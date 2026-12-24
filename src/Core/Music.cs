using System;
using System.Collections.Generic;
using Godot;

/// <summary>Crossfading music beds + ambience loops.</summary>
public static class Music
{
	public const string TrackMenu = "music_menu";
	public const string TrackCalm = "music_calm";
	public const string TrackTense = "music_tense";
	public const string TrackHorde = "music_horde";

	private static AudioStreamPlayer _a;
	private static AudioStreamPlayer _b;
	private static bool _aLive;
	private static Node _root;
	private static string _current = "";
	private static float _targetDb = -13f;
	private static bool _musicOn = true;
	private static readonly List<AudioStreamPlayer> Beds = new();

	public static void Init(Node root)
	{
		_root = root;
		if (!GodotObject.IsInstanceValid(_a) || _a.GetParent() != _root) { _a = MakePlayer(); _aLive = true; }
		if (!GodotObject.IsInstanceValid(_b) || _b.GetParent() != _root) _b = MakePlayer();
		for (int i = Beds.Count - 1; i >= 0; i--)
			if (!GodotObject.IsInstanceValid(Beds[i]) || Beds[i].GetParent() != _root) Beds.RemoveAt(i);
	}

	private static AudioStreamPlayer MakePlayer()
	{
		var p = new AudioStreamPlayer { Bus = Sound.BusAmb, VolumeDb = -60f };
		_root.AddChild(p);
		return p;
	}

	/// <summary>Crossfade to a track; no-op when it is already playing.</summary>
	public static void Play(string track, float db = -13f)
	{
		if (_root == null) return;
		bool same = _current == track;
		_current = track;
		_targetDb = db;
		if (!_musicOn || DevArgs.NoAudio || Sound.Muted)
		{
			FadeOut();
			return;
		}
		if (same && (_aLive ? _a : _b)?.Playing == true) return;

		AudioStreamPlayer from = _aLive ? _a : _b;
		AudioStreamPlayer to = _aLive ? _b : _a;
		_aLive = !_aLive;

		to.Stop();
		to.Stream = Sound.Sfx(track);
		to.VolumeDb = -60f;
		to.Play();
		to.CreateTween().TweenProperty(to, "volume_db", _targetDb, 1.1);

		if (from != null && from.Playing)
		{
			Tween f = from.CreateTween();
			f.TweenProperty(from, "volume_db", -60f, 1.1);
			AudioStreamPlayer dead = from;
			f.TweenCallback(Callable.From(() => dead.Stop()));
		}
	}

	public static string Current => _current;

	public static void SetVolume(float db)
	{
		_targetDb = db;
		if (_a != null && _a.Playing) _a.VolumeDb = db;
		if (_b != null && _b.Playing) _b.VolumeDb = db;
	}

	public static void SetMusicOn(bool on)
	{
		_musicOn = on;
		if (!on) FadeOut();
		else Play(string.IsNullOrEmpty(_current) ? TrackCalm : _current, _targetDb);
	}

	private static void FadeOut()
	{
		foreach (AudioStreamPlayer p in new[] { _a, _b })
		{
			if (p == null || !p.Playing) continue;
			AudioStreamPlayer dead = p;
			Tween t = p.CreateTween();
			t.TweenProperty(p, "volume_db", -60f, 0.5);
			t.TweenCallback(Callable.From(() => dead.Stop()));
		}
	}

	/// <summary>Unpositioned ambience bed (hum, tunnel wind, distant groans...). Loops forever.</summary>
	public static void Bed(string key, string bus, float db)
	{
		if (_root == null) return;
		AudioStreamPlayer p = null;
		foreach (AudioStreamPlayer e in Beds)
			if (e.Stream == Sound.Sfx(key)) p = e;
		if (p == null)
		{
			p = new AudioStreamPlayer { Bus = bus, VolumeDb = db, Stream = Sound.Sfx(key) };
			_root.AddChild(p);
			Beds.Add(p);
			if (!DevArgs.NoAudio && !Sound.Muted) p.Play();
		}
		p.VolumeDb = db;
	}

	public static void StopAll()
	{
		_a?.Stop();
		_b?.Stop();
		foreach (AudioStreamPlayer p in Beds) p.Stop();
	}

	public static void PauseAll(bool paused)
	{
		if (_a != null) _a.StreamPaused = paused;
		if (_b != null) _b.StreamPaused = paused;
		foreach (AudioStreamPlayer p in Beds) p.StreamPaused = paused;
	}
}

