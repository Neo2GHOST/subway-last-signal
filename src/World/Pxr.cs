using System;
using Godot;

/// <summary>
/// Procedural surface generator: one height field per surface, then albedo / roughness /
/// normal maps derived from it so concrete and tiles actually catch the light.
/// </summary>
public sealed class Pxr
{
	public readonly int Size;
	public readonly float[] H;
	public readonly int Seed;

	private Pxr(int size, float[] h, int seed) { Size = size; H = h; Seed = seed; }

	public delegate void ShadeFn(Pxr p, float u, float v, ref float r, ref float g, ref float b, ref float rough);

	/// <summary>Bake a height function (u,v in 0..1, must tile) into a height field.</summary>
	public static Pxr Gen(int size, Func<float, float, int, double> heightFn, int seed = 0)
	{
		var h = new float[size * size];
		for (int y = 0; y < size; y++)
		{
			float v = (y + 0.5f) / size;
			for (int x = 0; x < size; x++)
			{
				float u = (x + 0.5f) / size;
				h[y * size + x] = (float)U.Clamp((float)heightFn(u, v, seed), 0f, 1f);
			}
		}
		return new Pxr(size, h, seed);
	}

	public float At(int x, int y) => H[Wrap(y) * Size + Wrap(x)];

	private int Wrap(int v)
	{
		int m = v % Size;
		return m < 0 ? m + Size : m;
	}

	/// <summary>Bilinear height sample in 0..1 uv, wrapping.</summary>
	public float Sample(float u, float v)
	{
		float x = u * Size - 0.5f, y = v * Size - 0.5f;
		int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
		float fx = x - x0, fy = y - y0;
		return Mathf.Lerp(
			Mathf.Lerp(At(x0, y0), At(x0 + 1, y0), fx),
			Mathf.Lerp(At(x0, y0 + 1), At(x0 + 1, y0 + 1), fx), fy);
	}

	public void Paint(ShadeFn fn, out Image albedo, out Image rough)
	{
		albedo = Image.CreateEmpty(Size, Size, true, Image.Format.Rgba8);
		rough = Image.CreateEmpty(Size, Size, false, Image.Format.Rgba8);
		for (int y = 0; y < Size; y++)
		{
			float v = (y + 0.5f) / Size;
			for (int x = 0; x < Size; x++)
			{
				float u = (x + 0.5f) / Size;
				float r = 0.5f, g = 0.5f, b = 0.5f, ro = 0.8f;
				fn(this, u, v, ref r, ref g, ref b, ref ro);
				albedo.SetPixel(x, y, new Color(U.Saturate(r), U.Saturate(g), U.Saturate(b), 1f));
				float rr = U.Clamp(ro, 0f, 1f);
				rough.SetPixel(x, y, new Color(rr, rr, rr, 1f));
			}
		}
	}

	/// <summary>Normal map from the height field (wrapping sobel).</summary>
	public Image Normal(float strength = 1.4f)
	{
		var img = Image.CreateEmpty(Size, Size, true, Image.Format.Rgba8);
		float s = strength * Size / 32f;
		for (int y = 0; y < Size; y++)
		{
			for (int x = 0; x < Size; x++)
			{
				float hl = At(x - 1, y), hr = At(x + 1, y);
				float hd = At(x, y - 1), hu = At(x, y + 1);
				var n = new Vector3((hl - hr) * s, (hd - hu) * s, 1f).Normalized();
				img.SetPixel(x, y, new Color(n.X * 0.5f + 0.5f, n.Y * 0.5f + 0.5f, n.Z * 0.5f + 0.5f, 1f));
			}
		}
		return img;
	}

	public static void Mix(Color a, Color b, float t, ref float r, ref float g, ref float b2)
	{
		r = U.LerpClamped(a.R, b.R, t);
		g = U.LerpClamped(a.G, b.G, t);
		b2 = U.LerpClamped(a.B, b.B, t);
	}

	/// <summary>A named surface: height function, shading and normal strength.</summary>
	public sealed class PatternDef
	{
		public int Size = 256;
		public Func<float, float, int, double> Height;
		public ShadeFn Shade;
		public float Nrm = 1.5f;

		public Image[] Build()
		{
			Pxr p = Gen(Size, Height, 1337);
			p.Paint(Shade, out Image alb, out Image rgh);
			return new[] { alb, rgh, p.Normal(Nrm) };
		}
	}
}

