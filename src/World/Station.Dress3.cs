using System;
using Godot;

/// <summary>Station dressing part 3: lockers and turnstile bank.</summary>
public sealed partial class Station
{
	internal static readonly Color AccBlue = new(0.35f, 0.72f, 0.90f);
	internal static readonly Color AccAmber = new(0.95f, 0.66f, 0.20f);
	internal static readonly Color AccWhite = new(0.90f, 0.92f, 0.92f);

	internal static Material Metal(float rough = 0.42f, float metal = 0.7f) =>
		Mats.Lit(new Color(0.46f, 0.48f, 0.50f), rough, metal);

	private void Lockers(Node3D p)
	{
		LockRun(p, new Vector3(-32.4f, 0, 8.5f), 7, 0.55f, MathF.PI * 0.5f);
		LockRun(p, new Vector3(32.4f, 0, -9.5f), 5, 0.55f, -MathF.PI * 0.5f);
		LockRun(p, new Vector3(4.5f, 0, 14.3f), 6, 0.55f, MathF.PI);
	}

	/// <summary>A row of staff lockers, some doors wrenched open.</summary>
	private void LockRun(Node3D p, Vector3 basePos, int count, float w, float yaw)
	{
		var g = new Node3D { Name = "Lockers", Transform = new Transform3D(Basis.FromEuler(new Vector3(0, yaw, 0)), basePos) };
		p.AddChild(g);
		var body = Mats.Surface("metal", Mats.S(1.4f), new Color(0.60f, 0.66f, 0.60f), 1.3f);
		float total = count * w;
		Geo.Box(g, new Vector3(total * 0.5f, 0.95f, 0), new Vector3(total, 1.9f, 0.46f), body, "LockerRow");
		Geo.BoxCollider(Geo.Body(g, new Vector3(total * 0.5f, 0.95f, 0), "LockerColl"), new Vector3(total, 1.95f, 0.5f));
		for (int i = 0; i < count; i++)
		{
			float x = (i + 0.5f) * w;
			bool open = _d.Chance(0.25f);
			Geo.Box(g, new Vector3(x, 0.95f, -0.24f), new Vector3(w * 0.86f, 1.76f, 0.02f),
				open ? Mats.Lit(new Color(0.03f, 0.03f, 0.03f), 0.9f) : Mats.Lit(new Color(0.30f, 0.35f, 0.33f), 0.55f, 0.5f),
				"LockerDoor");
			for (int v = 0; v < 3; v++)
				Geo.Box(g, new Vector3(x + 0.12f, 1.55f - v * 0.06f, -0.26f), new Vector3(w * 0.5f, 0.015f, 0.01f),
					Mats.Lit(new Color(0.12f, 0.13f, 0.13f), 0.7f), "Vent");
			Geo.Box(g, new Vector3(x + w * 0.3f, 1.0f, -0.27f), new Vector3(0.04f, 0.16f, 0.03f), Metal(0.35f), "Handle");
			if (open)
				Geo.BoxYaw(g, new Vector3(x - w * 0.4f, 0.95f, -0.55f), new Vector3(w * 0.8f, 1.7f, 0.03f),
					Mats.Lit(new Color(0.26f, 0.30f, 0.29f), 0.55f, 0.5f), _d.Signed() * 0.9f, "SwingDoor");
		}
		RegisterCover(basePos);
	}

	/// <summary>Waist-high turnstile bank in front of the ticket booth.</summary>
	private void Turnstiles(Node3D p)
	{
		var steel = Mats.Surface("metal", Mats.S(1.8f), CC, 1.4f);
		for (int i = 0; i < 4; i++)
		{
			var pos = new Vector3(-20.5f + i * 1.65f, 0, 10.6f);
			var g = new Node3D { Name = "Turnstile", Position = pos };
			p.AddChild(g);
			Geo.Box(g, Vector3.Up * 0.5f, new Vector3(1.4f, 1.0f, 0.6f), steel, "Housing");
			Geo.BoxCollider(Geo.Body(g, Vector3.Up * 0.5f, "TsColl"), new Vector3(1.45f, 1.05f, 0.65f));
			Geo.Box(g, Vector3.Up * 1.04f, new Vector3(1.42f, 0.08f, 0.66f),
				Mats.Lit(new Color(0.20f, 0.21f, 0.22f), 0.5f, 0.4f), "Top");
			for (int k = 0; k < 3; k++)
				Geo.Box(g, new Vector3(0, 0.72f + MathF.Cos(k / 3f * U.Tau) * 0.16f, MathF.Sin(k / 3f * U.Tau) * 0.16f),
					new Vector3(1.44f, 0.05f, 0.05f), Mats.Emissive(new Color(0.85f, 0.30f, 0.12f), 0.15f), "Baton");
			Geo.Box(g, new Vector3(0.55f, 0.85f, -0.33f), new Vector3(0.22f, 0.12f, 0.02f),
				Mats.Emissive(new Color(0.25f, 0.95f, 0.4f), 0.7f), "Lamp");
			RegisterCover(pos);
		}
	}
}
