using System;
using Godot;

/// <summary>Spr: layered paper poster with abstract typography, torn bottom edge.</summary>
public static partial class Spr
{
	public static ImageTexture Poster(int seed, Color accent)
	{
		const int Ww = 128, Hh = 180;
		var c = new Canv(Ww, Hh);
		var r = new Rng(seed);
		c.Clear();
		c.Rect(0, 0, Ww, Hh, new Color(0.70f, 0.67f, 0.60f));

		// key art block
		c.Rect(10, 12, 108, 74, new Color(accent.R * 0.85f, accent.G * 0.85f, accent.B * 0.85f, 0.95f));
		c.Circle(64 + r.Signed() * 20, 48 + r.Signed() * 12, 20 + r.Val * 10, new Color(0.92f, 0.88f, 0.80f, 0.95f), 0.2f);
		for (int i = 0; i < 5; i++)
			c.Line(16 + i * 22, 12, 42 + i * 22, 86, 3f, new Color(0.10f, 0.10f, 0.12f, 0.45f));
		c.Ring(64 + r.Signed() * 16, 48 + r.Signed() * 10, 12 + r.Val * 8, 2f, new Color(0.1f, 0.1f, 0.1f, 0.6f));

		// headline bars + body copy
		int rows = 3 + r.Int(2);
		for (int i = 0; i < rows; i++)
			c.Rect(12, 92 + i * 6, 40 + r.Val * 60, 3.4f, new Color(0.10f, 0.10f, 0.11f, 0.85f));
		for (int row = 0; row < 11; row++)
			c.Rect(12, 112 + row * 5, 26 + r.Val * 76, 2.2f, new Color(0.12f, 0.12f, 0.12f, 0.5f + r.Val * 0.3f));

		// second sheet pasted partly over the first
		if (r.Chance(0.45f))
		{
			var c2 = new Canv(70, 96);
			c2.Clear();
			c2.Rect(0, 0, 70, 96, new Color(0.78f, 0.72f, 0.55f, 0.95f));
			for (int i = 0; i < 9; i++)
				c2.Rect(6, 8 + i * 9, 20 + r.Val * 40, 3f, new Color(0.15f, 0.12f, 0.10f, 0.6f));
			c2.TextCentered("WARNING", 35, 4, 2.2f, new Color(0.6f, 0.12f, 0.08f, 0.95f));
			c2.Grain(seed + 5, 0.3f, 10);
			for (int y = 0; y < 96; y++)
				for (int x = 0; x < 70; x++)
				{
					int tx = 44 + x, ty = 54 + y;
					if (tx >= Ww || ty >= Hh) continue;
					var col = c2.Get(x, y);
					if (col.A > 0.02f) c.Set(tx, ty, col);
				}
		}

		// torn bottom edge
		for (int x = 0; x < Ww; x++)
		{
			int top = Hh - (int)(14f + U.Fbm2(x * 0.07f, 1.5f, 3, seed + 2) * 13f);
			for (int y = Math.Max(0, top); y < Hh; y++) c.Set(x, y, new Color(0, 0, 0, 0));
		}
		for (int i = 0; i < 18; i++)
			c.Circle(r.Float(Ww), r.Float(Hh), r.Float(0.6f, 2.6f), new Color(0.13f, 0.09f, 0.06f, r.Float(0.4f)), 0.9f);
		c.Grain(seed + 1, 0.32f, 12);
		return c.Tex();
	}
}
