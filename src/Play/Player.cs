using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// The player: a capsule with a camera on top, a torch, and two hands full of metal.
/// Movement is acceleration-damped so the character has weight, the view model lags
/// behind for that first-person heft, and everything the guns do lives in
/// <c>Player.Weapons.cs</c>.
/// </summary>
public sealed partial class Player : CharacterBody3D
{
	public static Player I;

	public const float EyeStand = 1.62f;
	public const float EyeCrouch = 1.04f;
	public const float BodyRadius = 0.34f;

	public event Action<float> Damaged;
	public event Action Died;

	private Station _station;
	private Camera3D _cam;
	private Node3D _pitch;
	private Node3D _view;
	private SpotLight3D _torch;
	private Rng _r = new Rng(7712);

	private float _yaw;
	private float _pitchA;
	private Vector3 _vel;
	private float _eye = EyeStand;
	private float _crouchT;
	private float _bobPhase;
	private float _bobAmt;
	private float _landDip;
	private float _jumpBuf;
	private float _wasFalling;
	private float _shook;

	public float Health = 100f;
	public float MaxHealth = 100f;
	public bool Dead;
	public bool Invulnerable;
	public float WalkSpeed = 4.4f;
	public float SprintMul = 1.52f;
	public float CrouchMul = 0.48f;
	public float Gravity = 24f;
	/// <summary>Take-off speed: 8.7 m/s under 24 m/s² clears the 1.35 m platform lip.</summary>
	public float JumpUp = 8.7f;
	/// <summary>Recent noise level; the horde steers towards it.</summary>
	public float Noise;

	public override void _Ready()
	{
		I = this;
		AddToGroup("player");
		CollisionLayer = Geo.LayerPlayer;
		CollisionMask = Geo.LayerWorld | Geo.LayerEnemy | Geo.LayerDebris;
		AddChild(new CollisionShape3D
		{
			Shape = new CapsuleShape3D { Radius = BodyRadius, Height = 1.74f },
			Position = new Vector3(0f, 0.87f, 0f)
		});

		_pitch = new Node3D { Name = "Pitch" };
		AddChild(_pitch);
		_cam = new Camera3D { Name = "Cam", Fov = 80f, Near = 0.025f, Far = 300f, CullMask = 1u | 2u };
		_pitch.AddChild(_cam);
		// View models hang off the camera, not the head: the hip rail is measured from the eye.
		_view = new Node3D { Name = "View" };
		_cam.AddChild(_view);
		// Dim studio lamp just for the gun: light mask bit 2, which no world visual
		// asks for, so it never leaks into the hall.
		_view.AddChild(new OmniLight3D
		{
			Name = "GunFill",
			Position = new Vector3(0f, -0.05f, -0.3f),
			LightCullMask = 2,
			LightColor = new Color(1f, 0.95f, 0.86f),
			LightEnergy = 2.2f,
			OmniRange = 2f,
			OmniAttenuation = 1.3f,
			ShadowEnabled = false
		});
		_cam.MakeCurrent();

		_torch = new SpotLight3D
		{
			Name = "Torch",
			Position = new Vector3(0.2f, -0.12f, -0.12f),
			LightEnergy = 2.6f,
			LightColor = new Color(1f, 0.93f, 0.8f),
			SpotAngle = 25f,
			SpotAngleAttenuation = 1.3f,
			SpotRange = 28f,
			SpotAttenuation = 1.3f,
			ShadowEnabled = true
		};
		_pitch.AddChild(_torch);

		Input.MouseMode = Input.MouseModeEnum.Captured;
		SetupWeapons();
		SetPhysicsProcess(true);
	}

	public void Configure(Station station, int seed)
	{
		_station = station;
		_r = new Rng(unchecked(seed ^ 0x51D3));
		if (DevArgs.God) Invulnerable = true;
	}

	public Vector3 EyePos => _cam.GlobalPosition;
	public Vector3 LookDir => -_cam.GlobalTransform.Basis.Z;
	public Camera3D Cam => _cam;
	public Station World => _station;
	public bool TorchOn => _torch.Visible;
	public float Yaw => _yaw;

	/// <summary>Put the player down somewhere and point them down the platform.</summary>
	public void PlaceAt(Vector3 at, float yaw = 0f)
	{
		GlobalPosition = at;
		_vel = Vector3.Zero;
		_yaw = yaw;
	}

	public void Revive()
	{
		Dead = false;
		Health = MaxHealth;
		_vel = Vector3.Zero;
		SetPhysicsProcess(true);
		Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	// ---------------------------------------------------------------- puppet input
	// A thin remote control the autoplayer bot uses in place of keyboard and mouse. Nothing
	// here is read unless something has set a puppet value, so play is untouched.

	/// <summary>World point to look at, or null to leave the view to the mouse.</summary>
	public Vector3? PuppetAim;

	/// <summary>Local movement wish: x = strafe, z = forward, in metres per second.</summary>
	public Vector3 PuppetWish;

	/// <summary>Hold the trigger.</summary>
	public bool PuppetFire;

	public void PuppetRelease()
	{
		PuppetAim = null;
		PuppetWish = Vector3.Zero;
		if (PuppetFire)
		{
			PuppetFire = false;
			Trigger(false);
		}
		Aim(false);
	}

	public void PuppetReload() => StartReload();

	public void PuppetSelect(int i) => SelectSlot(i);

	public override void _Process(double delta)
	{
		if (!PuppetAim.HasValue || Dead) return;
		Vector3 d = PuppetAim.Value - EyePos;
		float flat = new Vector2(d.X, d.Z).Length();
		_yaw = MathF.Atan2(-d.X, -d.Z);
		_pitchA = U.Clamp(MathF.Atan2(d.Y, MathF.Max(0.05f, flat)), -1.4f, 1.4f);
	}

	public void ToggleTorch()
	{
		_torch.Visible = !_torch.Visible;
		Sound.PlayAt("flashlight", EyePos, -11f, _torch.Visible ? 1.2f : 0.85f);
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (Dead) return;
		

		if (e is InputEventMouseMotion m && Input.MouseMode == Input.MouseModeEnum.Captured)
		{
			const float s = 0.0021f;
			_yaw -= m.Relative.X * s;
			_pitchA = U.Clamp(_pitchA - m.Relative.Y * s, -1.5f, 1.5f);
		}
		else if (e is InputEventMouseButton mb)
		{
			switch (mb.ButtonIndex)
			{
				case MouseButton.Left: Trigger(mb.Pressed); break;
				case MouseButton.Right: Aim(mb.Pressed); break;
				case MouseButton.WheelUp: CycleWeapon(1); break;
				case MouseButton.WheelDown: CycleWeapon(-1); break;
				default: break;
			}
		}
		else if (e is InputEventKey k && k.Pressed && !k.Echo)
		{
			switch ((Key)k.Keycode)
			{
				case Key.F: ToggleTorch(); break;
			case Key.E: Game.I?.Interact(); break;
				case Key.R: StartReload(); break;
				case Key.Q: CycleWeapon(-1); break;
				case Key.Key1: SelectSlot(0); break;
				case Key.Key2: SelectSlot(1); break;
				case Key.Key3: SelectSlot(2); break;
				default: break;
			}
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)Math.Min(delta, 1.0 / 25.0);
		if (Dead)
		{
			Velocity = new Vector3(Velocity.X * 0.86f, Velocity.Y, Velocity.Z * 0.86f);
			MoveAndSlide();
			return;
		}
		Move(dt);
		PoseCamera(dt);
		TickWeapons(dt);
		Noise = MathF.Max(0f, Noise - dt * 1.6f);
	}

	/// <summary>Acceleration-damped planar movement so the character has weight.</summary>
	private void Move(float dt)
	{

		float fw, st;
		bool crouch = Input.IsActionPressed("crouch"), puppet = PuppetWish != Vector3.Zero;
		if (puppet)
		{
			fw = PuppetWish.Z;
			st = PuppetWish.X;
		}
		else
		{
			fw = (Input.IsActionPressed("move_forward") ? 1f : 0f) - (Input.IsActionPressed("move_backward") ? 1f : 0f);
			st = (Input.IsActionPressed("move_right") ? 1f : 0f) - (Input.IsActionPressed("move_left") ? 1f : 0f);
		}
		bool sprint = !puppet && Input.IsActionPressed("move_sprint") && fw > 0f && !crouch;

		_crouchT = U.Clamp(_crouchT + (crouch ? dt * 6f : -dt * 6f), 0f, 1f);

		float speed = WalkSpeed * (1f - _crouchT * (1f - CrouchMul)) * (sprint ? SprintMul : 1f);
		float adsEase = 1f - 0.55f * AdsBlend;
		Vector3 wish = new Vector3(st, 0f, -fw);
		if (wish.LengthSquared() > 1e-6f) wish = wish.Normalized().Rotated(Vector3.Up, _yaw) * speed * adsEase;

		float accel = IsOnFloor() ? 60f : 14f;
		_vel = U.DampV(_vel, wish, accel * dt, dt);

		// The hop has to survive the gravity line right below: that line reads Velocity.Y
		// (last frame's slide value), so the rise is remembered as a flag, not preset in _vel.
		// A short input buffer, so a jump pressed one blink before landing still fires
		// at the platform lip instead of eating the edge.
		if (Input.IsActionJustPressed("jump")) _jumpBuf = 0.14f;
		_jumpBuf = MathF.Max(0f, _jumpBuf - dt);
		bool hop = _jumpBuf > 0f && IsOnFloor() && _crouchT < 0.6f;
		if (hop)
		{
			_jumpBuf = 0f;
			Fx.FootDust(GlobalPosition + Vector3.Down * 0.06f, 0.9f);
			Noise = 1f;
			Sound.PlayAt("step_wet", EyePos, -22f, 1.4f);
		}

		_vel = new Vector3(_vel.X, hop ? JumpUp : Velocity.Y - Gravity * dt, _vel.Z);
		if (IsOnFloor() && _vel.Y < 0f) _vel = new Vector3(_vel.X, -4.5f, _vel.Z);
		Velocity = _vel;
		MoveAndSlide();
		_vel = new Vector3(Velocity.X, 0f, Velocity.Z);

		float speedNow = _vel.Length();
		float moving = U.Saturate(speedNow / MathF.Max(0.01f, WalkSpeed));
		_bobAmt = U.Damp(_bobAmt, moving * (1f - 0.55f * _crouchT) * (1f - 0.7f * AdsBlend), 9f, dt);
		_bobPhase += dt * (4.6f + 7.2f * moving) * (1f + 0.35f * (sprint ? 1f : 0f));
		_footTimer += dt * moving * (1f + (sprint ? 0.45f : 0f) - 0.4f * _crouchT);
		if (IsOnFloor() && _footTimer > 0.44f) { _footTimer = 0f; StepSound(moving); }

		// landing: dip the view, kick dust, make a noise the dead can hear
		float falling = MathF.Max(0f, -Velocity.Y);
		if (IsOnFloor() && _wasFalling > 6.5f)
		{
			_landDip = MathF.Min(0.22f, _wasFalling * 0.014f);
			Fx.FootDust(GlobalPosition + Vector3.Down * 0.06f, 1f + _wasFalling * 0.05f);
			Sound.PlayAt("step_dry", EyePos, -14f, 0.75f);
			Noise = 1f;
			Fx.ShakeNow(MathF.Min(0.35f, _wasFalling * 0.012f));
		}
		_wasFalling = IsOnFloor() ? 0f : falling;
		_landDip = U.Damp(_landDip, 0f, 7f, dt);
	}

	private void StepSound(float moving)
	{
		bool wet = _r.Chance(0.22f);
		string key = wet ? "step_wet" : _r.Chance(0.5f) ? "step_dry" : "step_grit";
		Sound.PlayAt(key, GlobalPosition, -17f + 6f * moving, _r.Float(0.9f, 1.12f));
		Noise = MathF.Max(Noise, 0.45f * moving);
		if (_r.Chance(0.5f)) Fx.FootDust(GlobalPosition + Vector3.Down * 0.04f, 0.35f + 0.3f * moving);
	}

	/// <summary>Everything the camera does: bob, sway, recoil, roll, sprint field of view, death tilt.</summary>
	private void PoseCamera(float dt)
	{
		float eye = U.Lerp(EyeStand, EyeCrouch, _crouchT) - _landDip;
		float bobY = MathF.Sin(_bobPhase * 2f) * 0.032f * _bobAmt;
		float bobX = MathF.Sin(_bobPhase) * 0.026f * _bobAmt;
		_cam.Position = new Vector3(bobX, eye + bobY, 0f);
		_pitch.Rotation = new Vector3(_pitchA + _viewKickPitch, _yaw, RollOf());
		if (Dead)
		{
			_deathT = MathF.Min(1f, _deathT + dt * 1.1f);
			_cam.Rotation = new Vector3(0f, 0f, 1.15f * _deathT);
			_cam.Position += new Vector3(0f, -0.42f * _deathT, 0f);
		}
	}

	private float RollOf()
	{
		float strafe = U.Clamp(_vel.Dot(new Vector3(MathF.Cos(_yaw), 0f, MathF.Sin(_yaw))), -WalkSpeed, WalkSpeed);
		return -strafe / WalkSpeed * 0.021f * (1f - AdsBlend);
	}

	private float _footTimer;
	private float _deathT;

	// ---------------------------------------------------------------- health

	public void Hurt(float amount, Vector3 fromWorld, bool silent = false)
	{
		if (Dead || Invulnerable || amount <= 0f) return;
		Health = MathF.Max(0f, Health - amount);
		Damaged?.Invoke(amount);
		Hud.I?.Vignette(Mathf.Clamp(amount / 45f, 0.18f, 1f));
		// every hit blinks the world: a full fifth of a second for something that
		// reached you or sneaked up outside your view, a shorter cut for gunfire
		// heard from across the hall - it is never allowed to go unseen
		Vector3 toAtk = fromWorld - EyePos;
		float atkDist = toAtk.Length();
		float spot = atkDist > 0.01f ? LookDir.Dot(toAtk / atkDist) : 1f;
		bool close = atkDist < 8f || (atkDist < 60f && spot < 0.45f);
		Hud.I?.Dim(close ? 0.21f : 0.13f);
		if (DevArgs.Dev) GD.Print($"[dim] d={atkDist:F1} spot={spot:F2} {(close ? "BLACKOUT" : "DIP")}");
		Fx.ShakeNow(Mathf.Clamp(amount * 0.012f, 0.06f, 0.4f));
		if (!silent) Sound.PlayAt("player_hurt", EyePos, -4f, _r.Float(0.94f, 1.07f));
		Game.I?.NoteHurt();
		if (Health <= 0f) Die(fromWorld);
	}

	/// <summary>A melee hit landed: you lose ground on purpose. Getting shoved back a
	/// step is what keeps a grab survivable - you can re-aim, or run.</summary>
	public void Shove(Vector3 from, float power)
	{
		if (Dead) return;
		Vector3 away = GlobalPosition - from;
		away.Y = 0f;
		if (away.LengthSquared() < 1e-4f) away = -LookDir;
		_vel += away.Normalized() * power;
	}

	public void Heal(float amount)
	{
		if (Dead) return;
		Health = MathF.Min(MaxHealth, Health + amount);
	}

	private void Die(Vector3 fromWorld)
	{
		if (Dead) return;
		Dead = true;
		_deathT = 0f;
		Died?.Invoke();
		Input.MouseMode = Input.MouseModeEnum.Visible;
		Fx.Blood(EyePos + LookDir * 0.3f, LookDir, 22f);
		Sound.PlayAt("player_die", EyePos, 0f, 1f);
		Sound.PlayAt("bone_break", EyePos, -6f, 0.8f);
		Fx.ShakeNow(0.55f);
		Game.I?.PlayerDied();
	}
}
