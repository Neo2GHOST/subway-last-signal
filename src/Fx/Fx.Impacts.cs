using System;
using Godot;

public sealed partial class Fx
{
	// ============================================================== helpers

	public static void Spark(Vector3 at, Vector3 normal, int n = 10, float speed = 5f)
		=> Emit(PoolKind.Spark, at, normal, n, speed, 52f, 0.42f, 0.10f,
			new Color(1f, 0.72f, 0.28f, 1f), -13f, 1.1f);

	public static void Glow(Vector3 at, float size, Color col, float life = 0.09f)
		=> Emit(PoolKind.Glow, at, Vector3.Up, 1, 0.02f, 0f, life, size, col, 0f, 0f);

	public static void Smoke(Vector3 at, Vector3 normal, int n = 3, float size = 0.22f, Color? col = null)
		=> Emit(PoolKind.Smoke, at, normal, n, 1.1f, 46f, 1.15f, size,
			col ?? new Color(0.5f, 0.48f, 0.45f, 0.5f), 0.6f, 0.9f);

	public static void Debris(Vector3 at, Vector3 normal, int n = 8, float size = 0.07f, Color? col = null)
		=> Emit(PoolKind.Debris, at, normal, n, 3.4f, 62f, 0.85f, size,
			col ?? new Color(0.42f, 0.40f, 0.37f, 1f), -16f, 0.7f);

	public static void Ring(Vector3 at, Vector3 normal, float r0, float r1, float life, Color col)
	{
		if (I == null) return;
		foreach (Shock r in I._rings)
		{
			if (r.On) continue;
			r.Play(at, normal, r0, r1, life, col);
			return;
		}
	}

	public static void Flash(Vector3 at, Color col, float energy, float range, float life = 0.11f)
	{
		if (I == null) return;
		foreach (Lamp l in I._lamps)
		{
			if (l.On) continue;
			l.Play(at, col, energy, range, life);
			return;
		}
	}

	/// <summary>Place a surface decal; `depth` pushes the quad off the surface so it never z-fights.</summary>
	public static void Decal(string key, Vector3 pos, Vector3 normal, float size, float life, float depth = 0.012f)
	{
		if (I == null) return;
		DecalQ d = I._freeDecals.Count > 0 ? I._freeDecals.Dequeue() : I.OldestDecal();
		d.Play(key, pos + normal * depth, normal, size, I._r.Angle(), life);
	}

	/// <summary>Decals never run out: steal whichever one is closest to expiring.</summary>
	private DecalQ OldestDecal()
	{
		DecalQ best = _decals[0];
		float bestLeft = float.MaxValue;
		foreach (DecalQ d in _decals)
		{
			float left = d.On ? d.Life - d.Age : 0f;
			if (left < bestLeft) { bestLeft = left; best = d; }
		}
		return best;
	}

	private void Release(DecalQ d)
	{
		if (!_freeDecals.Contains(d)) _freeDecals.Enqueue(d);
	}

	// ============================================================== impacts

	/// <summary>Generic bullet impact: decal, dust, sparks and a surface-tuned sound.</summary>
	public static void Impact(Vector3 pos, Vector3 normal, SurfKind kind, float scale = 1f)
	{
		if (I == null) return;
		Rng r = I._r;
		switch (kind)
		{
			case SurfKind.Metal:
				Spark(pos, normal, (int)(9 * scale), 6f);
				Decal("bullet_hole", pos, normal, 0.11f * scale, 40f);
				Smoke(pos, normal, 1, 0.10f * scale, new Color(0.6f, 0.6f, 0.62f, 0.35f));
				Sound.PlayAt("hit_metal", pos, -6f, r.Float(0.92f, 1.1f));
				Flash(pos, new Color(1f, 0.75f, 0.35f), 1.4f * scale, 2.6f, 0.07f);
				break;
			case SurfKind.Concrete:
				Debris(pos, normal, (int)(10 * scale), 0.06f * scale);
				Smoke(pos, normal, 2, 0.16f * scale, new Color(0.62f, 0.60f, 0.56f, 0.45f));
				Decal("crack", pos, normal, 0.20f * scale, 40f);
				Sound.PlayAt("hit_concrete", pos, -5f, r.Float(0.9f, 1.08f));
				break;
			case SurfKind.Tile:
				Debris(pos, normal, (int)(7 * scale), 0.045f * scale, new Color(0.75f, 0.77f, 0.74f, 1f));
				Spark(pos, normal, 3, 3.2f);
				Decal("bullet_hole", pos, normal, 0.10f * scale, 40f);
				Sound.PlayAt("debris", pos, -6f, r.Float(1.1f, 1.35f));
				break;
			case SurfKind.Wood:
				Debris(pos, normal, (int)(9 * scale), 0.07f * scale, new Color(0.42f, 0.30f, 0.19f, 1f));
				Smoke(pos, normal, 1, 0.11f * scale);
				Decal("crack", pos, normal, 0.17f * scale, 40f);
				Sound.PlayAt("debris", pos, -6f, r.Float(0.8f, 0.95f));
				break;
			case SurfKind.Glass:
				Spark(pos, normal, 6, 4f);
				Debris(pos, normal, 10, 0.04f, new Color(0.65f, 0.82f, 0.86f, 1f));
				Sound.PlayAt("hit_glass", pos, -6f, r.Float(0.95f, 1.15f));
				break;
			case SurfKind.Flesh:
				Blood(pos, -normal, 10f * scale);
				break;
		}
	}

	/// <summary>Blood spray plus a splat decal on the surface behind the hit.</summary>
	public static void Blood(Vector3 pos, Vector3 dir, float amount)
	{
		if (I == null) return;
		Rng r = I._r;
		int n = U.ClampI((int)(amount * 1.6f), 3, 42);
		Emit(PoolKind.Blood, pos, dir, n, 3.2f + amount * 0.2f, 46f, 0.62f, 0.10f + amount * 0.008f,
			new Color(0.45f, 0.03f, 0.03f, 0.95f), -15f, 0.6f);
		Glow(pos, 0.34f + amount * 0.02f, new Color(0.5f, 0.05f, 0.05f, 0.55f), 0.12f);
		if (r.Chance(0.6f))
		{
			Vector3 surf = dir.LengthSquared() > 0.5f ? -dir.Normalized() : Vector3.Up;
			Decal(r.Chance(0.5f) ? "blood_splat" : "blood_0", pos + Vector3.Down * 0.02f, surf,
				0.5f + amount * 0.06f, 90f, 0.014f);
		}
	}

	/// <summary>Ricochet: sparks along the graze, a whine and a bright chip in the surface.</summary>
	public static void Ricochet(Vector3 pos, Vector3 normal, Vector3 incoming)
	{
		if (I == null) return;
		Rng r = I._r;
		Vector3 graze = (incoming - normal * incoming.Dot(normal));
		graze = graze.LengthSquared() < 1e-6f ? normal : graze.Normalized();
		Emit(PoolKind.Spark, pos, graze, 14, 9f, 22f, 0.55f, 0.09f, new Color(1f, 0.8f, 0.4f, 1f), -12f, 0.8f);
		Decal("ricochet", pos, normal, 0.16f, 40f);
		Sound.PlayAt("hit_metal", pos, -8f, r.Float(1.4f, 1.8f));
		Flash(pos, new Color(1f, 0.85f, 0.5f), 1.1f, 2.2f, 0.05f);
	}

	/// <summary>Muzzle flash: glow, point light, smoke wisp and a camera kick.</summary>
	public static void Muzzle(Vector3 pos, Vector3 dir, float scale, Color col, float shake)
	{
		if (I == null) return;
		// A flash beside the eye lights the fog right on the lens: shrink it when close.
		if (Player.I != null) scale *= Mathf.Clamp(Player.I.EyePos.DistanceTo(pos) * 0.9f, 0.42f, 1f);
		Glow(pos + dir * 0.12f, 0.55f * scale, new Color(col.R, col.G, col.B, 0.95f), 0.055f);
		Spark(pos, dir, 4, 4.5f * scale);
		Flash(pos + dir * 0.2f, col, 4.2f * scale, 7f * scale, 0.06f);
		if (I._r.Chance(0.7f))
			// Wisp blooms downrange, never on the shooter's face.
			Smoke(pos + dir * 1.1f, dir, 1, 0.1f * scale, new Color(0.55f, 0.55f, 0.55f, 0.3f));
		if (shake > 0f) I.Shake(shake, pos);
	}

	public static void Tracer(Vector3 from, Vector3 to, float width, Color col, float speed = 220f)
	{
		if (I == null) return;
		foreach (Streak t in I._tracers)
		{
			if (t.On) continue;
			t.Play(from, to, width, col, speed);
			return;
		}
	}

	public static void Explode(Vector3 pos, float radius, Color col)
	{
		if (I == null) return;
		Ring(pos, Vector3.Up, radius * 0.12f, radius, 0.45f, new Color(col.R, col.G, col.B, 0.9f));
		Emit(PoolKind.Spark, pos, Vector3.Up, 46, radius * 3.4f, 90f, 0.7f, 0.14f, col, -14f, 0.9f);
		Emit(PoolKind.Smoke, pos, Vector3.Up, 18, radius * 1.1f, 90f, 2.0f, radius * 0.55f,
			new Color(0.35f, 0.34f, 0.33f, 0.75f), 0.8f, 0.8f);
		Debris(pos, Vector3.Up, 26, radius * 0.09f);
		Flash(pos, new Color(1f, 0.7f, 0.35f), 26f, radius * 5f, 0.3f);
		Sound.PlayAt("brute_slam", pos, 1f, 0.78f);
		I.Shake(0.9f * Mathf.Clamp(radius / 4f, 0.3f, 2f), pos);
	}

	/// <summary>Ground slam: dust crown, ring and a thump the player feels in the teeth.</summary>
	public static void Slam(Vector3 pos, float radius)
	{
		if (I == null) return;
		Emit(PoolKind.Smoke, pos, Vector3.Up, 14, radius * 1.4f, 78f, 1.3f, radius * 0.4f,
			new Color(0.48f, 0.44f, 0.40f, 0.6f), -0.4f, 1.2f);
		Debris(pos, Vector3.Up, 16, radius * 0.07f);
		Ring(pos + Vector3.Up * 0.03f, Vector3.Up, 0.2f, radius * 1.6f, 0.4f,
			new Color(0.9f, 0.85f, 0.75f, 0.5f));
		Sound.PlayAt("brute_slam", pos, -2f, 1f);
		I.Shake(1f, pos);
	}

	/// <summary>Thin steam jet, used for the live third rail, burst pipes and venting coolants.</summary>
	public static void Steam(Vector3 pos, float amount = 1f)
	{
		Emit(PoolKind.Smoke, pos, Vector3.Up, (int)(4 * amount), 2.2f * amount, 26f, 1.6f, 0.3f * amount,
			new Color(0.8f, 0.83f, 0.85f, 0.33f), 1.4f, 0.55f);
	}

	/// <summary>Dust kicked up by footsteps, landings and skids.</summary>
	public static void FootDust(Vector3 pos, float amount = 1f)
	{
		Emit(PoolKind.Smoke, pos, Vector3.Up, 2, 0.8f * amount, 70f, 0.5f, 0.11f * amount,
			new Color(0.55f, 0.52f, 0.47f, 0.28f), -0.3f, 1.6f);
	}
}

/// <summary>What a shot hit; picks decal, particles and sound.</summary>
public enum SurfKind { Concrete, Metal, Tile, Wood, Glass, Flesh }
