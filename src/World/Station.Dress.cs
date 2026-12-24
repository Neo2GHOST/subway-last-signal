using System;
using Godot;

/// <summary>
/// Station dressing: benches, bins, signage, vending machines, lockers, turnstiles,
/// hanging boards, dripping pipes, debris. Everything is built from primitives and
/// scattered with the run's RNG so repeat visits read differently.
/// </summary>
public sealed partial class Station
{
	private Rng _d;

	public void Dress(Rng r)
	{
		_d = r;
		Node3D props = Node(Root, "Props");
		Benches(props);
		BinsAndTrash(props);
		Signage(props);
		Vending(props);
		Lockers(props);
		Turnstiles(props);
		Pipes(props);
		Debris(props);
		Posters(props);
		GroundMist mist = new() { Name = "GroundMist" };
		Root.AddChild(mist);
		mist.Scatter(r);
		GD.Print($"[SubWay] props placed, {CoverPoints.Count} cover spots");
	}

	/// <summary>Rows of benches along both platforms, kept clear of the columns.</summary>
	private void Benches(Node3D p)
	{
		var wood = Mats.Lit(new Color(0.28f, 0.19f, 0.13f), 0.72f);
		var legMat = Mats.Lit(new Color(0.22f, 0.23f, 0.24f), 0.45f, 0.7f);
		foreach (float s in new[] { -1f, 1f })
		{
			for (float x = -28f; x <= 28f; x += 10f)
			{
				if (MathF.Abs(x % 16f) < 3f) continue;   // keep column bays clear
				Bench(p, new Vector3(x, 0, s * 12.4f), s > 0 ? 0f : MathF.PI, wood, legMat);
				RegisterCover(new Vector3(x, 0, s * 12.4f));
			}
		}
	}

	private void Bench(Node3D p, Vector3 basePos, float yaw, Material wood, Material legMat)
	{
		var g =new Node3D { Name = "Bench", Transform = new Transform3D(Basis.FromEuler(new Vector3(0, yaw, 0)), basePos) };
		p.AddChild(g);
		Geo.Box(g, new Vector3(0, 0.52f, 0), new Vector3(2.2f, 0.09f, 0.62f), wood, "Seat");
		Geo.Box(g, new Vector3(0, 0.80f, -0.28f), new Vector3(2.2f, 0.5f, 0.08f), wood, "Back");
		foreach (float s in new[] { -1f, 1f })
		{
			Geo.Box(g, new Vector3(s * 0.92f, 0.26f, 0), new Vector3(0.1f, 0.52f, 0.56f), legMat, "Leg");
			Geo.Box(g, new Vector3(s * 0.92f, 0.55f, 0), new Vector3(0.16f, 0.06f, 0.66f), legMat, "Arm");
		}
		Geo.BoxCollider(Geo.Body(g, new Vector3(0, 0.35f, 0), "BenchColl"), new Vector3(2.25f, 0.9f, 0.7f));
	}

	/// <summary>Overflowing bins and scattered litter near bench bays.</summary>
	private void BinsAndTrash(Node3D p)
	{
		var metal = Mats.Surface("metal", Mats.S(1.6f), CC, 1.2f);
		foreach (float s in new[] { -1f, 1f })
		{
			for (float x = -24f; x <= 24f; x += 14f)
			{
				Vector3 pos = new(x + _d.Signed() * 1.5f, 0, s * (L.TrackHalf + 1.1f));
				Geo.Cylinder(p, pos + Vector3.Up * 0.55f, 1.05f, 0.36f, metal, "Bin", 12);
				Geo.Cylinder(p, pos + Vector3.Up * 1.10f, 0.10f, 0.40f,
					Mats.Lit(new Color(0.16f, 0.17f, 0.17f), 0.6f), "BinRim", 12);
				Geo.BoxCollider(Geo.Body(p, pos + Vector3.Up * 0.55f, "BinColl"), new Vector3(0.8f, 1.15f, 0.8f));
				// rubbish spilling out
				for (int i = 0; i < 5; i++)
				{
					var pp = pos + new Vector3(_d.Signed() * 0.9f, 0.02f + _d.Val * 0.05f, _d.Signed() * 0.9f);
					Geo.Box(p, pp, new Vector3(0.14f + _d.Val * 0.16f, 0.03f, 0.12f + _d.Val * 0.14f),
						Mats.Lit(new Color(0.55f + _d.Val * 0.2f, 0.52f, 0.45f), 0.9f), "Litter");
				}
			}
		}
	}
}
