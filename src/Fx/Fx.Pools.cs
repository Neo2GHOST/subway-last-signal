using System;
using System.Collections.Generic;
using Godot;

public sealed partial class Fx
{
	// =========================================================== particle pool

	/// <summary>
	/// Fixed-size billboard particle pool rendered as one MultiMesh. Position and colour
	/// are written per instance each frame; dead slots collapse to a speck far below the
	/// station so they cost nothing but the instance count stays constant.
	/// </summary>
	public sealed class Pool
	{
		private static readonly Transform3D Hidden = new(new Basis(1e-4f, 0f, 0f, 0f, 1e-4f, 0f, 0f, 0f, 1e-4f),
			new Vector3(0f, -400f, 0f));

		private readonly Fx _f;
		private readonly MultiMesh _mm;
		private readonly MultiMeshInstance3D _mi;
		private readonly P[] _p;
		private readonly int _cap;
		private readonly bool _soft;
		private int _cur;

		public Pool(Fx f, string name, ImageTexture tex, int cap, bool additive, bool soft)
		{
			_f = f; _cap = cap; _soft = soft;

			StandardMaterial3D m = additive ? Mats.Additive(tex, billboard: true)
				: soft ? Mats.Soft(tex)
				: Mats.Alpha(tex, unshaded: true, vertexColors: true);
			m.VertexColorUseAsAlbedo = true;

			_mm = new MultiMesh
			{
				TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
				UseColors = true,
				Mesh = new QuadMesh { Size = Vector2.One, Material = m },
				CustomAabb = new Aabb(Vector3.One * -600f, Vector3.One * 1200f),
				InstanceCount = cap
			};
			_mi = new MultiMeshInstance3D
			{
				Name = "pool_" + name,
				Multimesh = _mm,
				CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
			};
			_mi.IgnoreOcclusionCulling = true;
			_mi.ExtraCullMargin = 900f;
			f.Root.AddChild(_mi);

			_p = new P[cap];
			for (int i = 0; i < cap; i++) _p[i] = new P();
		}

		public void Arm()
		{
			for (int i = 0; i < _cap; i++)
			{
				_mm.SetInstanceTransform(i, Hidden);
				_mm.SetInstanceColor(i, new Color(0f, 0f, 0f, 0f));
			}
		}

		/// <summary>Fire a cone burst. Slots are reused round-robin, so heavy spam self-limits.</summary>
		public void Burst(Vector3 at, Vector3 dir, int count, float speed, float spreadDeg, float life,
			float size, Color col, float gravity, float drag)
		{
			Rng r = _f._r;
			Vector3 d = dir.LengthSquared() > 1e-8f ? dir.Normalized() : Vector3.Up;
			for (int i = 0; i < count; i++)
			{
				P p = _p[_cur];
				_cur = _cur + 1 >= _cap ? 0 : _cur + 1;

				Vector3 v = Tilt(d, spreadDeg, r);
				float sp = speed * r.Float(0.4f, 1.3f);
				p.Pos = at + v * 0.03f + r.OnDisc(0.03f);
				p.Vel = v * sp;
				p.Age = 0f;
				p.Life = life * r.Float(0.65f, 1.4f);
				p.S0 = size * r.Float(0.7f, 1.25f);
				p.S1 = _soft ? p.S0 * r.Float(2.4f, 3.8f) : p.S0 * r.Float(0.02f, 0.45f);
				p.Grav = gravity;
				p.Drag = drag;
				p.FadePow = _soft ? 1.4f : 0.65f;
				p.GrowPow = _soft ? 0.6f : 1.1f;
				float bright = r.Float(0.75f, 1.25f);
				p.Tint = new Color(col.R * bright, col.G * bright, col.B * bright, col.A);
				p.Alive = true;
			}
		}

		public void Step(float dt)
		{
			for (int i = 0; i < _cap; i++)
			{
				P p = _p[i];
				if (!p.Alive) continue;
				p.Age += dt;
				if (p.Age >= p.Life)
				{
					p.Alive = false;
					_mm.SetInstanceTransform(i, Hidden);
					continue;
				}
				p.Vel += new Vector3(0f, p.Grav, 0f) * dt;
				p.Vel *= 1f - MathF.Min(0.92f, p.Drag * dt);
				p.Pos += p.Vel * dt;

				float t = p.Age / p.Life;
				float s = U.Lerp(p.S0, p.S1, MathF.Pow(t, p.GrowPow));
				float a = p.Tint.A * MathF.Pow(1f - t, p.FadePow);
				_mm.SetInstanceTransform(i, new Transform3D(new Basis(s, 0f, 0f, 0f, s, 0f, 0f, 0f, s), p.Pos));
				_mm.SetInstanceColor(i, new Color(p.Tint.R, p.Tint.G, p.Tint.B, a));
			}
		}

		/// <summary>Random direction inside a cone around `d` (degrees half-angle).</summary>
		private static Vector3 Tilt(Vector3 d, float deg, Rng r)
		{
			if (deg <= 0.01f) return d;
			Vector3 help = Mathf.Abs(d.Y) < 0.92f ? Vector3.Up : Vector3.Right;
			Vector3 u = d.Cross(help).Normalized();
			Vector3 v = d.Cross(u);
			float ang = r.Float(deg * U.Deg2Rad);
			float rot = r.Angle();
			float s = MathF.Sin(ang), c = MathF.Cos(ang);
			return (d * c + (u * MathF.Cos(rot) + v * MathF.Sin(rot)) * s).Normalized();
		}

		public int AliveCount
		{
			get
			{
				int n = 0;
				for (int i = 0; i < _cap; i++) if (_p[i].Alive) n++;
				return n;
			}
		}
	}

	// ================================================================ tracer

	/// <summary>Additive light streak that races from muzzle to hit point, then dissolves.</summary>
	private sealed class Streak
	{
		private readonly MeshInstance3D _mi;
		private readonly StandardMaterial3D _m;
		private Vector3 _a, _b;
		private Color _col;
		private float _age, _life, _w, _hot;
		private bool _on;

		public Streak(Fx f)
		{
			_m = Mats.Additive(Spr.Get("flare"), vertexColors: false);
			_mi = new MeshInstance3D
			{
				Mesh = new BoxMesh { Size = Vector3.One },
				MaterialOverride = _m,
				Visible = false,
				CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
			};
			f.Root.AddChild(_mi);
		}

		public void Play(Vector3 a, Vector3 b, float width, Color c, float speed)
		{
			_a = a; _b = b; _w = width; _age = 0f;
			_col = c;
			float len = a.DistanceTo(b);
			_life = Mathf.Clamp(len / Mathf.Max(20f, speed), 0.03f, 0.14f);
			_hot = 1f;
			_mi.Visible = true;
			Draw(0f);
			_on = true;
		}

		private void Draw(float t)
		{
			Vector3 d = _b - _a;
			float len = d.Length();
			if (len < 0.01f) { _mi.Visible = false; return; }
			Vector3 start = _a + d * t;
			float seg = Mathf.Max(0.06f, len * (1f - t));
			Vector3 mid = start + d * (seg * 0.5f / len);
			Basis rot = Geo.Orient(d, 0f);
			_mi.GlobalTransform = new Transform3D(rot.Scaled(new Vector3(_w, _w, seg)), mid);
			float k = _hot;
			_m.AlbedoColor = new Color(_col.R, _col.G, _col.B, k);
		}

		public bool On => _on;
		public float Age => _age;
		public float Life => _life;

		public void Step(float dt)
		{
			if (!_on) return;
			_age += dt;
			if (_age >= _life) { _on = false; _mi.Visible = false; return; }
			_hot = 1f - U.Saturate(_age / _life);
			Draw(U.Saturate(_age / _life) * 0.85f);
		}
	}

	// ============================================================== decal

	/// <summary>
	/// A projected quad lying on a surface: bullet holes, blood, soot, cracks. Pooled and
	/// recycled oldest-first, with a fade-in so shots appear instantly but never pop harshly.
	/// </summary>
	private sealed class DecalQ
	{
		private readonly Fx _f;
		private readonly MeshInstance3D _mi;
		private readonly Dictionary<string, StandardMaterial3D> _mats = new();
		private Basis _base;
		private float _size, _age, _life, _fadeIn;
		private bool _on;

		public DecalQ(Fx f)
		{
			_f = f;
			_mi = new MeshInstance3D
			{
				Mesh = new QuadMesh { Size = Vector2.One },
				Visible = false,
				CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
			};
			f.DecalRoot.AddChild(_mi);
		}

		private StandardMaterial3D Mat(string key)
		{
			if (!_mats.TryGetValue(key, out StandardMaterial3D m))
			{
				m = Mats.Alpha(Spr.Get(key), rough: 0.85f, unshaded: false, doubleSided: false);
				m.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
				m.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
				m.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
				_mats[key] = m;
			}
			return m;
		}

		public void Play(string key, Vector3 pos, Vector3 normal, float size, float roll, float life)
		{
			_mi.MaterialOverride = Mat(key);
			_base = Geo.Orient(normal, roll);
			_size = size; _age = 0f; _life = life; _fadeIn = 0.06f;
			_mi.GlobalTransform = new Transform3D(_base.Scaled(new Vector3(size, size, size)), pos);
			_mi.Visible = true;
			_mi.Transparency = 1f;
			_on = true;
		}

		public bool On => _on;
		public float Age => _age;
		public float Life => _life;

		public void Step(float dt)
		{
			if (!_on) return;
			_age += dt;
			if (_age >= _life)
			{
				_on = false;
				_mi.Visible = false;
				_f.Release(this);
				return;
			}
			float a = MathF.Min(1f, _age / _fadeIn);
			float tail = _life - _age;
			if (tail < 1.2f) a *= tail / 1.2f;
			_mi.Transparency = 1f - U.Clamp(a, 0f, 1f);
		}
	}

	// ================================================================ rings

	/// <summary>Expanding additive shock ring used for slams, detonations and wave stingers.</summary>
	private sealed class Shock
	{
		private readonly MeshInstance3D _mi;
		private readonly StandardMaterial3D _m;
		private Vector3 _pos;
		private Basis _rot;
		private float _age, _life, _r0, _r1, _peak;
		private Color _col;
		private bool _on;

		public Shock(Fx f)
		{
			_m = Mats.Additive(Spr.Get("ring"), vertexColors: false);
			_mi = new MeshInstance3D
			{
				Mesh = new QuadMesh { Size = Vector2.One },
				MaterialOverride = _m,
				Visible = false,
				CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
			};
			f.Root.AddChild(_mi);
		}

		public void Play(Vector3 pos, Vector3 normal, float r0, float r1, float life, Color col)
		{
			_pos = pos; _r0 = r0; _r1 = r1; _life = life; _age = 0f; _col = col; _peak = 1f;
			_rot = Geo.Orient(normal, 0f);
			_mi.Visible = true;
			_on = true;
			Step(0f);
		}

		public bool On => _on;
		public float Age => _age;
		public float Life => _life;

		public void Step(float dt)
		{
			if (!_on) return;
			_age += dt;
			if (_age >= _life) { _on = false; _mi.Visible = false; return; }
			float t = U.Saturate(_age / _life);
			float s = U.Lerp(_r0, _r1, U.EaseOut(t, 2.4f));
			_mi.GlobalTransform = new Transform3D(_rot.Scaled(new Vector3(s, s, s)), _pos);
			float a = (1f - t) * (1f - t) * _peak;
			_m.AlbedoColor = new Color(_col.R, _col.G, _col.B, a);
		}
	}

	// ================================================================ lamps

	/// <summary>
	/// Flash light with a two-stage envelope: instant spike then fast decay. Used for
	/// muzzle flashes, explosions and the blue arc of a live cable.
	/// </summary>
	private sealed class Lamp
	{
		private readonly OmniLight3D _l;
		private float _age, _life, _e0, _r0;
		private bool _on;

		public Lamp(Fx f)
		{
			_l = new OmniLight3D
			{
				Visible = false,
				ShadowEnabled = false,
				OmniAttenuation = 2.4f
			};
			f.Root.AddChild(_l);
		}

		public void Play(Vector3 pos, Color col, float energy, float range, float life)
		{
			_age = 0f; _life = life; _e0 = energy; _r0 = range;
			_l.LightColor = col;
			_l.GlobalPosition = pos + Vector3.Up * 0.15f;
			_l.Visible = true;
			_on = true;
			Step(0f);
		}

		public bool On => _on;
		public float Age => _age;
		public float Life => _life;

		public void Step(float dt)
		{
			if (!_on) return;
			_age += dt;
			if (_age >= _life) { _on = false; _l.Visible = false; _l.LightEnergy = 0f; return; }
			float t = U.Saturate(_age / _life);
			// snap up in the first 8%, then a smooth quadratic bleed off
			float env = t < 0.08f ? 1f : (1f - (t - 0.08f) / 0.92f);
			_l.LightEnergy = _e0 * env * env;
			_l.OmniRange = _r0 * (0.75f + 0.25f * env);
		}
	}
}
