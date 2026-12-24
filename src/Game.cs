using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// The game root: builds the station, wires the systems together, runs the wave loop and
/// the shop, keeps score, and handles restart. This is the only place that knows about
/// every subsystem; everything else talks through the few static handles they publish.
/// </summary>
public sealed partial class Game : Node3D
{
	public static Game I;

	public enum Phase { Boot, Intro, Playing, Shop, Dead }

	public Phase Stage = Phase.Boot;
	public Station World;
	public LightRig Lights;
	public Node3D PickupRoot;
	public Node3D EnemyRoot;
	public Rng R;

	public int Coins;
	public int Kills;
	public int Headshots;
	public int WaveNumber;
	public float TimeAlive;
	public bool Over;

	private Player _player;
	private float _traceT;
	private Hud _hud;
	private float _restartT;
	private int _shots;
	private bool _firstSpawnPending = true;

	public bool Running => Stage == Phase.Playing || Stage == Phase.Shop;
	public bool Busy => _player != null && _player.Reloading;
	public int Seed => DevArgs.Seed;

	public override void _Ready()
	{
		I = this;
		EnsureInput();
		Engine.TimeScale = Math.Max(0.05f, DevArgs.Speed);
		R = new Rng(DevArgs.Seed == 0 ? unchecked((int)System.Environment.TickCount) : DevArgs.Seed);
		Name = "Game";

		if (DevArgs.Mute) Sound.SetMuted(true);
		GetTree().AutoAcceptQuit = !DevArgs.Dev;

		PickupRoot = new Node3D { Name = "Pickups" };
		EnemyRoot = new Node3D { Name = "Enemies" };
		AddChild(PickupRoot);
		AddChild(EnemyRoot);

		BuildEnvironment();
		if (!DevArgs.NoAudio)
		{
			Sound.Init(this);
			Music.Init(this);
		}

		var fx = new Fx { Name = "Fx" };
		AddChild(fx);
		Fx.Configure(new Rng(DevArgs.Seed ^ 0xFACE));
		Projectile.Prewarm(this);

		World = new Station(NewNode("Station"));
		Lights = new LightRig { Name = "Lights" };
		AddChild(Lights);
		World.Build(R);
		World.Dress(R);
		Lights.Build(R);

		_player = new Player { Name = "Player" };
		AddChild(_player);
		_player.Configure(World, DevArgs.Seed);
		_player.PlaceAt(L.PlayerStart, MathF.PI * 0.5f);

		_hud = new Hud { Name = "Hud" };
		AddChild(_hud);

		Ambience();
		StartWave(Math.Max(1, DevArgs.StartWave));
		if (DevArgs.AutoPlay) AddChild(new AutoPlay(this) { Name = "AutoPlay" });
		GD.Print($"[SubWay] ready: seed {DevArgs.Seed}, wave {WaveNumber}, {(DevArgs.Dev ? "dev" : "player")} mode");
	}

	private Node3D NewNode(string name)
	{
		var n = new Node3D { Name = name };
		AddChild(n);
		return n;
	}

	/// <summary>
	/// <c>--shot N</c>: a PNG in the user folder at game frame N after boot, so a look pass can
	/// be reviewed without a person at the keyboard. <c>--shots=</c> (default 1, max 8) takes a
	/// burst every <c>--shotgap=</c> frames (default 150), and every capture prints where the
	/// camera is and where the nearest live enemy sits relative to the view — the difference
	/// between "hidden by dark" and "never drawn" in one line.
	/// </summary>
	private void TickScreenshot()
	{
		int at = DevArgs.ShotAt;
		if (at <= 0 || _shots >= Math.Clamp(DevArgs.Num("shots", 1), 1, 8)) return;
		float due = (at + _shots * Math.Max(10, DevArgs.Num("shotgap", 150))) / 60f;
		if (TimeAlive < due) return;
		_shots++;
		Image img = GetViewport().GetTexture().GetImage();
		if (img == null || img.GetWidth() < 8)
		{
			GD.Print("[SubWay] no picture to save (nothing is being rendered)");
			return;
		}
		string path = $"user://shot-{DevArgs.Seed}-{_shots}.png";
		img.SavePng(path);
		GD.Print($"[SubWay] wrote {ProjectSettings.GlobalizePath(path)}");
		GD.Print(FrameReport());
	}

	/// <summary>One line for the log: camera pose, lamp count, and the nearest enemy's bearing.</summary>
	private string FrameReport()
	{
		if (_player == null) return "[shot] no player";
		Vector3 eye = _player.EyePos;
		Vector3 fwd = -_player.Cam.GlobalTransform.Basis.Z;
		Enemy near = null;
		float nd = float.MaxValue;
		foreach (Enemy e in Enemy.Live)
		{
			if (e == null || e.Dead) continue;
			float d = e.GlobalPosition.DistanceTo(eye);
			if (d < nd) { nd = d; near = e; }
		}
		string foe = "none";
		if (near != null)
		{
			Vector3 to = near.Head - eye;
			float ang = fwd.AngleTo(to) * U.Rad2Deg;
			foe = $"{near.Type} {nd:0.0}m off-axis {ang:0}\u00b0 at {near.GlobalPosition.X:0},{near.GlobalPosition.Y:0},{near.GlobalPosition.Z:0}";
		}
		return $"[shot] cam {eye.X:0.0},{eye.Y:0.0},{eye.Z:0.0} fwd {fwd.X:0.0},{fwd.Z:0.0} " +
			   $"lamps {Lights?.LitCount ?? -1}/{Lights?.FixtureCount ?? -1} stage {Stage} wave {WaveNumber} enemy {foe}";
	}

	/// <summary>
	/// The moves list, declared here rather than in project.godot so the key defaults live
	/// next to the code that uses them. WASD, space, ctrl, shift.
	/// </summary>
	private static void EnsureInput()
	{
		AddAction("move_forward", Key.W, Key.Up);
		AddAction("move_backward", Key.S, Key.Down);
		AddAction("move_left", Key.A, Key.Left);
		AddAction("move_right", Key.D, Key.Right);
		AddAction("jump", Key.Space);
		AddAction("crouch", Key.Ctrl);
		AddAction("move_sprint", Key.Shift);
		AddAction("use", Key.E);
		AddAction("fire", MouseButton.Left);
		AddAction("aim", MouseButton.Right);
	}

	private static void AddAction(string name, params Key[] keys)
	{
		if (InputMap.HasAction(name)) return;
		InputMap.AddAction(name);
		foreach (Key k in keys)
		{
			var ev = new InputEventKey { PhysicalKeycode = k };
			InputMap.ActionAddEvent(name, ev);
		}
	}

	private static void AddAction(string name, params MouseButton[] buttons)
	{
		if (InputMap.HasAction(name)) return;
		InputMap.AddAction(name);
		foreach (MouseButton b in buttons)
			InputMap.ActionAddEvent(name, new InputEventMouseButton { ButtonIndex = b });
	}

	/// <summary>The look of the place: cold ambient, thick air, bloom that makes lamps bleed.</summary>
	private void BuildEnvironment()
	{
		var we = new WorldEnvironment { Name = "WorldEnvironment" };
		var e = new Godot.Environment
		{
			BackgroundMode = Godot.Environment.BGMode.Color,
			BackgroundColor = new Color(0.006f, 0.008f, 0.012f),
			AmbientLightSource = Godot.Environment.AmbientSource.Color,
			AmbientLightColor = new Color(0.16f, 0.2f, 0.28f),
			AmbientLightEnergy = 0.09f,
			TonemapMode = Godot.Environment.ToneMapper.Aces,
			TonemapWhite = 1.35f,
			FogEnabled = true,
			FogLightColor = new Color(0.36f, 0.42f, 0.5f),
			FogDensity = 0.0064f,
			FogHeight = 0f,
			FogHeightDensity = 2.1f,
			VolumetricFogEnabled = true,
			VolumetricFogAlbedo = new Color(0.74f, 0.8f, 0.92f),
			VolumetricFogDensity = 0.0034f,
			VolumetricFogEmission = new Color(0.014f, 0.019f, 0.032f),
			VolumetricFogAnisotropy = 0.55f,
			VolumetricFogLength = 80f,
			GlowEnabled = true,
			GlowNormalized = false,
			GlowBloom = 0.045f,
			GlowStrength = 0.62f,
			GlowMix = 0.65f,
			GlowIntensity = 0.55f,
			GlowHdrThreshold = 0.62f,
			AdjustmentEnabled = true,
			AdjustmentContrast = 1.06f,
			AdjustmentSaturation = 0.88f,
			AdjustmentBrightness = 0.99f
		};
		we.Environment = e;
		AddChild(we);
	}

	private void Ambience()
	{
		if (DevArgs.NoAudio) return;
		Music.Play(DevArgs.AutoStart ? Music.TrackCalm : Music.TrackMenu, -18f);
		Music.Bed("amb_hum", Sound.BusAmb, -16f);
		Music.Bed("amb_tunnel", Sound.BusAmb, -20f);
		Sound.Play2D("amb_far", -22f, 1f);
	}
}
