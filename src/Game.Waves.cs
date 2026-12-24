using System;
using System.Collections.Generic;
using Godot;

public sealed partial class Game
{
	/// <summary>One wave: how many are still queued, how many are on the floor.</summary>
	private sealed class WaveState
	{
		public int Number;
		public int Queued;
		public int Spawned;
		public float SpawnT;
		public float Cadence = 1.15f;
		public Vector3 LastMouth;
		public float ClearT;
	}

	private WaveState _ws = new WaveState();
	private float _intermission;

	public bool WaveActive => _ws.Queued > 0 || AliveCount() > 0;
	public int AliveCount()
	{
		int n = 0;
		for (int i = 0; i < Enemy.Live.Count; i++) if (!Enemy.Live[i].Dead) n++;
		return n;
	}

	public string WaveLine => Stage switch
	{
		Phase.Shop => "CART IN THE STATION",
		Phase.Dead => "SIGNAL LOST",
		_ => WaveNumber <= 0 ? "" : "WAVE " + WaveNumber + "   " + AliveCount() + " LEFT"
	};

	public string TimerLine => Stage switch
	{
		Phase.Shop => ShopOpen ? "SPEND IT   [1-4]   [E] CLOSES"
			: "CART IS HERE - WALK TO IT   [" + MathF.Max(0, (int)MathF.Ceiling(_intermission)) + "s TO ROLL OUT]",
		Phase.Dead => _restartT > 0f ? "RESTARTING IN " + MathF.Ceiling(_restartT) : "RESTARTING",
		_ => _ws.Queued > 0 ? "MORE COMING: " + _ws.Queued : ""
	};

	public void StartWave(int n)
	{
		WaveNumber = Math.Max(1, n);
		_ws = new WaveState { Number = WaveNumber };
		int walkers = 5 + WaveNumber * 3 + WaveNumber * WaveNumber / 2;
		int runners = WaveNumber >= 2 ? 1 + WaveNumber : 0;
		int spitters = WaveNumber >= 3 ? (WaveNumber - 1) / 2 : 0;
		int brutes = WaveNumber >= 4 ? (WaveNumber - 2) / 3 : 0;

		_mix[0] = walkers;
		_mix[1] = runners;
		_mix[2] = spitters;
		_mix[3] = brutes;
		_mixCount = walkers + runners + spitters + brutes;
		_mixTaken = 0;
		_ws.Queued = _mixCount;
		_ws.Cadence = MathF.Max(0.34f, 1.25f - WaveNumber * 0.07f);
		Stage = Phase.Playing;

		Sound.Play2D("wave_start", -4f, 1f);
		Lights?.Surge(1.2f);
		if (WaveNumber > 1) Lights?.BrownOut(1.4f, 3 + WaveNumber / 2, R);
		if (!DevArgs.NoAudio) Music.Play(Music.TrackHorde, -15f);
		_hud?.Banner(WaveNumber == 1 ? "WAVE 1   WASD MOVE, SPACE JUMP, F TORCH" : "WAVE " + WaveNumber,
			WaveNumber == 1 ? 5.2f : 2.6f);
		GD.Print($"[SubWay] wave {WaveNumber}: {_ws.Queued} inbound ({walkers}w {runners}r {spitters}s {brutes}b)");
	}

	/// <summary>Which kind comes next: the mix is drawn from a bag so a wave never feels scripted.</summary>
	private readonly int[] _mix = new int[4];
	private int _mixCount;
	private int _mixTaken;

	private Enemy.Kind NextKind()
	{
		if (_mixTaken >= _mixCount) return Enemy.Kind.Walker;
		int pick = R.Int(_mixCount - _mixTaken);
		int run = 0;
		for (int k = 0; k < 4; k++)
		{
			if (_mix[k] == 0) continue;
			if (run + _mix[k] > pick)
			{
				_mix[k]--;
				_mixTaken++;
				return (Enemy.Kind)k;
			}
			run += _mix[k];
		}
		return Enemy.Kind.Walker;
	}

	private void TickWaves(float dt)
	{
		if (Stage == Phase.Shop)
		{
			if (!ShopOpen) _intermission -= dt;
			if (_intermission <= 0f) EndShop();
			return;
		}
		if (Stage != Phase.Playing) return;

		// drip-feed the horde in from the tunnels
		if (_ws.Queued > 0)
		{
			_ws.SpawnT -= dt;
			if (_ws.SpawnT <= 0f)
			{
				_ws.SpawnT = _ws.Cadence * R.Float(0.65f, 1.5f);
				int burst = _ws.Queued > 24 ? 2 : 1;
				for (int i = 0; i < burst && _ws.Queued > 0; i++) SpawnOne();
			}
		}
		else if (AliveCount() == 0)
		{
			_ws.ClearT += dt;
			if (_ws.ClearT > 1.6f) CompleteWave();
		}
		else _ws.ClearT = 0f;
	}

	private void SpawnOne()
	{
		Enemy.Kind kind = NextKind();
		// most drip out of the tunnels, a good third climbs up onto the platforms behind
		Vector3 pp = _player != null ? _player.GlobalPosition : Vector3.Zero;
		Vector3 at = R.Chance(0.35f) ? World.PickPlatformSpawn(pp, R) : World.PickSpawn(pp, _ws.LastMouth, R);
		_ws.LastMouth = at;
		_ws.Queued--;
		_ws.Spawned++;

		Vector3 jitter = new Vector3(R.Float(-1.2f, 1.2f), 0f, R.Float(-1.2f, 1.2f));
		Enemy e = Enemy.Make(EnemyRoot, kind, at + jitter, 1f + (WaveNumber - 1) * 0.09f, 1f + (WaveNumber - 1) * 0.06f, R);
		e.SetPrey(_player);
		Fx.Steam(at + Vector3.Up * 0.4f, 0.7f);
		Sound.PlayAt("gate_buzz", at, -18f, R.Float(0.85f, 1.1f));
		if (kind == Enemy.Kind.Brute) Sound.PlayAt("zombie_roar", at, -12f, 0.8f);
	}

	private void CompleteWave()
	{
		int bonus = 90 + WaveNumber * 35;
		AddCoins(bonus);
		Sound.Play2D("wave_clear", -6f, 1f);
		if (!DevArgs.NoAudio) Music.Play(Music.TrackCalm, -17f);
		GD.Print($"[SubWay] wave {WaveNumber} cleared, +${bonus}");

		if (DevArgs.NoShop) { StartWave(WaveNumber + 1); return; }

		Stage = Phase.Shop;
		_intermission = 46f;
		Lights?.Restore(3 + WaveNumber / 2, R);
		_hud?.Banner("THE CART IS HERE", 3.2f);
		BringCart();

		// A thrown-down ammo case by the handcart: nobody should face the next wave dry.
		Pickup.Spawn(Pickup.Kind.Ammo, _cartTo + new Vector3(1.6f, 0.4f, MathF.Sign(_cartTo.Z) * 1.1f), R, 0);
	}
}
