using System;
using Godot;

/// <summary>
/// One carried weapon: its spec plus live ammo state and the recoil/shake springs that
/// make firing feel like something is pushing back.
/// </summary>
public sealed class Weapon
{
	public WeaponSpec Spec;

	/// <summary>Rounds in the magazine right now.</summary>
	public int Magazine;
	/// <summary>Spare rounds in the pouches.</summary>
	public int Reserve;
	/// <summary>For pump/lever actions: time still locked before the next shot.</summary>
	public float Cocking;

	// recoil springs, in camera space
	public Vector2 Recoil;
	public Vector2 RecoilVel;
	/// <summary>Weapon-view model kick, in the same units the model uses.</summary>
	public float KickAmt;
	public float Squeeze;

	public Weapon(WeaponSpec spec)
	{
		Spec = spec;
		Magazine = spec.Mag;
		Reserve = spec.Reserve;
	}

	public int Total => Magazine + Reserve;
	public bool Empty => Magazine <= 0;
	public bool OutOfAmmo => Magazine <= 0 && Reserve <= 0;

	public void Tick(float dt)
	{
		if (Cocking > 0f) Cocking = MathF.Max(0f, Cocking - dt);
		// critically damped spring back to zero
		float k = Spec.RecoilRecover * Spec.RecoilRecover;
		float c = 2f * Spec.RecoilRecover;
		RecoilVel += (-Recoil * k - RecoilVel * c) * dt;
		Recoil += RecoilVel * dt;
		if (Recoil.Length() < 1e-5f && RecoilVel.Length() < 1e-4f) { Recoil = Vector2.Zero; RecoilVel = Vector2.Zero; }
		KickAmt = U.Damp(KickAmt, 0f, 14f, dt);
		Squeeze = U.Damp(Squeeze, 0f, 9f, dt);
	}

	/// <summary>Add a shot's worth of recoil impulse (pitch, yaw).</summary>
	public void Kick(float pitch, float yaw)
	{
		RecoilVel += new Vector2(pitch, yaw) * Spec.RecoilKick * 26f;
		KickAmt += 1f;
		Squeeze += 1f;
	}

	/// <summary>Load as many rounds as possible; returns rounds loaded.</summary>
	public int FullReload()
	{
		int need = Spec.Mag - Magazine;
		int take = Math.Min(need, Reserve);
		Magazine += take;
		Reserve -= take;
		return take;
	}

	/// <summary>Top up one round (pump shotguns).</summary>
	public bool CycleRound()
	{
		if (Magazine >= Spec.Mag || Reserve <= 0) return false;
		Magazine++;
		Reserve--;
		return true;
	}

	public void Refill()
	{
		Magazine = Spec.Mag;
		Reserve = Math.Min(Spec.MaxReserve, Reserve + Spec.Mag * 3);
	}
}
