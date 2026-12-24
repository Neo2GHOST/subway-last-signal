using System;
using System.Collections.Generic;
using Godot;

/// <summary>Registry of procedural surface patterns (definitions live in Patterns.A/B.cs).</summary>
public static partial class Patterns
{
	private static readonly Dictionary<string, Pxr.PatternDef> Defs = new();
	private static bool _init;

	public static Pxr.PatternDef Get(string key)
	{
		Init();
		if (Defs.TryGetValue(key, out Pxr.PatternDef d)) return d;
		GD.PushWarning($"[SubWay] unknown surface pattern '{key}', using concrete");
		return Defs["concrete"];
	}

	public static bool Has(string key) { Init(); return Defs.ContainsKey(key); }
	public static IEnumerable<string> Keys { get { Init(); return Defs.Keys; } }

	private static void Init()
	{
		if (_init) return;
		_init = true;
		RegisterA();
		RegisterB();
		RegisterC();
	}

	internal static void Add(string key, Pxr.PatternDef def) => Defs[key] = def;

	// helpers shared by pattern definitions
	internal static readonly Color Wet = new(0.09f, 0.10f, 0.11f);
	internal static readonly Color Grime = new(0.14f, 0.14f, 0.13f);
	internal static readonly Color Dust = new(0.62f, 0.58f, 0.5f);

	/// <summary>Grid helper: 1 at grout/edge, 0 in cell centre, tiling with n cells.</summary>
	internal static float CellEdge(float u, float v, int n, float bevel)
	{
		float tu = (u * n) % 1f, tv = (v * n) % 1f;
		float e = Mathf.Min(Mathf.Min(tu, 1f - tu), Mathf.Min(tv, 1f - tv));
		return U.Smoothstep(0f, bevel, e);
	}
}
