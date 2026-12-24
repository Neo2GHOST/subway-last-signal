using System;
using Godot;

/// <summary>
/// Builds a first-person weapon model out of boxes, using only the spec's proportions.
/// Nothing is imported: slide, frame, magazine, stock, rail, sights and muzzle all come
/// from numbers in Specs.cs. Also returns the muzzle marker used to hang flash and light.
/// </summary>
public static class GunModel
{
	/// <summary>Whole thing, already posed in weapon-view space (muzzle down -Z).</summary>
	public static Node3D Build(WeaponSpec spec, out Marker3D muzzle, out Node3D ejectPoint)
	{
		var root = new Node3D { Name = "Gun_" + spec.Id };
		// the model itself is parented to a sway pivot so the view can lag behind the camera
		var sway = new Node3D { Name = "Sway" };
		root.AddChild(sway);

		var steel = Mats.Lit(spec.Steel, 0.36f, 0.85f);
		var dark = Mats.Lit(spec.Steel * 0.55f, 0.5f, 0.6f);
		var grip = Mats.Lit(spec.Grip, 0.75f, 0.05f);
		var accent = Mats.Lit(new Color(0.42f, 0.38f, 0.3f), 0.55f, 0.3f);

		Vector3 b = spec.BodySize;
		Vector3 bar = spec.BarrelSize;
		float bz = -b.Z * 0.5f;
		var wood = Mats.Lit(new Color(0.33f, 0.2f, 0.11f), 0.82f, 0.08f);
		var glow = Mats.Emissive(new Color(0.35f, 0.8f, 1f), 2.4f);
		Vector3 muzzlePos, ejectPos;

		// a distinct silhouette per family, from the spec's proportions: pistols are a
		// slide over a grip, SMGs tube guns with skeletal stocks, the pump gun wood and
		// twin tubes, the marksman a scope on a handguard, the LMG a drum-fed mule and
		// the arc gun prongs and glowing glass. Muzzle direction is -Z.
		static MeshInstance3D Tube(Node3D p, Vector3 c, float len, float r, Material m, string n)
		{
			var mi = Geo.Cylinder(p, c, len, r, m, n);
			mi.RotationDegrees = new Vector3(90f, 0f, 0f);   // run the cylinder along Z
			return mi;
		}

		switch (spec.Model)
		{
			case "smg":
			{
				Tube(sway, new Vector3(0f, 0f, bz * 0.5f), b.Z * 0.78f, b.Y * 0.44f, steel, "Receiver");
				Geo.Box(sway, new Vector3(0f, b.Y * 0.5f, bz * 0.62f), new Vector3(b.X * 0.8f, b.Y * 0.16f, b.Z * 0.72f), dark, "Rail");
				Tube(sway, new Vector3(0f, b.Y * 0.05f, bz * 1.02f), b.Z * 0.5f, b.Y * 0.16f, dark, "Barrel");
				Tube(sway, new Vector3(0f, b.Y * 0.05f, bz * 0.96f), b.Z * 0.2f, b.Y * 0.34f, accent, "Shroud");
				Tube(sway, new Vector3(0f, b.Y * 0.05f, bz * 0.9f), b.Z * 0.04f, b.Y * 0.4f, dark, "VentL");
				Tube(sway, new Vector3(0f, b.Y * 0.05f, bz * 1.06f), b.Z * 0.04f, b.Y * 0.4f, dark, "VentR");
				Geo.BoxYaw(sway, new Vector3(0f, -b.Y * 1.32f, bz * 0.62f), new Vector3(b.X * 0.55f, b.Y * 2.15f, b.X * 0.62f), dark, 0.16f, "Mag");
				Geo.BoxYaw(sway, new Vector3(0f, -b.Y * 1.15f, bz * 0.22f), new Vector3(b.X * 0.72f, b.Y * 1.25f, b.X * 0.9f), grip, -0.28f, "Grip");
				Geo.BoxYaw(sway, new Vector3(0f, -b.Y * 1.0f, bz * 1.0f), new Vector3(b.X * 0.5f, b.Y * 0.9f, b.X * 0.58f), dark, 0.22f, "Foregrip");
				Tube(sway, new Vector3(-b.X * 0.5f, b.Y * 0.1f, b.Z * 0.3f), b.Z * 0.42f, 0.008f, dark, "RodL");
				Tube(sway, new Vector3(b.X * 0.5f, b.Y * 0.1f, b.Z * 0.3f), b.Z * 0.42f, 0.008f, dark, "RodR");
				Geo.Box(sway, new Vector3(0f, b.Y * 0.1f, b.Z * 0.56f), new Vector3(b.X * 0.66f, b.Y * 0.8f, 0.03f), dark, "Butt");
				Geo.Box(sway, new Vector3(0f, b.Y * 0.75f, bz * 0.95f), new Vector3(b.X * 0.24f, b.Y * 0.3f, b.X * 0.3f), dark, "Post");
				Geo.Box(sway, new Vector3(0f, b.Y * 0.72f, b.Z * 0.02f), new Vector3(b.X * 0.8f, b.Y * 0.2f, b.X * 0.3f), dark, "Notch");
				muzzlePos = new Vector3(0f, b.Y * 0.05f, bz * 1.28f);
				ejectPos = new Vector3(b.X * 0.75f, b.Y * 0.35f, bz * 0.55f);
				break;
			}
			case "shotgun":
			{
				float tubeZ = -(b.Z * 0.75f + bar.Z * 0.5f);
				Geo.Box(sway, new Vector3(0f, 0f, bz * 0.78f), new Vector3(b.X, b.Y * 0.92f, b.Z * 0.42f), steel, "Receiver");
				Tube(sway, new Vector3(0f, b.Y * 0.26f, tubeZ), bar.Z * 1.15f, bar.Y * 0.5f, steel, "Barrel");
				Tube(sway, new Vector3(0f, -b.Y * 0.1f, tubeZ + bar.Z * 0.06f), bar.Z * 1.0f, bar.Y * 0.34f, dark, "MagTube");
				Tube(sway, new Vector3(0f, b.Y * 0.44f, tubeZ), bar.Z * 1.05f, bar.Y * 0.14f, dark, "Rib");
				Geo.Box(sway, new Vector3(0f, -b.Y * 0.02f, tubeZ + bar.Z * 0.18f), new Vector3(b.X * 1.2f, b.Y * 0.6f, b.Z * 0.24f), wood, "Pump");
				Geo.Box(sway, new Vector3(0f, -b.Y * 0.28f, b.Z * 0.42f), new Vector3(b.X * 0.85f, b.Y * 1.05f, b.Z * 0.5f), wood, "Stock");
				Geo.Box(sway, new Vector3(0f, -b.Y * 0.36f, b.Z * 0.68f), new Vector3(b.X * 0.9f, b.Y * 1.0f, 0.035f), dark, "Butt");
				Geo.Box(sway, new Vector3(0f, -b.Y * 1.0f, b.Z * 0.07f), new Vector3(b.X * 0.7f, b.Y * 0.85f, b.X * 0.9f), grip, "Grip");
				Geo.Box(sway, new Vector3(0f, -b.Y * 0.6f, bz * 0.5f), new Vector3(b.X * 0.3f, b.Y * 0.14f, b.X * 0.7f), dark, "Guard");
				Geo.Box(sway, new Vector3(0f, b.Y * 0.6f, tubeZ - bar.Z * 0.5f), new Vector3(b.X * 0.2f, b.Y * 0.16f, b.X * 0.2f), dark, "Bead");
				muzzlePos = new Vector3(0f, b.Y * 0.26f, tubeZ - bar.Z * 0.58f);
				ejectPos = new Vector3(b.X * 0.72f, b.Y * 0.25f, bz * 0.78f);
				break;
			}
			case "rifle":
			{
				Geo.Box(sway, new Vector3(0f, 0f, bz * 0.52f), new Vector3(b.X * 0.9f, b.Y * 0.8f, b.Z * 0.3f), steel, "Receiver");
				Geo.Box(sway, new Vector3(0f, 0f, -b.Z * 0.62f), new Vector3(b.X * 0.78f, b.Y * 0.62f, b.Z * 0.34f), grip, "Handguard");
				Geo.Box(sway, new Vector3(0f, -b.Y * 0.1f, -b.Z * 0.58f), new Vector3(b.X * 0.84f, b.Y * 0.1f, b.Z * 0.05f), dark, "VentA");
				Geo.Box(sway, new Vector3(0f, -b.Y * 0.1f, -b.Z * 0.68f), new Vector3(b.X * 0.84f, b.Y * 0.1f, b.Z * 0.05f), dark, "VentB");
				Tube(sway, new Vector3(0f, b.Y * 0.08f, -b.Z * 1.04f), b.Z * 0.56f, b.Y * 0.14f, dark, "Barrel");
				Tube(sway, new Vector3(0f, b.Y * 0.08f, -b.Z * 1.36f), b.Z * 0.1f, b.Y * 0.2f, steel, "FlashHider");
				Tube(sway, new Vector3(0f, b.Y * 0.82f, -b.Z * 0.05f), b.Z * 0.34f, b.Y * 0.3f, dark, "Scope");
				Tube(sway, new Vector3(0f, b.Y * 0.82f, -b.Z * 0.24f), b.Z * 0.03f, b.Y * 0.34f, steel, "ScopeRing");
				Tube(sway, new Vector3(0f, b.Y * 0.82f, b.Z * 0.14f), b.Z * 0.03f, b.Y * 0.34f, steel, "ScopeRingRear");
				Tube(sway, new Vector3(0f, b.Y * 0.82f, -b.Z * 0.225f), b.Z * 0.012f, b.Y * 0.24f, glow, "Lens");
				Geo.Box(sway, new Vector3(0f, b.Y * 0.56f, -b.Z * 0.05f), new Vector3(b.X * 0.3f, b.Y * 0.3f, b.Z * 0.06f), dark, "ScopeMount");
				Geo.BoxYaw(sway, new Vector3(0f, -b.Y * 1.0f, -b.Z * 0.03f), new Vector3(b.X * 0.5f, b.Y * 1.25f, b.X * 0.58f), dark, 0.18f, "Mag");
				Geo.BoxYaw(sway, new Vector3(0f, -b.Y * 0.98f, b.Z * 0.1f), new Vector3(b.X * 0.7f, b.Y * 1.15f, b.X * 0.85f), grip, -0.3f, "Grip");
				Geo.Box(sway, new Vector3(0f, -b.Y * 0.7f, bz * 0.18f), new Vector3(b.X * 0.3f, b.Y * 0.14f, b.X * 0.72f), dark, "Guard");
				Tube(sway, new Vector3(0f, -b.Y * 0.16f, b.Z * 0.4f), b.Z * 0.4f, b.Y * 0.13f, dark, "StockArm");
				Geo.Box(sway, new Vector3(0f, -b.Y * 0.02f, b.Z * 0.34f), new Vector3(b.X * 0.6f, b.Y * 0.3f, b.Z * 0.3f), grip, "Cheek");
				Geo.Box(sway, new Vector3(0f, -b.Y * 0.16f, b.Z * 0.6f), new Vector3(b.X * 0.7f, b.Y * 0.7f, 0.03f), grip, "Butt");
				muzzlePos = new Vector3(0f, b.Y * 0.08f, -b.Z * 1.42f);
				ejectPos = new Vector3(b.X * 0.8f, b.Y * 0.3f, bz * 0.5f);
				break;
			}
			case "lmg":
			{
				Geo.Box(sway, new Vector3(0f, 0f, bz * 0.45f), new Vector3(b.X, b.Y, b.Z * 0.48f), steel, "Receiver");
				Geo.Box(sway, new Vector3(0f, -b.Y * 0.2f, bz * 0.62f), new Vector3(b.X * 0.9f, b.Y * 0.6f, b.Z * 0.24f), dark, "FeedTray");
				Tube(sway, new Vector3(0f, b.Y * 0.12f, -b.Z * 0.74f), b.Z * 0.64f, b.Y * 0.28f, steel, "HeavyBarrel");
				Tube(sway, new Vector3(0f, b.Y * 0.12f, -b.Z * 0.62f), b.Z * 0.03f, b.Y * 0.44f, dark, "FinA");
				Tube(sway, new Vector3(0f, b.Y * 0.12f, -b.Z * 0.76f), b.Z * 0.03f, b.Y * 0.44f, dark, "FinB");
				Tube(sway, new Vector3(0f, b.Y * 0.12f, -b.Z * 0.9f), b.Z * 0.03f, b.Y * 0.44f, dark, "FinC");
				Tube(sway, new Vector3(0f, b.Y * 0.12f, -b.Z * 1.04f), b.Z * 0.09f, b.Y * 0.34f, steel, "MuzzleBrake");
				var drum = Geo.Cylinder(sway, new Vector3(-b.X * 1.5f, -b.Y * 0.28f, -b.Z * 0.18f), b.X * 0.9f, b.Y * 1.05f, dark, "Drum");
				drum.RotationDegrees = new Vector3(0f, 0f, 90f);   // drum lies on its side
				Geo.Box(sway, new Vector3(0f, b.Y * 0.9f, -b.Z * 0.1f), new Vector3(b.X * 0.3f, b.Y * 0.16f, b.Z * 0.3f), dark, "HandleTop");
				Geo.Box(sway, new Vector3(-b.X * 0.5f, b.Y * 0.68f, -b.Z * 0.1f), new Vector3(b.X * 0.18f, b.Y * 0.4f, b.Z * 0.06f), dark, "HandleLFoot");
				Geo.Box(sway, new Vector3(b.X * 0.5f, b.Y * 0.68f, -b.Z * 0.1f), new Vector3(b.X * 0.18f, b.Y * 0.4f, b.Z * 0.06f), dark, "HandleRFoot");
				Geo.BoxYaw(sway, new Vector3(0f, -b.Y * 1.15f, b.Z * 0.06f), new Vector3(b.X * 0.72f, b.Y * 1.3f, b.Z * 0.16f), grip, -0.3f, "Grip");
				Geo.Box(sway, new Vector3(0f, -b.Y * 0.8f, bz * 0.3f), new Vector3(b.X * 0.3f, b.Y * 0.14f, b.X * 0.75f), dark, "Guard");
				Geo.Box(sway, new Vector3(0f, -b.Y * 0.2f, b.Z * 0.42f), new Vector3(b.X * 0.85f, b.Y * 1.1f, b.Z * 0.3f), grip, "Stock");
				Geo.Box(sway, new Vector3(0f, -b.Y * 0.5f, bz * 0.55f), new Vector3(b.X * 0.7f, b.Y * 0.5f, b.Z * 0.2f), accent, "AmmoBag");
				muzzlePos = new Vector3(0f, b.Y * 0.12f, -b.Z * 1.1f);
				ejectPos = new Vector3(b.X * 0.85f, b.Y * 0.25f, -b.Z * 0.14f);
				break;
			}
			case "tesla":
			{
				Geo.Box(sway, new Vector3(0f, 0f, bz * 0.58f), new Vector3(b.X, b.Y * 0.85f, b.Z * 0.5f), dark, "Frame");
				Geo.Box(sway, new Vector3(0f, b.Y * 0.55f, bz * 0.5f), new Vector3(b.X * 0.8f, b.Y * 0.3f, b.Z * 0.44f), steel, "Shroud");
				Tube(sway, new Vector3(0f, b.Y * 0.02f, -b.Z * 0.7f), b.Z * 0.42f, b.Y * 0.42f, dark, "CoilHousing");
				Tube(sway, new Vector3(0f, b.Y * 0.02f, -b.Z * 0.6f), b.Z * 0.05f, b.Y * 0.54f, glow, "CoilA");
				Tube(sway, new Vector3(0f, b.Y * 0.02f, -b.Z * 0.84f), b.Z * 0.05f, b.Y * 0.54f, glow, "CoilB");
				Tube(sway, new Vector3(-0.045f, b.Y * 0.26f, -b.Z * 0.94f), b.Z * 0.3f, 0.012f, steel, "ProngL");
				Tube(sway, new Vector3(0.045f, b.Y * 0.26f, -b.Z * 0.94f), b.Z * 0.3f, 0.012f, steel, "ProngR");
				Geo.Box(sway, new Vector3(-0.045f, b.Y * 0.26f, -b.Z * 1.1f), new Vector3(0.032f, 0.032f, 0.032f), glow, "TipL");
				Geo.Box(sway, new Vector3(0.045f, b.Y * 0.26f, -b.Z * 1.1f), new Vector3(0.032f, 0.032f, 0.032f), glow, "TipR");
				Geo.Box(sway, new Vector3(0f, b.Y * 0.26f, -b.Z * 0.84f), new Vector3(b.X * 0.55f, b.Y * 0.5f, b.Z * 0.12f), glow, "ArcCore");
				Tube(sway, new Vector3(0f, b.Y * 0.78f, -b.Z * 0.28f), b.Z * 0.3f, b.Y * 0.18f,
					Mats.Emissive(new Color(0.5f, 0.9f, 1f), 0.8f), "VacuumTube");
				Tube(sway, new Vector3(-b.X * 0.62f, -b.Y * 0.12f, bz * 0.35f), b.Z * 0.5f, 0.014f, grip, "CableL");
				Tube(sway, new Vector3(b.X * 0.62f, -b.Y * 0.12f, bz * 0.35f), b.Z * 0.5f, 0.014f, grip, "CableR");
				Geo.BoxYaw(sway, new Vector3(0f, -b.Y * 1.15f, bz * 0.25f), new Vector3(b.X * 0.65f, b.Y * 1.6f, b.X * 0.7f), dark, 0.12f, "Battery");
				Geo.BoxYaw(sway, new Vector3(0f, -b.Y * 1.05f, b.Z * 0.02f), new Vector3(b.X * 0.72f, b.Y * 1.2f, b.X * 0.88f), grip, -0.28f, "Grip");
				Geo.Box(sway, new Vector3(0f, -b.Y * 0.66f, bz * 0.2f), new Vector3(b.X * 0.3f, b.Y * 0.14f, b.X * 0.7f), dark, "Guard");
				muzzlePos = new Vector3(0f, b.Y * 0.02f, -b.Z * 1.0f);
				ejectPos = new Vector3(b.X * 0.8f, b.Y * 0.4f, bz * 0.55f);
				break;
			}
			default:   // pistol: what you wake up holding
			{
				Geo.Box(sway, new Vector3(0f, b.Y * 0.3f, bz * 0.94f), new Vector3(b.X * 1.05f, b.Y * 0.52f, b.Z * 0.98f), steel, "Slide");
				Geo.Box(sway, new Vector3(0f, -b.Y * 0.1f, bz * 0.82f), new Vector3(b.X * 0.9f, b.Y * 0.4f, b.Z * 0.78f), dark, "Frame");
				Tube(sway, new Vector3(0f, b.Y * 0.3f, bz * 1.06f), b.Z * 0.2f, b.X * 0.3f, dark, "Barrel");
				Geo.BoxYaw(sway, new Vector3(0f, -b.Y * 1.35f, b.Z * 0.05f), new Vector3(b.X * 0.85f, b.Y * 1.55f, b.X * 1.15f), grip, -0.32f, "Grip");
				Geo.Box(sway, new Vector3(0f, -b.Y * 0.72f, bz * 0.3f), new Vector3(b.X * 0.3f, b.Y * 0.14f, b.X * 0.7f), dark, "Guard");
				Geo.BoxYaw(sway, new Vector3(0f, b.Y * 0.05f, b.Z * 0.03f), new Vector3(b.X * 0.5f, b.Y * 0.45f, b.X * 0.5f), dark, 0.4f, "Hammer");
				Geo.Box(sway, new Vector3(0f, b.Y * 0.62f, bz * 0.88f), new Vector3(b.X * 0.3f, b.Y * 0.22f, b.X * 0.4f), dark, "Post");
				Geo.Box(sway, new Vector3(0f, b.Y * 0.6f, b.Z * 0.01f), new Vector3(b.X * 0.95f, b.Y * 0.2f, b.X * 0.4f), dark, "Notch");
				muzzlePos = new Vector3(0f, b.Y * 0.3f, bz * 1.16f);
				ejectPos = new Vector3(b.X * 0.7f, b.Y * 0.42f, bz * 0.7f);
				break;
			}
		}

		muzzle = new Marker3D { Name = "Muzzle", Position = muzzlePos };
		sway.AddChild(muzzle);

		ejectPoint = new Node3D { Name = "Eject", Position = ejectPos };
		sway.AddChild(ejectPoint);

		
		return root;
	}

	public static Node3D SwayOf(Node3D root) => root.GetNodeOrNull("Sway") as Node3D;
}
