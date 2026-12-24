using System;
using Godot;

/// <summary>
/// Bile and other thrown garbage: a glowing quad that flies, splashes and hurts.
/// Pooled by the kind, because a horde throws a lot of it.
/// </summary>
public sealed partial class Projectile : Node3D
{
	private const int Max = 48;
	private static readonly Projectile[] Pool = new Projectile[Max];
	private static int _next;
	private static readonly Color Bile = new Color(0.55f, 0.85f, 0.22f);

	private MeshInstance3D _vis;
	private Vector3 _vel;
	private float _life, _dmg, _grav = 6.5f;
	private Player _target;
	private bool _alive;

	/// <summary>Build the pool once, under any parent node.</summary>
	public static void Prewarm(Node3D parent)
	{
		var mat = Mats.Additive(Spr.Get("flare"), Bile, false, false, true);
		for (int i = 0; i < Max; i++)
		{
			var p = new Projectile { Name = "Proj" + i, Visible = false };
			p._vis = Geo.Mesh(p, Vector3.Zero, new QuadMesh { Size = new Vector2(0.34f, 0.34f) }, mat, "Goo");
			
			parent.AddChild(p);
			Pool[i] = p;
		}
	}

	public static void Launch(Vector3 from, Vector3 vel, float dmg, Player target)
	{
		Projectile p = Next();
		if (p == null) return;
		p.GlobalPosition = from;
		p._vel = vel;
		p._dmg = dmg;
		p._target = target;
		p._life = 3f;
		p._alive = true;
		p.Visible = true;
		Fx.Glow(from, 0.34f, Bile, 0.12f);
	}

	private static Projectile Next()
	{
		for (int i = 0; i < Max; i++)
		{
			int k = (_next + i) % Max;
			if (!Pool[k]._alive) { _next = (k + 1) % Max; return Pool[k]; }
		}
		_next = (_next + 1) % Max;
		return Pool[_next - 1 < 0 ? 0 : _next];
	}

	public override void _Process(double delta)
	{
		if (!_alive) return;
		float dt = (float)delta;
		_life -= dt;
		if (_life <= 0f) { Kill(); return; }

		_vel += Vector3.Down * (_grav * dt);
		Vector3 step = _vel * dt;
		float len = step.Length();
		PhysicsDirectSpaceState3D sp = GetWorld3D()?.DirectSpaceState;

		if (sp != null && len > 1e-5f)
		{
			var q = PhysicsRayQueryParameters3D.Create(GlobalPosition, GlobalPosition + step, Geo.LayerWorld);
			Godot.Collections.Dictionary h = sp.IntersectRay(q);
			if (h.Count > 0) { Splash((Vector3)h["position"], (Vector3)h["normal"]); return; }
		}

		Translate(step);

		if (_target != null && !_target.Dead)
		{
			float r = 0.55f + _vel.Length() * dt;
			if (GlobalPosition.DistanceSquaredTo(_target.EyePos + Vector3.Down * 0.35f) < r * r)
			{
				_target.Hurt(_dmg, GlobalPosition);
				Splash(GlobalPosition, -_vel.Normalized());
			}
		}

		if (_r2 < 0.08f) { _r2 = 0.06f; Fx.Glow(GlobalPosition, 0.16f, Bile, 0.1f); }
		_r2 -= dt;
	}

	private float _r2;

	private void Splash(Vector3 at, Vector3 normal)
	{
		if (normal.LengthSquared() < 0.5f) normal = Vector3.Up;
		Fx.Ring(at, normal, 0.1f, 1.1f, 0.3f, new Color(Bile.R, Bile.G, Bile.B, 0.55f));
		Fx.Emit(Fx.PoolKind.Spark, at, normal * 2.4f, 10, 3.2f, 1.2f, 0.5f, 0.05f, Bile, -8f, 2f);
		Fx.Decal("oil", at + normal * 0.012f, normal, 0.9f, 14f);
		Sound.PlayAt("steam", at, -14f, 1.25f);
		Fx.Glow(at, 0.6f, Bile, 0.14f);
		Kill();
	}

	private void Kill()
	{
		_alive = false;
		Visible = false;
	}
}
