using System;
using Godot;

/// <summary>Rails, sleepers, cable runs, drains and the tunnel bores the horde comes from.</summary>
public sealed partial class Station
{
	/// <summary>Track bed furniture: two rails, sleepers, side cable ducts, third rail hazard.</summary>
	private void BuildTrack(Node3D arch)
	{
		Node3D t = Node(arch, "Track");
		float len = L.MaxX - L.MinX;
		var railMat = Mats.Surface("rail_metal", Mats.S(2.4f, 0.5f), CC, 1.0f);
		var sleeper = Mats.Lit(new Color(0.20f, 0.17f, 0.15f), 0.88f);

		foreach (float s in new[] { -1f, 1f })
		{
			// running rail: thin visual box above the ballast
			Geo.Box(t, new Vector3(0, L.TrackY + 0.10f, s * L.RailZ), new Vector3(len, 0.20f, 0.075f), railMat, "Rail");
			Geo.Box(t, new Vector3(0, L.TrackY + 0.02f, s * (L.RailZ + 0.13f)), new Vector3(len, 0.05f, 0.19f),
				Mats.Lit(new Color(0.42f, 0.44f, 0.46f), 0.35f, 0.8f), "RailBase");
		}

		// sleepers every 0.9 m (visual only - ballast is the collider)
		for (float x = L.MinX + 0.5f; x < L.MaxX; x += 0.9f)
			Geo.Box(t, new Vector3(x, L.TrackY + 0.02f, 0), new Vector3(0.24f, 0.07f, L.RailZ * 2f + 0.9f), sleeper, "Sleeper");

		// cable ducts along the base of the track walls + a live third rail
		foreach (float s in new[] { -1f, 1f })
		{
			Geo.Box(t, new Vector3(0, L.TrackY + 0.30f, s * (L.TrackHalf - 0.35f)), new Vector3(len, 0.55f, 0.6f),
				Mats.Surface("concrete", Mats.S(0.5f), new Color(0.62f, 0.62f, 0.60f)), "Duct");
			Geo.Box(t, new Vector3(0, L.TrackY + 0.62f, s * (L.TrackHalf - 0.35f)), new Vector3(len, 0.10f, 0.5f),
				Mats.Lit(new Color(0.55f, 0.30f, 0.10f), 0.5f, 0.3f), "DuctCover");
		}
		// cable bundles: long thin cylinders snaking along the duct
		var cable = Mats.Lit(new Color(0.10f, 0.10f, 0.11f), 0.72f);
		foreach (float s in new[] { -1f, 1f })
			for (int i = 0; i < 3; i++)
			{
				var c = Geo.Cylinder(t, new Vector3(0, L.TrackY + 0.60f + i * 0.055f, s * (L.TrackHalf - 0.20f - i * 0.13f)),
					len, 0.035f, cable, "Cable", 6);
				c.RotationDegrees = new Vector3(0, 0, 90f);
			}

		// yellow safety line painted on the platform edge is the warning texture; add tactile studs
		foreach (float s in new[] { -1f, 1f })
			for (float x = L.MinX + 1f; x < L.MaxX; x += 2.0f)
				Geo.Box(arch, new Vector3(x, 0.02f, s * (L.TrackHalf + 0.62f)), new Vector3(0.15f, 0.03f, 0.15f),
					Mats.Lit(new Color(0.55f, 0.46f, 0.12f), 0.6f), "Stud");
	}

	/// <summary>Tunnel tubes beyond each end wall, with a slight curve and spawn points inside.</summary>
	private void BuildTunnels(Node3D arch)
	{
		var rock = Mats.Surface("rock", Mats.S(0.55f), CC, 1.8f);
		var metal = Mats.Lit(new Color(0.33f, 0.34f, 0.35f), 0.55f, 0.55f);

		foreach (float s in new[] { -1f, 1f })
		{
			Node3D tun = Node(arch, s > 0 ? "TunnelEast" : "TunnelWest");
			float x0 = s > 0 ? L.MaxX : L.MinX;
			float dir = s;

			// invert arch ribs + liner: a run of boxes forming a square-ish bore
			for (int i = 0; i < 14; i++)
			{
				float d = i * 2.2f;
				float x = x0 + dir * d;
				// side walls of the bore
				foreach (float zs in new[] { -1f, 1f })
					Geo.StaticBox(tun, new Vector3(x, L.TrackY + 1.6f, zs * (L.MouthHalfW + 0.3f)),
						new Vector3(2.3f, 4.2f, 0.6f), rock, Geo.LayerWorld, uint.MaxValue, "TBore");
				// crown
				Geo.StaticBox(tun, new Vector3(x, L.MouthH + 0.3f, 0), new Vector3(2.3f, 0.7f, L.MouthHalfW * 2f + 1.2f),
					rock, Geo.LayerWorld, uint.MaxValue, "TCrown");
				// floor of the tunnel continues the track bed
				Geo.Floor(tun, new Vector3(x, L.TrackY - 0.3f, 0), new Vector3(2.3f, 0.6f, L.MouthHalfW * 2f + 1f),
					Mats.Surface("ballast", Mats.S(1.2f), CC, 1.5f), "TFloor");
				// steel ribs
				if (i % 2 == 0)
					foreach (float zs in new[] { -1f, 1f })
						Geo.Box(tun, new Vector3(x, L.TrackY + 1.8f, zs * (L.MouthHalfW - 0.06f)),
							new Vector3(0.22f, 3.8f, 0.16f), metal, "Rib");
			}

			// a dim service light deep in each tunnel so the mouth reads as dark
			var lamp = new OmniLight3D
			{
				Position = new Vector3(x0 + dir * 14f, L.TrackY + 3.0f, 0f),
				LightColor = new Color(1f, 0.55f, 0.25f),
				LightEnergy = 0.9f,
				OmniRange = 11f,
				ShadowEnabled = false,
				OmniAttenuation = 1.9f,
				ShadowBias = 0.06f
			};
			tun.AddChild(lamp);

			SpawnMouths.Add(new Vector3(x0 - dir * 1.5f, L.TrackY + 0.05f, 0f));
			this.Tunnels.Add(new Vector3(x0 + dir * 20f, L.TrackY + 0.05f, 0f));
		}
	}
}

