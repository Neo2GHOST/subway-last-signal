using System;
using System.Collections.Generic;
using Godot;

public sealed partial class Player
{
	/// <summary>A hand: a weapon plus the view model that goes with it.</summary>
	public sealed class Slot
	{
		public Weapon Gun;
		public Node3D Model;
		public Marker3D Muzzle;
		public Node3D Eject;
	}

	public readonly List<Slot> Slots = new();
	public int Active;

	private const uint SolidMask = Geo.LayerWorld | Geo.LayerEnemy | Geo.LayerHitbox | Geo.LayerDebris;

	private readonly Godot.Collections.Array<Rid> _skip = new();
	private PhysicsDirectSpaceState3D _space;
	private bool _ads;
	private float _adsT;
	private float _nextShot;
	private float _switchLock;
	private float _reloadT;
	private Weapon _reloading;
	private bool _reloadShell;
	private bool _lastTrigger;
	private Vector3 _lastEject;
	private float _ejectCool;
	private float _viewKickPitch;

	public Slot Now => Active >= 0 && Active < Slots.Count ? Slots[Active] : null;
	public Weapon Gun => Now?.Gun;
	public float AdsBlend => _adsT;
	/// <summary>Where the muzzle of the gun in hand is, in world space.</summary>
	public Vector3 MuzzlePos => Now?.Muzzle?.GlobalPosition ?? (EyePos + LookDir * 0.45f);

	public bool Reloading => _reloading != null;
	public bool Busy => _reloading != null || _switchLock > 0f;

	/// <summary>Ammo box: every owned weapon gets a little longer.</summary>
	public bool GiveAmmo(Rng r)
	{
		bool any = false;
		foreach (Slot s in Slots)
		{
			Weapon w = s.Gun;
			if (w == null || w.Reserve >= w.Spec.MaxReserve) continue;
			int add = Math.Min(w.Spec.MaxReserve - w.Reserve, Math.Max(8, w.Spec.Mag / 2) + r.Int(12));
			w.Reserve += add;
			any = true;

		}
		if (any) Game.I?.NoteAmmo();
		return any;
	}

	private void SetupWeapons()
	{
			_space = GetWorld3D()?.DirectSpaceState;
		if (Fx.I != null) Fx.I.Shook += OnShook;
		Slots.Add(new Slot());
		Slots.Add(new Slot());
		Slots.Add(new Slot());
		Give(Specs.Weapons[0]);
		Active = 0;
		ShowModel();
	}

	private void OnShook(float amount, Vector3 at)
	{
		float ear = U.Clamp(1f - EyePos.DistanceTo(at) / 16f, 0f, 1f);
		_shook += amount * ear;
	}

	/// <summary>Hand a weapon to the player, filling an empty slot or replacing this one.</summary>
	public Slot Give(WeaponSpec spec)
	{
		Slot s = null;
		foreach (Slot o in Slots) if (o.Gun == null) { s = o; break; }
		if (s == null) s = Now ?? Slots[0];
		if (s.Model != null) { s.Model.QueueFree(); s.Model = null; }
		s.Gun = new Weapon(spec);
		s.Model = GunModel.Build(spec, out s.Muzzle, out s.Eject);
		s.Model.Visible = false;
		TagViewLights(s.Model);
		_view.AddChild(s.Model);
		Sound.PlayAt("pickup_coin", EyePos, -15f, 1.5f);
		if (ReferenceEquals(s, Now)) { _switchLock = 0.2f; ShowModel(); }
		return s;
	}

	/// <summary>View models live on render layer 2: the world's lamps (mask 1)
	/// skip them and only the camera's GunFill (also mask 2) lights them, so the
	/// gun never reads as a black silhouette in the dark.</summary>
	private static void TagViewLights(Node n)
	{
		foreach (Node c in n.GetChildren())
		{
			if (c is VisualInstance3D vi) vi.Layers = 2u;
			TagViewLights(c);
		}
	}

	public void SelectSlot(int i)
	{
		if (i < 0 || i >= Slots.Count || Slots[i].Gun == null || i == Active) return;
		Active = i;
		CancelReload();
		_switchLock = 0.26f;
		ShowModel();
		Sound.PlayAt("reload_mag", EyePos, -14f, 1.35f);
	}

	public void CycleWeapon(int dir)
	{
		for (int n = 1; n <= Slots.Count; n++)
		{
			int i = ((Active + dir * n) % Slots.Count + Slots.Count) % Slots.Count;
			if (Slots[i].Gun != null) { SelectSlot(i); return; }
		}
	}

	private void ShowModel()
	{
		for (int i = 0; i < Slots.Count; i++)
			if (Slots[i].Model != null) Slots[i].Model.Visible = i == Active;
	}

	private void Trigger(bool down)
	{
		if (Dead) return;
		if (down && !_lastTrigger) TryFire();
		_lastTrigger = down;
	}

	private void Aim(bool down)
	{
		_ads = down;
		if (down) CancelReload();
	}

	private void TickWeapons(float dt)
	{
		if (PuppetFire != _lastTrigger && !Dead) Trigger(PuppetFire);
		_adsT = U.Damp(_adsT, _ads && !Busy ? 1f : 0f, 16f, dt);
		if (_switchLock > 0f) _switchLock = MathF.Max(0f, _switchLock - dt);
		if (_nextShot > 0f) _nextShot = MathF.Max(0f, _nextShot - dt);
		if (_ejectCool > 0f) _ejectCool = MathF.Max(0f, _ejectCool - dt);
		_shook = U.Damp(_shook, 0f, 6.5f, dt);
		_viewKickPitch = U.Damp(_viewKickPitch, 0f, 7f, dt);

		Weapon g = Gun;
		if (g != null) g.Tick(dt);
		TickReload(dt);
		PoseGun(dt, g);
		if (_lastTrigger && g != null && g.Spec.Auto && _nextShot <= 0f && !Busy) TryFire();
	}

	// ---------------------------------------------------------------- firing

	private void TryFire()
	{
		Weapon g = Gun;
		if (g == null || Busy || Dead) return;
		if (_nextShot > 0f) return;

		if (g.Magazine <= 0)
		{
			_nextShot = 0.28f;
			Sound.PlayAt("dry_fire", EyePos, -10f, 1f);
			if (g.Reserve > 0) StartReload();
			return;
		}

		g.Magazine--;
		_nextShot = g.Spec.Interval;
		WeaponSpec s = g.Spec;
		Vector3 from = Now.Muzzle.GlobalPosition;
		Vector3 dir = Cone(g);

		int pellets = Math.Max(1, s.Pellets);
		for (int p = 0; p < pellets; p++) Shot(g, from, pellets == 1 ? dir : Cone(g), s.Damage);

		Fx.Muzzle(from, dir, Mathf.Clamp(0.5f + s.RecoilKick * 0.3f, 0.5f, 1.7f), s.Muzzle, 0f);
		Fx.Flash(from, s.Muzzle, 2.6f + s.RecoilKick * 0.9f, 6.5f, 0.05f);
		g.Kick(s.RecoilKick * 0.5f, _r.Signed() * s.RecoilYaw);
		_viewKickPitch += s.RecoilKick * 0.011f;
		_shook = MathF.Min(1.4f, _shook + s.Shake);
		Sound.PlayAt(s.FireSound, from, s.SoundDb, s.SoundPitch * _r.Float(0.97f, 1.04f));
		EjectShell(g);
		Hud.I?.KickCrosshair(s.RecoilKick);
		if (_crouchT > 0.4f) _crouchT -= 0.2f;
	}

	/// <summary>Aim direction plus spread: tighter when settled or aiming, wider running.</summary>
	private Vector3 Cone(Weapon g)
	{
		Vector3 d0 = LookDir;
		float move = U.Saturate(_vel.Length() / MathF.Max(0.01f, WalkSpeed));
		float mul = U.Lerp(1f + (g.Spec.MoveSpreadMul - 1f) * move, g.Spec.AdsSpreadMul, _adsT);
		float deg = g.Spec.SpreadDeg * U.Clamp(mul, 0.05f, 8f);
		if (deg < 0.02f) return d0;
		float a = _r.Float(U.Tau);
		float rad = deg * U.Deg2Rad * MathF.Sqrt(_r.Val);
		Vector3 right = d0.Cross(Vector3.Up).Normalized();
		Vector3 up = right.Cross(d0).Normalized();
		return (d0 + right * (MathF.Cos(a) * rad) + up * (MathF.Sin(a) * rad)).Normalized();
	}

	/// <summary>One projectile: ray out, hurt or chew something, leave a tracer.</summary>
	private void Shot(Weapon g, Vector3 from, Vector3 dir, float dmg)
	{
		if (_space == null) _space = GetWorld3D()?.DirectSpaceState;
		if (_space == null) return;

		Vector3 far = from + dir * g.Spec.Range;
		_skip.Clear();
		Vector3 castFrom = from;
		float travelled = 0f;
		bool any = false;
		int pierceLeft = 1 + Math.Max(0, (int)g.Spec.Pierce);

		// a zombie swallowing the barrel swallows the ray too: the muzzle starts inside
		// its capsule and a real raycast misses it completely. Anything glued to you is
		// judged with a sphere test instead, so face-hugging stays punishable.
		if (PointBlankHit(g, from, dir, dmg, out float pbLen))
		{
			pierceLeft--;
			castFrom = from + dir * (pbLen + 0.3f);
			travelled = pbLen + 0.3f;
			any = true;
		}

		for (int n = 0; n < 5 && pierceLeft > 0; n++)
		{
			var q = PhysicsRayQueryParameters3D.Create(castFrom, far, SolidMask, _skip);
			q.CollideWithAreas = false;
			Godot.Collections.Dictionary h = _space.IntersectRay(q);
			if (h.Count == 0) break;

			Godot.GodotObject col = h["collider"].AsGodotObject();
			Vector3 pt = (Vector3)h["position"];
			Vector3 nrm = (Vector3)h["normal"];
			travelled += castFrom.DistanceTo(pt);
			any = true;

			if (col is Enemy foe)
			{
				bool head = col is Node nn && nn.HasMeta("head");
				float d2 = dmg * (head ? g.Spec.HeadMul : 1f) * g.Spec.DamageAt(travelled);
				foe.Hurt(d2, dir * g.Spec.Knockback, this, head);
				Fx.Blood(pt, dir, head ? 13f : 7f);
				if (head) Sound.PlayAt("hit_flesh", pt, -4f, 1.25f);
				else Sound.PlayAt("hit_flesh", pt, -8f, 1f);
				--pierceLeft;
				_skip.Add((Rid)h["rid"]);
				castFrom = pt + dir * 0.03f;
			}
			else
			{
				SurfKind kind = SurfOf(col);
				Fx.Impact(pt, nrm, kind, Mathf.Clamp(dmg / 24f, 0.55f, 2.2f));
				if (kind != SurfKind.Flesh && dmg > 32f)
					Fx.Ring(pt, nrm, 0.08f, 1.1f, 0.2f, new Color(0.8f, 0.75f, 0.62f, 0.35f));
				break;
			}
		}

		Fx.Tracer(from, from + dir * (any && travelled < g.Spec.Range ? travelled : g.Spec.Range),
			any ? 0.014f : 0.019f, g.Spec.Tracer, g.Spec.Id == "sparky" ? 60f : 240f);
	}

	/// <summary>
	/// The close-range half of hitscan: every live zombie whose body sphere sits close
	/// in front of the muzzle, nearest first. Returns true and applies one hit; the
	/// caller trims a pierce and starts the real ray beyond the body it just ate.
	/// </summary>
	private bool PointBlankHit(Weapon g, Vector3 from, Vector3 dir, float dmg, out float len)
	{
		len = 0f;
		Enemy best = null;
		bool bestHead = false;
		float bestT = 1.95f;
		foreach (Enemy e in Enemy.Live)
		{
			if (e == null || e.Dead) continue;
			Vector3 body = e.Chest;
			float t = (body - from).Dot(dir);
			if (t < 0.05f || t > bestT) continue;
			float rad = e.K.Radius + 0.22f;
			Vector3 near = from + dir * t;
			if (near.DistanceSquaredTo(body) > rad * rad) continue;
			bool head = near.DistanceSquaredTo(e.Head) < rad * rad * 0.45f;
			best = e; bestT = t; bestHead = head;
		}
		if (best == null) return false;

		len = bestT;
		Vector3 pt = from + dir * bestT;
		float d2 = dmg * (bestHead ? g.Spec.HeadMul : 1f) * g.Spec.DamageAt(bestT);
		best.Hurt(d2, dir * g.Spec.Knockback, this, bestHead);
		Fx.Blood(pt, dir, bestHead ? 13f : 7f);
		Sound.PlayAt("hit_flesh", pt, -5f, bestHead ? 1.2f : 0.95f);
		return true;
	}

	private static SurfKind SurfOf(Godot.GodotObject col)
	{
		if (col is StaticBody3D sb && sb.HasMeta("surface"))
			return (SurfKind)(int)sb.GetMeta("surface").AsInt64();
		return SurfKind.Concrete;
	}

	/// <summary>Toss a casing. It is pure particle work; no rigid bodies in a room full of corpses.</summary>
	private void EjectShell(Weapon g)
	{
		if (g.Spec.Model == "pistol" && _ejectCool > 0f) return;
		_ejectCool = 0.06f;
		Slot s = Now;
		if (s.Eject == null) return;
		Vector3 at = s.Eject.GlobalPosition;
		Vector3 right = LookDir.Cross(Vector3.Up).Normalized();
		_lastEject = at;
		Fx.Emit(Fx.PoolKind.Glow, at, right * 3f + Vector3.Up * 2.2f + _r.InsideBox(new Vector3(0.4f, 0.4f, 0.4f)),
			g.Spec.Model == "shotgun" ? 0 : 1, 1.2f, 0.5f, 0.5f, 0.035f, new Color(0.85f, 0.72f, 0.4f), -12f, 1.2f);
		if (g.Spec.Model != "tesla") Sound.PlayAt("shell_drop", at, -18f, _r.Float(0.95f, 1.2f));
	}

	// ---------------------------------------------------------------- reload

	private void StartReload()
	{
		Weapon g = Gun;
		if (g == null || Busy || Dead || g.Magazine >= g.Spec.Mag || g.Reserve <= 0) return;
		_reloading = g;
		_reloadShell = g.Spec.ShellByShell;
		_reloadT = _reloadShell ? 0.55f : g.Spec.ReloadSec;
		_ads = false;
		Sound.PlayAt(_reloadShell ? "pump" : "reload_mag", EyePos, -8f, _r.Float(0.94f, 1.05f));
	}

	private void CancelReload()
	{
		_reloading = null;
		_reloadT = 0f;
	}

	private void TickReload(float dt)
	{
		Weapon g = _reloading;
		if (g == null) return;
		if (Busy && _switchLock > 0f) return;

		_reloadT -= dt;
		if (_reloadT > 0f) return;

		if (_reloadShell)
		{
			if (g.CycleRound())
			{
				Sound.PlayAt("reload_shell", EyePos, -10f, _r.Float(0.96f, 1.06f));
				_reloadT = 0.5f;
				// a shell in the chamber means you can interrupt and fire
				if (!Input.IsMouseButtonPressed(MouseButton.Left)) StartShellWait();
			}
			else
			{
				Sound.PlayAt("pump", EyePos, -9f, 1.05f);
				g.Cocking = 0.2f;
				CancelReload();
			}
		}
		else
		{
			g.FullReload();
			Sound.PlayAt("reload_done", EyePos, -10f, 1f);
			g.Cocking = 0.12f;
			CancelReload();
		}
	}

	private void StartShellWait()
	{
		// keep cycling shells while the trigger is not held; stop the moment it is
		_reloading = Gun;
		_reloadT = 0.06f;
	}

	/// <summary>
	/// Weapon-view pose: base position, sway that lags the camera, ADS rail, recoil kick,
	/// reload tilt and a death droop. Everything is damped so nothing snaps.
	/// </summary>
	private void PoseGun(float dt, Weapon g)
	{
		Slot s = Now;
		if (s?.Model == null) return;

		// hip -> ads rail
		Vector3 hip = new Vector3(0.14f, -0.15f, -0.3f);
		Vector3 ads = new Vector3(0.0f, -0.108f, -0.2f);
		if (g != null)
		{
			float longGun = g.Spec.Model is "rifle" or "lmg" or "shotgun" ? 1f : 0f;
			hip.Z -= longGun * 0.05f;
			ads.Z -= longGun * 0.04f;
			hip.X += longGun * 0.01f;
		}
		Vector3 want = U.LerpV(hip, ads, _adsT);

		// sway: how fast the view turned last frame, plus walk bob
		Vector2 turn = g == null ? Vector2.Zero : g.RecoilVel * 0.006f;
		_sway = U.DampV(_sway, new Vector3(-turn.Y * 1.4f, turn.X * 1.1f, 0f) -
			new Vector3(MathF.Sin(_bobPhase) * 0.014f, MathF.Sin(_bobPhase * 2f) * 0.011f, 0f) * _bobAmt * 2.2f, 11f, dt);
		if (_sway.LengthSquared() > 0.0081f) _sway = _sway.Normalized() * 0.09f;

		float kick = g?.KickAmt ?? 0f;
		float reloadAmt = 0f;
		if (_reloading != null && g != null)
		{
			float total = _reloadShell ? 0.5f : MathF.Max(0.2f, g.Spec.ReloadSec);
			float p = U.Saturate(1f - _reloadT / total);
			reloadAmt = MathF.Sin(p * MathF.PI);
		}

		Vector3 pos = want + _sway + new Vector3(0f, -reloadAmt * 0.09f, kick * 0.035f);
		Vector3 rot = new Vector3(
			-(g?.Recoil.X ?? 0f) * 0.85f - reloadAmt * 0.5f - kick * 0.09f,
			_sway.X * 2.4f + reloadAmt * 0.28f,
			_sway.Y * 2.2f + reloadAmt * 0.22f + kick * 0.04f);
		if (Dead) { rot.X -= 0.9f; pos += new Vector3(0.05f, -0.16f, 0.1f); }

		s.Model.Position = U.DampV(s.Model.Position, pos, 22f, dt);
		s.Model.Rotation = U.DampV(s.Model.Rotation, rot, 18f, dt);
		float fovWant = 80f + (IsRunning() ? 5.5f : 0f) - _adsT * 18f + (g?.Spec.Model == "rifle" ? _adsT * -8f : 0f);
		_cam.Fov = U.Damp(_cam.Fov, fovWant, 9f, dt);
	}

	private bool IsRunning() => _vel.LengthSquared() > WalkSpeed * WalkSpeed * 1.1f;

	private Vector3 _sway;
}
