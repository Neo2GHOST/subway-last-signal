using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Every 2D sprite in the game, painted procedurally and cached by key:
/// bullet holes, blood, sparks, smoke, icons, reticles, muzzle flash.
/// </summary>
public static partial class Spr
{
	private static readonly Dictionary<string, ImageTexture> Cache = new();
	private static readonly Rng R = new Rng(91723);

	public static ImageTexture Get(string key)
	{
		if (Cache.TryGetValue(key, out ImageTexture t)) return t;
		t = Build(key);
		Cache[key] = t;
		return t;
	}

	public static Texture2D Tex(string key) => Get(key);

	private static ImageTexture Build(string key) => key switch
	{
		"spark" => Spark(),
		"smoke" => Smoke(),
		"dust" => DustPuff(),
		"flare" => Flare(),
		"ring" => ShockRing(),
		"flash" => MuzzleFlash(),
		"blood_0" => Blood(0),
		"blood_1" => Blood(1),
		"blood_2" => Blood(2),
		"blood_splat" => BloodSplat(),
		"bullet_hole" => BulletHole(),
		"ricochet" => Ricochet(),
		"crack" => CrackDecal(),
		"handprint" => Handprint(),
		"shoe" => ShoePrint(),
		"oil" => OilStain(),
		"puddle" => Puddle(),
		"crystal" => CrystalDecal(),
		_ => Ui.Build(key) ?? Ui.Dot()
	};

	// ------------------------------------------------------------- particles

	public static ImageTexture Spark()
	{
		var c = Canv.Sq(32);
		c.Clear();
		c.Circle(16, 16, 15, new Color(1f, 0.85f, 0.5f, 0.35f), 1f);
		c.Circle(16, 16, 6, new Color(1f, 0.97f, 0.85f, 1f), 0.65f);
		for (int i = 0; i < 6; i++)
		{
			float a = i / 6f * U.Tau + 0.3f;
			c.Line(16, 16, 16 + MathF.Cos(a) * 15f, 16 + MathF.Sin(a) * 15f, 1.6f, new Color(1f, 0.9f, 0.6f, 0.55f));
		}
		return c.Tex();
	}

	public static ImageTexture Smoke()
	{
		var c = Canv.Sq(64);
		c.Clear();
		var rnd = new Rng(5);
		for (int i = 0; i < 16; i++)
		{
			float a = rnd.Angle();
			float r = rnd.Val * 0.34f * 26f;
			c.Circle(32 + MathF.Cos(a) * r, 32 + MathF.Sin(a) * r,
				11f + rnd.Val * 11f, new Color(1f, 1f, 1f, 0.14f + rnd.Val * 0.16f), 1f);
		}
		return c.Radial(1.5f, 0.15f).Grain(11, 0.3f, 10).BlurAlpha(1, 0.6f).Tex();
	}

	public static ImageTexture DustPuff()
	{
		var c = Canv.Sq(48);
		c.Clear();
		var rnd = new Rng(19);
		for (int i = 0; i < 22; i++)
		{
			var p = U.DiscRand(19f, 0.6f) + new Vector3(24, 24, 0);
			c.Circle(p.X, p.Y, 3f + rnd.Val * 6f, new Color(1f, 1f, 1f, 0.1f + rnd.Val * 0.16f), 1f);
		}
		return c.Radial(1.7f, 0.05f).Grain(3, 0.42f, 14).Tex();
	}

	public static ImageTexture Flare()
	{
		var c = Canv.Sq(64);
		c.Clear();
		c.Circle(32, 32, 31, new Color(1f, 0.62f, 0.18f, 0.16f), 1f);
		c.Circle(32, 32, 17, new Color(1f, 0.78f, 0.35f, 0.4f), 1f);
		c.Circle(32, 32, 7, new Color(1f, 0.95f, 0.85f, 1f), 0.7f);
		return c.Radial(1.9f, 0.02f).Tex();
	}

	public static ImageTexture ShockRing()
	{
		var c = Canv.Sq(64);
		c.Clear();
		c.Ring(32, 32, 27, 5.5f, new Color(1f, 1f, 1f, 0.85f));
		return c.BlurAlpha(1, 0.55f).Tex();
	}

	public static ImageTexture MuzzleFlash()
	{
		var c = Canv.Sq(96);
		c.Clear();
		c.Circle(48, 48, 20, new Color(1f, 0.86f, 0.5f, 0.75f), 0.85f);
		for (int i = 0; i < 7; i++)
		{
			float a = i / 7f * U.Tau + 0.2f;
			float len = 26f + R.Val * 22f;
			c.Line(48, 48, 48 + MathF.Cos(a) * len, 48 + MathF.Sin(a) * len, 5f + R.Val * 6f,
				new Color(1f, 0.72f + R.Val * 0.25f, 0.3f, 0.55f));
		}
		c.Circle(48, 48, 9, new Color(1f, 1f, 0.92f, 1f), 0.5f);
		return c.Radial(1.2f, 0.12f).Tex();
	}
}
