using System;
using Godot;

/// <summary>Spr: procedural signage and posters for the station walls.</summary>
public static partial class Spr
{
	/// <summary>
	/// Enamel station sign: panel, border, title + subtitle, wear, optional hazard stripes.
	/// aspect = width / height. variant: 0 sign, 1 hazard banner, 2 warning, 3 map board.
	/// </summary>
	public static ImageTexture Sign(string text, string sub, Color accent, float aspect, int seed, int variant = 0)
	{
		const int Hh = 128;
		var c = new Canv((int)(Hh * aspect), Hh);
		var r = new Rng(seed);
		c.Clear();
		Color panel = variant switch
		{
			1 => new Color(0.78f, 0.72f, 0.10f),
			2 => new Color(0.80f, 0.66f, 0.12f),
			3 => new Color(0.16f, 0.20f, 0.19f),
			_ => new Color(0.10f, 0.24f, 0.34f)
		};
		c.Rect(0, 0, c.W, c.H, panel);

		if (variant == 1 || variant == 2)
		{
			for (int i = -c.H; i < c.W + c.H; i += 26)
				c.Line(i, 0, i + c.H, c.H, 13f, new Color(0.10f, 0.10f, 0.10f, 0.92f));
			c.Rect(0, 0, c.W, c.H, new Color(panel.R, panel.G, panel.B, 0.42f));
		}

		for (int i = 0; i < (variant == 3 ? 3 : 5); i++)
		{
			float k = i;
			c.Rect(k, k, c.W - k * 2, 1, new Color(0.85f, 0.87f, 0.86f, 0.85f));
			c.Rect(k, c.H - 1 - k, c.W - k * 2, 1, new Color(0.85f, 0.87f, 0.86f, 0.85f));
			c.Rect(k, k, 1, c.H - k * 2, new Color(0.85f, 0.87f, 0.86f, 0.85f));
			c.Rect(c.W - 1 - k, k, 1, c.H - k * 2, new Color(0.85f, 0.87f, 0.86f, 0.85f));
		}

		if (variant == 3) NetworkMap(c, r);
		else
		{
			var ink = variant == 2 ? new Color(0.08f, 0.07f, 0.05f) : new Color(0.94f, 0.95f, 0.94f);
			float padX = 16f;
			if (!string.IsNullOrEmpty(text))
			{
				float px = Fit(c, text, c.W - padX * 2f, c.H * (string.IsNullOrEmpty(sub) ? 0.7f : 0.46f), 8f);
				if (!string.IsNullOrEmpty(sub))
				{
					c.TextCentered(text, c.W * 0.5f, c.H * 0.18f, px, ink);
					float px2 = Mathf.Max(1.4f, px * 0.44f);
					c.TextCentered(sub, c.W * 0.5f, c.H * 0.60f, px2, new Color(accent.R, accent.G, accent.B, 0.95f));
				}
				else c.TextCentered(text, c.W * 0.5f, (c.H - px * 5f) * 0.5f, px, ink);
			}
			else if (!string.IsNullOrEmpty(sub))
				c.TextCentered(sub, c.W * 0.5f, (c.H - 20f) * 0.5f, 4f, ink);
		}

		foreach (var pt in new[] { new Vector2(11, 11), new Vector2(c.W - 12, 11), new Vector2(11, c.H - 12), new Vector2(c.W - 12, c.H - 12) })
		{
			c.Circle(pt.X, pt.Y, 3.2f, new Color(0.35f, 0.36f, 0.36f, 0.9f), 0.4f);
			c.Line(pt.X - 2, pt.Y, pt.X + 2, pt.Y, 1f, new Color(0.1f, 0.1f, 0.1f, 0.8f));
		}

		Wear(c, r, seed);
		return c.Tex();
	}

	/// <summary>Biggest 3x5 pixel size that still fits the box.</summary>
	private static float Fit(Canv c, string s, float maxWidth, float maxH, float cap)
	{
		if (string.IsNullOrEmpty(s)) return cap;
		float byW = maxWidth / MathF.Max(1f, s.Length * 4f);
		return U.Clamp(Mathf.Min(byW, maxH / 5f), 1f, cap);
	}

	/// <summary>Common aging pass: chips, rust runs, scratches, grain.</summary>
	private static void Wear(Canv c, Rng r, int seed)
	{
		for (int i = 0; i < 26; i++)
			c.Circle(r.Float(c.W), r.Float(c.H), r.Float(0.8f, 3.4f), new Color(0.16f, 0.10f, 0.07f, r.Float(0.5f)), 0.9f);
		for (int i = 0; i < 9; i++)
		{
			float x = r.Float(c.W);
			c.Walk(x, 0, MathF.PI * 0.5f, r.Float(8f, c.H * 0.8f), 3f, r.Float(0.8f, 2.4f),
				new Color(0.10f, 0.10f, 0.10f, 0.30f), 0.35f, i + seed, 0.4f);
		}
		for (int i = 0; i < 14; i++)
		{
			float x = r.Float(c.W), y = r.Float(c.H), a = r.Angle();
			c.Line(x, y, x + MathF.Cos(a) * r.Float(5f, 26f), y + MathF.Sin(a) * r.Float(5f, 26f), 0.9f,
				new Color(0.9f, 0.9f, 0.9f, 0.10f));
		}
		c.Grain(seed + 3, 0.20f, 14);
	}

	/// <summary>Line map for the "network map" board variant.</summary>
	private static void NetworkMap(Canv c, Rng r)
	{
		float midY = c.H * 0.54f;
		c.Line(12, midY, c.W - 12, midY, 4f, new Color(0.9f, 0.85f, 0.35f, 0.85f));
		c.Line(12, midY - 18, c.W * 0.62f, midY - 18, 3f, new Color(0.4f, 0.55f, 0.85f, 0.6f));
		c.Line(c.W * 0.62f, midY - 18, c.W * 0.8f, midY, 3f, new Color(0.4f, 0.55f, 0.85f, 0.6f));
		int stations = Math.Max(3, (int)(c.W / 30f));
		float span = c.W - 36f;
		for (int i = 0; i < stations; i++)
		{
			float x = 18 + i * span / MathF.Max(1f, stations - 1);
			c.Circle(x, midY, 3.4f, new Color(0.92f, 0.92f, 0.90f, 0.9f), 0.3f);
			if (i % 2 == 0) c.Line(x, midY - 5, x, midY - 14, 1f, new Color(0.8f, 0.8f, 0.8f, 0.5f));
		}
		float here = 18 + stations * 0.5f * span / MathF.Max(1f, stations - 1);
		c.Ring(here, midY, 7f, 1.6f, new Color(0.95f, 0.4f, 0.3f, 0.95f));
		c.TextCentered("NETWORK MAP", c.W * 0.5f, 14, 2.4f, new Color(0.85f, 0.87f, 0.86f, 0.9f));
	}
}
