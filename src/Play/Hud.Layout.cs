using System;
using Godot;

public sealed partial class Hud
{
	public override void _Process(double delta)
	{
		float dt = (float)Math.Min(delta, 0.1f);
		_vs = GetViewport() != null ? GetViewport().GetVisibleRect().Size : new Vector2(1600, 900);

		_vig = U.Damp(_vig, 0f, 2.4f, dt);
		_hitMark = U.Damp(_hitMark, 0f, 6.5f, dt);
		_crossKick = U.Damp(_crossKick, 0f, 8.5f, dt);
		_coinPulse = U.Damp(_coinPulse, 0f, 4.5f, dt);
		if (_centerT > 0f) _centerT = MathF.Max(0f, _centerT - dt);

		Player p = Player.I;
		Game g = Game.I;
		float hp = p == null ? 0f : p.Health;
		float max = p == null ? 100f : MathF.Max(1f, p.MaxHealth);
		_hpShown = U.Damp(_hpShown, hp, 11f, dt);

		// ---- top: coins, score, wave state
		_coins.Position = new Vector2(34, 20 - _coinPulse * 4f);
		_kills.Position = new Vector2(36, 50);
		_wave.Position = new Vector2((_vs.X - _wave.Size.X) * 0.5f, 16);
		_timer.Position = new Vector2((_vs.X - _timer.Size.X) * 0.5f, 44);
		if (g != null)
		{
			_coins.Text = "$" + U.Coin(g.Coins);
			_kills.Text = g.Kills + " DOWN   " + g.Headshots + " HEAD";
			_wave.Text = g.WaveLine ?? "";
			_timer.Text = g.TimerLine ?? "";
		}

		// ---- bottom left: health
		_hpBack.Position = new Vector2(34, _vs.Y - 60);
		_hpFill.Position = new Vector2(36, _vs.Y - 58);
		_hp.Position = new Vector2(40, _vs.Y - 92);
		_hp.Text = ((int)MathF.Round(_hpShown)).ToString();
		_hpFill.Size = new Vector2(264f * U.Clamp(hp / max, 0f, 1f), 14);
		float hueracy = U.Saturate(hp / 55f);
		_hpFill.Color = new Color(U.Lerp(0.7f, 0.24f, hueracy), U.Lerp(0.16f, 0.6f, hueracy * hueracy), 0.14f, 0.95f);

		// ---- bottom right: weapon and reserve
		bool any = p != null && p.Gun != null && !p.Dead;
		_ammo.Position = new Vector2(_vs.X - 300, _vs.Y - 96);
		_ammoBar.Position = new Vector2(_vs.X - 260, _vs.Y - 50);
		_weapon.Position = new Vector2(_vs.X - 300, _vs.Y - 32);
		for (int i = 0; i < _slotBox.Count; i++)
		{
			_slotBox[i].Position = new Vector2(_vs.X - 156 + i * 44, _vs.Y - 132);
			_slotName[i].Position = new Vector2(_vs.X - 150 + i * 44, _vs.Y - 126);
		}

		if (p != null)
		{
			Weapon w = p.Gun;
			_ammo.Text = w == null ? "-" : w.Magazine + " / " + w.Reserve;
			_ammo.SelfModulate = w != null && w.Magazine == 0 ? new Color(1f, 0.42f, 0.34f) : new Color(0.96f, 0.93f, 0.86f);
			_weapon.Text = w == null ? "" : w.Spec.Name + ((g != null && g.Busy) ? "   RELOADING" : string.Empty);
			_ammoBar.Size = new Vector2(220f * U.Clamp(w == null ? 0f : (float)w.Magazine / MathF.Max(1, w.Spec.Mag), 0f, 1f), 6);

			for (int i = 0; i < _slotBox.Count; i++)
			{
				bool has = p.Slots.Count > i && p.Slots[i].Gun != null;
				bool on = p.Active == i;
				_slotBox[i].Color = on
					? new Color(0.82f, 0.72f, 0.4f, has ? 0.9f : 0.28f)
					: new Color(0.07f, 0.08f, 0.09f, has ? 0.68f : 0.2f);
				_slotName[i].Text = has ? (i + 1).ToString() : "";
			}

			// ---- crosshair: opens with spread and recoil, closes on the sights
			_crosshair.Visible = !p.Dead;
			float bloom = w == null ? 0f : w.Spec.SpreadDeg * (1f + 2.4f * (1f - p.AdsBlend));
			float size = 20f + bloom * 5.5f + _crossKick * 4.2f;
			_crosshair.Size = new Vector2(size, size);
			_crosshair.Position = new Vector2((_vs.X - size) * 0.5f, (_vs.Y - size) * 0.5f);
			_crosshair.Modulate = new Color(1f, 1f, 1f, U.Lerp(0.9f, 0.3f, p.AdsBlend) * (p.Dead ? 0f : 1f));
		}

		// ---- hit marker
		_dot.Visible = _hitMark > 0.02f;
		if (_dot.Visible)
		{
			_dot.Position = new Vector2(_vs.X * 0.5f - 2f, _vs.Y * 0.5f - 2f);
			_dot.Size = new Vector2(4, 4);
			_dot.Scale = Vector2.One * (1f + _hitMark * 2.2f);
			_dot.Color = new Color(1f, 0.95f, 0.9f, _hitMark);
		}

		// ---- full frame washes
		_vign.Color = new Color(0.55f, 0.02f, 0.02f, _vig * 0.5f);
		_hitFlash.Color = new Color(1f, 0.9f, 0.84f, _hitMark * 0.07f);
		bool low = p != null && !p.Dead && hp < 35f;
		_lowPulse.Color = new Color(0.45f, 0.01f, 0.01f,
			low ? 0.09f + 0.07f * MathF.Sin(System.Environment.TickCount * 0.006f) : 0f);

		// ---- sneak-hit blackout: full black on its own layer, tearing back at the end
		if (_dimT > 0f) _dimT = MathF.Max(0f, _dimT - dt);
		bool blink = _dimT > 0.0005f;
		if (_blackLayer.Visible != blink) _blackLayer.Visible = blink;
		if (blink) _black.Color = new Color(0f, 0f, 0f, U.Clamp(_dimT / 0.045f, 0f, 1f));

		// ---- banners and prompts
		_center.Text = _centerT > 0f ? _centerText : "";
		_center.Position = new Vector2((_vs.X - _center.Size.X) * 0.5f, _vs.Y * 0.3f);
		_center.Modulate = new Color(1f, 1f, 1f, U.Clamp(_centerT * 1.4f, 0f, 1f));
		_hint.Text = _hintText;
		_hint.Position = new Vector2((_vs.X - _hint.Size.X) * 0.5f, _vs.Y - 122);
		_ = any;
	}
}
