using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Every transient visual in the game: sparks, smoke, blood, debris, tracers, muzzle
/// flash, shock rings and projected decals. Particles live in MultiMesh pools, so a
/// whole horde dying at once still costs a handful of draw calls and zero allocations.
/// </summary>
public sealed partial class Fx : Node3D
{
	public static Fx I;

	/// <summary>Screen shake request; the player listens and applies view space shake.</summary>
	[Signal] public delegate void ShookEventHandler(float amount, Vector3 at);

	public Node3D DecalRoot;
	public Node3D Root;

	private Pool _sparks, _smoke, _blood, _debris, _glow;
	private readonly List<Streak> _tracers = new();
	private readonly List<DecalQ> _decals = new();
	private readonly Queue<DecalQ> _freeDecals = new();
	private readonly List<Shock> _rings = new();
	private readonly List<Lamp> _lamps = new();
	private Rng _r = new Rng(4242);


	public override void _Ready()
	{
		I = this;
		Root = new Node3D { Name = "Effects" };
		DecalRoot = new Node3D { Name = "Decals" };
		AddChild(Root);
		AddChild(DecalRoot);

		_sparks = new Pool(this, "sparks", Spr.Get("spark"), 420, true, false);
		_glow = new Pool(this, "glow", Spr.Get("flare"), 96, true, false);
		_smoke = new Pool(this, "smoke", Spr.Get("smoke"), 300, true, true);
		_blood = new Pool(this, "blood", Spr.Get("blood_0"), 260, false, false);
		_debris = new Pool(this, "debris", Spr.Get("dust"), 220, false, false);

		for (int i = 0; i < 20; i++) _tracers.Add(new Streak(this));
		for (int i = 0; i < 80; i++) { var d = new DecalQ(this); _decals.Add(d); _freeDecals.Enqueue(d); }
		for (int i = 0; i < 10; i++) _rings.Add(new Shock(this));
		for (int i = 0; i < 8; i++) _lamps.Add(new Lamp(this));

		// park the pools far below the floor while empty so they never pop into view
		foreach (Pool p in new[] { _sparks, _smoke, _blood, _debris, _glow }) p.Arm();
		SetProcess(true);
	}

	public static void Configure(Rng r) { if (r != null) I._r = r; }

	/// <summary>Random spin helper so impacts never look stamped.</summary>
	private static float Jitter(Rng r, float amt) => r.Float(-amt, amt);

	// ------------------------------------------------------------- particles

	/// <summary>Emit a cone burst. `kind` picks the pool/material.</summary>
	public static void Emit(PoolKind kind, Vector3 at, Vector3 dir, int count, float speed, float spread,
		float life, float size, Color col, float gravity = -9f, float drag = 1.5f)
	{
		if (I == null) return;
		Pool p = PoolFor(kind);
		p?.Burst(at, dir, count, speed, spread, life, size, col, gravity, drag);
	}

	public static Pool PoolFor(PoolKind k) => k switch
	{
		PoolKind.Spark => I._sparks,
		PoolKind.Smoke => I._smoke,
		PoolKind.Blood => I._blood,
		PoolKind.Debris => I._debris,
		_ => I._glow
	};

	public override void _Process(double delta)
	{
		float dt = (float)Math.Min(delta, 0.06);
		for (int i = 0; i < 5; i++)
		{
			Pool p = i switch
			{
				0 => _sparks, 1 => _smoke, 2 => _blood, 3 => _debris, _ => _glow
			};
			p.Step(dt);
		}
		for (int i = 0; i < _tracers.Count; i++) _tracers[i].Step(dt);
		for (int i = 0; i < _decals.Count; i++) _decals[i].Step(dt);
		for (int i = 0; i < _rings.Count; i++) _rings[i].Step(dt);
		for (int i = 0; i < _lamps.Count; i++) _lamps[i].Step(dt);
	}

	public void Shake(float amount, Vector3 at) => EmitSignal(SignalName.Shook, amount, at);
	/// <summary>Add camera shake from anywhere, including static helpers.</summary>
	public static void ShakeNow(float amount) { if (I != null) I.Shake(amount, I.GlobalPosition); }


	// --------------------------------------------------------------- pools

	public enum PoolKind { Spark, Smoke, Blood, Debris, Glow }

	/// <summary>One simulation slot. Struct-of-fields, no allocation ever.</summary>
	private sealed class P
	{
		public Vector3 Pos, Vel;
		public float Age, Life, S0, S1, Grav, Drag, FadePow, GrowPow;
		public Color Tint = Colors.White;
		public bool Alive;
	}
}
