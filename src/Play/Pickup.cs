using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Everything the dead leave behind: coins, spare rounds, the occasional medkit, and the
/// weapons the shop cart sells. One node each. Loot lies flat and still exactly where it
/// fell - the only way to get it is to walk within arm's reach of it.
/// </summary>
public sealed partial class Pickup : Node3D
{
	public enum Kind { Coin, Ammo, Medkit, Weapon, SpareBar }

	public const uint Layer = Geo.LayerInteract;
	private static readonly List<Pickup> All = new();
	private static readonly Dictionary<Kind, ItemModel> Models = new();

	private Kind _kind;
	private MeshInstance3D _vis;
	private Vector3 _vel;
	private float _life, _spin, _age, _value;
	private WeaponSpec _spec;
	private bool _grounded;
	private int _ammo;
	private Rng _r = new Rng(9);

	private const float PickRadius = 1.0f;

	/// <summary>Called when a corpse has settled: coins most of the time, hardware sometimes.</summary>
	public static void DropFor(Enemy dead, Rng r)
	{
		if (dead == null) return;
		Enemy.Kind ek = dead.Type;
		Vector3 at = dead.GlobalPosition + Vector3.Up * 0.45f + new Vector3(r.Float(-0.2f, 0.2f), 0f, r.Float(-0.2f, 0.2f));

		int coins = ek == Enemy.Kind.Brute ? r.Int(3, 6) : r.Int(0, 3);
		for (int i = 0; i < coins; i++) Spawn(Kind.Coin, at, r, 0, r.Float(18f, 42f) * (ek == Enemy.Kind.Brute ? 3f : 1f));

		if (r.Chance(0.22f)) Spawn(Kind.Ammo, at, r, 0, 0f);
		if (r.Chance(ek == Enemy.Kind.Brute ? 0.5f : 0.055f)) Spawn(Kind.Medkit, at, r, 0, 0f);
		if (ek == Enemy.Kind.Brute) Spawn(Kind.SpareBar, at, r, 0, 0f);
	}

	public static Pickup Spawn(Kind kind, Vector3 at, Rng r, int ammo = 0, float coinValue = 0f, WeaponSpec spec = null)
	{
		Node3D host = Game.I?.PickupRoot;
		if (host == null) return null;
		var p = new Pickup { Name = "Pickup_" + kind };
		host.AddChild(p);
		p._kind = kind;
		p._spec = spec;
		p._ammo = ammo;
		p._value = kind == Kind.Coin ? MathF.Max(10f, coinValue) : 0f;
		p._r = r;
		p._life = kind == Kind.Weapon ? 999f : kind == Kind.Coin ? 42f : 60f;
		p.GlobalPosition = at;
		p._vel = new Vector3(r.Float(-1.4f, 1.4f), r.Float(1.6f, 3.1f), r.Float(-1.4f, 1.4f));
		p.Build();
		All.Add(p);
		return p;
	}

	private void Build()
	{
		ItemModel m = Model(_kind, _spec);
		_vis = new MeshInstance3D { Name = "Vis", Mesh = m.Mesh, MaterialOverride = m.Mat };
		if (m.Tint.HasValue && _vis.MaterialOverride is StandardMaterial3D sm) sm.AlbedoColor = m.Tint.Value;
		AddChild(_vis);
		_spin = _r.Angle();
	}

	private readonly struct ItemModel
	{
		public readonly Mesh Mesh;
		public readonly Material Mat;
		public readonly Color? Tint;
		public ItemModel(Mesh m, Material mat, Color? tint = null) { Mesh = m; Mat = mat; Tint = tint; }
	}

	private static ItemModel Model(Kind k, WeaponSpec spec)
	{
		if (Models.TryGetValue(k, out ItemModel cached) && k != Kind.Weapon) return cached;

		ItemModel made = k switch
		{
			Kind.Coin => new ItemModel(new CylinderMesh { TopRadius = 0.085f, BottomRadius = 0.085f, Height = 0.025f },
				Mats.Lit(new Color(0.85f, 0.68f, 0.24f), 0.28f, 0.95f)),
			Kind.Ammo => new ItemModel(new BoxMesh { Size = new Vector3(0.24f, 0.14f, 0.16f) },
				Mats.Lit(new Color(0.32f, 0.34f, 0.26f), 0.6f, 0.3f)),
			Kind.Medkit => new ItemModel(new BoxMesh { Size = new Vector3(0.22f, 0.14f, 0.16f) },
				Mats.Lit(new Color(0.82f, 0.83f, 0.8f), 0.5f, 0.05f)),
			Kind.SpareBar => new ItemModel(new BoxMesh { Size = new Vector3(0.1f, 0.1f, 0.5f) },
				Mats.Lit(new Color(0.5f, 0.5f, 0.53f), 0.55f, 0.6f)),
			Kind.Weapon => WeaponModel(spec),
			_ => new ItemModel(new BoxMesh { Size = new Vector3(0.15f, 0.15f, 0.15f) }, Mats.Lit(new Color(0.4f, 0.4f, 0.42f)))
		};
		if (k != Kind.Weapon) Models[k] = made;
		return made;
	}

	private static ItemModel WeaponModel(WeaponSpec spec)
	{
		if (spec == null) return new ItemModel(new BoxMesh { Size = new Vector3(0.3f, 0.12f, 0.1f) }, Mats.Lit(new Color(0.4f, 0.4f, 0.42f)));
		return new ItemModel(DropMesh(spec), Mats.Lit(spec.Steel, 0.34f, 0.85f));
	}

	/// <summary>A dropped gun keeps its family silhouette: receiver, barrel, magazine
	/// and stock merged into one mesh, lying flat exactly where it fell.</summary>
	private static Mesh DropMesh(WeaponSpec spec)
	{
		Vector3 b = spec.BodySize;
		var imm = new ImmediateMesh();
		imm.SurfaceBegin(Mesh.PrimitiveType.Triangles);

		void Face(Vector3 a, Vector3 v, Vector3 c, Vector3 d, Vector3 n)
		{
			imm.SurfaceSetNormal(n); imm.SurfaceAddVertex(a);
			imm.SurfaceSetNormal(n); imm.SurfaceAddVertex(v);
			imm.SurfaceSetNormal(n); imm.SurfaceAddVertex(c);
			imm.SurfaceSetNormal(n); imm.SurfaceAddVertex(a);
			imm.SurfaceSetNormal(n); imm.SurfaceAddVertex(c);
			imm.SurfaceSetNormal(n); imm.SurfaceAddVertex(d);
		}
		void Box(Vector3 ctr, Vector3 size)
		{
			Vector3 h = size * 0.5f, p0 = ctr - h, p1 = ctr + h;
			Face(new Vector3(p0.X, p0.Y, p1.Z), new Vector3(p1.X, p0.Y, p1.Z), new Vector3(p1.X, p1.Y, p1.Z), new Vector3(p0.X, p1.Y, p1.Z), new Vector3(0f, 0f, 1f));
			Face(new Vector3(p1.X, p0.Y, p0.Z), new Vector3(p0.X, p0.Y, p0.Z), new Vector3(p0.X, p1.Y, p0.Z), new Vector3(p1.X, p1.Y, p0.Z), new Vector3(0f, 0f, -1f));
			Face(new Vector3(p1.X, p0.Y, p1.Z), new Vector3(p1.X, p0.Y, p0.Z), new Vector3(p1.X, p1.Y, p0.Z), new Vector3(p1.X, p1.Y, p1.Z), new Vector3(1f, 0f, 0f));
			Face(new Vector3(p0.X, p0.Y, p0.Z), new Vector3(p0.X, p0.Y, p1.Z), new Vector3(p0.X, p1.Y, p1.Z), new Vector3(p0.X, p1.Y, p0.Z), new Vector3(-1f, 0f, 0f));
			Face(new Vector3(p0.X, p1.Y, p1.Z), new Vector3(p1.X, p1.Y, p1.Z), new Vector3(p1.X, p1.Y, p0.Z), new Vector3(p0.X, p1.Y, p0.Z), new Vector3(0f, 1f, 0f));
			Face(new Vector3(p0.X, p0.Y, p0.Z), new Vector3(p1.X, p0.Y, p0.Z), new Vector3(p1.X, p0.Y, p1.Z), new Vector3(p0.X, p0.Y, p1.Z), new Vector3(0f, -1f, 0f));
		}

		float y = b.Y * 0.3f;
		switch (spec.Model)
		{
			case "smg":
				Box(new Vector3(0f, y, -b.Z * 0.15f), new Vector3(b.X, b.Y * 0.9f, b.Z * 0.75f));
				Box(new Vector3(0f, y, -b.Z * 0.66f), new Vector3(b.X * 0.5f, b.Y * 0.45f, b.Z * 0.35f));
				Box(new Vector3(0f, y * 0.3f, -b.Z * 0.12f), new Vector3(b.X * 0.5f, b.Y * 1.1f, b.X * 0.6f));
				Box(new Vector3(0f, y * 0.3f, b.Z * 0.26f), new Vector3(b.X * 0.65f, b.Y * 0.8f, b.X * 0.8f));
				break;
			case "shotgun":
				Box(new Vector3(0f, y + b.Y * 0.2f, -b.Z * 0.5f), new Vector3(b.X * 0.75f, b.Y * 0.4f, b.Z * 1.05f));
				Box(new Vector3(0f, y - b.Y * 0.1f, -b.Z * 0.44f), new Vector3(b.X * 0.65f, b.Y * 0.34f, b.Z * 0.85f));
				Box(new Vector3(0f, y - b.Y * 0.3f, b.Z * 0.34f), new Vector3(b.X * 0.9f, b.Y * 0.7f, b.Z * 0.4f));
				Box(new Vector3(0f, y * 0.4f, -b.Z * 0.1f), new Vector3(b.X, b.Y * 0.7f, b.Z * 0.36f));
				break;
			case "rifle":
				Box(new Vector3(0f, y, -b.Z * 0.3f), new Vector3(b.X * 0.8f, b.Y * 0.65f, b.Z * 0.55f));
				Box(new Vector3(0f, y, -b.Z * 0.85f), new Vector3(b.X * 0.38f, b.Y * 0.38f, b.Z * 0.6f));
				Box(new Vector3(0f, y + b.Y * 0.6f, -b.Z * 0.28f), new Vector3(b.X * 0.55f, b.Y * 0.4f, b.Z * 0.3f));
				Box(new Vector3(0f, y, b.Z * 0.4f), new Vector3(b.X * 0.8f, b.Y * 0.7f, b.Z * 0.34f));
				Box(new Vector3(0f, y * 0.3f, -b.Z * 0.02f), new Vector3(b.X * 0.5f, b.Y * 0.9f, b.X * 0.6f));
				break;
			case "lmg":
				Box(new Vector3(0f, y, -b.Z * 0.18f), new Vector3(b.X, b.Y, b.Z * 0.55f));
				Box(new Vector3(0f, y, -b.Z * 0.8f), new Vector3(b.X * 0.6f, b.Y * 0.55f, b.Z * 0.45f));
				Box(new Vector3(-b.X * 1.2f, y * 0.6f, -b.Z * 0.1f), new Vector3(b.X * 0.7f, b.Y * 0.9f, b.Z * 0.3f));
				Box(new Vector3(0f, y + b.Y * 0.8f, -b.Z * 0.18f), new Vector3(b.X * 0.55f, b.Y * 0.2f, b.Z * 0.26f));
				Box(new Vector3(0f, y, b.Z * 0.42f), new Vector3(b.X * 0.85f, b.Y * 0.9f, b.Z * 0.3f));
				break;
			case "tesla":
				Box(new Vector3(0f, y, -b.Z * 0.14f), new Vector3(b.X, b.Y * 0.85f, b.Z * 0.5f));
				Box(new Vector3(-b.X * 0.8f, y + b.Y * 0.2f, -b.Z * 0.72f), new Vector3(b.X * 0.3f, b.Y * 0.3f, b.Z * 0.34f));
				Box(new Vector3(b.X * 0.8f, y + b.Y * 0.2f, -b.Z * 0.72f), new Vector3(b.X * 0.3f, b.Y * 0.3f, b.Z * 0.34f));
				Box(new Vector3(0f, y + b.Y * 0.2f, -b.Z * 0.62f), new Vector3(b.X * 0.6f, b.Y * 0.55f, b.Z * 0.16f));
				Box(new Vector3(0f, y * 0.3f, b.Z * 0.14f), new Vector3(b.X * 0.62f, b.Y * 0.9f, b.X * 0.8f));
				break;
			default:   // pistol
				Box(new Vector3(0f, y, -b.Z * 0.08f), new Vector3(b.X, b.Y * 0.85f, b.Z * 0.9f));
				Box(new Vector3(0f, y * 0.25f, b.Z * 0.24f), new Vector3(b.X * 0.8f, b.Y, b.X));
				Box(new Vector3(0f, y, -b.Z * 0.56f), new Vector3(b.X * 0.5f, b.Y * 0.45f, b.Z * 0.22f));
				break;
		}
		imm.SurfaceEnd();
		return imm;
	}

	public override void _Ready() => SetPhysicsProcess(true);

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)Math.Min(delta, 1.0 / 25.0);
		_age += dt;
		_life -= dt;
		if (_life <= 0f) { Fizzle(); return; }

		Player p = Player.I;
		Vector3 me = GlobalPosition;
		float dip = p == null ? 999f : me.DistanceSquaredTo(p.EyePos + Vector3.Down * 0.75f);

		if (!_grounded)
		{
			_vel += Vector3.Down * 19f * dt;
			me += _vel * dt;
			float floor = L.FloorFor(me) + Ground();
			if (me.Y <= floor)
			{
				me = new Vector3(me.X, floor, me.Z);
				if (_vel.Y < -1.2f)
				{
					_vel = new Vector3(_vel.X * 0.4f, -_vel.Y * 0.32f, _vel.Z * 0.4f);
					if (_kind == Kind.Coin) Sound.PlayAt("pickup_coin", me, -24f, 1.45f);
				}
				else _vel = Vector3.Zero;
				if (_vel.LengthSquared() < 0.04f) _grounded = true;
			}
		}
		// lying where it fell: the only pickup is walking up to it
		else if (p != null && dip < PickRadius * PickRadius) { Collect(p); return; }

		GlobalPosition = me;

		if (!_grounded) _spin += dt * (_kind == Kind.Coin ? 4.2f : 1.4f);
		if (_vis != null)
		{
			// grounded loot does not bob, spin or breathe: stone still on the floor
			if (!_grounded)
			{
				_vis.Position = new Vector3(0f, MathF.Sin(_age * 2.4f) * 0.035f, 0f);
				_vis.Rotation = new Vector3(_kind == Kind.Coin ? MathF.PI * 0.5f : 0.2f, _spin, 0f);
			}
			float fade = U.Clamp(_life / 2.5f, 0f, 1f);
			_vis.Scale = Vector3.One * fade;
		}
		if ((_kind == Kind.Weapon || _kind == Kind.Medkit || _kind == Kind.Ammo) && _r.Chance(dt * 4f))
			Fx.Glow(me + Vector3.Up * 0.12f, 0.1f, Halo(), 0.18f);
		if (_kind == Kind.Coin && _r.Chance(dt * 1.4f)) Fx.Glow(me, 0.07f, new Color(1f, 0.8f, 0.35f), 0.1f);
	}

	private Color Halo() => _kind switch
	{
		Kind.Medkit => new Color(0.4f, 1f, 0.55f),
		Kind.Ammo => new Color(1f, 0.85f, 0.4f),
		_ => new Color(0.5f, 0.8f, 1f)
	};

	private float Ground() => _kind switch
	{
		Kind.Coin => 0.02f,
		Kind.Weapon => 0.12f,
		_ => 0.08f
	};

	/// <summary>Picked up by hand: pay nothing, just be close enough.</summary>
	private void Collect(Player p)
	{
		switch (_kind)
		{
			case Kind.Coin:
				Game.I?.AddCoins((int)MathF.Round(_value));
				Sound.PlayAt("pickup_coin", p.EyePos, -12f, _r.Float(1.05f, 1.35f));
				Fx.Glow(GlobalPosition, 0.26f, new Color(1f, 0.85f, 0.4f), 0.12f);
				break;
			case Kind.Ammo:
				if (!p.GiveAmmo(_r)) { Refuse(); return; }
				Sound.PlayAt("pickup_ammo", p.EyePos, -10f, 1f);
				break;
			case Kind.Medkit:
				if (p.Health >= p.MaxHealth) { Refuse(); return; }
				p.Heal(35f);
				Sound.PlayAt("pickup_health", p.EyePos, -9f, 1f);
				break;
			case Kind.SpareBar:
				Game.I?.AddCoins(120);
				Sound.PlayAt("pickup_coin", p.EyePos, -11f, 0.8f);
				break;
			case Kind.Weapon:
				if (_spec == null) { Fizzle(); return; }
				p.Give(_spec);
				Sound.PlayAt("unlock", p.EyePos, -6f, 1f);
				break;
		}
		Detach();
	}

	private void Refuse()
	{
		Sound.PlayAt("shop_deny", Player.I != null ? Player.I.EyePos : GlobalPosition, -16f, 1f);
		_life = MathF.Max(_life, 4f);
	}

	private void Fizzle()
	{
		if (_kind == Kind.Coin) Fx.Glow(GlobalPosition, 0.12f, new Color(0.7f, 0.6f, 0.3f), 0.1f);
		Detach();
	}

	private void Detach()
	{
		All.Remove(this);
		SetPhysicsProcess(false);
		QueueFree();
	}

	/// <summary>Nearest pickup of a kind, used by the shop cart and dev tools.</summary>
	public static Pickup Nearest(Vector3 at, Kind? only = null)
	{
		Pickup best = null;
		float bd = float.MaxValue;
		for (int i = 0; i < All.Count; i++)
		{
			Pickup p = All[i];
			if (only.HasValue && p._kind != only.Value) continue;
			float d = at.DistanceSquaredTo(p.GlobalPosition);
			if (d < bd) { bd = d; best = p; }
		}
		return best;
	}

	public Kind ItemType => _kind;
	public bool Available => IsInsideTree();
	public WeaponSpec Spec => _spec;
	public int Coins => (int)MathF.Round(_value);

	/// <summary>Clear the floor (restart, or the dev wiped the level).</summary>
	public static void ClearAll()
	{
		for (int i = All.Count - 1; i >= 0; i--) All[i].Detach();
		All.Clear();
	}
}
