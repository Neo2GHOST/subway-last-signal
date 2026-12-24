using System;
using Godot;

/// <summary>
/// Geometry helpers: everything in the station is a box or cylinder built at load time,
/// each with a matching collision shape. Keeps the level code short and readable.
/// </summary>
public static class Geo
{
	public const uint LayerWorld = 1;
	public const uint LayerPlayer = 2;
	public const uint LayerEnemy = 4;
	public const uint LayerHitbox = 8;
	public const uint LayerInteract = 16;
	public const uint LayerDebris = 32;
	public const uint LayerFx = 64;

	public static MeshInstance3D Mesh(Node parent, Vector3 pos, Mesh mesh, Material mat, string name = null)
	{
		var m = new MeshInstance3D { Name = name ?? "Mesh", Mesh = mesh, MaterialOverride = mat };
		m.Position = pos;
		parent.AddChild(m);
		return m;
	}

	/// <summary>
	/// Basis for a +Z facing quad whose normal is `normal`, rolled `roll` radians about it.
	/// Every blood splat, bullet hole and scorch mark is placed with this.
	/// </summary>
	public static Basis Orient(Vector3 normal, float roll)
	{
		Vector3 n = normal.LengthSquared() < 1e-8f ? Vector3.Up : normal.Normalized();
		Vector3 help = Mathf.Abs(n.Y) > 0.92f ? Vector3.Right : Vector3.Up;
		Vector3 x = help.Cross(n).Normalized();
		Vector3 y = n.Cross(x).Normalized();
		if (roll != 0f)
		{
			float c = MathF.Cos(roll), s = MathF.Sin(roll);
			Vector3 xr = x * c + y * s;
			y = y * c - x * s;
			x = xr;
		}
		// columns are the local axes expressed in world space, supplied row-major
		return new Basis(x.X, y.X, n.X, x.Y, y.Y, n.Y, x.Z, y.Z, n.Z);
	}

	/// <summary>Axis-aligned box visual (no collision).</summary>
	public static MeshInstance3D Box(Node parent, Vector3 center, Vector3 size, Material mat, string name = "Box") =>
		Mesh(parent, center, new BoxMesh { Size = size }, mat, name);

	/// <summary>Box rotated around Y (yaw in radians).</summary>
	public static MeshInstance3D BoxYaw(Node parent, Vector3 center, Vector3 size, Material mat, float yaw, string name = "Box")
	{
		var m = new MeshInstance3D
		{
			Name = name,
			Mesh = new BoxMesh { Size = size },
			MaterialOverride = mat,
			Transform = new Transform3D(Basis.FromEuler(new Vector3(0f, yaw, 0f)), center)
		};
		parent.AddChild(m);
		return m;
	}

	/// <summary>Static body + box collision + box visual: how walls, floors and crates are made.</summary>
	public static StaticBody3D StaticBox(Node parent, Vector3 center, Vector3 size, Material mat,
		uint collisionLayer = LayerWorld, uint collisionMask = uint.MaxValue, string name = "Wall", bool visual = true)
	{
		var body = new StaticBody3D
		{
			Name = name,
			CollisionLayer = collisionLayer,
			CollisionMask = collisionMask
		};
		body.Position = center;
		parent.AddChild(body);
		if (visual) Box(body, Vector3.Zero, size, mat);
		body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
		return body;
	}

	public static StaticBody3D Floor(Node parent, Vector3 center, Vector3 size, Material mat, string name = "Floor") =>
		StaticBox(parent, center, size, mat, LayerWorld, uint.MaxValue, name);

	public static StaticBody3D Body(Node parent, Vector3 center, string name = "Body", uint layer = LayerWorld)
	{
		var b = new StaticBody3D { Name = name, CollisionLayer = layer, CollisionMask = uint.MaxValue };
		b.Position = center;
		parent.AddChild(b);
		return b;
	}

	public static CollisionShape3D BoxCollider(Node parent, Vector3 size, Vector3? offset = null)
	{
		var cs = new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = offset ?? Vector3.Zero };
		parent.AddChild(cs);
		return cs;
	}

	public static CollisionShape3D CapsuleCollider(Node parent, float radius, float height, Vector3? offset = null)
	{
		var cs = new CollisionShape3D
		{
			Shape = new CapsuleShape3D { Radius = radius, Height = height },
			Position = offset ?? Vector3.Zero
		};
		parent.AddChild(cs);
		return cs;
	}

	/// <summary>Thin quad for decals, posters, screens and glass.</summary>
	public static MeshInstance3D Quad(Node parent, Vector3 center, Vector2 size, Material mat,
		string facing = "+y", string name = "Quad")
	{
		var m = new MeshInstance3D { Name = name, Mesh = new PlaneMesh { Size = size }, MaterialOverride = mat };
		m.Transform = new Transform3D(Facing(facing), center);
		parent.AddChild(m);
		return m;
	}

	/// <summary>Quad orientation: +y floor, -y ceiling, +x/-x/+z/-z walls.</summary>
	public static Basis Facing(string dir) => dir switch
	{
		"-y" => Basis.FromEuler(new Vector3(180f * U.Deg2Rad, 0f, 0f)),
		"+x" => Basis.FromEuler(new Vector3(0f, 90f * U.Deg2Rad, 0f)),
		"-x" => Basis.FromEuler(new Vector3(0f, -90f * U.Deg2Rad, 0f)),
		"+z" => Basis.FromEuler(new Vector3(0f, 180f * U.Deg2Rad, 0f)),
		"-z" => Basis.FromEuler(new Vector3(0f, 0f, 0f)),
		_ => Basis.Identity
	};

	public static MeshInstance3D Cylinder(Node parent, Vector3 center, float height, float radius, Material mat,
		string name = "Cylinder", int radial = 10)
	{
		var c = new CylinderMesh { Height = height, TopRadius = radius, BottomRadius = radius, RadialSegments = radial, Rings = 1 };
		return Mesh(parent, center, c, mat, name);
	}

	public static StaticBody3D PillarAt(Node parent, Vector3 basePos, float size, Material mat, string name = "Column")
	{
		var b = StaticBox(parent, basePos + Vector3.Up * 2.8f, new Vector3(size, 5.6f, size), mat, LayerWorld, uint.MaxValue, name);
		return b;
	}

	public static Area3D AreaBox(Node parent, Vector3 center, Vector3 size, uint layer, uint mask, string name = "Area")
	{
		var a = new Area3D { Name = name, CollisionLayer = layer, CollisionMask = mask };
		a.Position = center;
		a.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
		parent.AddChild(a);
		return a;
	}

	/// <summary>Repeat a prop along a line (benches, lockers, lights...).</summary>
	public static void EachX(Node parent, float from, float to, float step, Action<Node, float> build)
	{
		for (float x = from; x <= to + 0.001f; x += step) build(parent, x);
	}
}
