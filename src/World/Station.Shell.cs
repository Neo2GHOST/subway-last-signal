using System;
using Godot;

/// <summary>Station shell: platforms, track bed, walls, ceiling, columns, tunnels.</summary>
public sealed partial class Station
{
	private static readonly Color CC = new(1f, 1f, 1f);

	public void Build(Rng r)
	{
		Node3D arch = Node(Root, "Architecture");
		Shell(arch);
		BuildTrack(arch);
		BuildTunnels(arch);
		GD.Print($"[SubWay] station built: {SpawnMouths.Count} mouths, {CoverPoints.Count} cover points");
	}

	private static Node3D Node(Node parent, string name)
	{
		var n = new Node3D { Name = name };
		parent.AddChild(n);
		return n;
	}

	/// <summary>Floors, platform fronts, perimeter walls, end walls with tunnel mouths, ceiling.</summary>
	private void Shell(Node3D arch)
	{
		// ---- platform slabs (two, split along the track) + track bed floor
		foreach (float s in new[] { -1f, 1f })
		{
			Geo.Floor(arch, new Vector3(0, -0.35f, (L.TrackHalf + 15f) * 0.5f * s),
				new Vector3(L.MaxX - L.MinX, 0.7f, 15f - L.TrackHalf),
				Mats.Surface("concrete_floor", Mats.S(0.55f), CC, 1.1f), $"Platform{(s > 0 ? "S" : "N")}");
		}
		Geo.Floor(arch, new Vector3(0, L.TrackY - 0.3f, 0), new Vector3(L.MaxX - L.MinX, 0.6f, L.TrackHalf * 2f),
			Mats.Surface("ballast", Mats.S(1.4f), CC, 1.6f), "TrackBed");

		// ---- platform nose strips (visual edge + collision lip)
		foreach (float s in new[] { -1f, 1f })
		{
			Geo.StaticBox(arch, new Vector3(0, -0.06f, s * (L.TrackHalf + 0.02f)),
				new Vector3(L.MaxX - L.MinX, 0.14f, 0.30f),
				Mats.Surface("warning", Mats.S(2.2f, 1f), CC, 0.6f), Geo.LayerWorld, uint.MaxValue, "EdgeStrip");
		}

		// ---- side walls: tiled wainscot under painted plaster
		foreach (float s in new[] { -1f, 1f })
		{
			float z = s * (15f + L.WallThick * 0.5f);
			Geo.StaticBox(arch, new Vector3(0, 1.15f, z), new Vector3(L.MaxX - L.MinX, 2.9f, L.WallThick),
				Mats.Surface("tiles", Mats.S(0.62f, 0.9f), CC, 1.1f), Geo.LayerWorld, uint.MaxValue, $"Wall{(s > 0 ? "S" : "N")}");
			Geo.StaticBox(arch, new Vector3(0, 3.9f, z), new Vector3(L.MaxX - L.MinX, 3.0f, L.WallThick),
				Mats.Surface("concrete", Mats.S(0.28f), new Color(0.80f, 0.83f, 0.82f), 1.0f),
				Geo.LayerWorld, uint.MaxValue, $"WallUpper{(s > 0 ? "S" : "N")}");
			// cornice band separating wainscot from plaster
			Geo.Box(arch, new Vector3(0, 2.62f, z - s * 0.07f), new Vector3(L.MaxX - L.MinX, 0.16f, 0.16f),
				Mats.Lit(new Color(0.34f, 0.30f, 0.26f), 0.55f, 0.1f));
		}

		// ---- end walls with an arched tunnel mouth each
		foreach (float s in new[] { -1f, 1f })
		{
			float x = s * (34f + L.WallThick * 0.5f);
			float sideW = (15f - L.MouthHalfW);
			foreach (float zs in new[] { -1f, 1f })
			{
				Geo.StaticBox(arch, new Vector3(x, 2.7f, zs * (L.MouthHalfW + sideW * 0.5f)),
					new Vector3(L.WallThick, 5.4f, sideW),
					Mats.Surface("concrete", Mats.S(0.3f), new Color(0.78f, 0.80f, 0.79f)),
					Geo.LayerWorld, uint.MaxValue, $"EndWall{(s > 0 ? "E" : "W")}");
			}
			// lintel above the opening
			Geo.StaticBox(arch, new Vector3(x, L.MouthH + (5.4f - L.MouthH) * 0.5f, 0),
				new Vector3(L.WallThick, 5.4f - L.MouthH, L.MouthHalfW * 2f),
				Mats.Surface("concrete", Mats.S(0.3f), new Color(0.78f, 0.80f, 0.79f)),
				Geo.LayerWorld, uint.MaxValue, "Lintel");
		}

		// ---- ceiling: solid slab with a collide-able underside
		Geo.StaticBox(arch, new Vector3(0, L.CeilY + 0.3f, 0), new Vector3(L.MaxX - L.MinX + 2f, 0.6f, 32f),
			Mats.Surface("ceiling", Mats.S(0.34f), CC, 1.2f), Geo.LayerWorld, uint.MaxValue, "Ceiling");

		// ---------------- columns down the middle of both platforms
		for (float x = -30f; x <= 30.1f; x += 8f)
		{
			foreach (float s in new[] { -1f, 1f })
			{
				float z = s * (L.TrackHalf + 5.0f);
				Column(arch, new Vector3(x, 0, z));
				RegisterCover(new Vector3(x, 0, z));
			}
		}

		// ---------------- raised signal booth on the west platform (shop / safe corner)
		Booth(arch, new Vector3(-26f, 0f, 10.5f));
	}


	/// <summary>Booth for the between-waves shop: glass front, counter and a light of its own.</summary>
	private void Booth(Node3D parent, Vector3 basePos)
	{
		Node3D b = Node(parent, "Booth");
		var frame = Mats.Lit(new Color(0.30f, 0.33f, 0.34f), 0.42f, 0.65f);
		Geo.StaticBox(b, basePos + new Vector3(0, 0.06f, 0), new Vector3(7.6f, 0.12f, 6.4f),
			Mats.Surface("granite", Mats.S(0.8f), CC, 1.0f), Geo.LayerWorld, uint.MaxValue, "BoothFloor");
		// back + side walls
		Geo.StaticBox(b, basePos + new Vector3(0, 1.5f, 3.1f), new Vector3(7.6f, 2.9f, 0.25f), frame,
			Geo.LayerWorld, uint.MaxValue, "BoothBack");
		foreach (float s in new[] { -1f, 1f })
			Geo.StaticBox(b, basePos + new Vector3(s * 3.7f, 1.5f, 0), new Vector3(0.25f, 2.9f, 6.4f), frame,
				Geo.LayerWorld, uint.MaxValue, "BoothSide");
		// glass front (visual only - the player walks through the gap at the near side)
		Geo.Quad(b, basePos + new Vector3(0, 1.5f, -3.1f), new Vector2(7.4f, 2.8f),
			Mats.Lit(new Color(0.42f, 0.60f, 0.66f, 0.28f), 0.08f, 0.1f, doubleSided: true), "-z", "BoothGlass");
		Geo.Box(b, basePos + new Vector3(0, 3.05f, 0), new Vector3(7.8f, 0.22f, 6.6f), frame);
		// counter
		Geo.StaticBox(b, basePos + new Vector3(0, 0.55f, -2.2f), new Vector3(4.6f, 1.1f, 0.7f),
			Mats.Surface("granite", Mats.S(0.9f), CC, 0.9f), Geo.LayerWorld, uint.MaxValue, "Counter");
		RegisterCover(basePos + new Vector3(0, 0, -2.2f));
	}


	/// <summary>Portal column: stone base + shaft + capital.</summary>
	private static void Column(Node3D parent, Vector3 basePos)
	{
		var stone = Mats.Surface("granite", Mats.S(0.7f), CC, 1.2f);
		Geo.StaticBox(parent, basePos + Vector3.Up * 0.28f, new Vector3(1.25f, 0.56f, 1.25f), stone,
			Geo.LayerWorld, uint.MaxValue, "ColBase");
		Geo.StaticBox(parent, basePos + Vector3.Up * 2.85f, new Vector3(0.9f, 4.6f, 0.9f), stone,
			Geo.LayerWorld, uint.MaxValue, "ColShaft");
		Geo.Box(parent, basePos + Vector3.Up * 5.3f, new Vector3(1.2f, 0.32f, 1.2f), stone);
		// brushed metal collar
		Geo.Box(parent, basePos + Vector3.Up * 0.72f, new Vector3(1.0f, 0.12f, 1.0f),
			Mats.Lit(new Color(0.5f, 0.52f, 0.54f), 0.35f, 0.7f));
	}

	// BUILD_TRACK
	// BUILD_TUNNELS
}

