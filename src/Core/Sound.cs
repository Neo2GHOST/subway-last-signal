using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Procedural audio: every sample is synthesised into an AudioStreamWav at load
/// time, except enemy voices which prefer real recordings from VoiceFiles.
/// Buses carry an algorithmic reverb so the whole station sounds like a concrete tunnel.
/// </summary>
public static partial class Sound
{
	public const int Rate = 32000;

	/// <summary>Recorded voices get a standing level boost - the mix keys were
	/// balanced against loud synthesised blips, the real takes need the lift.</summary>
	public const float VoiceBoost = 7f;

	public const string BusMaster = "Master";
	public const string BusWeapon = "Weapon";
	public const string BusEnemy = "Enemy";
	public const string BusWorld = "World";
	public const string BusUi = "UI";
	public const string BusAmb = "Ambience";

	private static readonly Dictionary<string, AudioStreamWav> Cache = new();
	private static readonly List<AudioStreamPlayer> Pool = new();
	private static readonly List<AudioStreamPlayer3D> Pool3D = new();
	private static Node _root;
	private static bool _buses;
	private static int _next;
	private static int _next3D;
	private static float _masterDb = -2f;
	private static float _sfxDb;
	private static bool _muted;

	/// <summary>Creates the bus layout and player pool. Safe to call twice.</summary>
	public static void Init(Node root)
	{
		_root = root;

		// after a run ends the old Game is freed and takes the pooled players with
		// it; drop every dead or foreign-parented entry so they rebuild below the
		// new root, not the grave of the old one
		for (int i = Pool.Count - 1; i >= 0; i--)
			if (!GodotObject.IsInstanceValid(Pool[i]) || Pool[i].GetParent() != _root) Pool.RemoveAt(i);
		for (int i = Pool3D.Count - 1; i >= 0; i--)
			if (!GodotObject.IsInstanceValid(Pool3D[i]) || Pool3D[i].GetParent() != _root) Pool3D.RemoveAt(i);

		if (_buses) return;
		_buses = true;

		AddBus(BusWeapon, BusMaster, 0f);
		AddBus(BusEnemy, BusMaster, -1f);
		AddBus(BusWorld, BusMaster, -2f);
		AddBus(BusUi, BusMaster, -3f);
		AddBus(BusAmb, BusMaster, -7f);

		int master = AudioServer.GetBusIndex(BusMaster);
		if (master >= 0)
			AudioServer.AddBusEffect(master, new AudioEffectReverb { RoomSize = 0.9f, Wet = 0.3f, Dry = 0.8f, Hipass = 0.22f }, 0);

		int wb = AudioServer.GetBusIndex(BusWeapon);
		if (wb >= 0)
			AudioServer.AddBusEffect(wb, new AudioEffectReverb { RoomSize = 0.96f, Wet = 0.4f, Dry = 0.62f, Hipass = 0.3f }, 0);

		SetMasterVolume(_masterDb);
		GD.Print($"[SubWay] audio buses: {AudioServer.BusCount}, mix {AudioServer.GetMixRate()} Hz");
	}

	private static void AddBus(string name, string send, float volDb)
	{
		if (AudioServer.GetBusIndex(name) >= 0) return;
		int idx = AudioServer.BusCount;
		AudioServer.AddBus(idx);
		AudioServer.SetBusName(idx, name);
		AudioServer.SetBusSend(idx, send);
		AudioServer.SetBusVolumeDb(idx, volDb);
	}

	public static void SetMasterVolume(float db)
	{
		_masterDb = db;
		int i = AudioServer.GetBusIndex(BusMaster);
		if (i >= 0) AudioServer.SetBusVolumeDb(i, _muted ? -80f : db);
	}

	public static void SetSfxVolume(float db)
	{
		_sfxDb = db;
		Apply(BusWeapon, db);
		Apply(BusEnemy, db - 1f);
		Apply(BusWorld, db - 2f);
		Apply(BusUi, db - 3f);
	}

	private static void Apply(string bus, float db)
	{
		int i = AudioServer.GetBusIndex(bus);
		if (i >= 0) AudioServer.SetBusVolumeDb(i, _muted ? -80f : db);
	}

	public static void SetMuted(bool muted) => _muted = muted;
	public static bool Muted => _muted;

	/// <summary>Synthesise once, then serve from cache.</summary>
	public static AudioStreamWav Sfx(string key)
	{
		if (Cache.TryGetValue(key, out AudioStreamWav cached)) return cached;
		AudioStreamWav w = SfxFactory.Get(key) ?? Silence(0.05f);
		Cache[key] = w;
		return w;
	}

	public static AudioStreamWav Silence(float seconds)
	{
		int n = Math.Max(2, (int)(seconds * Rate)) * 2;
		return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Data = new byte[n] };
	}

	/// <summary>Unpositioned one-shot (UI, player-local sounds).</summary>
	public static void Play2D(string key, float volDb = 0f, float pitch = 1f)
	{
		if (_root == null || _muted || DevArgs.NoAudio) return;
		AudioStreamPlayer p = Next2D();
		if (p == null) return;
		float jitter = 1f;
		bool fileVoice = VoiceFiles.TryGet(key, out AudioStreamWav file, out jitter);
		p.Stream = fileVoice ? file : Sfx(key);
		p.VolumeDb = volDb + (fileVoice ? VoiceBoost : 0f);
		p.PitchScale = Math.Clamp(pitch * jitter, 0.2f, 4f);
		p.Play();
	}

	/// <summary>Positioned one-shot; distance is picked per sound kind unless overridden.</summary>
	public static void PlayAt(string key, Vector3 pos, float volDb = 0f, float pitch = 1f, float maxDistance = 0f)
	{
		if (_root == null || _muted || DevArgs.NoAudio) return;
		AudioStreamPlayer3D p = Next3D();
		if (p == null) return;
		float jitter = 1f;
		bool fileVoice = VoiceFiles.TryGet(key, out AudioStreamWav file, out jitter);
		p.Stream = fileVoice ? file : Sfx(key);
		p.VolumeDb = volDb + (fileVoice ? VoiceBoost : 0f);
		p.PitchScale = Math.Clamp(pitch * jitter, 0.2f, 4f);
		p.GlobalPosition = pos;
		p.MaxDistance = maxDistance > 0f ? maxDistance : DistanceFor(key);
		p.Play();
		if (fileVoice && DevArgs.Dev)
			GD.Print($"[voice] {key} vol={volDb + VoiceBoost:F1}dB pos=({pos.X:F0},{pos.Z:F0}) playing={p.Playing}");
	}

	private static float DistanceFor(string key) => key switch
	{
		"pistol_fire" or "smg_fire" => 52f,
		"shotgun_fire" or "rifle_fire" => 68f,
		"zombie_roar" => 88f,
		"zombie_growl" => 42f,
		"zombie_die" or "zombie_pain" => 32f,
		"brute_step" => 22f,
		"zombie_step" => 15f,
		"gate_buzz" or "gate_open" => 42f,
		"steam" => 18f,
		"wave_start" => 95f,
		_ => 26f
	};

	private static AudioStreamPlayer Next2D()
	{
		if (Pool.Count == 0)
		{
			for (int i = 0; i < 12; i++)
			{
				var p = new AudioStreamPlayer { Bus = BusWeapon };
				_root.AddChild(p);
				Pool.Add(p);
			}
		}
		for (int i = 0; i < Pool.Count; i++)
		{
			_next = (_next + 1) % Pool.Count;
			if (!Pool[_next].Playing) return Pool[_next];
		}
		_next = (_next + 1) % Pool.Count;
		return Pool[_next];
	}

	private static AudioStreamPlayer3D Next3D()
	{
		if (Pool3D.Count == 0)
		{
			// real voice clips are several seconds long; a horde plus footsteps and
			// impacts needs more slots than the old 1 s procedural grunts required
			for (int i = 0; i < 36; i++)
			{
				var p = new AudioStreamPlayer3D { Bus = BusWorld, MaxDb = 3f, UnitSize = 2f };
				_root.AddChild(p);
				Pool3D.Add(p);
			}
		}
		for (int i = 0; i < Pool3D.Count; i++)
		{
			_next3D = (_next3D + 1) % Pool3D.Count;
			if (!Pool3D[_next3D].Playing) return Pool3D[_next3D];
		}
		_next3D = (_next3D + 1) % Pool3D.Count;
		return Pool3D[_next3D];
	}

	public static void StopAll()
	{
		foreach (AudioStreamPlayer p in Pool) if (GodotObject.IsInstanceValid(p)) p.Stop();
		foreach (AudioStreamPlayer3D p in Pool3D) if (GodotObject.IsInstanceValid(p)) p.Stop();
		Music.StopAll();
	}
}


