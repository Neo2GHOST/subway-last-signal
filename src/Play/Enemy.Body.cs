using System;
using System.Collections.Generic;
using Godot;

public sealed partial class Enemy
{
	private Node3D _torso, _head, _armL, _armR, _legL, _legR;
	private Node3D _kneeL, _kneeR, _elbowL, _elbowR, _jaw;
	private StandardMaterial3D _skinMat, _clothMat;
	private float _fallT = -1f;

	// body parts that can light up white when the thing roars: the tuple stores the
	// base emission so the flash fades back into it instead of killing weapon glow
	private readonly List<(StandardMaterial3D m, bool on, Color e, float en)> _glow = new();
	private float _flashT;
	private OmniLight3D _flashLight;
	private bool _bledOnce;

	/// <summary>Striking white flash that accompanies a distant roar - you can see
	/// which shadow in the tunnel just screamed at you. The shout also throws a blink
	/// of cold light into the dark so the roar lights the platform around it.</summary>
	public void FlashWhite()
	{
		_flashT = MathF.Max(_flashT, 0.5f);
		_flashLight ??= MakeFlashLight();
	}

	private OmniLight3D MakeFlashLight()
	{
		var l = new OmniLight3D
		{
			Name = "RoarLight",
			Position = new Vector3(0f, (K?.ChestH ?? 1.3f) + 0.2f, 0f),
			LightColor = new Color(1f, 0.95f, 0.86f),
			OmniRange = 8f,
			OmniAttenuation = 1.2f,
			LightCullMask = 1u,
			ShadowEnabled = false,
			Visible = false
		};
		AddChild(l);
		return l;
	}

	private void TickFlash(float dt)
	{
		if (_flashT <= 0f) return;
		_flashT = MathF.Max(0f, _flashT - dt);
		float a = _flashT / 0.5f;
		a *= a;
		foreach ((StandardMaterial3D m, bool on, Color e, float en) g in _glow)
		{
			if (g.m == null) continue;
			if (a > 0.02f)
			{
				g.m.EmissionEnabled = true;
				g.m.Emission = new Color(1f, 1f, 1f);
				g.m.EmissionEnergyMultiplier = 6f * a;
			}
			else
			{
				g.m.EmissionEnabled = g.on;
				g.m.Emission = g.e;
				g.m.EmissionEnergyMultiplier = g.en;
			}
		}
		if (_flashLight != null)
		{
			_flashLight.Visible = a > 0.01f;
			_flashLight.LightEnergy = 16f * a;
		}
	}

	/// <summary>Register a per-enemy material as flashable and return it.</summary>
	private StandardMaterial3D Glow(StandardMaterial3D m)
	{
		_glow.Add((m, m.EmissionEnabled, m.Emission, m.EmissionEnergyMultiplier));
		return m;
	}

	/// <summary>Dried blood on old steel: black-reds blooming to rust, matte and
	/// lightless - and deliberately NOT part of the roar glow set, so a screaming
	/// zombie lights its hide but never its hardware. No station tool wears this
	/// colour: these are trophies, each one someone's last.</summary>
	private StandardMaterial3D BloodSteel()
	{
		Color c = new Color(0.14f, 0.022f, 0.018f).Lerp(new Color(0.42f, 0.075f, 0.04f), _r.Float(0f, 1f));
		StandardMaterial3D m = Mats.Lit(c, 0.62f, 0.35f);
		m.EmissionEnabled = false;   // the dark keeps the dark: only the hall's lamps touch these
		return m;
	}

	/// <summary>Whatever the arm happens to be holding: a rail spiked into a sword,
	/// a fireman's axe, a knot of welded scrap for a mace, or a spiked paclát.
	/// Built edge-up in a fist node tilted over the hand, brute-swap optional.</summary>
	private void BuildWeapon(Node3D hand, float s)
	{
		var w = new Node3D
		{
			Name = "Weapon",
			Position = new Vector3(0.02f * s, -0.26f * s, -0.04f * s),
			Rotation = new Vector3(-_r.Float(0.95f, 1.3f), _r.Float(-0.6f, 0.6f), 0f)
		};
		hand.AddChild(w);

		Material steel = BloodSteel();
		Material grip = Mats.Lit(new Color(0.085f, 0.055f, 0.04f), 0.85f, 0.15f);
		int kind = Type == Kind.Brute ? _r.Int(1, 3) : _r.Int(0, 3);

		switch (kind)
		{
			case 0: // sword: a rail on a hilt, ground to a flat point
				Geo.Box(w, new Vector3(0f, -0.09f * s, 0f), new Vector3(0.05f * s, 0.2f * s, 0.05f * s), grip, "WGrip");
				Geo.Box(w, new Vector3(0f, 0.02f * s, 0f), new Vector3(0.24f * s, 0.045f * s, 0.06f * s), steel, "WGuard");
				Geo.Box(w, new Vector3(0f, 0.41f * s, 0f), new Vector3(0.055f * s, 0.74f * s, 0.14f * s), steel, "WBlade");
				break;
			case 1: // fireman's axe: long shaft, wedge head, back spike
				Geo.Box(w, new Vector3(0f, 0.12f * s, 0f), new Vector3(0.055f * s, 0.78f * s, 0.055f * s), grip, "WShaft");
				Geo.Box(w, new Vector3(0.12f * s, 0.45f * s, 0f), new Vector3(0.24f * s, 0.3f * s, 0.05f * s), steel, "WHead");
				Geo.Box(w, new Vector3(0.28f * s, 0.45f * s, 0f), new Vector3(0.12f * s, 0.13f * s, 0.045f * s), steel, "WBit");
				Geo.Box(w, new Vector3(-0.13f * s, 0.45f * s, 0f), new Vector3(0.1f * s, 0.08f * s, 0.045f * s), steel, "WPoll");
				break;
			case 2: // mace: a knot of welded scrap angled on a pipe
				Geo.Box(w, new Vector3(0f, 0.1f * s, 0f), new Vector3(0.06f * s, 0.72f * s, 0.06f * s), grip, "WShaft");
				var knot = new Node3D { Name = "WKnot", Position = new Vector3(0f, 0.55f * s, 0f), Rotation = new Vector3(0.78f, 0.7f, 0f) };
				w.AddChild(knot);
				Geo.Box(knot, Vector3.Zero, new Vector3(0.3f * s, 0.2f * s, 0.2f * s), steel, "WCore");
				Geo.Box(knot, Vector3.Zero, new Vector3(0.2f * s, 0.28f * s, 0.15f * s), steel, "WCore2");
				break;
			default: // paclát: spiked ball on a handle
				Geo.Box(w, new Vector3(0f, 0.1f * s, 0f), new Vector3(0.06f * s, 0.7f * s, 0.06f * s), grip, "WShaft");
				Geo.Box(w, new Vector3(0f, 0.54f * s, 0f), new Vector3(0.19f * s, 0.21f * s, 0.19f * s), steel, "WCore");
				Geo.Box(w, new Vector3(0.16f * s, 0.54f * s, 0f), new Vector3(0.14f * s, 0.065f * s, 0.065f * s), steel, "WSpikeX");
				Geo.Box(w, new Vector3(-0.16f * s, 0.54f * s, 0f), new Vector3(0.14f * s, 0.065f * s, 0.065f * s), steel, "WSpike2");
				Geo.Box(w, new Vector3(0f, 0.54f * s, -0.16f * s), new Vector3(0.065f * s, 0.065f * s, 0.14f * s), steel, "WSpikeZ");
				Geo.Box(w, new Vector3(0f, 0.54f * s, 0.16f * s), new Vector3(0.065f * s, 0.065f * s, 0.14f * s), steel, "WSpike2z");
				Geo.Box(w, new Vector3(0f, 0.71f * s, 0f), new Vector3(0.065f * s, 0.14f * s, 0.065f * s), steel, "WSpikeY");
				break;
		}
	}

	/// <summary>One leg hung from a hip point: thigh, knee hinge, shin, foot.</summary>
	private void AddLeg(Node3D hip, out Node3D knee, float s, float bulk, float thick, Material trouser, Material shoe)
	{
		Geo.Box(hip, new Vector3(0f, -0.21f * s, 0f), new Vector3(0.15f * s * bulk * thick, 0.44f * s, 0.16f * s * thick), trouser, "Thigh");
		knee = new Node3D { Name = "Knee", Position = new Vector3(0f, -0.44f * s, 0f) };
		hip.AddChild(knee);
		Geo.Box(knee, new Vector3(0f, -0.2f * s, 0f), new Vector3(0.12f * s * thick, 0.42f * s, 0.13f * s * thick), trouser, "Shin");
		Geo.Box(knee, new Vector3(0f, -0.385f * s, -0.045f * s), new Vector3(0.13f * s * thick, 0.07f * s, 0.24f * s), shoe, "Foot");
	}

	/// <summary>One arm hung from a shoulder: sleeve, elbow hinge, bare forearm, hand.</summary>
	private void AddArm(Node3D shoulder, out Node3D elbow, float s, float len, float thick, Material sleeve, Material bare)
	{
		float u = 0.3f * s * len, f = 0.28f * s;
		Geo.Box(shoulder, new Vector3(0f, -u * 0.5f, 0f), new Vector3(0.115f * s * thick, u, 0.115f * s * thick), sleeve, "UpperArm");
		elbow = new Node3D { Name = "Elbow", Position = new Vector3(0f, -u, 0f) };
		shoulder.AddChild(elbow);
		Geo.Box(elbow, new Vector3(0f, -f * 0.5f, 0f), new Vector3(0.1f * s * thick, f, 0.1f * s * thick), bare, "Forearm");
		Geo.Box(elbow, new Vector3(0f, -f - 0.05f * s, -0.02f * s), new Vector3(0.09f * s * thick, 0.1f * s, 0.15f * s), bare, "Hand");
	}

	/// <summary>A body of boxes on working hinges: hinged legs, elbow arms, a spine pivot,</summary>
	/// a head on a neck and a jaw - everything the walk cycle and the roar need to move.
	private void BuildModel()
	{
		float s = K.HeadH / 1.62f;
		float bulk = 0.72f + (K.Radius / 0.36f) * 0.3f;   // brute thick, runner skinny
		float thick = _r.Float(0.7f, 1.3f);   // this body's girth: torso and limb sections +-30%
		// rot palette: every body owns its own hue instead of one grey-black mush -
		// usually near the species tone, but often straying far (teal, rust, bruise purple)
		float hue = (K.Skin.H + _r.Float(-0.14f, 0.14f) + (_r.Chance(0.38f) ? _r.Float(0.24f, 0.6f) : 0f) + 1f) % 1f;
		float sat = _r.Float(0.34f, 0.72f);
		float val = _r.Float(0.42f, 0.86f);
		Color hide = Color.FromHsv(hue, sat, val);
		_skinMat = Glow(Mats.Lit(hide, 0.86f, 0.02f));
		_clothMat = Glow(Mats.Lit(Color.FromHsv((hue + _r.Float(0.36f, 0.62f)) % 1f, sat * 0.62f, val * 0.38f), 0.92f, 0f));
		StandardMaterial3D shoe = Glow(Mats.Lit(hide.Darkened(0.6f) * new Color(0.62f, 0.6f, 0.56f), 0.9f, 0.1f));
		Material eye = Glow(Mats.Emissive(Colors.White, 6f));

		// legs hung off the pelvis height, one hinge at the hip and one at the knee
		float hip = 0.88f * s;
		_legL = new Node3D { Name = "LegL", Position = new Vector3(-0.115f * s * (0.6f + 0.4f * thick), hip, 0f) };
		_legR = new Node3D { Name = "LegR", Position = new Vector3(0.115f * s * (0.6f + 0.4f * thick), hip, 0f) };
		_body.AddChild(_legL);
		_body.AddChild(_legR);
		AddLeg(_legL, out _kneeL, s, bulk, thick, _clothMat, shoe);
		AddLeg(_legR, out _kneeR, s, bulk, thick, _clothMat, shoe);

		// spine from the waist: lets it hunch, lurch and arch back when it roars
		_torso = new Node3D { Name = "Torso", Position = new Vector3(0f, 0.86f * s, 0f) };
		_body.AddChild(_torso);
		Geo.Box(_torso, new Vector3(0f, -0.04f * s, 0f), new Vector3(0.30f * s * bulk * thick, 0.20f * s, 0.22f * s * thick), _clothMat, "Pelvis");
		Geo.Box(_torso, new Vector3(0f, 0.1f * s, 0f), new Vector3(0.27f * s * bulk * thick, 0.16f * s, 0.21f * s * thick), _skinMat, "Belly");
		Geo.Box(_torso, new Vector3(0f, 0.38f * s, 0f), new Vector3(0.4f * s * bulk * thick, 0.44f * s, 0.25f * s * thick), _clothMat, "Chest");
		Geo.Box(_torso, new Vector3(0f, 0.58f * s, 0f), new Vector3(0.5f * s * bulk * thick, 0.12f * s, 0.24f * s * thick), _clothMat, "Shoulders");
		if (_r.Chance(0.3f))
			Geo.Box(_torso, new Vector3(0f, 0.38f * s, 0.18f * s), new Vector3(0.24f * s, 0.32f * s, 0.13f * s), shoe, "Backpack");

		float armY = 0.55f * s, ax = 0.27f * s * bulk * thick;
		_armL = new Node3D { Name = "ArmL", Position = new Vector3(-ax, armY, 0f) };
		_armR = new Node3D { Name = "ArmR", Position = new Vector3(ax, armY, 0f) };
		_torso.AddChild(_armL);
		_torso.AddChild(_armR);
		AddArm(_armL, out _elbowL, s, _r.Float(0.95f, 1.05f), thick, _r.Chance(0.55f) ? _clothMat : _skinMat, _skinMat);
		AddArm(_armR, out _elbowR, s, _r.Float(0.95f, 1.05f), thick, _r.Chance(0.55f) ? _clothMat : _skinMat, _skinMat);

		// neck, skull, a working jaw, eyes that light in the dark, maybe some hair
		_head = new Node3D { Name = "Head", Position = new Vector3(0f, 0.66f * s, 0f) };
		_torso.AddChild(_head);
		Geo.Box(_head, new Vector3(0f, -0.09f * s, 0f), new Vector3(0.1f * s, 0.14f * s, 0.1f * s), _skinMat, "Neck");
		Geo.Box(_head, Vector3.Zero, new Vector3(0.24f * s, 0.27f * s, 0.25f * s), _skinMat, "Skull");
		_jaw = Geo.Box(_head, new Vector3(0f, -0.1f * s, -0.115f * s), new Vector3(0.16f * s, 0.1f * s, 0.08f * s), _skinMat, "Jaw");
		Geo.Box(_head, new Vector3(-0.062f * s, 0.03f * s, -0.135f * s), new Vector3(0.075f, 0.05f, 0.03f), eye, "EyeL");
		Geo.Box(_head, new Vector3(0.062f * s, 0.03f * s, -0.135f * s), new Vector3(0.075f, 0.05f, 0.03f), eye, "EyeR");
		if (_r.Chance(0.6f))
			Geo.Box(_head, new Vector3(0f, 0.11f * s, 0.015f * s), new Vector3(0.21f * s, 0.09f * s, 0.225f * s), shoe, "Hair");

		if (K.Ranged)
		{
			// a swollen sacs where the ribs should be, so you can tell what is coming
			Geo.Box(_torso, new Vector3(0f, 0.16f * s, -0.19f * s), new Vector3(0.3f * s, 0.34f * s, 0.16f * s),
				Mats.Emissive(new Color(0.55f, 0.8f, 0.2f), 0.9f), "Blister");
		}
		else
		{
			// every arm carries its own idea of a weapon - and you always see the
			// dark blood steel of the one that is about to hit you
			BuildWeapon(_elbowR, s * (K.Radius > 0.5f ? 1.3f : 1f));
		}
	}

	/// <summary>Cold start: no sound, no sway; the dead do not breathe.</summary>
	private void Appearance()
	{
		_facing = U.YawOf(_prey != null ? _prey.GlobalPosition - GlobalPosition : Vector3.Forward);
		_body.Rotation = new Vector3(0f, _facing, 0f);
		_moanT = _r.Float(0.35f, 2.6f);
		_nextShout = _r.Float(1.2f, 5f);
		SwayArm();
	}

	/// <summary>Take a hit. Heavy enough punches stagger, which is how you clear a doorway.</summary>
	public void Hurt(float dmg, Vector3 knock, Player from, bool head)
	{
		if (Dead || dmg <= 0f) return;
		Health -= dmg;
		_prey ??= from;
		_interest = from != null ? from.GlobalPosition : _interest;
		if (_stray) { _stray = false; _hasteT = _r.Float(3f, 6f); }   // shot: whatever it was, it is angry now

		float mass = MathF.Max(0.2f, K.KnockResist);
		_vel += new Vector3(knock.X, MathF.Min(1.6f, knock.Y + 0.5f), knock.Z) * (1.1f / mass);
		if (dmg / mass > 22f) _stagger = MathF.Min(0.75f, _stagger + dmg / (mass * 90f));

		Vector3 at = Chest;
		Fx.Blood(at, knock.LengthSquared() > 0.01f ? knock.Normalized() : Vector3.Back, head ? 12f : 6f);
		Sound.PlayAt("zombie_pain", at, -12f, _r.Float(0.88f, 1.12f) * (head ? 1.15f : 1f));
		if (_body != null) _body.Scale = Vector3.One * 1.06f;

		if (Health <= 0f) Die(knock, head);
	}

	private void Die(Vector3 knock, bool head)
	{
		if (Dead) return;
		Dead = true;
		_fallT = 0f;
		Health = 0f;
		CollisionLayer = 0;
		CollisionMask = Geo.LayerWorld;

		Game.I?.NoteKill(this, head);
		Sound.PlayAt("zombie_die", Chest, -6f, _r.Float(0.8f, 1.05f));
		if (K.Radius > 0.5f) Sound.PlayAt("brute_slam", GlobalPosition, -8f, 0.9f);
		Fx.Blood(Chest, knock.LengthSquared() > 0.01f ? knock.Normalized() : Vector3.Up, head ? 26f : 16f);
		if (head) Fx.Blood(Head, Vector3.Up, 18f);

		// guts, then drop the lights out of the eyes
		Fx.Emit(Fx.PoolKind.Debris, Chest, Vector3.Up * 2f + knock * 0.2f, 8, 2.4f, 1.1f, 1.1f, 0.05f,
			new Color(0.34f, 0.16f, 0.14f), -14f, 0.8f);
		Pickup.DropFor(this, _r);
		_prey = null;
	}

	/// <summary>The floor a corpse belongs to: below the platform plane the trench
	/// owns it no matter where its root hovers - corpses topple with their roots
	/// past the fall edge while the body hangs over the bed.</summary>
	private float CorpseFloor()
	{
		if (GlobalPosition.Y < L.PlatY - 0.15f) return L.TrackY;
		float f = L.FloorFor(GlobalPosition);
		// teetering on the lip: if the feet are barely on platform but the trench
		// is right there, the blood runs to where the pool will actually form
		if (f > L.TrackY && MathF.Abs(GlobalPosition.Z) - L.TrackHalf < 1.1f) return L.TrackY;
		return f;
	}

	/// <summary>Tip over, twitch, then quietly delete once the room stopped looking.</summary>
	private void TickCorpse(float dt)
	{
		_fallT += dt;

		float floor = CorpseFloor();
		if (GlobalPosition.Y - floor > 0.08f)
		{
			Vector3 slide = Vector3.Down * 2.6f;
			// hanging over the lip? gravity drags the body down INTO the bed
			float over = MathF.Abs(GlobalPosition.Z) - (L.TrackHalf - 0.35f);
			if (over > 0f && GlobalPosition.Y < L.PlatY + 0.05f)
				slide += new Vector3(0f, 0f, -MathF.Sign(GlobalPosition.Z) * MathF.Min(over, 1f) * 2.2f);
			Translate(slide * dt);
		}

		// the blood falls with the body: the pool only opens once the corpse has
		// actually come down, and it opens on the floor the body ended on - trench
		// floor for everything that toppled over the lip
		if (!_bledOnce && _fallT > 0.15f && GlobalPosition.Y - floor <= 0.08f)
		{
			_bledOnce = true;
			Vector3 at = new(GlobalPosition.X, floor + 0.024f, GlobalPosition.Z);
			if (floor < L.PlatY - 0.5f)
				at.Z = MathF.Sign(at.Z == 0f ? 1f : at.Z) * MathF.Min(MathF.Abs(at.Z), L.TrackHalf - 0.6f);
			Fx.Decal("blood_splat", at, Vector3.Up, _r.Float(1.2f, 2.2f), 26f);
			Fx.Decal("blood_splat", at + new Vector3(_r.Float(-0.9f, 0.9f), 0f, _r.Float(-0.9f, 0.9f)),
				Vector3.Up, _r.Float(0.5f, 1.1f), 20f);
			if (_r.Chance(0.6f))
				Fx.Decal("blood_splat", at + new Vector3(_r.Float(-1.6f, 1.6f), 0f, _r.Float(-1.6f, 1.6f)),
					Vector3.Up, _r.Float(0.35f, 0.7f), 16f);
		}

		if (_body != null)
		{
			// topple away from the shot that finished it, then settle flat
			float fall = U.Clamp(_fallT / 0.5f, 0f, 1f) * MathF.PI * 0.48f;
			_body.Rotation = new Vector3(fall, _facing, MathF.Sin(_fallT * 2.1f) * 0.05f * (1f - U.Clamp(_fallT, 0f, 1f)));
			if (_fallT < 1.2f && _r.Chance(dt * 7f)) Fx.FootDust(GlobalPosition + Vector3.Down * 0.02f, 0.2f);
		}

		if (_fallT < 16f) return;
		if (Player.I != null && Player.I.EyePos.DistanceSquaredTo(GlobalPosition) < 36f) return;
		Live.Remove(this);
		QueueFree();
	}
}
