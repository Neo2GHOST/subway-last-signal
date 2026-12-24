using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// The dead, in four flavours. They walk, they run, they throw themselves at you.
/// Movement is a kinematic character with whisker avoidance and mutual separation: the
/// station is one long room, so a navigation mesh would be a luxury the frame budget
/// cannot pay for.
/// </summary>
public sealed partial class Enemy : CharacterBody3D
{
	public enum Kind { Walker, Runner, Brute, Spitter }

	public sealed class KindData
	{
		public string Name;
		public float Health, Speed, Damage, Reach;
		public float ChestH = 1.35f, HeadH = 1.62f, Radius = 0.36f;
		public float KnockResist = 1f, Payout = 40;
		public float AttackSec = 1.1f, Windup = 0.42f;
		public bool Ranged;
		public Color Skin = new Color(0.34f, 0.4f, 0.33f);
	}

	public static readonly Dictionary<Kind, KindData> Kinds = new()
	{
		[Kind.Walker] = new KindData { Name = "Shambler", Health = 55f, Speed = 2.25f, Damage = 9f, Reach = 1.55f, Payout = 40 },
		[Kind.Runner] = new KindData { Name = "Sprinter", Health = 34f, Speed = 5.5f, Damage = 6f, Reach = 1.4f, ChestH = 1.22f, HeadH = 1.5f, Radius = 0.3f, KnockResist = 0.6f, Payout = 55, AttackSec = 0.75f, Windup = 0.22f, Skin = new Color(0.38f, 0.36f, 0.3f) },
		[Kind.Brute] = new KindData { Name = "Brute", Health = 330f, Speed = 2.6f, Damage = 27f, Reach = 2.35f, ChestH = 1.85f, HeadH = 2.25f, Radius = 0.62f, KnockResist = 3.4f, Payout = 220, AttackSec = 1.6f, Windup = 0.62f, Skin = new Color(0.3f, 0.33f, 0.28f) },
		[Kind.Spitter] = new KindData { Name = "Bile", Health = 78f, Speed = 2.9f, Damage = 12f, Reach = 13f, ChestH = 1.3f, HeadH = 1.55f, Radius = 0.34f, KnockResist = 0.9f, Payout = 95, AttackSec = 2.4f, Windup = 0.55f, Ranged = true, Skin = new Color(0.36f, 0.42f, 0.24f) }
	};

	public static readonly List<Enemy> Live = new();

	public Kind Type;
	public WeaponSpec DropWeapon;
	public KindData K;
	public float Health, MaxHealth;
	public float DamageScale = 1f, SpeedScale = 1f;
	public bool Dead;
	public float Age;

	internal Rng _r = new Rng(3);
	internal Player _prey;
	internal Vector3 _interest;
	internal Vector3 _vel;
	internal float _attackT, _windup, _stagger, _moanT, _stepT, _facing, _lungeT;
	internal bool _lunge;
	internal bool _stray;                                 // loiters before it starts hunting
	internal float _roamT, _hasteT, _huntR;               // roam mood, fresh-hunt rush, bite radius
	internal Vector3 _roamTo;
	internal float _hopCd, _hopT, _stuckT, _prevSpeed;    // the platform-leaping rig
	internal float _orbit;                                // which way this one circles prey
	internal float _shoutT, _shoutDur, _nextShout;        // random arms-up roars
	internal Node3D _body;

	public Vector3 Chest => GlobalPosition + Vector3.Up * (K?.ChestH ?? 1.3f);
	public Vector3 Head => GlobalPosition + Vector3.Up * (K?.HeadH ?? 1.6f);
	public bool IsHead(Vector3 world) =>
		!Dead && world.Y > GlobalPosition.Y + (K?.HeadH ?? 1.6f) - 0.26f;

	/// <summary>Build one and drop it at a tunnel mouth.</summary>
	public static Enemy Make(Node3D parent, Kind kind, Vector3 at, float hpScale, float dmgScale, Rng r)
	{
		var e = new Enemy { Name = "Enemy_" + kind, Type = kind, K = Kinds[kind] };
		e.MaxHealth = e.K.Health * hpScale;
		e.Health = e.MaxHealth;
		e.DamageScale = dmgScale;
		e._r = new Rng(r.Int(1 << 30));
		e.SpeedScale = r.Float(0.92f, 1.08f);
		e._interest = at;
		// about half of them loiter at first: drifting blindly around the station until
		// the prey wanders close, a stray sound lands, they get shot, or the mood dies
		e._stray = e._r.Chance(0.5f);
		if (e._stray)
		{
			e._roamT = e._r.Float(12f, 40f);
			e._huntR = e._r.Float(7f, 12f);
		}
		e._orbit = e._r.Chance(0.5f) ? 1f : -1f;
		e._body = new Node3D { Name = "Body" };
		e.AddChild(e._body);
		e.BuildModel();
		// Added last: _Ready reads K, and Godot runs it the moment we join the tree.
		parent.AddChild(e);
		e.GlobalPosition = at;
		for (int i = Live.Count - 1; i >= 0; i--)
			if (!GodotObject.IsInstanceValid(Live[i])) Live.RemoveAt(i);
		Live.Add(e);
		e.Appearance();
		return e;
	}

	public override void _Ready()
	{
		CollisionLayer = Geo.LayerEnemy;
		CollisionMask = Geo.LayerWorld | Geo.LayerEnemy | Geo.LayerPlayer;
		AddChild(new CollisionShape3D
		{
			Shape = new CapsuleShape3D { Radius = K.Radius, Height = K.HeadH + 0.18f },
			Position = new Vector3(0f, (K.HeadH + 0.18f) * 0.5f, 0f)
		});
		SetPhysicsProcess(true);
	}

	/// <summary>A run ending frees the whole tree behind its back: never leave a
	/// dead reference in the static roster for the next run to trip over.</summary>
	public override void _ExitTree()
	{
		Live.Remove(this);
	}

	public void SetPrey(Player p) => _prey = p;

	/// <summary>A noise turns the head; for a loiterer it also kills most of the roaming mood.</summary>
	public void PointInterestAt(Vector3 at)
	{
		_interest = at;
		if (_stray) _roamT = MathF.Min(_roamT, _r.Float(0f, 2f));
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)Math.Min(delta, 1.0 / 25.0);
		TickFlash(dt);
		Age += dt;
		if (Dead) { TickCorpse(dt); return; }

		WanderThink(dt);   // the half that has not clocked you yet drifts around blind

		Vector3 target = _stray ? _roamTo : _prey != null && !_prey.Dead ? _prey.GlobalPosition : _interest;
		Vector3 toMe = target - GlobalPosition;
		toMe.Y = 0f;
		float dist = toMe.Length();

		if (_stagger > 0f) _stagger = MathF.Max(0f, _stagger - dt);
		_attackT = MathF.Max(0f, _attackT - dt);
		if (_lunge) { _lungeT -= dt; if (_lungeT <= 0f) _lunge = false; }
		ShoutThink(dt, dist);

		bool inReach = !_stray && _shoutT <= 0f && dist < K.Reach && (!K.Ranged || dist > 3f);
		if (inReach && _stagger <= 0f && Age > 0.4f) Attack(dt, target);
		else Walk(dt, toMe, dist);

		Moan(dt, dist);
	}
}
