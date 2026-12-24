using System;
using Godot;

/// <summary>
/// Minimal software canvas with analytic anti-aliasing: paints every 2D sprite in the game
/// (decals, particles, icons, posters) straight into an Image. No external assets.
/// </summary>
public sealed partial class Canv
{
	public readonly int W;
	public readonly int H;
	internal readonly float[] _c;

	public Canv(int w, int h)
	{
		W = Math.Max(1, w);
		H = Math.Max(1, h);
		_c = new float[W * H * 4];
	}

	public static Canv Sq(int size) => new Canv(size, size);

	public void Clear(Color c)
	{
		for (int i = 0; i < W * H; i++)
		{
			int o = i * 4;
			_c[o] = c.R; _c[o + 1] = c.G; _c[o + 2] = c.B; _c[o + 3] = c.A;
		}
	}

	public void Clear() => Clear(new Color(0, 0, 0, 0));

	public Color Get(int x, int y)
	{
		if (x < 0 || y < 0 || x >= W || y >= H) return new Color(0, 0, 0, 0);
		int i = (y * W + x) * 4;
		return new Color(_c[i], _c[i + 1], _c[i + 2], _c[i + 3]);
	}

	public void Set(int x, int y, Color c)
	{
		if (x < 0 || y < 0 || x >= W || y >= H || c.A <= 0.0001f) return;
		int i = (y * W + x) * 4;
		float a = c.A + _c[i + 3] * (1f - c.A);
		_c[i] = (c.R * c.A + _c[i] * _c[i + 3] * (1f - c.A)) / a;
		_c[i + 1] = (c.G * c.A + _c[i + 1] * _c[i + 3] * (1f - c.A)) / a;
		_c[i + 2] = (c.B * c.A + _c[i + 2] * _c[i + 3] * (1f - c.A)) / a;
		_c[i + 3] = a;
	}

	public Canv Rect(float x, float y, float w, float h, Color c)
	{
		for (int py = (int)MathF.Floor(y); py < Math.Ceiling(y + h); py++)
		{
			for (int px = (int)MathF.Floor(x); px < Math.Ceiling(x + w); px++)
			{
				float a = Cov(px, x, x + w) * Cov(py, y, y + h);
				if (a <= 0.002f) continue;
				Set(px, py, new Color(c.R, c.G, c.B, c.A * a));
			}
		}
		return this;
	}

	private static float Cov(int p, float lo, float hi) =>
		U.Clamp(p + 1f - lo, 0f, 1f) * U.Clamp(hi - p, 0f, 1f);

	public Canv Circle(float cx, float cy, float r, Color c, float soft = 0f)
	{
		if (r <= 0f) return this;
		float inner = soft > 0f ? r * (1f - soft) : r - 0.6f;
		float band = MathF.Max(0.35f, r - inner);
		for (int py = (int)(cy - r - 1); py <= cy + r + 1; py++)
		{
			for (int px = (int)(cx - r - 1); px <= cx + r + 1; px++)
			{
				float dx = px + 0.5f - cx, dy = py + 0.5f - cy;
				float d = MathF.Sqrt(dx * dx + dy * dy);
				float a = U.Clamp(r - d, 0f, band) / band;
				if (a <= 0.002f) continue;
				Set(px, py, new Color(c.R, c.G, c.B, c.A * a));
			}
		}
		return this;
	}

	public Canv Ring(float cx, float cy, float r, float thickness, Color c)
	{
		for (int py = (int)(cy - r - thickness); py <= cy + r + thickness; py++)
		{
			for (int px = (int)(cx - r - thickness); px <= cx + r + thickness; px++)
			{
				float dx = px + 0.5f - cx, dy = py + 0.5f - cy;
				float d = MathF.Sqrt(dx * dx + dy * dy);
				float a = U.Clamp(thickness - MathF.Abs(d - r), 0f, 1f);
				if (a <= 0.002f) continue;
				Set(px, py, new Color(c.R, c.G, c.B, c.A * a));
			}
		}
		return this;
	}

	public Canv Line(float x0, float y0, float x1, float y1, float width, Color c)
	{
		float len = MathF.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
		int steps = Math.Max(2, (int)(len * 2f));
		for (int i = 0; i <= steps; i++)
		{
			float t = i / (float)steps;
			Circle(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, width * 0.5f, c, 0.3f);
		}
		return this;
	}

	/// <summary>Random-walk polyline (cracks, drips, graffiti strokes).</summary>
	public Canv Walk(float x, float y, float heading, float len, float step, float width, Color c,
		float wiggle = 0.6f, int seed = 0, float taper = 1f)
	{
		float px = x, py = y, h = heading;
		int n = Math.Max(1, (int)(len / step));
		for (int i = 0; i < n; i++)
		{
			float t = i / (float)n;
			h += U.Hash01(i, seed, 3) * wiggle - wiggle * 0.5f;
			float nx = px + MathF.Cos(h) * step, ny = py + MathF.Sin(h) * step;
			Line(px, py, nx, ny, width * U.LerpClamped(1f, taper, t), c);
			px = nx; py = ny;
		}
		return this;
	}
}
