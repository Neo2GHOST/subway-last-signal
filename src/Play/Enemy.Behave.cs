using System;
using Godot;

public sealed partial class Enemy
{
	private void Walk(float dt, Vector3 toMe, float dist)
	{
		Vector3 wish = dist > 0.05f ? toMe / MathF.Max(0.01f, dist) : Vector3.Zero;
		if (wish.LengthSquared() > 1e-5f) wish = Steer(wish);

		// personal space is mutual: a zombie parked in your face blocks both your
		// shots and your retreat, so they stop crushing into prey - circle instead
		// and keep a working metre, which is exactly what you need to shoot or run
		if (!_stray && _shoutT <= 0f && _hopT <= 0f && dist < 1.15f)
		{
			wish = wish.Rotated(Vector3.Up, _orbit * 0.7f);
			if (dist < 0.95f) wish *= U.Clamp((dist - 0.5f) / 0.45f, 0.12f, 1f);
		}

		float speed = K.Speed * SpeedScale;
		if (_stagger > 0f) speed *= 0.3f;
		if (_lunge) speed *= 2.1f;
		if (_stray) speed *= 0.55f;      // loiterers shuffle, they are not chasing yet
		if (_hasteT > 0f) speed *= 1.45f;   // the fresh-hunt rush right after turning hostile
		if (_shoutT > 0f) speed *= 0.4f;    // arms overhead, feet forget their job
		if (_hopT > 0f) speed *= 1.3f;      // carry the body over the lip it leapt at
		speed *= U.Clamp(0.3f + Crowding(), 0.3f, 1f);

		_vel = U.DampV(_vel, wish * speed, 11f, dt);
		float floor = L.FloorFor(GlobalPosition);
		float airborne = GlobalPosition.Y - floor;

		// blocked (the platform lip is a solid 1.35 m step): brace for a blink,
		// then throw the whole body at it. Gravity here is 20, so 7.8-8.6 m/s of
		// leg is 1.5-1.85 m of clearance - one hop clears the platform.
		if (_hopCd > 0f) _hopCd -= dt;
		if (_hopT > 0f) _hopT -= dt;
		bool leaping = false;
		if (airborne <= 0.12f && _hopCd <= 0f && wish.LengthSquared() > 0.01f && _prevSpeed < speed * 0.55f)
		{
			_stuckT += dt;
			if (_stuckT > 0.24f)
			{
				_stuckT = 0f;
				_hopCd = _r.Float(0.9f, 1.7f);
				_hopT = _r.Float(0.55f, 0.85f);
				leaping = true;
			}
		}
		else _stuckT = MathF.Max(0f, _stuckT - dt * 2.5f);

		_vel = new Vector3(_vel.X, airborne > 0.12f ? Velocity.Y - 20f * dt : -3.5f, _vel.Z);
		if (leaping)
		{
			_vel.Y = _r.Float(7.8f, 8.6f);
			Fx.FootDust(GlobalPosition + Vector3.Down * 0.05f, 0.8f);
			Sound.PlayAt("zombie_growl", GlobalPosition + Vector3.Up * 0.7f, -20f, _r.Float(1.0f, 1.35f));
		}
		Velocity = _vel;
		MoveAndSlide();
		_vel = new Vector3(Velocity.X, 0f, Velocity.Z);
		_prevSpeed = _vel.Length();

		if (_vel.LengthSquared() > 0.2f)
		{
			_facing = U.AngleDamp(_facing, U.YawOf(_vel), 9f, dt);
			_body.Rotation = new Vector3(0f, _facing, 0f);
			StepSounds(dt);
		}
		Shamble(dt);
	}

	/// <summary>Whisker avoidance: when a shoulder check finds a wall, slide along it.</summary>
	private Vector3 Steer(Vector3 wish)
	{
		PhysicsDirectSpaceState3D sp = GetWorld3D()?.DirectSpaceState;
		if (sp == null) return wish;

		float side = _r.Coin() ? 1f : -1f;
		Vector3 right = wish.Cross(Vector3.Up).Normalized();
		Vector3 chest = GlobalPosition + Vector3.Up * K.ChestH + right * (side * K.Radius * 2.2f);
		var q = PhysicsRayQueryParameters3D.Create(chest, chest + wish * (K.Radius + 0.9f), Geo.LayerWorld);
		Godot.Collections.Dictionary h = sp.IntersectRay(q);
		if (h.Count == 0) return wish;
		Vector3 n = (Vector3)h["normal"];

		Vector3 slide = wish - n * wish.Dot(n);
		if (slide.LengthSquared() < 1e-4f) return wish;
		return slide.Normalized().Rotated(Vector3.Up, side * 0.45f);
	}

	/// <summary>How shoulder-to-shoulder it is: 1 when clear, under 1 in a crush.</summary>
	private float Crowding()
	{
		float push = 0f;
		for (int i = 0; i < Live.Count; i++)
		{
			Enemy e = Live[i];
			if (ReferenceEquals(e, this) || e.Dead) continue;
			float d2 = GlobalPosition.DistanceSquaredTo(e.GlobalPosition);
			float r2 = (K.Radius + e.K.Radius) * (K.Radius + e.K.Radius) * 4.2f;
			if (d2 < r2) push -= 1f - MathF.Sqrt(d2 / r2);
		}
		return 1f + push;
	}

	private void StepSounds(float dt)
	{
		_stepT += dt;
		float every = K.Speed > 3f ? 0.26f : K.Speed < 1.8f ? 0.72f : 0.5f;
		if (_stepT < every) return;
		_stepT = 0f;
		Sound.PlayAt(K.Speed < 1.8f ? "brute_step" : "zombie_step",
			GlobalPosition + Vector3.Down * 0.05f, -16f, _r.Float(0.86f, 1.16f));
		if (_r.Chance(0.3f)) Fx.FootDust(GlobalPosition + Vector3.Down * 0.04f, 0.3f);
	}

	// ---------------------------------------------------------------- attacking

	private void Attack(float dt, Vector3 target)
	{
		if (_attackT > 0f) { Winddown(); return; }

		_windup = MathF.Min(_windup + dt, K.Windup);
		Lean(MathF.Sin(_windup / MathF.Max(0.01f, K.Windup) * MathF.PI * 0.5f));
		if (_windup < K.Windup) return;

		_windup = 0f;
		_attackT = K.AttackSec;
		Vector3 aim = target - GlobalPosition;
		aim.Y = 0f;
		_facing = U.AngleDamp(_facing, U.YawOf(aim), 22f, dt);
		_body.Rotation = new Vector3(0f, _facing, 0f);

		float dmg = K.Damage * DamageScale;
		if (K.Ranged) Spit(dmg);
		else
		{
			Sound.PlayAt(K.Radius > 0.5f ? "brute_swing" : "melee", Chest, -8f, _r.Float(0.9f, 1.1f));
				if (_r.Chance(0.55f)) Sound.PlayAt("zombie_growl", Chest, -9f, _r.Float(1.05f, 1.5f));
			if (_prey != null && !_prey.Dead && _prey.GlobalPosition.DistanceSquaredTo(GlobalPosition) <
				(K.Reach + 0.5f) * (K.Reach + 0.5f))
			{
				_prey.Hurt(dmg, GlobalPosition);
				_prey.Shove(GlobalPosition, K.Radius > 0.5f ? 5.2f : 3.2f);   // a metre to breathe
				Sound.PlayAt("melee_hit", _prey.EyePos, -10f, 1f);
			}
			if (K.Radius > 0.5f)
			{
				Fx.Slam(GlobalPosition + Vector3.Down * 0.05f + Dir() * 1.1f, 2.4f);
				Fx.ShakeNow(0.28f);
				Game.I?.Hear(GlobalPosition, 9f);
			}
			SwayArm();
		}
	}


	private void Winddown() => Lean(U.Damp(_leanAmt, 0f, 10f, 0.016f));

	private float _leanAmt;

	private void Lean(float amt)
	{
		_leanAmt = amt;
		if (_body != null) _body.Rotation = new Vector3(amt * 0.32f, _facing, 0f);
	}

	private void SwayArm()
	{
		if (_armL != null) _armL.Rotation = new Vector3(1.25f, 0f, 0.32f);
		if (_armR != null) _armR.Rotation = new Vector3(1.25f, 0f, -0.32f);
		if (_elbowL != null) _elbowL.Rotation = new Vector3(0.95f, 0f, 0f);
		if (_elbowR != null) _elbowR.Rotation = new Vector3(0.95f, 0f, 0f);
		if (_jaw != null) _jaw.Rotation = new Vector3(-0.12f, 0f, 0f);
	}

	private void Spit(float dmg)
	{
		if (_prey == null || _prey.Dead) return;
		Sound.PlayAt("gate_buzz", Chest, -12f, 1.4f);
		Vector3 from = Chest + Dir() * 0.3f;
		Vector3 to = _prey.EyePos + Vector3.Down * 0.2f;
		Vector3 dir = (to - from).Normalized();
		Projectile.Launch(from, dir * 16f, dmg, _prey);
	}

	private Vector3 Dir() => U.DirFromYaw(_facing);

	private void Moan(float dt, float dist)
	{
		_moanT -= dt;
		if (_moanT > 0f) return;
		// hunters check in often; loiterers mutter to themselves
		_moanT = _stray ? _r.Float(2.6f, 7.5f) : _r.Float(1.6f, 4.6f);
		if (dist > 40f) return;
		float ear = U.Clamp(1f - dist / 40f, 0f, 1f);
		bool bellow = !_stray && _shoutT <= 0f && _r.Chance(0.22f);
		if (bellow) ShoutVoice(dist);
		else Sound.PlayAt("zombie_growl", Chest, -10f + 7f * ear, _r.Float(0.72f, 1.22f));
	}

	/// <summary>
	/// The voice behind a shout. Distant bellows have to fight the station ambience,
	/// so the further away the thing is, the louder it pushes and the more its voice
	/// climbs in pitch (high frequencies carry through the tunnels), and every shout
	/// flashes the body white so the noise gets an address you can see.
	/// </summary>
	private void ShoutVoice(float dist)
	{
		float far = U.Clamp((dist - 12f) / 26f, 0f, 1f);
		Sound.PlayAt("zombie_roar", Chest, 3f + 11f * far, _r.Float(0.8f, 1.08f) * (1f + 0.38f * far));
		FlashWhite();
	}

	// ---------------------------------------------------------------- roaring

	/// <summary>
	/// Every so often one of them throws its head back and shouts: loiterers at random,
	/// hunters mostly when you are close enough to hear it. No attacks while roaring.
	/// </summary>
	private void ShoutThink(float dt, float dist)
	{
		if (_shoutT > 0f)
		{
			_shoutT = MathF.Max(0f, _shoutT - dt);
			return;
		}
		_nextShout -= dt;
		if (_nextShout > 0f || Age < 2.2f || _stagger > 0f) return;
		_nextShout = _r.Float(_stray ? 4f : 3.2f, _stray ? 13f : 8.5f);
		float urge = !_stray && dist < 20f ? 0.85f : 0.6f;
		if (!_r.Chance(urge)) return;
		_shoutDur = _r.Float(0.85f, 1.5f);
		_shoutT = _shoutDur;
		ShoutVoice(dist);
	}

	/// <summary>0..1 envelope of the current roar: quick arms up, slower arms down.</summary>
	private float ShoutAmt()
	{
		if (_shoutT <= 0f || _shoutDur <= 0f) return 0f;
		return MathF.Min(MathF.Min((_shoutDur - _shoutT) / 0.18f, 1f), MathF.Min(_shoutT / 0.32f, 1f));
	}

	// menace flourish: current and next random pose of each arm plus the swap timer
	private Vector3 _wR, _wL, _wRT, _wLT;
	private float _wT;

	/// <summary>
	/// The whole rig animated: walk cycle in the legs, arms that reach, swing or go
	/// overhead with the shout, a spine that hunches and a jaw that hangs open.
	/// </summary>
	private void Shamble(float dt)
	{
		float gait = U.Clamp(_prevSpeed / MathF.Max(0.01f, K.Speed * SpeedScale), 0f, 1f);
		float t = Age * (3.1f + 5.9f * gait);
		float sw = MathF.Sin(t);
		float aSw = MathF.Sin(t + 2.2f);
		float shout = ShoutAmt();

		// legs: hip hinge plus knees that only bend the way rotten knees can
		if (_legL != null) _legL.Rotation = new Vector3(sw * (0.35f + 0.6f * gait) * (1f - shout), 0f, 0.05f);
		if (_legR != null) _legR.Rotation = new Vector3(-sw * (0.35f + 0.6f * gait) * (1f - shout), 0f, -0.05f);
		if (_kneeL != null) _kneeL.Rotation = new Vector3(MathF.Max(0f, -sw) * (0.45f + 0.75f * gait) * (1f - shout), 0f, 0f);
		if (_kneeR != null) _kneeR.Rotation = new Vector3(MathF.Max(0f, sw) * (0.45f + 0.75f * gait) * (1f - shout), 0f, 0f);

		// arms: hunting reaches, roaring throws both hands at the ceiling, shambling swings
		bool reaching = !_stray && shout <= 0.01f;
		Vector3 aL = new Vector3(1.15f + aSw * 0.3f * (0.35f + gait), 0f, 0.30f + sw * 0.10f);
		Vector3 aR = new Vector3(1.15f - aSw * 0.3f * (0.35f + gait), 0f, -0.30f - sw * 0.10f);
		float eL = 0.95f - sw * 0.25f, eR = 0.95f + sw * 0.25f;
		if (reaching) { aL.X += 0.5f; aR.X += 0.5f; eL -= 0.45f; eR -= 0.45f; }
		if (shout > 0.01f)
		{
			aL = aL.Lerp(new Vector3(2.85f, 0f, 0.6f), shout);
			aR = aR.Lerp(new Vector3(2.85f, 0f, -0.6f), shout);
			eL = U.Lerp(eL, 0.1f, shout);
			eR = U.Lerp(eR, 0.1f, shout);
		}

		// menace flourish: within striking range the weapon arm chops and weaves at
		// random angles roughly downrange at the prey, while the free arm cuts the
		// air on a completely different schedule
		bool threat = reaching && !K.Ranged && shout <= 0.01f &&
			_prey != null && !_prey.Dead &&
			_prey.GlobalPosition.DistanceTo(GlobalPosition) < 8f;
		if (threat)
		{
			_wT -= dt;
			if (_wT <= 0f)
			{
				_wT = _r.Float(0.14f, 0.4f);
				_wRT = new Vector3(_r.Float(-0.55f, 0.85f), _r.Float(-0.6f, 0.6f), _r.Float(-0.45f, 0.45f));
				_wLT = new Vector3(_r.Float(-0.6f, 0.6f), _r.Float(-0.8f, 0.8f), _r.Float(-0.55f, 0.55f));
			}
			float kv = MathF.Min(1f, dt * 7.5f);
			_wR = _wR.Lerp(_wRT, kv);
			_wL = _wL.Lerp(_wLT, kv * 0.85f);
			aR += _wR;
			aL += _wL;
			eR = U.Clamp(eR - _wR.X * 0.5f, 0.05f, 1.7f);
			eL = U.Clamp(eL - _wL.X * 0.4f, 0.05f, 1.7f);
		}
		else
		{
			float ko = MathF.Min(1f, dt * 4f);
			_wR = _wR.Lerp(Vector3.Zero, ko);
			_wL = _wL.Lerp(Vector3.Zero, ko);
		}

		if (_armL != null) _armL.Rotation = aL;
		if (_armR != null) _armR.Rotation = aR;
		if (_elbowL != null) _elbowL.Rotation = new Vector3(eL, 0f, 0f);
		if (_elbowR != null) _elbowR.Rotation = new Vector3(eR, 0f, 0f);

		if (_torso != null)
			_torso.Rotation = new Vector3(-0.16f - 0.22f * gait - (reaching ? 0.08f : 0f) + shout * 0.3f,
				MathF.Sin(t * 0.31f) * 0.08f, MathF.Sin(t * 0.5f) * 0.055f);

		Vector3 hd = new Vector3(0.14f + MathF.Sin(t * 0.4f) * 0.07f + shout * 0.5f,
			MathF.Sin(t * 0.27f) * 0.22f * (1f - shout), 0.08f);
		if (reaching && _prey != null && !_prey.Dead)
		{
			float yaw = U.YawOf(_prey.GlobalPosition - GlobalPosition) - _facing;
			while (yaw > MathF.PI) yaw -= U.Tau;
			while (yaw < -MathF.PI) yaw += U.Tau;
			hd = hd.Lerp(new Vector3(0.05f, U.Clamp(yaw, -0.9f, 0.9f), 0f), 0.7f);
		}
		if (_head != null) _head.Rotation = hd;
		if (_jaw != null) _jaw.Rotation = new Vector3(-0.12f - shout * 0.5f, 0f, 0f);
	}

	// ---------------------------------------------------------------- loitering

	/// <summary>
	/// Half the horde starts out blind: a loiterer drifts chaotically around the station,
	/// picking a new random idea every few seconds so the line never reads as a patrol.
	/// It turns into a real hunt when prey walks into sniffing range, when the loitering
	/// mood expires on its own, when it hears something (PointInterestAt) or gets shot
	/// (Hurt) - and it hunts *faster* than its hatching siblings while the rush lasts.
	/// </summary>
	private void WanderThink(float dt)
	{
		if (!_stray)
		{
			if (_hasteT > 0f) _hasteT -= dt;
			return;
		}

		Vector3 preyPos = _prey != null && !_prey.Dead ? _prey.GlobalPosition : _interest;

		// prey in sniffing range: the wandering snaps off and the rush begins
		float sniff = GlobalPosition.DistanceTo(preyPos);
		if (Age > 1.5f && sniff < _huntR)
		{
			_stray = false;
			_hasteT = _r.Float(4f, 9f);
			_interest = preyPos;
			ShoutVoice(sniff);
			return;
		}

		// the mood for wandering expires by itself: hunt anyway, just more sure of it
		_roamT -= dt;
		if (_roamT <= 0f)
		{
			_stray = false;
			_hasteT = _r.Float(2f, 5f);
			Sound.PlayAt("zombie_growl", Chest, -11f, _r.Float(0.9f, 1.15f));
			return;
		}

		// chaos engine: a new destination often, or the moment the old one is at arm's reach
		if (_roamTo == Vector3.Zero || GlobalPosition.DistanceSquaredTo(_roamTo) < 4f || _r.Chance(dt * 0.45f))
			_roamTo = L.Confine(new Vector3(_r.Float(L.MinX + 2f, L.MaxX - 2f), 0f,
				_r.Float(L.MinZ + 2f, L.MaxZ - 2f)), 1.2f);
	}
}
