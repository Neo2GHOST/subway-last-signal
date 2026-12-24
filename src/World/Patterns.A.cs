using System;
using Godot;

/// <summary>Concrete and tiled architecture surfaces.</summary>
public static partial class Patterns
{
	internal static void RegisterA()
	{
		Add("concrete", new Pxr.PatternDef
		{
			Size = 256,
			Nrm = 1.3f,
			Height = (u, v, s) =>
			{
				double h = 0.52 + 0.15 * U.FbmTile(u, v, 5, 6, 0.55f, s) + 0.09 * U.Patches(u, v, 7, s + 3);
				float cr = U.RidgedTile(u, v, 3, 3, s + 11);
				if (cr > 0.87f) h -= (cr - 0.87f) * 2.6f;
				return h;
			},
			Shade = (Pxr p, float u, float v, ref float r, ref float g, ref float b, ref float ro) =>
			{
				float h = p.Sample(u, v);
				float grime = U.Saturate(U.FbmTile(u, v, 4, 3, 0.6f, 91) * 0.85f + 0.18f - 0.42f * v);
				Pxr.Mix(new Color(0.400f, 0.392f, 0.372f), Grime, grime, ref r, ref g, ref b);
				float spec = U.Saturate((h - 0.53f) * 3.4f);
				r = U.LerpClamped(r, 0.55f, spec * 0.30f);
				g = U.LerpClamped(g, 0.54f, spec * 0.30f);
				b = U.LerpClamped(b, 0.51f, spec * 0.30f);
				ro = 0.86f - 0.24f * grime + 0.05f * spec;
			}
		});

		Add("concrete_floor", new Pxr.PatternDef
		{
			Size = 256,
			Nrm = 1.5f,
			Height = (u, v, s) =>
			{
				float edge = CellEdge(u, v, 1, 0.022f);
				double h = 0.40f + 0.5f * edge + 0.10 * U.FbmTile(u, v, 5, 10, 0.5f, s);
				h += 0.05 * U.TileNoise(u, v, 64, s + 2);
				float cr = U.RidgedTile(u, v, 4, 2, s + 9);
				if (cr > 0.9f) h -= (cr - 0.9f) * 2.2f;
				return h;
			},
			Shade = (Pxr p, float u, float v, ref float r, ref float g, ref float b, ref float ro) =>
			{
				float h = p.Sample(u, v);
				float wear = U.Saturate(0.55f - 0.45f * U.FbmTile(u, v, 3, 2, 0.7f, 13)) * 0.8f;
				Pxr.Mix(new Color(0.36f, 0.355f, 0.34f), new Color(0.23f, 0.228f, 0.225f), wear, ref r, ref g, ref b);
				float agg = U.Saturate(U.TileNoise(u, v, 128, 4) - 0.35f) * 1.4f * h;
				r = U.LerpClamped(r, 0.60f, agg * 0.28f);
				g = U.LerpClamped(g, 0.58f, agg * 0.28f);
				b = U.LerpClamped(b, 0.55f, agg * 0.28f);
				float joint = 1f - U.Smoothstep(0.4f, 0.9f, h);
				ro = 0.72f + 0.2f * joint - 0.15f * wear;
			}
		});

		Add("tiles", new Pxr.PatternDef
		{
			Size = 256,
			Nrm = 2.6f,
			Height = (u, v, s) =>
			{
				const int nx = 4, ny = 6;
				int row = (int)(v * ny);
				float off = (row % 2) * 0.5f / nx;
				float tu = (u * nx + off) % 1f, tv = (v * ny) % 1f;
				float e = Mathf.Min(Mathf.Min(tu, 1f - tu), Mathf.Min(tv, 1f - tv));
				float h = 0.30f + 0.62f * U.Smoothstep(0f, 0.10f, e);
				h -= 0.22f * U.Saturate((U.Patches(u, v, 11, s + 5) - 0.87f) * 7f);
				h += 0.015f * U.TileNoise(u, v, 48, s);
				return h;
			},
			Shade = (Pxr p, float u, float v, ref float r, ref float g, ref float b, ref float ro) =>
			{
				float h = p.Sample(u, v);
				int row = (int)(v * 6);
				float jitter = U.Hash01((int)(u * 4) + (row % 2) * 37, row, 21);
				var glaze = new Color(0.55f, 0.60f, 0.59f).Lerp(new Color(0.47f, 0.51f, 0.46f), jitter);
				float t = U.Smoothstep(0.34f, 0.78f, h);
				Pxr.Mix(new Color(0.24f, 0.23f, 0.215f), glaze, t, ref r, ref g, ref b);
				float dirt = U.Saturate(0.72f - v * 1.05f + 0.32f * U.FbmTile(u, v, 3, 2, 0.6f, 5));
				r = U.LerpClamped(r, 0.15f, dirt * 0.6f);
				g = U.LerpClamped(g, 0.16f, dirt * 0.6f);
				b = U.LerpClamped(b, 0.14f, dirt * 0.6f);
				ro = U.LerpClamped(0.92f, 0.14f, t) + dirt * 0.22f;
			}
		});
	}
}

