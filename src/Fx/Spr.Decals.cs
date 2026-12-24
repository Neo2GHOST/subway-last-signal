using System;
using Godot;

/// <summary>Spr: surface decals (blood, impact marks, stains, prints).</summary>
public static partial class Spr
{
	public static ImageTexture Blood(int variant)
	{
		var c = Canv.Sq(96);
		c.Clear();
		var rnd = new Rng(101 + variant * 7);
		Color dark = new Color(0.24f, 0.02f, 0.03f, 0.92f);
		float cx = 48 + rnd.Signed() * 6f, cy = 48 + rnd.Signed() * 6f;
		float baseR = 15f + rnd.Val * 9f;
		for (int i = 0; i < 11; i++)
		{
			float a = rnd.Angle();
			float d = rnd.Val * baseR * 1.05f;
			c.Circle(cx + MathF.Cos(a) * d, cy + MathF.Sin(a) * d,
				5f + rnd.Val * 7f, new Color(0.24f, 0.025f, 0.035f, 0.55f + rnd.Val * 0.35f), 0.9f);
		}
		int drips = 3 + variant % 3 * 2;
		for (int i = 0; i < drips; i++)
		{
			float a = rnd.Angle();
			float x = cx + MathF.Cos(a) * baseR * 0.8f;
			float y = cy + MathF.Sin(a) * baseR * 0.8f;
			c.Walk(x, y, U.Tau * 0.25f + rnd.Signed() * 0.5f, 10f + rnd.Val * 16f, 3f,
				1.4f + rnd.Val * 1.8f, dark, 0.5f, i + variant, 0.35f);
			c.Circle(x, y + rnd.Val * 18f, 1.4f + rnd.Val * 1.6f, dark, 0.7f);
		}
		return c.Grain(5 + variant, 0.22f, 12).BlurAlpha(1, 0.35f).Tex();
	}

	public static ImageTexture BloodSplat()
	{
		var c = Canv.Sq(128);
		c.Clear();
		var rnd = new Rng(777);
		float dir = rnd.Angle();
		for (int i = 0; i < 34; i++)
		{
			float spread = rnd.Signed() * 1.1f;
			float d = rnd.Val * rnd.Val * 58f;
			float a = dir + spread;
			float x = 64 + MathF.Cos(a) * d, y = 64 + MathF.Sin(a) * d;
			c.Circle(x, y, 1.2f + (1f - d / 60f) * 9f * (0.5f + rnd.Val * 0.5f),
				new Color(0.22f, 0.02f, 0.03f, 0.4f + rnd.Val * 0.5f), 0.85f);
		}
		c.Walk(64, 64, dir, 52f, 4f, 6f, new Color(0.22f, 0.02f, 0.03f, 0.6f), 0.7f, 4, 0.2f);
		return c.BlurAlpha(1, 0.25f).Grain(9, 0.2f, 14).Tex();
	}

	public static ImageTexture BulletHole()
	{
		var c = Canv.Sq(48);
		c.Clear();
		c.Circle(24, 24, 13, new Color(0.55f, 0.52f, 0.48f, 0.22f), 1f);
		c.Circle(24, 24, 8, new Color(0.10f, 0.095f, 0.09f, 0.75f), 0.9f);
		c.Circle(24, 24, 4.2f, new Color(0.02f, 0.02f, 0.02f, 0.95f), 0.6f);
		var rnd = new Rng(31);
		for (int i = 0; i < 9; i++)
			c.Walk(24, 24, rnd.Angle(), 5f + rnd.Val * 11f, 2.4f, 1.1f, new Color(0.04f, 0.04f, 0.04f, 0.5f), 0.9f, i, 0.3f);
		return c.Grain(2, 0.3f, 12).Tex();
	}

	public static ImageTexture Ricochet()
	{
		var c = Canv.Sq(48);
		c.Clear();
		var rnd = new Rng(53);
		float a0 = rnd.Angle();
		for (int i = 0; i < 5; i++)
			c.Walk(24, 24, a0 + rnd.Signed() * 0.8f, 9f + rnd.Val * 11f, 2.2f, 1.6f - i * 0.15f,
				new Color(0.06f, 0.06f, 0.06f, 0.55f), 0.7f, i, 0.25f);
		c.Circle(24, 24, 3f, new Color(0.05f, 0.05f, 0.05f, 0.7f), 0.8f);
		c.Circle(24, 24, 8f, new Color(0.6f, 0.56f, 0.5f, 0.14f), 1f);
		return c.Tex();
	}

	public static ImageTexture CrackDecal()
	{
		var c = Canv.Sq(96);
		c.Clear();
		var rnd = new Rng(151);
		for (int i = 0; i < 7; i++)
			c.Walk(48, 48, i / 7f * U.Tau + rnd.Signed() * 0.4f, 22f + rnd.Val * 20f, 3.4f, 2.4f,
				new Color(0.05f, 0.05f, 0.05f, 0.5f), 0.75f, i, 0.15f);
		c.Circle(48, 48, 9, new Color(0.08f, 0.08f, 0.08f, 0.45f), 1f);
		return c.Grain(4, 0.18f, 10).Tex();
	}

	public static ImageTexture Handprint()
	{
		var c = Canv.Sq(64);
		c.Clear();
		Color g = new Color(0.20f, 0.03f, 0.04f, 0.7f);
		c.Circle(32, 40, 11, g, 0.5f);
		float[] fx = { 20, 26, 33, 40 };
		float[] fl = { 15, 20, 19, 14 };
		for (int i = 0; i < 4; i++)
			c.Line(fx[i], 34, fx[i] + (i - 1.5f) * 1.6f, 34 - fl[i], 4.2f, g);
		c.Line(41, 34, 48, 40, 4.4f, g);
		c.BlurAlpha(1, 0.4f).Grain(6, 0.5f, 18).ScaleAlpha(0.8f);
		return c.Tex();
	}

	public static ImageTexture ShoePrint()
	{
		var c = Canv.Sq(48);
		c.Clear();
		Color g = new Color(0.06f, 0.06f, 0.06f, 0.42f);
		c.Circle(24, 14, 8.5f, g, 0.4f);
		c.Rect(17, 18, 14, 20, g);
		c.Circle(24, 38, 7f, g, 0.4f);
		for (int i = 0; i < 5; i++) c.Rect(17, 20 + i * 4, 14, 1.4f, new Color(0, 0, 0, 0.25f));
		return c.BlurAlpha(1, 0.5f).Grain(8, 0.55f, 16).Tex();
	}

	public static ImageTexture OilStain()
	{
		var c = Canv.Sq(96);
		c.Clear();
		var rnd = new Rng(401);
		for (int i = 0; i < 12; i++)
		{
			var p = U.DiscRand(30f, 0.8f) + new Vector3(48, 48, 0);
			c.Circle(p.X, p.Y, 10f + rnd.Val * 14f, new Color(0.05f, 0.05f, 0.06f, 0.28f), 1f);
		}
		return c.Grain(12, 0.35f, 8).BlurAlpha(2, 0.5f).Tex();
	}

	public static ImageTexture Puddle()
	{
		var c = Canv.Sq(96);
		c.Clear();
		var rnd = new Rng(404);
		for (int i = 0; i < 9; i++)
		{
			var p = U.DiscRand(26f, 1.1f) + new Vector3(48, 48, 0);
			c.Circle(p.X, p.Y, 14f + rnd.Val * 12f, new Color(0.06f, 0.09f, 0.11f, 0.32f), 1f);
		}
		return c.Grain(15, 0.18f, 6).BlurAlpha(2, 0.6f).Tex();
	}

	public static ImageTexture CrystalDecal()
	{
		var c = Canv.Sq(64);
		c.Clear();
		var rnd = new Rng(909);
		for (int i = 0; i < 9; i++)
		{
			float a = rnd.Angle();
			float d = rnd.Val * 22f;
			float x = 32 + MathF.Cos(a) * d, y = 32 + MathF.Sin(a) * d;
			float r = 3f + rnd.Val * 6f;
			for (int s = 0; s < 3; s++)
			{
				float aa = a + s / 3f * U.Tau;
				c.Line(x, y, x + MathF.Cos(aa) * r, y + MathF.Sin(aa) * r, 1.6f, new Color(0.45f, 0.95f, 0.85f, 0.6f));
			}
			c.Circle(x, y, r * 0.45f, new Color(0.5f, 1f, 0.9f, 0.5f), 1f);
		}
		return c.Radial(1.1f, 0.35f).Tex();
	}
}
