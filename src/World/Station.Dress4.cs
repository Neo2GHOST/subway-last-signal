using System;
using Godot;

/// <summary>Station dressing part 4: ceiling pipes, debris fields, wall posters.</summary>
public sealed partial class Station
{
	public Vector3 SteamVent;

	private void Pipes(Node3D p)
	{
		var pipe = Mats.Surface("metal", Mats.S(0.9f, 2.6f), new Color(0.62f, 0.58f, 0.50f), 1.5f);
		var dark = Mats.Lit(new Color(0.22f, 0.22f, 0.23f), 0.6f, 0.4f);
		float len = L.MaxX - L.MinX;
		foreach (float z in new[] { -13.0f, -11.9f, 12.1f, 13.2f })
		{
			float r = Mathf.Abs(z) > 12.5f ? 0.14f : 0.10f;
			FlatCyl(p, new Vector3(0, L.CeilY - 0.55f - (Mathf.Abs(z) % 0.7f) * 0.35f, z), len, r, pipe, "Pipe");
			for (float x = L.MinX + 3f; x < L.MaxX; x += 6f)
				Geo.Box(p, new Vector3(x, L.CeilY - 0.30f, z), new Vector3(0.06f, 0.5f, 0.06f), dark, "Hanger");
		}

		// burst pipe dripping onto the track - a wet patch and a hiss marker
		var wet = new Vector3(11f, L.TrackY, -3.2f);
		FlatCyl(p, new Vector3(wet.X, L.CeilY - 0.95f, wet.Z), 1.3f, 0.17f, pipe, "Burst");
		Geo.Quad(p, wet + Vector3.Up * 0.02f, new Vector2(3.6f, 3.2f),
			Mats.Alpha(Spr.Puddle(), new Color(0.55f, 0.66f, 0.70f), 0.10f), "+y", "WetPatch");
		SteamVent = new Vector3(wet.X, L.CeilY - 1.5f, wet.Z);
	}

	/// <summary>Cylinder laid along X (Godot cylinders stand up, so rotate them).</summary>
	private static void FlatCyl(Node3D p, Vector3 center, float length, float radius, Material mat, string name)
	{
		var m = Geo.Mesh(p, center, new CylinderMesh
		{
			Height = length,
			TopRadius = radius,
			BottomRadius = radius,
			RadialSegments = 8
		}, mat, name);
		m.RotationDegrees = new Vector3(0f, 0f, 90f);
	}

	private void Debris(Node3D p)
	{
		var concrete = Mats.Surface("concrete", Mats.S(1.4f), new Color(0.75f, 0.75f, 0.74f), 1.6f);
		var rebar = Mats.Lit(new Color(0.35f, 0.22f, 0.14f), 0.6f, 0.5f);
		for (int i = 0; i < 28; i++)
		{
			float x = _d.Float(L.MinX + 3f, L.MaxX - 3f);
			bool plat = _d.Chance(0.72f);
			float z = plat ? _d.Float(L.TrackHalf + 1f, 14f) * (_d.Coin() ? 1f : -1f) : _d.Float(-L.TrackHalf + 0.7f, L.TrackHalf - 0.7f);
			float y = plat ? 0f : L.TrackY;
			var size = new Vector3(_d.Float(0.3f, 1.5f), _d.Float(0.12f, 0.5f), _d.Float(0.3f, 1.2f));
			Geo.BoxYaw(p, new Vector3(x, y + size.Y * 0.5f, z), size, concrete, _d.Angle(), "Slab");
			if (_d.Chance(0.35f))
				for (int k = 0; k < 3; k++)
					Geo.Cylinder(p, new Vector3(x + _d.Signed() * 0.5f, y + size.Y + 0.18f, z + _d.Signed() * 0.5f),
						0.45f, 0.02f, rebar, "Rebar", 5);
		}

		// overturned benches near the tunnel mouths
		for (int i = 0; i < 4; i++)
		{
			var g = new Node3D { Name = "TippedBench" };
			g.Transform = new Transform3D(Basis.FromEuler(new Vector3(0.15f, _d.Angle(), 1.4f)),
				new Vector3(_d.Float(-24f, 24f), 0.26f, (_d.Coin() ? 1 : -1) * _d.Float(7f, 13f)));
			p.AddChild(g);
			Geo.Box(g, Vector3.Zero, new Vector3(2.2f, 0.1f, 0.6f), Mats.Lit(new Color(0.26f, 0.18f, 0.13f), 0.75f), "Seat");
		}
	}

	/// <summary>Posters pasted along the tiled wainscot at eye level.</summary>
	private void Posters(Node3D p)
	{
		Color[] accents =
		{
			new(0.80f, 0.28f, 0.22f), new(0.22f, 0.50f, 0.72f),
			new(0.85f, 0.68f, 0.20f), new(0.35f, 0.65f, 0.42f)
		};
		for (float x = L.MinX + 5f; x < L.MaxX - 4f; x += 5.5f)
		{
			foreach (float s in new[] { -1f, 1f })
			{
				if (!_d.Chance(0.6f)) continue;
				var tex = Spr.Poster(1000 + (int)(x * 7 + s * 31), accents[_d.Int(accents.Length)]);
				float w = _d.Float(0.85f, 1.25f);
				Geo.Quad(p, new Vector3(x + _d.Signed() * 0.9f, 1.55f + _d.Signed() * 0.22f, s * 14.97f),
					new Vector2(w, w * 1.4f),
					Mats.Alpha(tex, vertexColors: false, doubleSided: false),
					s > 0 ? "-z" : "+z", "Poster");
			}
		}
	}
}
