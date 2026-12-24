using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Real voice recordings (Mixkit, see assets/voice/README.txt) that replace the
/// synthesised enemy voices where present. Files live in res://assets/voice named
/// "&lt;sound key&gt;__&lt;n&gt;.wavx" - the odd extension keeps the Godot importer from
/// touching them, so the raw bytes survive exported builds and AudioStreamWav
/// parses the RIFF data itself. Missing folder or key falls back to the procedurally
/// synthesised voice, so the game can never end up silent.
/// </summary>
public static class VoiceFiles
{
	private static readonly Dictionary<string, List<AudioStreamWav>> ByKey = new();
	private static readonly Random Rng = new();
	private static bool _loaded;

	/// <summary>Picks a random recording for the key, plus a small pitch jitter so
	/// repeats never sound identical. False = use the procedural voice.</summary>
	public static bool TryGet(string key, out AudioStreamWav stream, out float jitter)
	{
		stream = null;
		jitter = 1f;
		if (!_loaded) Load();
		if (!ByKey.TryGetValue(key, out List<AudioStreamWav> list) || list.Count == 0) return false;
		stream = list[Rng.Next(list.Count)];
		jitter = 0.94f + (float)Rng.NextDouble() * 0.13f;
		return true;
	}

	private static void Load()
	{
		_loaded = true;
		using DirAccess dir = DirAccess.Open("res://assets/voice");
		if (dir == null) return;
		foreach (string f in dir.GetFiles())
		{
			if (!f.EndsWith(".wavx", StringComparison.Ordinal)) continue;
			string name = f[..^5];
			int sep = name.IndexOf("__", StringComparison.Ordinal);
			string key = sep > 0 ? name[..sep] : name;
			AudioStreamWav w = ReadWav("res://assets/voice/" + f);
			if (w == null) { GD.PushWarning($"[Sound] unreadable voice file {f}"); continue; }
			Normalize(w, 0.15f);
			if (!ByKey.TryGetValue(key, out List<AudioStreamWav> list))
				ByKey[key] = list = new List<AudioStreamWav>();
			list.Add(w);
		}
		int total = 0;
		foreach (KeyValuePair<string, List<AudioStreamWav>> kv in ByKey) total += kv.Value.Count;
		GD.Print($"[Sound] voice recordings loaded: {total} files, keys: {string.Join(", ", ByKey.Keys)}");
	}

	/// <summary>Minimal RIFF/PCM reader. The .wavx files are deliberately not imported
	/// by the editor (so exports keep the raw bytes), which means Godot's resource
	/// loader cannot see them, so we parse the header ourselves. 16-bit PCM only,
	/// which is exactly what the ffmpeg recipe in README.txt produces.</summary>
	private static AudioStreamWav ReadWav(string path)
	{
		using FileAccess f = FileAccess.Open(path, FileAccess.ModeFlags.Read);
		if (f == null) return null;
		byte[] b = f.GetBuffer((long)f.GetLength());
		if (b.Length < 44 || Tag(b, 0) != "RIFF" || Tag(b, 8) != "WAVE") return null;

		int channels = 0, rate = 0, bits = 0, codec = 0;
		long dataOff = -1, dataLen = 0;
		for (long p = 12; p + 8 <= b.Length; )
		{
			string id = Tag(b, p);
			long size = (uint)(b[p + 4] | (b[p + 5] << 8) | (b[p + 6] << 16) | (b[p + 7] << 24));
			long body = p + 8;
			if (id == "fmt ")
			{
				codec = (short)(b[body] | (b[body + 1] << 8));
				channels = b[body + 2] | (b[body + 3] << 8);
				rate = b[body + 4] | (b[body + 5] << 8) | (b[body + 6] << 16) | (b[body + 7] << 24);
				bits = b[body + 14] | (b[body + 15] << 8);
			}
			else if (id == "data")
			{
				dataOff = body;
				dataLen = Math.Min(size, b.Length - body);
			}
			p = body + size + (size & 1);
		}
		if (dataOff < 0 || codec != 1 || bits != 16 || channels is < 1 or > 2 || rate <= 0)
		{
			GD.PushWarning($"[Sound] {path}: only 16-bit PCM wav supported (codec {codec}, {bits} bit, {channels} ch)");
			return null;
		}
		AudioStreamWav w = new()
		{
			Format = AudioStreamWav.FormatEnum.Format16Bits,
			MixRate = rate,
			Stereo = channels == 2,
		};
		// NOTE: build the sample array locally and assign once - the Data getter
		// hands out copies, so mutating w.Data in place would be thrown away.
		byte[] pcm = new byte[dataLen];
		Array.Copy(b, dataOff, pcm, 0, dataLen);
		w.Data = pcm;
		return w;
	}

	private static string Tag(byte[] b, long p) =>
		$"{(char)b[p]}{(char)b[p + 1]}{(char)b[p + 2]}{(char)b[p + 3]}";

	/// <summary>Peak AND loudness normalisation of the raw 16-bit PCM. Internet recordings
	/// sit 15-25 dB below the synthesised voices the volume keys were balanced against,
	/// so every clip is pushed toward a target RMS while the peak is capped at 0.98 -
	/// otherwise quiet takes play as an inaudible whisper under gunfire.</summary>
	private static void Normalize(AudioStreamWav w, float targetRms)
	{
		byte[] d = w.Data;
		double sum = 0;
		int peak = 0;
		for (int i = 0; i + 1 < d.Length; i += 2)
		{
			int s = (short)(d[i] | (d[i + 1] << 8));
			if (s == short.MinValue) s = short.MaxValue;
			int a = Math.Abs(s);
			if (a > peak) peak = a;
			sum += (double)s * s;
		}
		if (peak <= 0) return;
		double rms = Math.Sqrt(sum / Math.Max(1, d.Length / 2)) / 32768.0;
		double g = 0.98 * 32768.0 / peak;
		if (rms > 0.0005) g = Math.Min(g, targetRms / rms);
		if (g is > 0.995 and < 1.005) return;
		for (int i = 0; i + 1 < d.Length; i += 2)
		{
			int s = (short)(d[i] | (d[i + 1] << 8));
			int v = (int)(s * g);
			v = Math.Clamp(v, short.MinValue + 1, short.MaxValue - 1);
			d[i] = (byte)(v & 0xFF);
			d[i + 1] = (byte)((v >> 8) & 0xFF);
		}
		w.Data = d;
	}
}
