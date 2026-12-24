using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Math, RNG, noise and dev-tooling helpers shared by every system.
/// All randomness flows through Rng so a run stays reproducible from --seed.
/// </summary>
public static partial class U
{
	public const float Tau = MathF.PI * 2f;
	public const float Deg2Rad = MathF.PI / 180f;
	public const float Rad2Deg = 180f / MathF.PI;

	public static readonly Rng Rand = new Rng(20261012);

	public static float Clamp(float v, float lo, float hi) => v < lo ? lo : (v > hi ? hi : v);
	public static double ClampD(double v, double lo, double hi) => v < lo ? lo : (v > hi ? hi : v);
	public static int ClampI(int v, int lo, int hi) => v < lo ? lo : (v > hi ? hi : v);
	public static float Saturate(float v) => Clamp(v, 0f, 1f);
	public static float Lerp(float a, float b, float t) => a + (b - a) * t;
	public static float LerpClamped(float a, float b, float t) => a + (b - a) * Clamp(t, 0f, 1f);
	public static float InvLerp(float a, float b, float v) => MathF.Abs(b - a) < 1e-6f ? 0f : (v - a) / (b - a);
	public static Vector3 LerpV(Vector3 a, Vector3 b, float t) => a + (b - a) * t;

	/// <summary>Frame-rate independent exponential approach; lambda is speed per second.</summary>
	public static float Damp(float a, float b, float lambda, float dt) =>
		Mathf.Lerp(a, b, 1f - MathF.Exp(-lambda * dt));

	public static Vector3 DampV(Vector3 a, Vector3 b, float lambda, float dt)
	{
		float k = 1f - MathF.Exp(-lambda * dt);
		return a + (b - a) * k;
	}

	public static Vector3 DampV(Vector3 a, Vector3 b, float lambda, float dt, float maxDelta)
	{
		Vector3 want = (b - a) * (1f - MathF.Exp(-lambda * dt));
		return want.LengthSquared() > maxDelta * maxDelta ? a + want.Normalized() * maxDelta : a + want;
	}

	public static float Smoothstep(float e0, float e1, float x)
	{
		float t = Clamp((x - e0) / MathF.Max(1e-6f, e1 - e0), 0f, 1f);
		return t * t * (3f - 2f * t);
	}

	public static float Smootherstep(float e0, float e1, float x)
	{
		float t = Clamp((x - e0) / MathF.Max(1e-6f, e1 - e0), 0f, 1f);
		return t * t * t * (t * (t * 6f - 15f) + 10f);
	}

	public static float EaseIn(float t, float p = 2f) => MathF.Pow(Clamp(t, 0f, 1f), p);
	public static float EaseOut(float t, float p = 2f) => 1f - MathF.Pow(1f - Clamp(t, 0f, 1f), p);
	public static float EaseInOut(float t) => t < 0.5f ? 2f * t * t : 1f - MathF.Pow(-2f * t + 2f, 2f) / 2f;

	public static float AngleDiff(float a, float b)
	{
		float d = (b - a) % U.Tau;
		if (d > MathF.PI) d -= U.Tau;
		if (d < -MathF.PI) d += U.Tau;
		return d;
	}

	public static float AngleMoveToward(float a, float target, float maxDelta)
	{
		float d = AngleDiff(a, target);
		return MathF.Abs(d) <= maxDelta ? target : a + MathF.Sign(d) * maxDelta;
	}

	public static float AngleDamp(float a, float target, float lambda, float dt) =>
		a + AngleDiff(a, target) * (1f - MathF.Exp(-lambda * dt));

	/// <summary>Yaw (Godot convention, -Z forward) of a horizontal direction.</summary>
	public static float YawOf(Vector3 dir) => MathF.Atan2(-dir.X, -dir.Z);

	public static Vector3 DirFromYaw(float yaw) => new Vector3(-MathF.Sin(yaw), 0f, -MathF.Cos(yaw));

	/// <summary>Random point on a horizontal disc, biased toward the rim.</summary>
	public static Vector3 DiscRand(float radius, float rimBias = 0.5f)
	{
		float a = Rand.Angle();
		float r = radius * MathF.Pow(Rand.Val, 1f / (1f + rimBias));
		return new Vector3(MathF.Cos(a) * r, 0f, MathF.Sin(a) * r);
	}

	public static float DbToLinear(float db) => MathF.Pow(10f, db / 20f);

	public static string Coin(int cents) =>
		cents.ToString("#,##0", System.Globalization.CultureInfo.InvariantCulture);

	public static string Clock(long ms)
	{
		long s = ms / 1000;
		return $"{s / 60:00}:{s % 60:00}";
	}
}

/// <summary>Procedural noise used by textures, level dressing and audio.</summary>
public static partial class U
{
	public static float Hash1(int x, int y, int seed)
	{
		unchecked
		{
			uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)seed * 2147483647u;
			h = (h ^ (h >> 13)) * 1274126177u;
			h ^= h >> 16;
			return (h & 0xFFFFFF) / (float)(0xFFFFFF + 1) * 2f - 1f;
		}
	}

	public static float Hash01(int x, int y, int seed)
	{
		unchecked
		{
			uint h = (uint)x * 2654435761u ^ (uint)y * 2246822519u ^ (uint)seed * 3266489917u;
			h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
			return (h & 0xFFFFFF) / (float)(0xFFFFFF + 1);
		}
	}

	/// <summary>Smooth value noise, roughly [-1,1].</summary>
	public static float ValueNoise(float x, float y, int seed = 0)
	{
		int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
		float xf = x - xi, yf = y - yi;
		float u = xf * xf * (3f - 2f * xf);
		float v = yf * yf * (3f - 2f * yf);
		return Mathf.Lerp(
			Mathf.Lerp(Hash1(xi, yi, seed), Hash1(xi + 1, yi, seed), u),
			Mathf.Lerp(Hash1(xi, yi + 1, seed), Hash1(xi + 1, yi + 1, seed), u), v);
	}

	/// <summary>Fractal value noise, normalized to [-1,1].</summary>
	public static float Fbm2(float x, float y, int octaves = 4, float lacunarity = 2.03f, float gain = 0.5f, int seed = 0)
	{
		float sum = 0f, amp = 1f, norm = 0f, fx = x, fy = y;
		for (int i = 0; i < octaves; i++)
		{
			sum += ValueNoise(fx, fy, seed + i * 977) * amp;
			norm += amp;
			amp *= gain;
			fx *= lacunarity;
			fy *= lacunarity;
		}
		return norm > 0f ? sum / norm : 0f;
	}

	/// <summary>Perlin-style gradient noise in roughly [-1,1].</summary>
	public static float Perlin2(float x, float y, int seed = 0)
	{
		int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
		float xf = x - xi, yf = y - yi;
		return Mathf.Lerp(
			Mathf.Lerp(Grad(xi, yi, xf, yf, seed), Grad(xi + 1, yi, xf - 1f, yf, seed), Fade(xf)),
			Mathf.Lerp(Grad(xi, yi + 1, xf, yf - 1f, seed), Grad(xi + 1, yi + 1, xf - 1f, yf - 1f, seed), Fade(xf)),
			Fade(yf)) * 1.35f;
	}

	private static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);

	private static float Grad(int gx, int gy, float dx, float dy, int seed)
	{
		float a = Hash1(gx, gy, seed) * MathF.PI;
		return MathF.Cos(a) * dx + MathF.Sin(a) * dy;
	}

	/// <summary>Ridged noise: dark sharp lines (cracks, cables, puddle rims). 0..1.</summary>
	public static float Ridged(float x, float y, int octaves = 4, int seed = 0)
	{
		float sum = 0f, amp = 1f, norm = 0f, fx = x, fy = y;
		for (int i = 0; i < octaves; i++)
		{
			float n = 1f - MathF.Abs(Perlin2(fx, fy, seed + i * 733));
			sum += n * n * amp;
			norm += amp;
			amp *= 0.5f;
			fx *= 2.07f;
			fy *= 2.07f;
		}
		return norm > 0f ? sum / norm : 0f;
	}
}

/// <summary>Small deterministic RNG wrapper. Everything game-logic random uses this.</summary>
public sealed class Rng
{
	private readonly Random _r;

	public Rng(int seed) => _r = new Random(seed);

	public double Double => _r.NextDouble();
	public float Val => (float)_r.NextDouble();
	public float Float(float max) => (float)_r.NextDouble() * max;
	public float Float(float min, float max) => min + (float)_r.NextDouble() * (max - min);
	public int Int(int maxExclusive) => _r.Next(Math.Max(1, maxExclusive));
	public int Int(int minInclusive, int maxInclusive) => _r.Next(minInclusive, maxInclusive + 1);
	public bool Chance(float p) => _r.NextDouble() < p;
	public bool Coin() => _r.Next(2) == 0;
	public float Angle() => (float)_r.NextDouble() * U.Tau;
	public float Signed() => (float)(_r.NextDouble() * 2.0 - 1.0);
	public float Range(float min, float max) => min + (float)_r.NextDouble() * (max - min);
	public T Pick<T>(IList<T> list) => list[_r.Next(list.Count)];
	public T PickEnum<T>() where T : struct, Enum
	{
		T[] v = Enum.GetValues<T>();
		return v[_r.Next(v.Length)];
	}

	/// <summary>Approx. normal distribution in about [-1,1].</summary>
	public float Gauss() => (float)(_r.NextDouble() + _r.NextDouble() + _r.NextDouble() - 1.5) * 0.6667f;

	public Vector3 OnDisc(float radius)
	{
		float a = Angle();
		float r = radius * MathF.Sqrt(Val);
		return new Vector3(MathF.Cos(a) * r, 0f, MathF.Sin(a) * r);
	}

	public Vector3 InsideBox(Vector3 half) =>
		new Vector3(Float(-half.X, half.X), Float(-half.Y, half.Y), Float(-half.Z, half.Z));
}

/// <summary>
/// Command line switches: --dev --autostart --shot 40 --fps --wave 3 --seed 7 --noaudio --god
/// --dev additionally enables hotkeys (F1 screenshot, F2 skip wave, F9 wireframe, F10 stats).
/// </summary>
public static class DevArgs
{
	private static bool _read;
	private static readonly HashSet<string> Flags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
	private static readonly Dictionary<string, string> Kv = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	public static bool Dev => Flag("dev");
	public static bool AutoStart => Flag("autostart") || Flag("shot");
	public static bool NoAudio => Flag("noaudio");
	public static bool Fps => Flag("fps") || Flag("printfps");
	public static bool God => Flag("god") || Flag("godmode");
	public static bool SafeSpawns => Flag("safe");
	public static bool Mute => Flag("mute");
	public static bool NoShop => Flag("nostop");
	public static bool AutoPlay => Flag("autoplay");
	/// <summary>--trace: prints the autoplay/wave decision heartbeat to stdout.</summary>
	public static bool Trace => Flag("trace");
	public static int ShotAt => Num("shot", 0);
	public static int StartWave => Math.Max(1, Num("wave", 1));
	public static int Seed => Num("seed", 0);
	public static float Speed => NumF("speed", 1f);

	public static void Reset() => _read = false;

	public static bool Flag(string name)
	{
		Read();
		return Flags.Contains(name);
	}

	public static string Str(string key, string fallback = "")
	{
		Read();
		return Kv.TryGetValue(key, out string v) ? v : fallback;
	}

	public static int Num(string key, int fallback)
	{
		Read();
		return Kv.TryGetValue(key, out string v) && int.TryParse(v, out int i) ? i : fallback;
	}

	public static float NumF(string key, float fallback)
	{
		Read();
		return Kv.TryGetValue(key, out string v) && float.TryParse(v,
			System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f) ? f : fallback;
	}

	private static void Read()
	{
		if (_read) return;
		_read = true;

		string nextKey = null;
		foreach (string raw in OS.GetCmdlineUserArgs())
		{
			string a = raw == null ? "" : raw.Trim();
			if (a.Length == 0) continue;

			if (a.StartsWith("--")) a = a.Substring(2);
			else if (a.StartsWith("-")) a = a.Substring(1);
			else if (nextKey != null && !a.StartsWith("-"))
			{
				Kv[nextKey] = a;
				nextKey = null;
				continue;
			}
			else continue;

			int eq = a.IndexOf('=');
			if (eq > 0)
			{
				Kv[a.Substring(0, eq)] = a.Substring(eq + 1);
				nextKey = null;
				continue;
			}
			Flags.Add(a);
			nextKey = a;
		}

		GD.Print($"[SubWay] dev={Dev} autostart={AutoStart} shot={ShotAt} fps={Fps} seed={Seed} wave={StartWave} audio={!NoAudio} speed={Speed}");
	}
}




