using System;
using Godot;

/// <summary>All station dimensions in one place, in metres. The hall runs along X.</summary>
public static class L
{
	// hall extents
	public const float MinX = -34f;
	public const float MaxX = 34f;
	public const float MinZ = -15f;
	public const float MaxZ = 15f;

	public const float PlatY = 0f;      // walkable platform height
	public const float TrackY = -1.35f; // track bed floor
	public const float CeilY = 5.4f;
	public const float WallTop = 5.4f;
	public const float TrackHalf = 4.6f;  // track bed spans z in [-4.6, 4.6]
	public const float EdgeZ = 4.6f;      // platform edge (yellow strip outside this)

	public const float WallThick = 0.6f;
	public const float RailZ = 2.05f;     // rails at z = +-2.05
	public const float RailTop = -0.12f;  // rail head above track floor

	// tunnel mouths (enemy spawns) at both ends of the track
	public const float MouthHalfW = 2.6f;
	public const float MouthH = 4.2f;
	public const float TunnelLen = 30f;
	public const float TunnelR = 1.9f;

	// player side of the map: tickets + exit are toward -X platform
	public static readonly Vector3 PlayerStart = new(-6.5f, 0f, 9.2f);
	public const float GravExtra = 4f;

	public static Vector3 MouthPos(bool farEnd) => new(farEnd ? MaxX + TunnelLen - 6f : MinX - TunnelLen + 6f, TrackY + 0.2f, 0f);

	public static bool OnPlatform(Vector3 p) => MathF.Abs(p.Z) > TrackHalf - 0.1f;
	public static bool InTrack(Vector3 p) => MathF.Abs(p.Z) <= TrackHalf;
	public static float FloorFor(Vector3 p) => InTrack(p) ? TrackY : PlatY;

	public static Vector3 PlatformCenter(float zSign) => new(0f, PlatY, zSign * (TrackHalf + 5.2f));

	/// <summary>Clamp a position into the walkable volume of the station.</summary>
	public static Vector3 Confine(Vector3 p, float margin = 0.6f)
	{
		p.X = U.Clamp(p.X, MinX + margin, MaxX - margin);
		p.Z = U.Clamp(p.Z, MinZ + margin, MaxZ - margin);
		return p;
	}
}

/// <summary>
/// The station: architecture, collision, spawn tunnel mouths, and the queries
/// the AI / wave director need (ground height, spawn selection, cover points).
/// </summary>
public sealed partial class Station
{
	public Node3D Root;
	public readonly System.Collections.Generic.List<Vector3> SpawnMouths = new();
	public readonly System.Collections.Generic.List<Vector3> Tunnels = new();
	public readonly System.Collections.Generic.List<Vector3> CoverPoints = new();
	public readonly System.Collections.Generic.List<Vector3> PlayerRepaths = new();

	public Station(Node3D root) { Root = root; }

	/// <summary>Floor height under a point (station has two levels: platform and track bed).</summary>
	public float GroundHeightAt(Vector3 p) => L.InTrack(p) ? L.TrackY : L.PlatY;

	public void RegisterCover(Vector3 p) => CoverPoints.Add(p);

	/// <summary>Pick a spawn mouth far from the player and from the previously used one.</summary>
	public Vector3 PickSpawn(Vector3 playerPos, Vector3 last, Rng r)
	{
		if (SpawnMouths.Count == 0) return new Vector3(L.MaxX, L.TrackY, 0f);
		Vector3 best = SpawnMouths[0];
		float bestScore = -1f;
		foreach (Vector3 m in SpawnMouths)
		{
			float s = m.DistanceTo(playerPos) + (m.DistanceTo(last) < 4f ? -30f : 0f) + r.Val * 6f;
			if (s > bestScore) { bestScore = s; best = m; }
		}
		return best;
	}

	/// <summary>
	/// A spot up on the raised walkway - about a third of the horde comes over the rail
	/// instead of out of the tunnels. Never lands closer than 12 m to the player; if the
	/// halls are that tight it falls back to a tunnel mouth.
	/// </summary>
	public Vector3 PickPlatformSpawn(Vector3 playerPos, Rng r)
	{
		for (int i = 0; i < 24; i++)
		{
			float z = r.Chance(0.5f) ? -(L.TrackHalf + 5.2f) : (L.TrackHalf + 5.2f);
			var p = new Vector3(r.Float(L.MinX + 3f, L.MaxX - 3f), L.PlatY, z);
			if (p.DistanceSquaredTo(playerPos) > 144f) return p;
		}
		return PickSpawn(playerPos, playerPos, r);
	}
}

