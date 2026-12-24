using System;
using Godot;

/// <summary>Station dressing part 2: signs, vending machine, lockers, turnstiles, pipes, debris, posters.</summary>
public sealed partial class Station
{
	private void Signage(Node3D p)
	{
		Sign(p, new Vector3(-14f, 3.0f, 14.6f), 4.4f, 1.15f, "NORTHGATE", "LINE 7 - TERM", AccBlue, 0, 11, "-z");
		Sign(p, new Vector3(9f, 3.1f, -14.6f), 4.4f, 1.15f, "NORTHGATE", "SOUTHBOUND", AccBlue, 0, 23, "+z");
		Sign(p, new Vector3(-22f, 3.2f, -14.6f), 2.3f, 1.15f, "WAY OUT", "WEST", AccWhite, 0, 31, "+z");
		Sign(p, new Vector3(24f, 3.2f, 14.6f), 2.6f, 1.1f, "HIGH VOLTAGE", "DO NOT ENTER", AccAmber, 2, 41, "-z");
		Sign(p, new Vector3(2f, 4.2f, 14.6f), 3.0f, 1.0f, "DANGER", "THIRD RAIL LIVE", AccAmber, 1, 57, "-z");
		Sign(p, new Vector3(-4f, 4.2f, -14.6f), 3.0f, 1.0f, "AUTHORISED", "PERSONNEL ONLY", AccAmber, 1, 63, "+z");
		Sign(p, new Vector3(-26f, 3.1f, 13.9f), 2.2f, 1.1f, "TICKETS", "SIGNAL BOOTH", AccBlue, 0, 71, "-z");
		Sign(p, new Vector3(14f, 2.6f, 14.6f), 3.0f, 2.1f, "", "", AccBlue, 3, 83, "-z");
		Sign(p, new Vector3(-30f, 2.4f, -14.6f), 2.0f, 1.4f, "HELP", "POINT 4-19", AccBlue, 0, 97, "+z");

		// hanging blade signs above the platform edge, double sided
		foreach (float x in new[] { -18f, 6f, 22f })
		{
			foreach (float s in new[] { -1f, 1f })
			{
				var tex = Spr.Sign("NORTHGATE", s > 0 ? "SOUTHBOUND" : "NORTHBOUND", AccBlue, 3.4f, 101 + (int)x, 0);
				var m = Mats.Alpha(tex, tint: new Color(0.92f, 0.94f, 0.95f), unshaded: false);
				Geo.Quad(p, new Vector3(x, 4.05f, s * 0.02f) + new Vector3(0, 0, s * (L.TrackHalf + 2.6f)),
					new Vector2(2.6f, 0.78f), m, s > 0 ? "-z" : "+z", "BladeSign");
			}
			// hanger rods
			Geo.Cylinder(p, new Vector3(x, 4.9f, 0), 0.9f, 0.03f, Metal(), "Rod");
		}
	}

	private void Sign(Node3D p, Vector3 pos, float w, float h, string text, string sub, Color accent,
		int variant, int seed, string facing)
	{
		var tex = Spr.Sign(text ?? "", sub ?? "", accent, w / h, seed, variant);
		var m = Mats.Alpha(tex, unshaded: false, rough: 0.42f);
		Geo.Quad(p, pos, new Vector2(w, h), m, facing, "Sign");
		// thin enamel backing so the sign has thickness against the wall
		Geo.Box(p, pos + Back(facing, 0.03f), new Vector3(w * 1.01f, h * 1.02f, 0.04f),
			Mats.Lit(new Color(0.12f, 0.14f, 0.16f), 0.4f));
	}

	private static Vector3 Back(string facing, float d) => facing switch
	{
		"+z" => new Vector3(0, 0, -d),
		"-z" => new Vector3(0, 0, d),
		"+x" => new Vector3(-d, 0, 0),
		"-x" => new Vector3(d, 0, 0),
		_ => Vector3.Zero
	};

	private void Vending(Node3D p)
	{
		Vend(p, new Vector3(17f, 0, 14.1f), MathF.PI);
		Vend(p, new Vector3(-11f, 0, -14.1f), 0f);
	}

	private void Vend(Node3D p, Vector3 basePos, float yaw)
	{
		var g = new Node3D { Name = "Vending", Transform = new Transform3D(Basis.FromEuler(new Vector3(0, yaw, 0)), basePos) };
		p.AddChild(g);
		var body = Mats.Surface("metal", Mats.S(1.1f), new Color(0.55f, 0.72f, 0.80f), 1.2f);
		Geo.Box(g, Vector3.Up * 1.0f, new Vector3(1.25f, 2.0f, 0.8f), body, "Case");
		Geo.BoxCollider(Geo.Body(g, Vector3.Up * 1.0f, "VendColl"), new Vector3(1.3f, 2.05f, 0.85f));
		// window with a dim glow and shelved goods
		var glow = new Color(0.55f, 0.85f, 0.75f);
		Geo.Box(g, new Vector3(-0.24f, 1.28f, -0.41f), new Vector3(0.72f, 1.10f, 0.03f),
			Mats.Emissive(glow * 0.35f, 0.8f), "Window");
		for (int row = 0; row < 4; row++)
		{
			Geo.Box(g, new Vector3(-0.24f, 0.78f + row * 0.28f, -0.36f), new Vector3(0.7f, 0.02f, 0.24f),
				Mats.Lit(new Color(0.2f, 0.2f, 0.22f), 0.6f), "Shelf");
			for (int i = 0; i < 4; i++)
				Geo.Box(g, new Vector3(-0.50f + i * 0.18f, 0.87f + row * 0.28f, -0.36f),
					new Vector3(0.11f, 0.16f, 0.16f),
					Mats.Lit(new Color(0.35f + _d.Val * 0.5f, 0.3f + _d.Val * 0.4f, 0.25f + _d.Val * 0.4f), 0.5f), "Goods");
		}
		// coin slot panel + dispenser
		Geo.Box(g, new Vector3(0.40f, 1.35f, -0.42f), new Vector3(0.36f, 0.7f, 0.04f),
			Mats.Lit(new Color(0.16f, 0.17f, 0.18f), 0.5f), "Panel");
		Geo.Box(g, new Vector3(0.40f, 0.55f, -0.42f), new Vector3(0.6f, 0.4f, 0.03f),
			Mats.Emissive(new Color(0.9f, 0.5f, 0.2f), 0.35f), "Dispense");
		var l = new OmniLight3D
		{
			Position = new Vector3(-0.3f, 1.3f, -0.9f),
			LightColor = glow,
			LightEnergy = 0.55f,
			OmniRange = 5.2f,
			ShadowEnabled = false,
		};
		g.AddChild(l);
		RegisterCover(basePos);
	}

	// PART_DRESS2
}
