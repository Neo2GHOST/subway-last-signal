using System;
using Godot;

/// <summary>
/// A weapon as pure data: fire rate, spread cone, recoil curve, ammo and the proportions
/// of its procedural model. The whole arsenal lives in `Specs`.
/// </summary>
public sealed class WeaponSpec
{
	public string Id = "";
	public string Name = "";
	public int Tier;
	public int Price;

	public float Rpm = 300f;
	public bool Auto = true;
	public int Mag = 24;
	public int Reserve = 120;
	public int MaxReserve = 240;
	public float ReloadSec = 1.5f;
	public bool ShellByShell;
	public int Pellets = 1;
	public float Damage = 14f;
	public float HeadMul = 2.2f;
	public float Range = 60f;
	public float FalloffAt = 22f;
	public float FalloffMin = 0.45f;
	public float SpreadDeg = 0.7f;
	public float MoveSpreadMul = 3.2f;
	public float AdsSpreadMul = 0.35f;
	public float RecoilKick = 0.9f;
	public float RecoilYaw = 0.25f;
	public float RecoilRecover = 7f;
	public float Shake = 0.18f;
	public float Pierce;
	public float Knockback = 1f;
	public string FireSound = "pistol_fire";
	public float SoundPitch = 1f;
	public float SoundDb;
	public Color Tracer = new(1f, 0.85f, 0.45f);
	public Color Muzzle = new(1f, 0.78f, 0.35f);
	public string Model = "pistol";
	public Vector3 BodySize = new(0.06f, 0.09f, 0.24f);
	public Vector3 BarrelSize = new(0.03f, 0.03f, 0.18f);
	public Color Steel = new(0.22f, 0.23f, 0.25f);
	public Color Grip = new(0.14f, 0.12f, 0.11f);

	public float Interval => 60f / MathF.Max(1f, Rpm);

	/// <summary>Damage after distance falloff.</summary>
	public float DamageAt(float dist)
	{
		if (dist <= FalloffAt) return Damage;
		float t = U.Saturate((dist - FalloffAt) / MathF.Max(1f, Range - FalloffAt));
		return Damage * U.Lerp(1f, FalloffMin, t);
	}
}
