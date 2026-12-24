using System;
using Godot;

/// <summary>Metal, trackbed and marking surfaces.</summary>
public static partial class Patterns
{
	internal static void RegisterC()
	{
		Add("metal", new Pxr.PatternDef
		{
			Size = 256,
			Nrm = 1.6f,
			Height = (u, v, s) =>
			{
				// diamond plate: rotated lozenges
				float du = (u + v) * 8f % 1f, dv = (u - v + 2f) * 8f % 1f;
				float d = 1f - (MathF.Abs(du - 0.5f) + MathF.Abs(dv - 0.5f)) * 2f;
				return 0.42f + 0.34f * U.Saturate(d * 3f) + 0.12f * U.TileNoise(u, v, 40, s);
			},
			Shade = (Pxr p, float u, float v, ref float r, ref float g, ref float b, ref float ro) =>
			{
				float h = p.Sample(u, v);
				float rust = U.Saturate(U.FbmTile(u, v, 4, 3, 0.6f, 33) * 1.15f + 0.18f * (1f - v) - 0.62f);
				Pxr.Mix(new Color(0.43f, 0.45f, 0.47f), new Color(0.62f, 0.64f, 0.66f), U.Saturate((h - 0.4f) * 2.2f), ref r, ref g, ref b);
				Pxr.Mix(new Color(r, g, b), new Color(0.34f, 0.16f, 0.08f), rust, ref r, ref g, ref b);
				ro = U.LerpClamped(0.18f, 0.80f, rust) + (1f - h) * 0.1f;
			}
		});

		Add("grate", new Pxr.PatternDef
		{
			Size = 128,
			Nrm = 3.0f,
			Height = (u, v, s) =>
			{
				const int n = 4;
				float tu = (u * n) % 1f, tv = (v * n) % 1f;
				bool hole = tu > 0.18f && tu < 0.82f && tv > 0.18f && tv < 0.82f;
				return hole ? 0.06f : 0.88f;
			},
			Shade = (Pxr p, float u, float v, ref float r, ref float g, ref float b, ref float ro) =>
			{
				float h = p.Sample(u, v);
				if (h < 0.4f) { r = g = b = 0.030f; ro = 0.92f; return; }
				float wear = U.FbmTile(u, v, 3, 4, 0.5f, 17) * 0.28f;
				r = 0.29f + wear; g = 0.30f + wear; b = 0.32f + wear;
				ro = 0.40f + wear;
			}
		});

		Add("rail_metal", new Pxr.PatternDef
		{
			Size = 128,
			Nrm = 1.0f,
			Height = (u, v, s) => 0.6f + 0.2f * U.TileNoise(u, v, 20, s) - 0.3f * U.Saturate(U.FbmTile(u, v, 3, 6, 0.6f, s + 2) - 0.6f),
			Shade = (Pxr p, float u, float v, ref float r, ref float g, ref float b, ref float ro) =>
			{
				float h = p.Sample(u, v);
				// polished head, rusty foot: bright where the wheels ride
				float pol = U.Saturate(0.75f - v * 2.1f);
				Pxr.Mix(new Color(0.30f, 0.20f, 0.14f), new Color(0.72f, 0.74f, 0.76f), pol, ref r, ref g, ref b);
				ro = U.LerpClamped(0.75f, 0.12f, pol);
			}
		});

		Add("ballast", new Pxr.PatternDef
		{
			Size = 256,
			Nrm = 3.4f,
			Height = (u, v, s) =>
			{
				// coarse crushed stone: jittered cells with sharp tops
				float best = 0f;
				for (int i = 0; i < 3; i++)
				{
					int n = 10 << i;
					float n1 = U.TileNoise(u + i * 0.31f, v + i * 0.17f, n, s + i * 17) * 0.5f + 0.5f;
					best = Mathf.Max(best, n1 * (1f - i * 0.22f));
				}
				return 0.18f + 0.72f * U.Smoothstep(0.35f, 0.85f, best);
			},
			Shade = (Pxr p, float u, float v, ref float r, ref float g, ref float b, ref float ro) =>
			{
				float h = p.Sample(u, v);
				float tone = U.TileNoise(u, v, 48, 9) * 0.5f + 0.5f;
				Pxr.Mix(new Color(0.13f, 0.125f, 0.12f), new Color(0.40f, 0.38f, 0.35f), U.Saturate(h + tone * 0.3f - 0.1f), ref r, ref g, ref b);
				ro = 0.9f - 0.15f * h;
			}
		});

		Add("rubber", new Pxr.PatternDef
		{
			Size = 128,
			Nrm = 1.2f,
			Height = (u, v, s) => 0.5f + 0.3f * U.TileNoise(u, v, 40, s) + 0.2f * U.Smoothstep(0.4f, 0.6f, U.TileNoise(u, v, 8, s + 3)),
			Shade = (Pxr p, float u, float v, ref float r, ref float g, ref float b, ref float ro) =>
			{
				float h = p.Sample(u, v);
				float t = 0.055f + 0.06f * h;
				r = t; g = t * 1.02f; b = t * 1.05f;
				ro = 0.88f - 0.1f * h;
			}
		});

		Add("warning", new Pxr.PatternDef
		{
			Size = 128,
			Nrm = 0.5f,
			Height = (u, v, s) => 0.5 + 0.06 * U.TileNoise(u, v, 24, s),
			Shade = (Pxr p, float u, float v, ref float r, ref float g, ref float b, ref float ro) =>
			{
				float stripe = ((u + v) * 4f) % 1f;
				bool yellow = stripe < 0.5f;
				float wear = U.Saturate(U.FbmTile(u, v, 4, 4, 0.6f, 61) * 1.2f - 0.5f);
				if (yellow) Pxr.Mix(new Color(0.78f, 0.62f, 0.10f), new Color(0.30f, 0.28f, 0.24f), wear, ref r, ref g, ref b);
				else Pxr.Mix(new Color(0.10f, 0.10f, 0.10f), new Color(0.24f, 0.23f, 0.22f), wear, ref r, ref g, ref b);
				ro = 0.6f + 0.25f * wear;
			}
		});

		Add("poster", new Pxr.PatternDef
		{
			Size = 256,
			Nrm = 0.9f,
			Height = (u, v, s) =>
			{
				// layered paper with torn top edges
				float layerA = 0.55f + 0.3f * (u > 0.12f ? 1f : 0f) * (v > 0.25f ? 1f : 0f);
				float tear = U.Smoothstep(0.55f + 0.2f * U.TileNoise(u, 0f, 12, s), 0.62f + 0.2f * U.TileNoise(u, 0f, 12, s + 5), v);
				return 0.35f + 0.5f * layerA * tear + 0.03f * U.TileNoise(u, v, 40, s);
			},
			Shade = (Pxr p, float u, float v, ref float r, ref float g, ref float b, ref float ro) =>
			{
				float h = p.Sample(u, v);
				int sheet = (int)(u * 3f + v * 2f);
				float hue = U.Hash01(sheet, sheet * 7 + 3, 13);
				var paper = new Color(0.62f, 0.58f, 0.50f).Lerp(new Color(0.30f, 0.42f, 0.52f), hue);
				float age = U.Saturate(U.FbmTile(u, v, 4, 3, 0.6f, 5) * 1.1f - 0.35f);
				Pxr.Mix(paper, new Color(0.20f, 0.18f, 0.15f), age * 0.8f, ref r, ref g, ref b);
				// faded ink blocks: abstract typography
				float inkRow = (v * 22f) % 1f;
				float inkCol = U.Hash01((int)(u * 16f), (int)(v * 22f), 4);
				if (inkRow < 0.55f && inkCol > 0.42f && h > 0.5f)
				{
					r *= 0.28f; g *= 0.27f; b *= 0.26f;
				}
				ro = 0.72f + 0.2f * age;
			}
		});
	}
}

