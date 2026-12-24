using System;
using System.Collections.Generic;
using Godot;

public sealed partial class Game
{
	/// <summary>What the cart is selling this stop: two guns, then powders and patch kit.</summary>
	private void BuildOffers()
	{
		_offers.Clear();
		int tier = Math.Min(3, 1 + (WaveNumber - 1) / 2);
		List<WeaponSpec> pool = new();
		foreach (WeaponSpec w in Specs.Weapons)
			if (w.Tier > 0 && w.Tier <= tier && w.Tier <= 3) pool.Add(w);
		pool.Sort((a, b) => a.Price.CompareTo(b.Price));

		for (int i = 0; i < Mathf2(2, pool.Count); i++)
		{
			WeaponSpec pick = pool[pool.Count == 1 ? 0 : R.Int(pool.Count)];
			pool.Remove(pick);
			WeaponSpec captured = pick;
			_offers.Add(new Offer
			{
				Label = captured.Name + "  " + captured.Damage + "dmg",
				Price = captured.Price,
				Buy = () =>
				{
					_player.Give(captured);
					_hud?.Banner(captured.Name + " IS YOURS", 1.8f);
				}
			});
		}

		_offers.Add(new Offer
		{
			Label = "ALL RESERVES TOPPED UP",
			Price = 320,
			Buy = () =>
			{
				foreach (Player.Slot s in _player.Slots) s.Gun?.Refill();
				_hud?.Banner("POUCHES FULL", 1.6f);
			}
		});
		_offers.Add(new Offer
		{
			Label = "MEDICA" + (_player.MaxHealth > 100f ? " (HURT)" : "KIT  +35 HP"),
			Price = 260,
			Buy = () =>
			{
				_player.Heal(35f);
				Sound.Play2D("pickup_health", -8f, 1f);
			}
		});
		_offers.Add(new Offer
		{
			Label = "SURGICAL KIT   +25 MAX HP",
			Price = 900,
			Buy = () =>
			{
				_player.MaxHealth += 25f;
				_player.Heal(25f);
				Sound.Play2D("unlock", -8f, 1.2f);
			}
		});
		_offers.Add(new Offer
		{
			Label = "RE-LAMP THE HALL",
			Price = 240,
			Buy = () =>
			{
				Lights?.Restore(6, R);
				Lights?.Surge(0.6f);
				_hud?.Banner("LIGHTS BACK ON", 1.6f);
			}
		});
	}

	private static int Mathf2(int a, int b) => Math.Min(a, b);

	private void BuildShopPanel()
	{
		if (_shopLayer != null) return;
		_shopLayer = new CanvasLayer { Name = "Shop", Layer = 70 };
		AddChild(_shopLayer);
		var root = new Control { Name = "Root", MouseFilter = Control.MouseFilterEnum.Ignore };
		root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		_shopLayer.AddChild(root);

		_shopBack = new ColorRect
		{
			Name = "Back",
			Color = new Color(0.03f, 0.035f, 0.04f, 0.9f),
			Size = new Vector2(560, 340),
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		root.AddChild(_shopBack);
		_shopText = new Label { Name = "Lines", MouseFilter = Control.MouseFilterEnum.Ignore };
		_shopText.AddThemeFontSizeOverride("font_size", 19);
		_shopText.AddThemeColorOverride("font_color", new Color(0.92f, 0.9f, 0.85f));
		_shopBack.AddChild(_shopText);
		_shopText.Position = new Vector2(26, 22);
		_shopText.Size = new Vector2(520, 300);
		LayoutShopPanel();
		RefreshShopText();
	}

	private void LayoutShopPanel()
	{
		if (_shopLayer == null) return;
		Vector2 vs = GetViewport().GetVisibleRect().Size;
		_shopBack.Position = new Vector2((vs.X - _shopBack.Size.X) * 0.5f, (vs.Y - _shopBack.Size.Y) * 0.5f);
	}

	private void RefreshShopText()
	{
		if (_shopText == null) return;
		var sb = new System.Text.StringBuilder(512);
		sb.AppendLine("  T H E   C A R T");
		sb.AppendLine("  $" + U.Coin(Coins) + " on you");
		sb.AppendLine("");
		for (int i = 0; i < _offers.Count; i++)
		{
			Offer o = _offers[i];
			string key = i < 5 ? (i + 1).ToString() : "-";
			string state = o.Sold ? "  SOLD" : Coins >= o.Price ? "" : "  (short)";
			sb.AppendLine($"  [{key}] {o.Label,-34}{U.Coin(o.Price),7}{state}");
		}
		sb.AppendLine("");
		sb.AppendLine("  [1-5] BUY      [E] BACK TO THE DARK");
		_shopText.Text = sb.ToString();
	}

	// ---------------------------------------------------------------- bookkeeping

	/// <summary>Every pickup and kill counter funnels through here.</summary>
	public void AddCoins(int cents)
	{
		if (cents <= 0) return;
		Coins += cents;
		_hud?.CoinPulse();
		if (ShopOpen) RefreshShopText();
	}

	public void NoteKill(Enemy e, bool head)
	{
		if (e == null) return;
		Kills++;
		if (head) Headshots++;
		AddCoins((int)MathF.Round(e.K.Payout * (head ? 1.35f : 1f)));
		Sound.Play2D(head ? "headshot" : "ui_move", head ? -14f : -20f, head ? 1.2f : 1.55f);
		_hud?.HitMark(head);
		if (Kills > 0 && Kills % 25 == 0) _hud?.Banner(Kills + " DOWN", 1.6f);
	}

	public void NoteAmmo() => _hud?.Banner("AMMO TOPPED UP", 1.2f);

	public void NoteHurt()
	{
		if (!DevArgs.NoAudio && _player != null && _player.Health < 32f) Sound.Play2D("player_low", -14f, 1f);
	}

	public void PlayerDied()
	{
		if (Stage == Phase.Dead) return;
		Stage = Phase.Dead;
		Over = true;
		_restartT = 7f;
		CloseShop();
		_hud?.Banner("SIGNAL LOST", 6f);
		if (!DevArgs.NoAudio) Music.Play(Music.TrackMenu, -22f);
		Lights?.AllMood(LightRig.Mood.Dying);
		GD.Print($"[SubWay] died on wave {WaveNumber}: ${Coins}, {Kills} kills, {U.Clock((long)(TimeAlive * 1000))}");
	}

	/// <summary>A noise in the station: every biter within earshot turns towards it.</summary>
	public void Hear(Vector3 at, float radius)
	{
		float r2 = radius * radius;
		for (int i = 0; i < Enemy.Live.Count; i++)
		{
			Enemy e = Enemy.Live[i];
			if (e.Dead) continue;
			if (e.GlobalPosition.DistanceSquaredTo(at) > r2) continue;
			e.PointInterestAt(at);
		}
	}

	public void MadeNoise(float amount)
	{
		if (_player != null) Hear(_player.GlobalPosition, 12f + 22f * amount);
	}

	private void Restart()
	{
		GetTree().ReloadCurrentScene();
	}
}
