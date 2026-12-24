using System;
using System.Collections.Generic;
using Godot;

/// <summary>The arsenal. Index 0 is what the player wakes up holding.</summary>
public static class Specs
{
	public static readonly List<WeaponSpec> Weapons = new();
	private static readonly Dictionary<string, WeaponSpec> ById = new();

	public static WeaponSpec Get(string id) => ById.TryGetValue(id, out WeaponSpec s) ? s : Weapons[0];

	private static WeaponSpec Add(WeaponSpec w)
	{
		Weapons.Add(w);
		ById[w.Id] = w;
		return w;
	}

	static Specs()
	{
		Add(new WeaponSpec
		{
			Id = "m1911", Name = "CHECKMATE 9", Tier = 0, Price = 0, Rpm = 400f, Auto = false,
			Mag = 12, Reserve = 84, MaxReserve = 168, ReloadSec = 1.25f, Damage = 21f,
			Range = 70f, FalloffAt = 26f, FalloffMin = 0.55f, SpreadDeg = 0.55f,
			RecoilKick = 1.15f, RecoilYaw = 0.3f, Shake = 0.16f, FireSound = "pistol_fire",
			Model = "pistol",
			BodySize = new Vector3(0.055f, 0.085f, 0.23f), BarrelSize = new Vector3(0.028f, 0.028f, 0.06f)
		});

		Add(new WeaponSpec
		{
			Id = "scorpion", Name = "SUBWAY SMG", Tier = 1, Price = 700, Rpm = 760f,
			Mag = 32, Reserve = 160, MaxReserve = 384, ReloadSec = 1.6f, Damage = 12f,
			Range = 55f, FalloffAt = 20f, FalloffMin = 0.4f, SpreadDeg = 1.5f, MoveSpreadMul = 2.4f,
			RecoilKick = 0.42f, RecoilYaw = 0.42f, Shake = 0.09f, FireSound = "smg_fire",
			SoundPitch = 1.08f, Model = "smg",
			BodySize = new Vector3(0.06f, 0.09f, 0.3f), BarrelSize = new Vector3(0.026f, 0.026f, 0.16f)
		});

		Add(new WeaponSpec
		{
			Id = "boompump", Name = "PLATFORM 12G", Tier = 1, Price = 950, Rpm = 78f, Auto = false,
			Mag = 6, Reserve = 42, MaxReserve = 96, ReloadSec = 2.4f, ShellByShell = true,
			Pellets = 9, Damage = 13f, Range = 26f, FalloffAt = 9f, FalloffMin = 0.28f,
			SpreadDeg = 3.4f, MoveSpreadMul = 1.5f, AdsSpreadMul = 0.8f,
			RecoilKick = 3.1f, RecoilYaw = 0.7f, RecoilRecover = 8f, Shake = 0.42f,
			Knockback = 2.4f, FireSound = "shotgun_fire", SoundPitch = 0.92f, SoundDb = 2f,
			Tracer = new Color(1f, 0.7f, 0.3f), Muzzle = new Color(1f, 0.66f, 0.28f), Model = "shotgun",
			BodySize = new Vector3(0.065f, 0.1f, 0.34f), BarrelSize = new Vector3(0.042f, 0.042f, 0.3f)
		});

		Add(new WeaponSpec
		{
			Id = "vector", Name = "QUARTER-TRICKLE", Tier = 2, Price = 1600, Rpm = 1150f,
			Mag = 44, Reserve = 220, MaxReserve = 528, ReloadSec = 1.75f, Damage = 11f,
			Range = 52f, FalloffAt = 18f, FalloffMin = 0.36f, SpreadDeg = 1.9f, MoveSpreadMul = 2.2f,
			RecoilKick = 0.34f, RecoilYaw = 0.5f, Shake = 0.075f, FireSound = "smg_fire",
			SoundPitch = 1.22f, Model = "smg", Steel = new Color(0.3f, 0.28f, 0.24f),
			BodySize = new Vector3(0.075f, 0.1f, 0.33f), BarrelSize = new Vector3(0.026f, 0.026f, 0.15f)
		});

		Add(new WeaponSpec
		{
			Id = "service", Name = "LINEWINDER DMR", Tier = 2, Price = 1900, Rpm = 340f, Auto = false,
			Mag = 16, Reserve = 96, MaxReserve = 208, ReloadSec = 2f, Damage = 48f, HeadMul = 2.8f,
			Range = 120f, FalloffAt = 46f, FalloffMin = 0.7f, SpreadDeg = 0.28f, MoveSpreadMul = 5f,
			AdsSpreadMul = 0.22f, RecoilKick = 2.4f, RecoilYaw = 0.35f, RecoilRecover = 8.5f,
			Shake = 0.28f, Pierce = 1f, FireSound = "rifle_fire", SoundPitch = 0.95f, SoundDb = 1.5f,
			Tracer = new Color(0.7f, 0.9f, 1f), Muzzle = new Color(0.75f, 0.88f, 1f), Model = "rifle",
			BodySize = new Vector3(0.06f, 0.095f, 0.46f), BarrelSize = new Vector3(0.024f, 0.024f, 0.34f)
		});

		Add(new WeaponSpec
		{
			Id = "lmg", Name = "TUNNEL RIPPER", Tier = 3, Price = 3200, Rpm = 690f,
			Mag = 100, Reserve = 300, MaxReserve = 700, ReloadSec = 3.6f, Damage = 15f,
			Range = 68f, FalloffAt = 26f, FalloffMin = 0.42f, SpreadDeg = 2.3f, MoveSpreadMul = 3f,
			AdsSpreadMul = 0.4f, RecoilKick = 0.55f, RecoilYaw = 0.6f, RecoilRecover = 6f,
			Shake = 0.11f, FireSound = "rifle_fire", SoundPitch = 0.78f, SoundDb = 2f, Model = "lmg",
			Steel = new Color(0.24f, 0.22f, 0.2f), Grip = new Color(0.18f, 0.16f, 0.13f),
			BodySize = new Vector3(0.085f, 0.12f, 0.52f), BarrelSize = new Vector3(0.036f, 0.036f, 0.4f)
		});

		Add(new WeaponSpec
		{
			Id = "sparky", Name = "THIRD RAIL", Tier = 3, Price = 3800, Rpm = 520f,
			Mag = 60, Reserve = 180, MaxReserve = 360, ReloadSec = 2.6f, Damage = 19f,
			Range = 34f, FalloffAt = 12f, FalloffMin = 0.5f, SpreadDeg = 5f, MoveSpreadMul = 1.2f,
			AdsSpreadMul = 0.9f, RecoilKick = 0.2f, RecoilYaw = 0.9f, Shake = 0.1f,
			Knockback = 0.3f, Pierce = 3f, FireSound = "gate_buzz", SoundPitch = 1.35f,
			Tracer = new Color(0.45f, 0.85f, 1f), Muzzle = new Color(0.5f, 0.85f, 1f), Model = "tesla",
			Steel = new Color(0.35f, 0.36f, 0.4f), Grip = new Color(0.2f, 0.18f, 0.12f),
			BodySize = new Vector3(0.09f, 0.13f, 0.36f), BarrelSize = new Vector3(0.05f, 0.05f, 0.16f)
		});
	}
}
