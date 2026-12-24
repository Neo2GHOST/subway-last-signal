using System;
using System.Collections.Generic;
using Godot;

public sealed partial class Game
{
	private sealed class Offer
	{
		public string Label;
		public int Price;
		public Action Buy;
		public bool Sold;
	}

	private readonly List<Offer> _offers = new();
	private CanvasLayer _shopLayer;
	private Label _shopText;
	private ColorRect _shopBack;
	private Node3D _cart;
	private Vector3 _cartFrom, _cartTo;
	private float _cartT, _cartDur = 3.4f;
	private bool _cartArrived;

	public bool ShopOpen { get; private set; }

	/// <summary>[E] near the handcar: trade. Leaving the cart sends it rolling and starts the horn.</summary>
	public void Interact()
	{
		if (Stage == Phase.Shop && _cart != null && _player != null)
		{
			float d = Flat(_player.GlobalPosition, _cartArrived ? _cart.GlobalPosition : _cartTo);
			if (d < 7.5f)
			{
				if (ShopOpen) EndShop();
				else OpenShop();
				return;
			}
		}
		if (Stage == Phase.Playing && _player != null && _ws.Queued == 0 && AliveCount() > 6)
			_hud?.Hint("HOLD YOUR GROUND");
	}

	/// <summary>Distance along the floor: the cart sits in the trench below the platform.
	/// </summary>
	private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();

	private void ToggleShop()
	{
		if (ShopOpen) CloseShop();
		else OpenShop();
	}

	private void BringCart()
	{
		if (_cart != null) { _cart.QueueFree(); _cart = null; }
		if (_player == null) return;

		// The handcar rolls down the track and stops under the platform edge the player
		// is standing on, so trading means walking to the lip, not down into the trench.
		float zSign = _player.GlobalPosition.Z >= 0f ? 1f : -1f;
		float fromX = _player.GlobalPosition.X < 0f ? L.MinX - 26f : L.MaxX + 26f;
		_cartFrom = new Vector3(fromX, L.TrackY + 0.05f, zSign * (L.TrackHalf + 0.9f));
		_cartTo = new Vector3(U.Clamp(_player.GlobalPosition.X, L.MinX + 8f, L.MaxX - 8f),
			L.TrackY + 0.05f, zSign * (L.TrackHalf - 0.25f));
		_cartT = 0f;
		_cartArrived = false;

		_cart = new Node3D { Name = "Handcar" };
		AddChild(_cart);
		_cart.GlobalPosition = _cartFrom;
		var steel = Mats.Lit(new Color(0.34f, 0.33f, 0.3f), 0.55f, 0.7f);
		var wood = Mats.Lit(new Color(0.35f, 0.26f, 0.17f), 0.85f, 0.02f);
		var lamp = Mats.Emissive(new Color(1f, 0.72f, 0.32f), 2.4f);

		Geo.Box(_cart, new Vector3(0f, 0.34f, 0f), new Vector3(2.1f, 0.16f, 1.25f), wood, "Deck");
		Geo.Box(_cart, new Vector3(0f, 0.12f, 0f), new Vector3(1.9f, 0.16f, 0.28f), steel, "Frame");
		Geo.Box(_cart, new Vector3(0f, 0.74f, -0.5f), new Vector3(1.6f, 0.7f, 0.16f), wood, "Crate");
		Geo.Box(_cart, new Vector3(-0.85f, 0.98f, 0.35f), new Vector3(0.12f, 1.1f, 0.12f), steel, "PumpL");
		Geo.Box(_cart, new Vector3(0.85f, 0.98f, 0.35f), new Vector3(0.12f, 1.1f, 0.12f), steel, "PumpR");
		Geo.Box(_cart, new Vector3(0f, 1.5f, 0f), new Vector3(0.24f, 0.2f, 0.24f), lamp, "Lantern");
		Geo.Cylinder(_cart, new Vector3(0f, 0.6f, 0f), 0.06f, 0.62f, steel, "Axle");
		var light = new OmniLight3D
		{
			Position = new Vector3(0f, 1.6f, 0f),
			LightColor = new Color(1f, 0.74f, 0.4f),
			LightEnergy = 1.6f,
			OmniRange = 9f,
			ShadowEnabled = false
		};
		_cart.AddChild(light);
		Sound.PlayAt("metal_drag", _cartFrom, -14f, 0.9f);
	}

	/// <summary>Public hook for the shop bot and the debug keys.</summary>
	public Player Who => _player;
	public int OfferCount => _offers.Count;

	/// <summary>Buy an offer by chip number; false if the shelf says otherwise.</summary>
	public bool TryBuyAt(int index)
	{
		if (index < 0 || index >= _offers.Count) return false;
		Offer o = _offers[index];
		if (o.Sold || o.Price > Coins) return false;
		Buy(index);
		return true;
	}

	/// <summary>Leave the shop from code, same as pressing E.</summary>
	public void LeaveShop()
	{
		if (ShopOpen) CloseShop();
	}

	/// <summary>Where the bot wants to stand: the handcart when trading, the far mouth otherwise.</summary>
	public Vector3 Objective()
	{
		if (_cartArrived && _cart != null) return _cart.GlobalPosition;
		if (Stage == Phase.Shop && _cart != null) return _cartTo;
		if (World != null && World.Tunnels.Count > 0) return World.Tunnels[^1];
		return new Vector3(L.MaxX - 10f, L.TrackY + 1f, 0f);
	}

	/// <summary>Cheapest offer still on the shelf that the purse can cover, or -1.</summary>
	public int CheapestAffordable()
	{
		int best = -1;
		for (int i = 0; i < _offers.Count; i++)
		{
			Offer o = _offers[i];
			if (o.Sold || o.Price > Coins) continue;
			if (best < 0 || o.Price < _offers[best].Price) best = i;
		}
		return best;
	}

	public override void _Process(double delta)
	{
		float dt = (float)Math.Min(delta, 0.1f);
		TimeAlive += dt;
		TickScreenshot();
		TickWaves(dt);
		TickCart(dt);
		TickPrompt();
		TickShopKeys();

		if (Stage == Phase.Dead)
		{
			_restartT -= dt;
			if (_restartT <= 0f) Restart();
		}
	}

	private void TickCart(float dt)
	{
		if (DevArgs.Flag("trace"))
		{
			_traceT -= dt;
			if (_traceT <= 0f)
			{
				_traceT = 2f;
				GD.Print($"[SubWay] .. stage {Stage} shop {ShopOpen} hold {_intermission:0} " +
						 $"cart {(_cart == null ? "-" : _cart.GlobalPosition.X.ToString("0"))} " +
						 $"{(_player == null ? "-" : _player.GlobalPosition.X.ToString("0"))} " +
						 $"live {AliveCount()} left {_ws.Queued}");
			}
		}
		if (_cart == null) return;
		if (!_cartArrived)
		{
			_cartT += dt;
			float t = U.Clamp(_cartT / _cartDur, 0f, 1f);
			float ease = U.EaseOut(t, 1.6f);
			_cart.GlobalPosition = U.LerpV(_cartFrom, _cartTo, ease) + Vector3.Up * MathF.Sin(_cartT * 22f) * 0.012f * (1f - t);
			_cart.Rotation = new Vector3(MathF.Sin(_cartT * 19f) * 0.01f * (1f - t), _cartFrom.X < _cartTo.X ? 0f : MathF.PI, 0f);
			if (t < 1f && R.Chance(dt * 6f))
			{
				Sound.PlayAt("metal_drag", _cart.GlobalPosition, -18f, R.Float(0.9f, 1.1f));
				Fx.Spark(_cart.GlobalPosition + Vector3.Down * 0.1f, Vector3.Up, 3, 2.4f);
			}
			if (t >= 1f) { _cartArrived = true; Sound.PlayAt("gate_open", _cart.GlobalPosition, -16f, 1.1f); }
		}
		else
		{
			_cart.Rotation = new Vector3(MathF.Sin(TimeAlive * 1.7f) * 0.006f, _cart.Rotation.Y, 0f);
			if (R.Chance(dt * 0.5f)) Sound.PlayAt("amb_drips", _cart.GlobalPosition, -22f, 1f);
		}
	}

	private void TickPrompt()
	{
		if (Stage != Phase.Shop || ShopOpen || _cart == null) { _hud?.Hint(""); return; }
		float d = _player != null ? Flat(_player.GlobalPosition, _cartTo) : 99f;
		_hud?.Hint(d < 7.5f ? "[E] TRADE AT THE CART" : "CART AT " + (_cartTo.X > _player.GlobalPosition.X ? "EAST" : "WEST") + " END OF THE TRACK");
	}

	private void OpenShop()
	{
		if (ShopOpen) return;
		ShopOpen = true;
		BuildOffers();
		BuildShopPanel();
		Music.PauseAll(true);
		Sound.Play2D("shop_open", -8f, 1f);
	}

	private void CloseShop()
	{
		if (!ShopOpen) return;
		ShopOpen = false;
		if (_shopLayer != null) { _shopLayer.QueueFree(); _shopLayer = null; _shopText = null; _shopBack = null; }
		Music.PauseAll(false);
		_hud?.Hint("");
	}

	private void SendCartAway()
	{
		if (_cart == null) return;
		_cart.QueueFree();
		_cart = null;
		_cartArrived = false;
		Sound.PlayAt("metal_drag", _cartTo, -16f, 0.8f);
	}

	private void EndShop()
	{
		CloseShop();
		SendCartAway();
		StartWave(WaveNumber + 1);
	}

	public void Buy(int index)
	{
		if (!ShopOpen || index < 0 || index >= _offers.Count) return;
		Offer o = _offers[index];
		if (o.Sold) { Sound.Play2D("shop_deny", -12f, 1f); return; }
		if (Coins < o.Price) { Sound.Play2D("shop_deny", -10f, 0.9f); return; }

		Coins -= o.Price;
		o.Buy?.Invoke();
		o.Sold = true;
		Sound.Play2D("shop_buy", -6f, 1f);
		RefreshShopText();
	}

	/// <summary>
	/// The digits while the panel is open: [1-5] buys the matching line of the offer,
	/// Esc steps back from the cart. Polled from the process (not an InputMap action)
	/// on purpose, so the keys work even while the player node keeps its own handlers.
	/// </summary>
	private void TickShopKeys()
	{
		if (!ShopOpen) return;
		if (Input.IsKeyPressed(Key.Escape)) { CloseShop(); return; }
		for (int i = 0; i < _offers.Count && i < 5; i++)
		{
			bool down = Input.IsKeyPressed(RowKey(i)) || Input.IsKeyPressed(PadKey(i));
			if (down && !_shopHeld[i]) { _shopHeld[i] = true; Buy(i); }
			else if (!down) _shopHeld[i] = false;
		}
	}

	private readonly bool[] _shopHeld = new bool[5];

	private static Key RowKey(int i) => i switch
	{
		0 => Key.Key1, 1 => Key.Key2, 2 => Key.Key3, 3 => Key.Key4, 4 => Key.Key5, _ => Key.None
	};

	private static Key PadKey(int i) => i switch
	{
		0 => Key.Kp1, 1 => Key.Kp2, 2 => Key.Kp3, 3 => Key.Kp4, 4 => Key.Kp5, _ => Key.None
	};
}
