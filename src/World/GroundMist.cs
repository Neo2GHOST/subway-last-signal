using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Ground mist that is never twice the same. Two layers: real volumetric FogVolumes
/// draped over the station - thick banks where the sight line dies, thin veils where
/// you can see to the end of the platform - plus a scatter of floor-hugging plates
/// for near-the-feet detail. Every chunk owns its density, size, height falloff and
/// its own breathing and creeping rhythm, so the air is lumpy in space and never
/// sits still in time. The volumes catch the lamps and the torch, which is what
/// makes the haze read as fog and not as a grey wallpaper.
/// </summary>
public sealed partial class GroundMist : Node3D
{
	private struct Plate
	{
		public MeshInstance3D Node;
		public StandardMaterial3D Mat;
		public Vector3 Base;
		public Color BaseColor;
		public float Phase, Rate, Drift;
	}

	private struct Veil
	{
		public FogVolume Node;
		public FogMaterial Mat;
		public Vector3 Base;
		public float BaseDensity, Phase, Rate, Drift, Yaw;
	}

	private struct Cloud
	{
		public FogVolume Node;
		public FogMaterial Mat;
		public FogMaterial Core;
		public Vector3 Vel;
		public float BaseDensity, Margin, Phase, Rate, Spin;
	}

	private readonly List<Plate> _plates = new();
	private readonly List<Veil> _veils = new();
	private readonly List<Cloud> _clouds = new();
	private float _t;

	/// <summary>Fog colours hang back from the lamps: cold, slightly blue, never white.</summary>
	private static readonly Color VeilTint = new(0.72f, 0.79f, 0.9f);

	public void Scatter(Rng r)
	{
		var tex = Spr.Smoke();

		// ---- volumetric pockets, not a wall: centres are picked with a minimum gap
		// between the thick ones so clear air always survives between them, sizes are
		// smaller than the hall, and half the patches are nearly ghost-thin
		var centres = new List<Vector3>();
		int guard = 0;
		while (centres.Count < 13 && guard++ < 260)
		{
			var c = new Vector3(r.Float(L.MinX + 3f, L.MaxX - 3f), 0f, r.Float(L.MinZ + 2f, L.MaxZ - 2f));
			float dens = r.Chance(0.5f) ? r.Float(0.05f, 0.19f) : r.Float(0.004f, 0.02f);
			float need = dens > 0.045f ? 5.2f : 2.6f;   // thick pockets must never merge into a band
			bool ok = true;
			for (int m = 0; m < centres.Count; m++)
				if (c.DistanceTo(centres[m]) < need) { ok = false; break; }
			if (!ok) continue;
			centres.Add(c);
			AddVeil(r, c, L.FloorFor(c), r.Float(2.5f, 6.8f), r.Float(0.9f, 2.1f), r.Float(2.5f, 6.4f), dens);
		}

		// track-bed puddles: low fog sitting in the trench in shallow lenses, wider
		// across the rails than deep but never spanning the hall end to end
		for (float bx = L.MinX + 8f; bx < L.MaxX - 6f;)
		{
			bx += r.Float(9f, 13.5f);
			var c = new Vector3(bx + r.Float(-2.5f, 2.5f), 0f, r.Float(-L.TrackHalf + 1.6f, L.TrackHalf - 1.6f));
			AddVeil(r, c, L.TrackY, r.Float(3.5f, 6.5f), r.Float(1.3f, 2.4f), r.Float(4.5f, 7f), r.Float(0.08f, 0.18f));
		}

		// ---- floor-hugging plates for the feet-level wisp between the banks
		for (int i = 0; i < 22; i++)
		{
			var c = new Vector3(r.Float(L.MinX + 2f, L.MaxX - 2f), 0f, r.Float(L.MinZ + 1.5f, L.MaxZ - 1.5f));
			float floor = L.FloorFor(c);

			// density: the point of the whole exercise - half-ghost patches next to thick ones
			float alpha = r.Float(0.05f, 0.22f);
			var tint = new Color(0.40f, 0.47f, 0.55f, alpha);

			int layers = r.Int(1) + 1 + (int)(r.Val * 3f);        // 1..4 plates high
			float top = r.Float(0.2f, 1.15f);                     // low crawl vs. knee fog
			float size = r.Float(2.6f, 6.4f);
			float yaw = r.Angle();

			for (int k = 0; k < layers; k++)
			{
				float h = layers == 1 ? 0.09f : 0.07f + top * k / (layers - 1);
				var mat = Mats.Alpha(tex, tint, unshaded: true);
				float s = size * (1f - 0.16f * k);
				var p = Geo.Mesh(this, c + Vector3.Up * h,
					new PlaneMesh { Size = new Vector2(s, s * r.Float(0.7f, 1f)) }, mat, "MistPlate");
				p.Rotation = new Vector3(0f, yaw, 0f);

				_plates.Add(new Plate
				{
					Node = p, Mat = mat, Base = p.Position, BaseColor = tint,
					Phase = r.Float(U.Tau), Rate = r.Float(0.05f, 0.22f), Drift = r.Float(0.15f, 0.5f)
				});
			}
		}
		// ---- high mist: heavy curtains torn off the ceiling and tall columns that
		// stand at head height and turn slowly. deliberately dense - the hall should
		// never read as clear air from end to end
		for (float hx = L.MinX + 4f; hx < L.MaxX - 3f;)
		{
			hx += r.Float(5.5f, 10.5f);
			var c = new Vector3(hx + r.Float(-2.5f, 2.5f), 0f, r.Float(L.MinZ + 2f, L.MaxZ - 2f));
			AddVeil(r, c, L.FloorFor(c), r.Float(3.8f, 8.5f), r.Float(1.9f, 3.8f), r.Float(3.8f, 8.5f),
				r.Chance(0.6f) ? r.Float(0.06f, 0.17f) : r.Float(0.02f, 0.05f), high: true);
		}
		for (int i = 0; i < 6; i++)
		{
			var c = new Vector3(r.Float(L.MinX + 3f, L.MaxX - 3f), 0f, r.Float(L.MinZ + 2f, L.MaxZ - 2f));
			AddVeil(r, c, L.FloorFor(c), r.Float(2.4f, 4.2f), r.Float(3.2f, 4.9f), r.Float(2.4f, 4.2f),
				r.Float(0.10f, 0.28f), high: true);
		}

		// rolling clouds: a dozen of them, 8-18 m wide, the bulk riding at 1-4 m so
		// they chew the sight line at chest and eye height. each drifts steadily one
		// way and re-enters at the far end - the hall never owns the same air twice
		for (int i = 0; i < 14; i++)
		{
			var c = new Vector3(r.Float(L.MinX + 2f, L.MaxX - 2f), 0f, r.Float(L.MinZ + 2f, L.MaxZ - 2f));
			AddCloud(r, c, r.Float(8f, 18f), r.Float(2.6f, 4.2f), r.Float(8f, 18f), r.Float(0.63f, 1.12f));
		}

		GD.Print($"[SubWay] ground mist: {_veils.Count} fog volumes + {_clouds.Count} clouds over {L.MaxX - L.MinX:0} m, {_plates.Count} plates");
	}

	private void AddCloud(Rng r, Vector3 at, float sx, float sy, float sz, float dens)
	{
		var mat = new FogMaterial
		{
			Density = dens,
			Albedo = VeilTint,
			Emission = new Color(0.006f, 0.009f, 0.016f),
			HeightFalloff = r.Float(0.6f, 1.6f),
			EdgeFade = r.Float(0.55f, 0.8f)     // a long soft ramp: no visible shell anywhere
		};
		// riding low: the bulk sits at eye height and the belly drags along the
		// floor, so a cloud swallows a standing man whole
		float y = r.Float(-0.5f, MathF.Max(0.9f, 2.5f - sy * 0.15f));

		// the outer volume fades long and soft; this inner core stays dense enough
		// to hide a brute standing behind it - opaque middle, edgeless transition
		var core = new FogMaterial
		{
			Density = dens * 1.35f,
			Albedo = VeilTint,
			Emission = new Color(0.004f, 0.006f, 0.011f),
			HeightFalloff = r.Float(0.5f, 1.2f),
			EdgeFade = r.Float(0.25f, 0.45f)
		};
		float yaw = r.Angle();
		float sp = r.Float(0.25f, 0.7f);
		var v = new FogVolume
		{
			Name = "MistCloud",
			Shape = RenderingServer.FogVolumeShape.Ellipsoid,
			Size = new Vector3(sx, sy, sz),
			Material = mat,
			Position = at + Vector3.Up * y,
			Rotation = new Vector3(r.Float(-0.06f, 0.06f), r.Angle(), r.Float(-0.06f, 0.06f))
		};
		AddChild(v);
		v.AddChild(new FogVolume
		{
			Name = "MistCore",
			Shape = RenderingServer.FogVolumeShape.Ellipsoid,
			Size = new Vector3(sx * 0.55f, sy * 0.6f, sz * 0.55f),
			Material = core
		});
		_clouds.Add(new Cloud
		{
			Node = v, Mat = mat, Core = core, BaseDensity = dens,
			Vel = new Vector3(MathF.Cos(yaw) * sp, 0f, MathF.Sin(yaw) * sp),
			Margin = MathF.Max(sx, sz) * 0.55f,
			Phase = r.Float(U.Tau), Rate = r.Float(0.06f, 0.16f),
			Spin = r.Float(0.015f, 0.05f) * (r.Coin() ? 1f : -1f)
		});
	}

	private void AddVeil(Rng r, Vector3 at, float floor, float sx, float sy, float sz, float dens, bool high = false)
	{
		var mat = new FogMaterial
		{
			Density = dens,
			Albedo = VeilTint,
			Emission = new Color(0.01f, 0.015f, 0.026f),
			HeightFalloff = high ? r.Float(1.6f, 3.2f) : r.Float(0.9f, 1.9f),
			EdgeFade = high ? r.Float(0.04f, 0.16f) : r.Float(0.12f, 0.38f)
		};
		// high veils hang from the ceiling like torn curtains; tall ones stand on the
		// floor but keep their weight up at head height
		float ycen = high
			? MathF.Max(L.CeilY - sy * 0.5f - r.Float(0.05f, 1.2f), floor + sy * 0.5f + 0.1f)
			: floor + sy * 0.30f;
		var v = new FogVolume
		{
			Name = "MistVeil",
			Shape = RenderingServer.FogVolumeShape.Ellipsoid,
			Size = new Vector3(sx, sy, sz),
			Material = mat,
			Position = at + Vector3.Up * ycen,
			Rotation = new Vector3(r.Float(-0.07f, 0.07f), r.Angle(), r.Float(-0.05f, 0.05f))
		};
		AddChild(v);
		_veils.Add(new Veil
		{
			Node = v, Mat = mat, Base = v.Position, BaseDensity = dens,
			Phase = r.Float(U.Tau), Rate = high ? r.Float(0.08f, 0.28f) : r.Float(0.05f, 0.2f),
			Drift = high ? r.Float(0.5f, 1.3f) : r.Float(0.3f, 0.9f),
			Yaw = (high ? r.Float(0.04f, 0.12f) : r.Float(0.03f, 0.09f)) * (r.Coin() ? 1f : -1f)
		});
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		_t += dt;
		for (int i = 0; i < _plates.Count; i++)
		{
			Plate p = _plates[i];
			float w = MathF.Sin(_t * p.Rate + p.Phase);

			var c = p.BaseColor;
			c.A = p.BaseColor.A * (0.55f + 0.45f * w);   // swell and thin
			p.Mat.AlbedoColor = c;

			p.Node.Position = p.Base + new Vector3(MathF.Sin(_t * p.Rate * 0.7f + p.Phase) * p.Drift, 0f,
				MathF.Cos(_t * p.Rate * 0.55f + p.Phase * 1.3f) * p.Drift);
		}
		for (int i = 0; i < _veils.Count; i++)
		{
			Veil v = _veils[i];
			float w = MathF.Sin(_t * v.Rate + v.Phase);

			v.Mat.Density = MathF.Max(0.002f, v.BaseDensity * (0.55f + 0.5f * w));
			v.Node.Position = v.Base + new Vector3(MathF.Sin(_t * v.Rate * 0.5f + v.Phase) * v.Drift,
				w * 0.14f, MathF.Cos(_t * v.Rate * 0.4f + v.Phase * 1.4f) * v.Drift);
			v.Node.Rotation += new Vector3(0f, v.Yaw * dt, 0f);   // slow swirl so edges never match up
		}
		for (int i = 0; i < _clouds.Count; i++)
		{
			Cloud c = _clouds[i];
			Vector3 p = c.Node.Position + c.Vel * dt;

			// steady one-way drift; the cloud leaves the map and sails back in
			if (p.X > L.MaxX + c.Margin) p.X = L.MinX - c.Margin;
			else if (p.X < L.MinX - c.Margin) p.X = L.MaxX + c.Margin;
			if (p.Z > L.MaxZ + c.Margin) p.Z = L.MinZ - c.Margin;
			else if (p.Z < L.MinZ - c.Margin) p.Z = L.MaxZ + c.Margin;

			c.Node.Position = p;
			c.Node.Rotation += new Vector3(0f, c.Spin * dt, 0f);
			float w = MathF.Sin(_t * c.Rate + c.Phase);
			float k = 0.88f + 0.16f * w;
			c.Mat.Density = c.BaseDensity * k;
			c.Core.Density = c.BaseDensity * 1.35f * k;
		}
	}
}
