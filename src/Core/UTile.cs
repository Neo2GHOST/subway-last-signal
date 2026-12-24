using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Tile-wrapping noise: the lattice is taken modulo the cycle count, so patterns built
/// from these functions repeat seamlessly on a UV quad - essential for procedural textures.
/// </summary>
public static partial class U
{
	private static int Mod(int a, int m)
	{
		if (m <= 0) return a;
		int r = a % m;
		return r < 0 ? r + m : r;
	}

	/// <summary>Value noise over a wrapping lattice; u,v are normalised cycles (0..1).</summary>
	public static float TileNoise(float u, float v, int cycles, int seed = 0)
	{
		if (cycles < 1) cycles = 1;
		float x = u * cycles, y = v * cycles;
		int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
		float xf = x - xi, yf = y - yi;
		float s = xf * xf * (3f - 2f * xf);
		float t = yf * yf * (3f - 2f * yf);
		int p = cycles;
		return Mathf.Lerp(
			Mathf.Lerp(Hash1(Mod(xi, p), Mod(yi, p), seed), Hash1(Mod(xi + 1, p), Mod(yi, p), seed), s),
			Mathf.Lerp(Hash1(Mod(xi, p), Mod(yi + 1, p), seed), Hash1(Mod(xi + 1, p), Mod(yi + 1, p), seed), s),
			t);
	}

	/// <summary>Fractal value noise that tiles with period 1 in u and v.</summary>
	public static float FbmTile(float u, float v, int octaves = 4, int baseCycles = 4, float gain = 0.5f, int seed = 0)
	{
		float sum = 0f, amp = 1f, norm = 0f;
		for (int i = 0; i < octaves; i++)
		{
			int cycles = Math.Max(1, baseCycles << i);
			sum += TileNoise(u, v, cycles, seed + i * 613) * amp;
			norm += amp;
			amp *= gain;
		}
		return norm > 0f ? sum / norm : 0f;
	}

	public static float RidgedTile(float u, float v, int octaves = 4, int baseCycles = 4, int seed = 0)
	{
		float sum = 0f, amp = 1f, norm = 0f;
		for (int i = 0; i < octaves; i++)
		{
			int cycles = Math.Max(1, baseCycles << i);
			float n = 1f - Math.Abs(TileNoise(u, v, cycles, seed + i * 613));
			sum += n * n * amp;
			norm += amp;
			amp *= 0.5f;
		}
		return norm > 0f ? sum / norm : 0f;
	}

	/// <summary>Seamless cellular/patchy mask, 0..1, good for grime blobs.</summary>
	public static float Patches(float u, float v, int cells, int seed = 0)
	{
		float best = 9f, second = 9f;
		int cx = (int)MathF.Floor(u * cells), cy = (int)MathF.Floor(v * cells);
		for (int oy = -1; oy <= 1; oy++)
		{
			for (int ox = -1; ox <= 1; ox++)
			{
				int gx = Mod(cx + ox, cells), gy = Mod(cy + oy, cells);
				float px = (gx + Hash01(gx, gy, seed)) / cells;
				float py = (gy + Hash01(gx, gy, seed + 7) ) / cells;
				float dx = u - px, dy = v - py;
				if (dx > 0.5f) dx -= 1f; if (dx < -0.5f) dx += 1f;
				if (dy > 0.5f) dy -= 1f; if (dy < -0.5f) dy += 1f;
				float d = MathF.Sqrt(dx * dx + dy * dy);
				if (d < best) { second = best; best = d; }
				else if (d < second) second = d;
			}
		}
		return Saturate((second - best) * cells * 1.6f);
	}
}
