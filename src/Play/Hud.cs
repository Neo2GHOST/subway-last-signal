using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// The HUD: crosshair, health, ammo, coins, wave state, damage vignette and the shop
/// screen. Everything is drawn from procedurally painted sprites and flat panels, so the
/// interface stays in the same grimy register as the station. Layout is done in absolute
/// pixels against the viewport every frame, which pins the corners without a forest of
/// containers.
/// </summary>
public sealed partial class Hud : CanvasLayer
{
	public static Hud I;

	private Control _root;
	private Label _hp, _ammo, _weapon, _coins, _wave, _center, _hint, _kills, _timer;
	private ColorRect _hpFill, _hpBack, _ammoBar, _vign, _hitFlash, _lowPulse, _dot, _black;
	private CanvasLayer _blackLayer;
	private TextureRect _crosshair, _scan;
	private readonly List<ColorRect> _slotBox = new();
	private readonly List<Label> _slotName = new();

	private float _vig, _hitMark, _crossKick, _hpShown = 100f, _coinPulse, _dimT;
	private string _centerText = "";
	private float _centerT;
	private string _hintText = "";
	private Vector2 _vs = new Vector2(1600, 900);

	public override void _Ready()
	{
		I = this;
		Layer = 60;
		_root = new Control { Name = "Root", MouseFilter = Control.MouseFilterEnum.Ignore };
		AddChild(_root);

		_vign = Fill(new Color(0.55f, 0.02f, 0.02f, 0f));
		_lowPulse = Fill(new Color(0.45f, 0.01f, 0.01f, 0f));
		_hitFlash = Fill(new Color(1f, 0.9f, 0.84f, 0f));
		_scan = new TextureRect
		{
			Name = "Scan",
			Texture = Spr.Get("scanlines"),
			StretchMode = TextureRect.StretchModeEnum.Tile,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			Modulate = new Color(1f, 1f, 1f, 0.085f)
		};
		_scan.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		_root.AddChild(_scan);

		// the hit blackout lives on its own CanvasLayer directly above everything
		// else: no other panel, shop screen or HUD re-layout can EVER hide it
		_blackLayer = new CanvasLayer { Name = "Blackout", Layer = 90, Visible = false };
		_black = new ColorRect
		{
			Name = "Black",
			Color = new Color(0f, 0f, 0f, 1f),
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		_black.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		_blackLayer.AddChild(_black);
		AddChild(_blackLayer);

		_hpBack = Box(new Vector2(268, 18), new Color(0.05f, 0.06f, 0.07f, 0.78f));
		_hpFill = Box(new Vector2(264, 14), new Color(0.66f, 0.17f, 0.14f, 0.95f));
		_ammoBar = Box(new Vector2(220, 6), new Color(0.78f, 0.7f, 0.42f, 0.9f));
		_dot = Box(new Vector2(3, 3), new Color(1f, 1f, 1f, 0f));

		_hp = Text(26, new Color(0.94f, 0.9f, 0.84f));
		_ammo = Text(32, new Color(0.96f, 0.93f, 0.86f));
		_weapon = Text(14, new Color(0.68f, 0.66f, 0.6f));
		_coins = Text(22, new Color(0.92f, 0.78f, 0.34f));
		_kills = Text(13, new Color(0.58f, 0.58f, 0.56f));
		_wave = Text(19, new Color(0.86f, 0.85f, 0.8f));
		_timer = Text(13, new Color(0.72f, 0.7f, 0.62f));
		_center = Text(44, new Color(0.95f, 0.91f, 0.84f));
		_hint = Text(17, new Color(0.86f, 0.83f, 0.7f));
		_wave.HorizontalAlignment = HorizontalAlignment.Center;
		_timer.HorizontalAlignment = HorizontalAlignment.Center;
		_center.HorizontalAlignment = HorizontalAlignment.Center;
		_hint.HorizontalAlignment = HorizontalAlignment.Center;

		_crosshair = new TextureRect
		{
			Name = "Cross",
			Texture = Spr.Get("crosshair"),
			Size = new Vector2(30, 30),
			StretchMode = TextureRect.StretchModeEnum.KeepCentered,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		_root.AddChild(_crosshair);

		for (int i = 0; i < 3; i++)
		{
			_slotBox.Add(Box(new Vector2(38, 38), new Color(0.07f, 0.08f, 0.09f, 0.66f)));
			_slotName.Add(Text(12, new Color(0.62f, 0.62f, 0.58f)));
		}
		SetProcess(true);
	}

	private ColorRect Fill(Color c)
	{
		var r = new ColorRect { Name = "Fill", Color = c, MouseFilter = Control.MouseFilterEnum.Ignore };
		r.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		_root.AddChild(r);
		return r;
	}

	private ColorRect Box(Vector2 size, Color c)
	{
		var r = new ColorRect { Name = "Box", Size = size, Color = c, MouseFilter = Control.MouseFilterEnum.Ignore };
		_root.AddChild(r);
		return r;
	}

	private Label Text(int px, Color col)
	{
		var l = new Label { Name = "Text", MouseFilter = Control.MouseFilterEnum.Ignore };
		l.AddThemeFontSizeOverride("font_size", px);
		l.AddThemeColorOverride("font_color", col);
		l.AddThemeConstantOverride("outline_size", 6);
		l.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.8f));
		_root.AddChild(l);
		return l;
	}

	// ---------------------------------------------------------------- pokes in

	/// <summary>Red screen thump when the player takes a hit.</summary>
	public void Vignette(float amount) => _vig = MathF.Min(1f, _vig + amount);

	/// <summary>Hard blackout: a hit snaps the world to black for a fifth of a
	/// second (shorter for shots heard from far away), then tears it back.</summary>
	public void Dim(float secs = 0.21f)
	{
		_dimT = MathF.Max(_dimT, secs);
		if (_blackLayer != null && _dimT > 0f) _blackLayer.Visible = true;   // do not wait a frame
	}

	/// <summary>White hit marker plus a soft crosshair bloom.</summary>
	public void HitMark(bool head)
	{
		_hitMark = 1f;
		_crossKick += head ? 1.6f : 0.9f;
	}

	public void KickCrosshair(float amount) => _crossKick += amount * 0.7f;

	public void CoinPulse() => _coinPulse = 1f;

	/// <summary>Big centred text with a fade: "WAVE 3", "THE CART IS HERE", "YOU DIED".</summary>
	public void Banner(string text, float secs = 2.4f)
	{
		_centerText = text ?? "";
		_centerT = secs;
	}

	/// <summary>Small persistent prompt above the crosshair's bottom margin ("[E] BUY").</summary>
	public void Hint(string text) => _hintText = text ?? "";

	public void ShopVisible(bool on)
	{
		_root.Visible = !on;
	}
}
