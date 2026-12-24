using System;
using Godot;

/// <summary>
/// Tiny procedural audio builder: accumulate primitives into a mono float buffer,
/// post-process, then bake to a 16-bit AudioStreamWav.
/// </summary>
public sealed partial class Ab
{
	public const int Rate = Sound.Rate;

	private readonly float[] _b;

	public Ab(double seconds)
	{
		int n = Math.Max(4, (int)(seconds * Rate));
		_b = new float[n];
	}

	public int Cap => _b.Length;
	public float this[int i] { get => _b[i]; set => _b[i] = value; }
	public float Seconds => (float)(_b.Length / (double)Rate);

	public static Ab Of(double seconds) => new Ab(seconds);

	private int Idx(double t) => (int)(t * Rate);

	/// <summary>Swept oscillator. shape: 0 sine, 1 tri, 2 saw, 3 square, 4 rich, 5 soft-square.</summary>
	public void Sin(double f0, double f1, double t0, double dur, double amp, double curve = 1.0, int shape = 0, double attack = 0.003, double decayPow = 1.0)
	{
		int i0 = Math.Max(0, Idx(t0));
		int i1 = Math.Min(_b.Length, Idx(t0 + dur));
		int span = Math.Max(1, i1 - i0);
		int att = Math.Max(1, (int)(attack * Rate));
		double phase = 0;
		double fRatio = f1 / Math.Max(0.0001, f0);
		for (int i = i0; i < i1; i++)
		{
			double tt = (i - i0) / (double)span;
			double attEnv = Math.Min(1.0, (i - i0) / (double)att);
			double env = attEnv * Math.Pow(Math.Max(0.0, 1.0 - tt), decayPow);
			double f = f0 * Math.Pow(Math.Max(0.0001, fRatio), Math.Pow(tt, curve));
			phase += 2.0 * Math.PI * f / Rate;
			if (phase > 2.0 * Math.PI) phase -= 2.0 * Math.PI;
			double p = phase / (2.0 * Math.PI);
			double s = shape switch
			{
				1 => 4.0 * Math.Abs(p - Math.Round(p)) - 1.0,
				2 => 2.0 * (p - Math.Floor(p)) - 1.0,
				3 => Math.Sin(phase) > 0 ? 1.0 : -1.0,
				4 => Math.Sin(phase) + 0.35 * Math.Sin(2 * phase) + 0.18 * Math.Sin(3 * phase),
				5 => Math.Sign(Math.Sin(phase)) * Math.Pow(Math.Abs(Math.Sin(phase)), 0.55),
				_ => Math.Sin(phase)
			};
			_b[i] += (float)(s * env * amp);
		}
	}

	/// <summary>Short broadband transient: mechanical clicks, strikes, contact noise.</summary>
	public void Click(double t0, double amp, double tone = 0.5, double dur = 0.004)
	{
		int i0 = Math.Max(0, Idx(t0));
		int n = Math.Max(2, Idx(dur));
		for (int k = 0; k < n && i0 + k < _b.Length; k++)
		{
			double e = 1.0 - k / (double)n;
			double r = U.Hash01(k, i0, 7) * 2.0 - 1.0;
			_b[i0 + k] += (float)((r * 0.85 + Math.Sin(k * (1.5 + tone * 7.0)) * 0.4) * e * amp);
		}
	}

	/// <summary>Filtered noise burst: breath, hiss, rumble, scuffs. decayPow>1 = fast tail.</summary>
	public void Noise(double t0, double dur, double amp, double cutoffHz = 4000, double decayPow = 1.4)
	{
		int i0 = Math.Max(0, Idx(t0));
		int i1 = Math.Min(_b.Length, Idx(t0 + dur));
		int span = Math.Max(1, i1 - i0);
		double a = 1.0 - Math.Exp(-2.0 * Math.PI * Math.Min(14000, cutoffHz) / Rate);
		double lp = 0;
		int seed = (int)(t0 * 1000.0) & 0xFFFF;
		for (int i = i0; i < i1; i++)
		{
			double tt = (i - i0) / (double)span;
			double raw = U.Hash01(i, seed, 131) * 2.0 - 1.0;
			lp += a * (raw - lp);
			double body = 0.18 + 0.82 * Math.Min(1.0, tt * 22.0);
			_b[i] += (float)(lp * Math.Pow(Math.Max(0.0, 1.0 - tt), decayPow) * body * amp);
		}
	}

	/// <summary>Damped resonant ring with harmonics: metal tang, glass, body thud.</summary>
	public void Ping(double t0, double freq, double decaySec, double amp, int harmonics = 3, double damp = 1.0)
	{
		int i0 = Math.Max(0, Idx(t0));
		int i1 = Math.Min(_b.Length, i0 + Math.Max(4, Idx(decaySec * 4.0)));
		for (int h = 1; h <= harmonics; h++)
		{
			double f = freq * h * (1.0 + (h - 1) * 0.008);
			double k = Math.Max(0.01, damp * decaySec / h);
			float a = (float)(amp / (h * 1.3));
			for (int i = i0; i < i1; i++)
			{
				double t = (i - i0) / (double)Rate;
				_b[i] += (float)(Math.Sin(2.0 * Math.PI * f * t) * Math.Exp(-t / k) * a);
			}
		}
	}

	/// <summary>Layer another builder on top, optionally delayed.</summary>
	public void Add(Ab other, double at = 0, double gain = 1.0)
	{
		int o = Idx(at);
		for (int i = 0; i < other.Cap && o + i >= 0 && o + i < _b.Length; i++)
			_b[o + i] += other._b[i] * (float)gain;
	}

	public Ab Lowpass(double cutoffHz, int passes = 1)
	{
		double a = 1.0 - Math.Exp(-2.0 * Math.PI * cutoffHz / Rate);
		for (int p = 0; p < passes; p++)
		{
			double lp = 0;
			for (int i = 0; i < _b.Length; i++) { lp += a * (_b[i] - lp); _b[i] = (float)lp; }
		}
		return this;
	}

	public Ab Highpass(double cutoffHz)
	{
		double r = Math.Exp(-2.0 * Math.PI * cutoffHz / Rate);
		double prevIn = 0, prevOut = 0;
		for (int i = 0; i < _b.Length; i++)
		{
			double cur = _b[i];
			double outv = r * (prevOut + cur - prevIn);
			_b[i] = (float)outv;
			prevIn = cur; prevOut = outv;
		}
		return this;
	}

	public Ab SoftClip(double drive = 1.6)
	{
		double d = Math.Max(0.05, drive);
		double norm = Math.Tanh(d);
		for (int i = 0; i < _b.Length; i++) _b[i] = (float)(Math.Tanh(_b[i] * d) / norm);
		return this;
	}

	public Ab Normalize(float peak = 0.86f)
	{
		float max = 0.0001f;
		for (int i = 0; i < _b.Length; i++) max = Math.Max(max, Math.Abs(_b[i]));
		float g = peak / max;
		if (g > 0.93f && g < 1.08f) return this;
		for (int i = 0; i < _b.Length; i++) _b[i] *= g;
		return this;
	}

	public Ab Gain(float g)
	{
		for (int i = 0; i < _b.Length; i++) _b[i] *= g;
		return this;
	}

	public Ab Fade(float fadeIn = 0.004f, float fadeOut = 0.012f)
	{
		int fi = Math.Max(1, (int)(fadeIn * Rate)), fo = Math.Max(1, (int)(fadeOut * Rate));
		for (int i = 0; i < Math.Min(fi, _b.Length); i++) _b[i] *= i / (float)fi;
		for (int i = 0; i < Math.Min(fo, _b.Length); i++) _b[_b.Length - 1 - i] *= i / (float)fo;
		return this;
	}

	/// <summary>Crude comb "tunnel" reverb for ambience beds.</summary>
	public Ab Comb(float mix = 0.35f, float decay = 0.42f)
	{
		int[] taps = { 1571, 2411, 3989, 5167, 7103, 9311 };
		var wet = new float[_b.Length];
		for (int t = 0; t < taps.Length; t++)
		{
			int d = taps[t];
			float g = decay - t * 0.04f;
			float acc = 0;
			for (int i = 0; i < _b.Length; i++)
			{
				acc = _b[i] + acc * g;
				wet[i] += acc * 0.14f;
			}
		}
		for (int i = 0; i < _b.Length; i++) _b[i] = _b[i] * (1f - mix) + wet[i] * mix;
		return Fade(0.01f, 0.05f);
	}

	private static void Write16(byte[] dst, int o, float v)
	{
		v = Math.Clamp(v, -1f, 1f);
		short s = (short)(v * 32000f);
		dst[o] = (byte)(s & 0xFF);
		dst[o + 1] = (byte)((s >> 8) & 0xFF);
	}

	/// <summary>Bake a widened stereo variant (right = delayed copy).</summary>
	public AudioStreamWav StereoWav(float width = 0.35f, float delayMs = 13f)
	{
		int d = Math.Max(1, (int)(delayMs * 0.001f * Rate));
		var data = new byte[_b.Length * 4];
		for (int i = 0; i < _b.Length; i++)
		{
			float l = _b[i];
			float r = _b[Math.Max(0, i - d)] * width + l * (1f - width);
			Write16(data, i * 4, l);
			Write16(data, i * 4 + 2, r);
		}
		return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Stereo = true, Data = data };
	}

	public AudioStreamWav Wav(bool loop = false, float loopStart = 0f, float loopEnd = 0f)
	{
		var data = new byte[_b.Length * 2];
		for (int i = 0; i < _b.Length; i++) Write16(data, i * 2, _b[i]);
		var w = new AudioStreamWav
		{
			Format = AudioStreamWav.FormatEnum.Format16Bits,
			MixRate = Rate,
			Stereo = false,
			Data = data
		};
		if (loop)
		{
			w.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
			w.LoopBegin = Math.Clamp((int)(loopStart * Rate), 0, _b.Length - 1);
			w.LoopEnd = Math.Clamp(loopEnd <= 0 ? _b.Length : (int)(loopEnd * Rate), 1, _b.Length);
		}
		return w;
	}
}


