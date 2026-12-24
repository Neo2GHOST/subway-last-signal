using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Ceiling strip lights: housings, glowing tubes and spot lights that brown out, stutter
/// and strobe. One rig drives every fixture so a wave can darken the whole station in a
/// single call, and only the handful of fixtures near the player are ever switched on.
/// </summary>
public sealed partial class LightRig : Node3D
{
	public enum Mood { Dead, Steady, Failing, Strobe, Dying }

	private sealed class Fixture
	{
		public OmniLight3D Light;
		public StandardMaterial3D Tube;
		public Vector3 Pos;
		public float Nominal;
		public Mood Mode;
		public float Phase;
		public float FailChance;
		public float MuteUntil;
		public float Level;
		public float Hue;
	}

	private readonly List<Fixture> _fx = new();
	private Rng _r = new Rng(1);
	private float _surge;
	private float _surgeUp;
	private float _time;

	/// <summary>Global station power 0..1 (brownouts when the horde trips the board).</summary>
	public float Power = 1f;

	public override void _Ready() => SetProcess(false);

	public void Build(Rng r)
	{
		_r = r;
		foreach (Node c in GetChildren()) { c.QueueFree(); }
		_fx.Clear();

		// main hall runs: two rows above the platforms, one over the track
		AddRow(new Vector3(0f, 0f, -10.2f), 4.92f, 9);
		AddRow(new Vector3(0f, 0f, 10.2f), 4.92f, 9);
		AddRow(new Vector3(0f, 0f, 0f), 5.05f, 8, 0.82f);

		// emergency exit signs and a couple of wall pack survivors
		foreach (float x in new[] { -30f, 30f })
			ExitSign(new Vector3(x, 3.4f, x < 0 ? 14.6f : -14.6f), x < 0);
		WallPack(new Vector3(-8f, 3.6f, 14.5f));
		WallPack(new Vector3(18f, 3.6f, -14.5f));

		SetProcess(true);
		GD.Print($"[SubWay] lighting: {_fx.Count} fixtures");
	}

	private void AddRow(Vector3 center, float y, int count, float scale = 1f)
	{
		float span = L.MaxX - L.MinX - 8f;
		for (int i = 0; i < count; i++)
		{
			float t = count == 1 ? 0.5f : i / (float)(count - 1);
			float x = L.MinX + 4f + t * span;
			// stagger the track row so it does not line up with the platform rows
			if (Mathf.Abs(center.Z) < 0.1f) x += span / (count * 2f);
			Fixture f = FixtureAt(new Vector3(x, y, center.Z), 2.35f * scale, Mood.Steady);
		}
	}

	private Fixture FixtureAt(Vector3 pos, float nominal, Mood mode)
	{
		var f = new Fixture
		{
			Pos = pos,
			Nominal = nominal,
			Mode = mode,
			Phase = _r.Float(U.Tau),
			FailChance = mode == Mood.Failing ? _r.Float(0.5f, 2.4f) : 0f,
			Hue = _r.Range(-0.03f, 0.05f)
		};

		// housing + diffuser
		var shell = Mats.Lit(new Color(0.24f, 0.25f, 0.26f), 0.5f, 0.35f);
		Geo.Box(this, pos + Vector3.Up * 0.13f, new Vector3(2.35f, 0.16f, 0.42f), shell, "LHousing");
		Geo.Box(this, pos + Vector3.Up * 0.03f, new Vector3(2.05f, 0.06f, 0.30f),
			Mats.Lit(new Color(0.78f, 0.79f, 0.76f), 0.5f), "LReflector");
		f.Tube = Mats.Emissive(new Color(0.83f + f.Hue, 0.88f, 0.78f - f.Hue), 1.6f);
		Geo.Mesh(this, pos, new BoxMesh { Size = new Vector3(2.0f, 0.04f, 0.26f) }, f.Tube, "LTube");

		f.Light = new OmniLight3D
		{
			Position = pos + Vector3.Down * 0.35f,
			LightColor = new Color(0.86f + f.Hue, 0.90f, 0.80f - f.Hue),
			LightEnergy = nominal,
			OmniRange = 13f,
			OmniAttenuation = 1.42f,
			ShadowEnabled = false,
			DistanceFadeShadow = 26f
		};
		AddChild(f.Light);
		_fx.Add(f);
		return f;
	}

	/// <summary>Green glowing EXIT box with its own weak light.</summary>
	private void ExitSign(Vector3 pos, bool faceNegX)
	{
		var tex = Spr.Sign("WAY OUT", "", new Color(0.35f, 0.95f, 0.55f), 2.2f, 1234, 0);
		Geo.Quad(this, pos, new Vector2(1.1f, 0.5f),
			Mats.Alpha(tex, unshaded: true, doubleSided: true), faceNegX ? "+x" : "-x", "ExitSign");
		var l = new OmniLight3D
		{
			Position = pos + (faceNegX ? Vector3.Left * 0.2f : Vector3.Right * 0.2f),
			LightColor = new Color(0.35f, 0.95f, 0.5f),
			LightEnergy = 0.5f,
			OmniRange = 5f,
			OmniAttenuation = 2.1f,
			ShadowEnabled = false
		};
		AddChild(l);
		_fx.Add(new Fixture
		{
			Pos = pos, Nominal = 0.5f, Mode = Mood.Failing, Light = l,
			Phase = 1.7f, FailChance = 0.4f, Tube = null
		});
	}

	/// <summary>Sealed wall pack: caged bulb that mostly works.</summary>
	private void WallPack(Vector3 pos)
	{
		FixtureAt(pos, 1.15f, _r.Chance(0.5f) ? Mood.Steady : Mood.Failing);
	}

	// ---------------------------------------------------------------- driving

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		_time += dt;

		// surge envelope: lights flare when a wave starts, then settle
		_surgeUp = _surgeUp > 0f ? MathF.Max(0f, _surgeUp - dt * 1.6f) : 0f;
		_surge = MathF.Max(_surge, _surgeUp);
		_surge = U.Damp(_surge, 0f, 2.2f, dt);

		float p = U.Clamp(Power, 0f, 1.4f);
		foreach (Fixture f in _fx)
		{
			float target = f.Nominal * p;
			switch (f.Mode)
			{
				case Mood.Dead: target = 0f; break;
				case Mood.Dying:
				{
					// slow strobe with random blackouts
					float s = MathF.Sin(_time * 8.5f + f.Phase);
					target *= s > -0.25f ? 1f : 0.05f;
					if (_r.Chance(f.FailChance * dt * 0.5f)) f.MuteUntil = _time + _r.Float(0.4f, 2.2f);
					if (_time < f.MuteUntil) target = 0f;
					break;
				}
				case Mood.Failing:
				{
					if (_r.Chance(f.FailChance * dt)) f.MuteUntil = _time + _r.Float(0.02f, 0.34f);
					if (_time < f.MuteUntil) target = target * 0.04f;
					else target *= 0.86f + 0.14f * MathF.Sin(_time * 47f + f.Phase);
					break;
				}
				case Mood.Strobe:
				{
					target *= MathF.Sin(_time * 13f + f.Phase) > 0f ? 1.35f : 0.04f;
					break;
				}
				default:
					target *= 0.965f + 0.035f * MathF.Sin(_time * 103f + f.Phase);
					break;
			}

			target *= 1f + _surge * 1.5f;
			// fast fix + hum: the visual tube tracks the lamp with a slight lag
			f.Level = f.Level < target ? Mathf.Min(target, f.Level + target * 26f * dt + 0.35f * dt)
				: U.Damp(f.Level, target, 34f, dt);
			f.Light.LightEnergy = f.Level;
			if (f.Tube != null) f.Tube.EmissionEnergyMultiplier = U.Clamp(f.Level * 0.72f, 0f, 6f);
		}
	}

	/// <summary>Black out a fraction of the hall for `sec` seconds (used when a wave lands).</summary>
	public void BrownOut(float sec, int count, Rng r)
	{
		for (int i = 0; i < count; i++)
		{
			Fixture f = _fx[r.Int(_fx.Count)];
			if (f.Mode == Mood.Dead) continue;
			f.MuteUntil = _time + sec * r.Float(0.4f, 1.3f);
		}
	}

	/// <summary>Everything flares: opening stinger for a wave.</summary>
	public void Surge(float amount = 1f) => _surgeUp = MathF.Max(_surgeUp, amount);

	/// <summary>Kill lights near a point (a brute smashing a fixture, a cable shot).</summary>
	public void Kill(Vector3 pos, float radius, Rng r)
	{
		foreach (Fixture f in _fx)
		{
			if (f.Pos.DistanceTo(pos) > radius) continue;
			if (f.Mode == Mood.Dead) continue;
			f.Mode = r.Chance(0.35f) ? Mood.Dying : Mood.Dead;
			Sound.PlayAt("light_off", f.Pos, -4f, r.Float(0.9f, 1.15f));
			Sound.PlayAt("hit_glass", f.Pos, -8f, r.Float(0.9f, 1.2f));
			return;
		}
	}

	/// <summary>Bring the dead ones back for the shop break so the safe zone feels safe.</summary>
	public void Restore(int count, Rng r)
	{
		for (int i = 0; i < count; i++)
		{
			Fixture f = _fx[r.Int(_fx.Count)];
			if (f.Mode == Mood.Dead || f.Mode == Mood.Dying)
			{
				f.Mode = r.Chance(0.3f) ? Mood.Failing : Mood.Steady;
				f.MuteUntil = 0f;
				Sound.PlayAt("light_on", f.Pos, -9f, r.Float(0.95f, 1.1f));
			}
		}
	}

	public void AllMood(Mood m)
	{
		foreach (Fixture f in _fx) { f.Mode = m; f.MuteUntil = 0f; }
	}

	/// <summary>Dim every lamp to a fraction, then let normal logic take over.</summary>
	public void SetPower(float p) => Power = p;

	public int LitCount
	{
		get
		{
			int n = 0;
			foreach (Fixture f in _fx) if (f.Level > 0.08f) n++;
			return n;
		}
	}

	public int FixtureCount => _fx.Count;
}
