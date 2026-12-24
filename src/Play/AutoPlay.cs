using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// A bot for <c>--autoplay</c>. It looks through the player's camera for real: picks the
/// nearest thing it can see, keeps the crosshair on it, bites, sidesteps, reloads when dry,
/// walks the length of the platform, and between waves goes to the handcart and buys the
/// cheapest thing it can afford. It exists so a whole run can be smoke-tested without a
/// person, and so a build can be watched working while something else is being fixed.
/// </summary>
public sealed partial class AutoPlay : Node
{
	private readonly Game _g;
	private readonly Rng _r = new Rng(0x5eed);
	private readonly List<Enemy> _seen = new();
	private PhysicsDirectSpaceState3D _space;
	private Vector3 _wander;
	private float _strafeT = -1f, _buyT, _roamT, _strafe, _squeezeT, _sayT;
	private bool _pressing, _done;

	public AutoPlay(Game g) => _g = g;

	public override void _Process(double delta)
	{
		float dt = (float)Math.Min(delta, 0.1f);
		if (_g.Stage != Game.Phase.Shop) _done = false;
		Player p = _g.Who;
		if (p == null) return;
		if (p.Dead) { p.PuppetRelease(); return; }
		if (_space == null) _space = _g.GetWorld3D()?.DirectSpaceState;

		if (_g.Stage == Game.Phase.Shop) Trade(dt, p);
		else Fight(dt, p);
	}

	// ---------------------------------------------------------------- wave

	private void Fight(float dt, Player p)
	{
		// A soldier with no bullets and a first aid kit in sight has one job.
		Pickup supply = Scavenge(p);
		if (supply != null)
		{
			p.PuppetFire = false;
			p.PuppetAim = supply.GlobalPosition + Vector3.Up * 0.2f;
			Step(p, supply.GlobalPosition, 1f, dt);
			return;
		}

		Enemy foe = ClosestFoe(p);
		if (DevArgs.Dev) Say(dt, p, foe);
		if (foe == null)
		{
			p.PuppetFire = false;
			p.PuppetAim = Wander(p) + Vector3.Up * 0.2f;
			Step(p, _g.Objective(), 1f, dt);
			return;
		}

		Vector3 chest = foe.Chest;
		float range = p.GlobalPosition.DistanceTo(foe.GlobalPosition);
		Weapon gun = p.Gun;
		p.PuppetAim = chest + foe.Velocity * (range * 0.012f);
		p.PuppetFire = range < 34f && Squeeze(dt, gun);

		// Keep a fighting distance, and never stand still next to something with claws.
		if (_strafeT <= 0f)
		{
			_strafeT = _r.Float(0.7f, 1.9f);
			_strafe = _r.Coin() ? _r.Float(0.5f, 1f) : -_r.Float(0.5f, 1f);
		}
		_strafeT -= dt;

		float toward = range > 9f ? 1f : range < 4.5f ? -1f : 0f;
		Step(p, p.GlobalPosition + (foe.GlobalPosition - p.GlobalPosition).Normalized() * 4f
			+ Vector3.Right * _strafe * 4f, toward, dt);

		Weapon w = p.Gun;
		if (w != null && w.Empty && w.Reserve > 0 && !p.Reloading) p.PuppetReload();
	}

	/// <summary>
	/// Automatic rifles fire on a held trigger; a pistol has to be squeezed again. The bot
	/// pretends to have a finger by holding for a heartbeat and letting go.
	/// </summary>
	private bool Squeeze(float dt, Weapon gun)
	{
		if (gun == null) return false;
		_squeezeT -= dt;
		if (gun.Spec.Auto) return true;
		if (_squeezeT > 0f) return _pressing = true;
		if (_squeezeT < -0.06f) _squeezeT = MathF.Max(0.11f, gun.Spec.Interval);
		return _pressing = false;
	}

	/// <summary>The nearest enemy with an unobstructed line to the muzzle.</summary>
	private Enemy ClosestFoe(Player p)
	{
		_seen.Clear();
		foreach (Enemy e in Enemy.Live)
			if (e != null && !e.Dead) _seen.Add(e);
		if (_seen.Count == 0) return null;

		_seen.Sort((a, b) => a.GlobalPosition.DistanceSquaredTo(p.GlobalPosition)
			.CompareTo(b.GlobalPosition.DistanceSquaredTo(p.GlobalPosition)));

		Vector3 muzzle = p.MuzzlePos;
		for (int i = 0; i < _seen.Count && i < 8; i++)
			if (Clear(muzzle, _seen[i].Chest)) return _seen[i];
		return null;
	}

	/// <summary>Walk toward a world point, in the direction the camera is facing.</summary>
	private void Step(Player p, Vector3 to, float scale, float dt)
	{
		Vector3 flat = to - p.GlobalPosition;
		flat.Y = 0f;
		if (flat.LengthSquared() < 0.35f || scale == 0f)
		{
			p.PuppetWish = Vector3.Zero;
			return;
		}
		Vector3 dir = flat.Normalized();
		float yaw = p.Yaw;
		Vector3 fwd = U.DirFromYaw(yaw);
		Vector3 right = new Vector3(fwd.Z, 0f, -fwd.X);
		p.PuppetWish = new Vector3(dir.Dot(right), 0f, dir.Dot(fwd)) * scale;
	}

	private Vector3 Wander(Player p)
	{
		_roamT -= (float)GetProcessDeltaTime();
		if (_roamT <= 0f || p.GlobalPosition.DistanceTo(_wander) < 4f)
		{
			_roamT = _r.Float(4f, 9f);
			Vector3 goal = _g.Objective();
			_wander = goal + new Vector3(_r.Float(-10f, 10f), 0f, _r.Float(-8f, 8f));
		}
		return _wander;
	}

	/// <summary>One line of what the bot is thinking, twice a second in dev builds.</summary>
	private void Say(float dt, Player p, Enemy foe)
	{
		_sayT -= dt;
		if (_sayT > 0f) return;
		_sayT = 0.5f;
		int live = 0;
		foreach (Enemy e in Enemy.Live)
			if (e != null && !e.Dead) live++;
		float dist = foe != null ? p.GlobalPosition.DistanceTo(foe.GlobalPosition) : -1f;
		Weapon w = p.Gun;
		GD.Print($"/ bot: live {live} see {(foe == null ? "-" : dist.ToString("0.0"))}m " +
				 $"mag {(w?.Magazine ?? -1)}/{(w?.Reserve ?? -1)} hp {p.Health:0} " +
				 $"x {p.GlobalPosition.X:0} stage {_g.Stage} wave {_g.WaveNumber} " +
				 $"kills {_g.Kills} coins {_g.Coins}");
	}

	/// <summary>Nothing to shoot with, or bleeding: fetch the nearest box that helps.</summary>
	private Pickup Scavenge(Player p)
	{
		bool dry = p.Gun == null || p.Gun.OutOfAmmo;
		bool hurt = p.Health < p.MaxHealth * 0.55f;
		if ((!dry && !hurt) || _g.PickupRoot == null) return null;

		const int Ammo = (int)Pickup.Kind.Ammo;
		const int Kit = (int)Pickup.Kind.Medkit;
		Pickup best = null;
		float bestD = 3600f;
		foreach (Node c in _g.PickupRoot.GetChildren())
		{
			if (c is not Pickup q || !q.Available) continue;
			int kind = (int)q.ItemType;
			bool wanted = (dry && kind == Ammo) || (hurt && kind == Kit);
			if (!wanted) continue;
			float d = q.GlobalPosition.DistanceSquaredTo(p.GlobalPosition);
			if (d < bestD) { bestD = d; best = q; }
		}
		return best;
	}

	// ---------------------------------------------------------------- trade

	private void Trade(float dt, Player p)
	{
		Vector3 goal = _g.Objective();
		p.PuppetFire = false;
		p.PuppetAim = goal + (Vector3.Up * (_g.ShopOpen ? 1.1f : 0.4f));

		if (!_g.ShopOpen)
		{
			// Done trading for this break: stand clear and let the timer count down.
			if (_done) { p.PuppetWish = Vector3.Zero; return; }
			float far = p.GlobalPosition.DistanceTo(goal);
			Step(p, goal, far > 4f ? 1f : 0f, dt);
			if (far < 6f) _g.Interact();
			return;
		}

		p.PuppetWish = Vector3.Zero;
		_buyT -= dt;
		if (_buyT > 0f) return;
		_buyT = 0.4f;

		int pick = _g.CheapestAffordable();
		if (pick >= 0) { _g.TryBuyAt(pick); return; }
		_done = true;
		_g.Interact();          // leaving the cart is what starts the next wave
	}

	/// <summary>True when nothing solid lies between two world points.</summary>
	private bool Clear(Vector3 from, Vector3 to)
	{
		if (_space == null || from.DistanceSquaredTo(to) < 0.01f) return true;
		var q = PhysicsRayQueryParameters3D.Create(from, to, Geo.LayerWorld);
		return _space.IntersectRay(q).Count == 0;
	}
}
