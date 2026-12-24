using System;
using System.Collections.Generic;
using Godot;

/// <summary>Canv: filters, image export and pixel-font text.</summary>
public sealed partial class Canv
{
	/// <summary>Multiply alpha by a radial falloff (soft round particle).</summary>
	public Canv Radial(float power = 1.4f, float inner = 0.08f)
	{
		float cx = W * 0.5f, cy = H * 0.5f, R = MathF.Sqrt(cx * cx + cy * cy);
		for (int y = 0; y < H; y++)
		{
			for (int x = 0; x < W; x++)
			{
				int i = (y * W + x) * 4;
				float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
				float d = MathF.Sqrt(dx * dx + dy * dy) / R;
				float f = U.Saturate(1f - MathF.Pow(U.Saturate((d - inner) / MathF.Max(0.001f, 1f - inner)), power));
				_c[i + 3] *= f;
			}
		}
		return this;
	}

	/// <summary>Seamless film grain multiplied into alpha (dust, paper, rough edges).</summary>
	public Canv Grain(int seed, float amount = 0.35f, int cells = 16)
	{
		for (int y = 0; y < H; y++)
		{
			for (int x = 0; x < W; x++)
			{
				int i = (y * W + x) * 4;
				float n = U.FbmTile((float)x / W, (float)y / H, 4, Math.Max(1, cells), 0.6f, seed);
				_c[i + 3] *= U.Saturate(1f - amount + amount * U.Saturate(n * 0.5f + 0.5f) * 1.7f);
			}
		}
		return this;
	}

	/// <summary>Wrap-around box blur of the alpha channel only.</summary>
	public Canv BlurAlpha(int radius = 1, float amount = 1f)
	{
		if (radius < 1) return this;
		var src = (float[])_c.Clone();
		for (int y = 0; y < H; y++)
		{
			for (int x = 0; x < W; x++)
			{
				float sum = 0f; int n = 0;
				for (int oy = -radius; oy <= radius; oy++)
				{
					int yy = (y + oy + H) % H;
					for (int ox = -radius; ox <= radius; ox++)
					{
						int xx = (x + ox + W) % W;
						sum += src[(yy * W + xx) * 4 + 3];
						n++;
					}
				}
				int i = (y * W + x) * 4;
				_c[i + 3] = src[i + 3] * (1f - amount) + sum / n * amount;
			}
		}
		return this;
	}

	public Canv Tint(Color by, float mix = 0.35f)
	{
		for (int i = 0; i < W * H; i++)
		{
			int o = i * 4;
			_c[o] = U.LerpClamped(_c[o], _c[o] * by.R, mix);
			_c[o + 1] = U.LerpClamped(_c[o + 1], _c[o + 1] * by.G, mix);
			_c[o + 2] = U.LerpClamped(_c[o + 2], _c[o + 2] * by.B, mix);
		}
		return this;
	}

	public Canv ScaleAlpha(float s)
	{
		for (int i = 0; i < W * H; i++) _c[i * 4 + 3] = U.Saturate(_c[i * 4 + 3] * s);
		return this;
	}

	public Image Img()
	{
		var img = Image.CreateEmpty(W, H, true, Image.Format.Rgba8);
		for (int y = 0; y < H; y++)
		{
			for (int x = 0; x < W; x++)
			{
				int i = (y * W + x) * 4;
				img.SetPixel(x, y, new Color(U.Saturate(_c[i]), U.Saturate(_c[i + 1]), U.Saturate(_c[i + 2]), U.Saturate(_c[i + 3])));
			}
		}
		return img;
	}

	public ImageTexture Tex() => ImageTexture.CreateFromImage(Img());

	/// <summary>Draw the 3x5 pixel font. Returns pen x after the string.</summary>
	public float Text(string s, float x, float y, float px, Color c, float tracking = 1f)
	{
		if (string.IsNullOrEmpty(s)) return x;
		float pen = x;
		foreach (char chRaw in s)
		{
			char ch = char.ToUpperInvariant(chRaw);
			if (!Font3x5.TryGet(ch, out string g))
			{
				pen += 4f * px * tracking;
				continue;
			}
			for (int row = 0; row < 5; row++)
			{
				for (int col = 0; col < 3; col++)
				{
					if (g[row * 3 + col] != '1') continue;
					Rect(pen + col * px, y + row * px, px + 0.65f, px + 0.65f, c);
				}
			}
			pen += 4f * px * tracking;
		}
		return pen;
	}

	public float TextWidth(string s, float px, float tracking = 1f) =>
		string.IsNullOrEmpty(s) ? 0f : s.Length * 4f * px * tracking - px * tracking;

	public float TextCentered(string s, float cx, float y, float px, Color c, float tracking = 1f) =>
		Text(s, cx - TextWidth(s, px, tracking) * 0.5f, y, px, c, tracking);
}

/// <summary>Compact 3x5 pixel font: 15 glyphs chars of 0/1 (5 rows x 3 columns).</summary>
public static class Font3x5
{
	private static readonly Dictionary<char, string> G = Build();

	public static bool TryGet(char c, out string glyph) => G.TryGetValue(c, out glyph);

	private static void Add(Dictionary<char, string> d, char c, string rows) => d[c] = rows;

	private static Dictionary<char, string> Build()
	{
		var d = new Dictionary<char, string>();
		Add(d, '0', "111101101101111"); Add(d, '1', "010110010010111"); Add(d, '2', "111001111100111");
		Add(d, '3', "111001111001111"); Add(d, '4', "101101111001001"); Add(d, '5', "111100111001111");
		Add(d, '6', "111100111101111"); Add(d, '7', "111001001010010"); Add(d, '8', "111101111101111");
		Add(d, '9', "111101111001111"); Add(d, 'A', "111101111101101"); Add(d, 'B', "110101110101110");
		Add(d, 'C', "111100100100111"); Add(d, 'D', "110101101101110"); Add(d, 'E', "111100111100111");
		Add(d, 'F', "111100111100100"); Add(d, 'G', "111100101101111"); Add(d, 'H', "101101111101101");
		Add(d, 'I', "111010010010111"); Add(d, 'J', "001001001101111"); Add(d, 'K', "101101110101101");
		Add(d, 'L', "100100100100111"); Add(d, 'M', "101111111101101"); Add(d, 'N', "110101101101101");
		Add(d, 'O', "111101101101111"); Add(d, 'P', "111101111100100"); Add(d, 'Q', "111101101111011");
		Add(d, 'R', "111101111110101"); Add(d, 'S', "111100111001111"); Add(d, 'T', "111010010010010");
		Add(d, 'U', "101101101101111"); Add(d, 'V', "101101101101010"); Add(d, 'W', "101101111111101");
		Add(d, 'X', "101101010101101"); Add(d, 'Y', "101101010010010"); Add(d, 'Z', "111001010100111");
		Add(d, ' ', "000000000000000"); Add(d, '-', "000000111000000"); Add(d, '.', "000000000000010");
		Add(d, ':', "000010000010000"); Add(d, '!', "010010010000010"); Add(d, '?', "111001010000010");
		Add(d, '/', "001001010100100"); Add(d, '\'', "010010000000000"); Add(d, '+', "000010111010000");
		Add(d, '>', "100010001010100"); Add(d, '<', "001010100010001"); Add(d, '#', "101111101111101");
		Add(d, '=', "000111000111000"); Add(d, '_', "000000000000111"); Add(d, ',', "000000000010010");
		Add(d, '*', "101010111010101"); Add(d, '%', "101001010100101"); Add(d, '(', "001010010010001");
		Add(d, ')', "100010010010100");
		return d;
	}
}

