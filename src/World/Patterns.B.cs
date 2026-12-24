using System;
using Godot;

/// <summary>Stone, platform edge, ceiling panels and tunnel rock.</summary>
public static partial class Patterns
{
	internal static void RegisterB()
	{
		Add("granite", new Pxr.PatternDef
		{
			Size = 256,
			Nrm = 1.1f,
			Height = (u, v, s) => 0.5f + 0.42f * CellEdge(u, v, 2, 0.04f) + 0.04f * U.TileNoise(u, v, 64, s),
			Shade = (Pxr p, float u, float v, ref float r, ref float g, ref float b, ref float ro) =>
			{
				float h = p.Sample(u, v);
				float grain = U.TileNoise(u, v, 96, 3) * 0.5f + 0.5f;
				float flake = U.TileNoise(u, v, 34, 8) * 0.5f + 0.5f;
				Pxr.Mix(new Color(0.29f, 0.29f, 0.30f), new Color(0.51f, 0.50f, 0.49f), grain, ref r, ref g, ref b);
				float f = U.Saturate(flake - 0.72f) * 1.7f;
				r = U.LerpClamped(r, 0.74f, f);
				g = U.LerpClamped(g, 0.73f, f);
				b = U.LerpClamped(b, 0.72f, f);
				ro = 0.22f + 0.4f * (1f - U.Smoothstep(0.45f, 0.9f, h));
			}
		});

		Add("platform_edge", new Pxr.PatternDef
		{
			Size = 256,
			Nrm = 2.4f,
			Height = (u, v, s) =>
			{
				// lower band = worn yellow paint, upper = tactile blister studs
				float band = U.Smoothstep(0.55f, 0.62f, v);
				float bump = v < 0.55f
					? U.Smoothstep(0.58f, 0.92f, U.TileNoise(u, v, 12, s + 3) * 0.5f + 0.5f)
					: 0f;
				return 0.34f + 0.10f * band + 0.42f * bump + 0.05f * U.TileNoise(u, v, 60, s);
			},
			Shade = (Pxr p, float u, float v, ref float r, ref float g, ref float b, ref float ro) =>
			{
				float h = p.Sample(u, v);
				if (v > 0.55f)
				{
					float wear = U.Saturate(U.FbmTile(u, v, 4, 5, 0.6f, 21) * 1.2f - 0.5f);
					Pxr.Mix(new Color(0.76f, 0.60f, 0.10f), new Color(0.32f, 0.29f, 0.21f), wear, ref r, ref g, ref b);
					ro = 0.52f + 0.3f * wear;
				}
				else
				{
					Pxr.Mix(new Color(0.15f, 0.15f, 0.15f), new Color(0.32f, 0.32f, 0.31f), U.Saturate(h), ref r, ref g, ref b);
					ro = 0.55f + 0.28f * (1f - h);
				}
			}
		});

		Add("ceiling", new Pxr.PatternDef
		{
			Size = 256,
			Nrm = 1.8f,
			Height = (u, v, s) =>
			{
				float cell = CellEdge(u, v, 4, 0.035f);
				float perf = 1f - U.Smoothstep(0.06f, 0.16f, U.TileNoise(u, v, 32, s) * 0.5f + 0.5f);
				double h = 0.55f + 0.3f * cell - 0.25f * perf * cell + 0.08 * U.FbmTile(u, v, 4, 2, 0.55f, s + 6);
				return h;
			},
			Shade = (Pxr p, float u, float v, ref float r, ref float g, ref float b, ref float ro) =>
			{
				float h = p.Sample(u, v);
				float stain = U.Saturate(U.FbmTile(u, v, 4, 2, 0.62f, 77) * 1.35f - 0.63f) * 1.4f;
				Pxr.Mix(new Color(0.42f, 0.42f, 0.40f), new Color(0.17f, 0.135f, 0.10f), U.Saturate(stain), ref r, ref g, ref b);
				float dark = U.Saturate(0.9f - h) * 0.5f;
				r = U.LerpClamped(r, 0.10f, dark);
				g = U.LerpClamped(g, 0.10f, dark);
				b = U.LerpClamped(b, 0.10f, dark);
				ro = 0.87f;
			}
		});

		Add("rock", new Pxr.PatternDef
		{
			Size = 256,
			Nrm = 3.2f,
			Height = (u, v, s) =>
			{
				double h = 0.5 + 0.34 * U.FbmTile(u, v, 6, 4, 0.58f, s);
				h -= 1.8 * U.Saturate(U.RidgedTile(u, v, 3, 2, s + 4) - 0.62f);
				return h;
			},
			Shade = (Pxr p, float u, float v, ref float r, ref float g, ref float b, ref float ro) =>
			{
				float h = p.Sample(u, v);
				Pxr.Mix(new Color(0.175f, 0.162f, 0.152f), new Color(0.40f, 0.372f, 0.345f), U.Saturate(h * 1.3f - 0.12f), ref r, ref g, ref b);
				float wet = U.Saturate(U.FbmTile(u, v, 3, 2, 0.7f, 71) - 0.56f) * 1.7f;
				r = U.LerpClamped(r, 0.095f, wet);
				g = U.LerpClamped(g, 0.10f, wet);
				b = U.LerpClamped(b, 0.105f, wet);
				ro = 0.95f - 0.6f * wet;
			}
		});
	}
}

