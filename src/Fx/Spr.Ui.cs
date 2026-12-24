using System;
using Godot;

/// <summary>Spr: HUD / UI textures.</summary>
public static partial class Spr
{
	internal static class Ui
	{
		public static ImageTexture Build(string key) => key switch
		{
			"dot" => Dot(),
			"crosshair" => Crosshair(),
			"grad_v" => GradV(),
			"scanlines" => Scanlines(),
			"noise" => NoiseTile(),
			"vignette" => Vignette(),
			"arrow" => Arrow(),
			"panel" => Panel(),
			"icon_ammo" => Icons.Ammo(),
			"icon_health" => Icons.Health(),
			"icon_coin" => Icons.Coin(),
			"icon_light" => Icons.Light(),
			"icon_pistol" => Icons.Weapon(0),
			"icon_smg" => Icons.Weapon(1),
			"icon_shotgun" => Icons.Weapon(2),
			"icon_rifle" => Icons.Weapon(3),
			"icon_melee" => Icons.Melee(),
			"icon_grenade" => Icons.Grenade(),
			"icon_armor" => Icons.Armor(),
			"icon_speed" => Icons.Speed(),
			"icon_damage" => Icons.Damage(),
			"icon_shield" => Icons.Shield(),
			"icon_reload" => Icons.Reload(),
			"icon_headshot" => Icons.Headshot(),
			_ => null
		};

		public static ImageTexture Dot()
		{
			var c = Canv.Sq(8);
			c.Clear();
			c.Rect(0, 0, 8, 8, Colors.White);
			return c.Tex();
		}

		public static ImageTexture Crosshair()
		{
			var c = Canv.Sq(64);
			c.Clear();
			var col = new Color(0.85f, 1f, 0.92f, 0.9f);
			c.Rect(31, 12, 2, 12, col);
			c.Rect(31, 40, 2, 12, col);
			c.Rect(12, 31, 12, 2, col);
			c.Rect(40, 31, 12, 2, col);
			c.Circle(32, 32, 1.5f, col, 0.4f);
			return c.Tex();
		}

		public static ImageTexture GradV()
		{
			var c = new Canv(4, 64);
			c.Clear();
			for (int y = 0; y < 64; y++)
			{
				float t = 1f - y / 63f;
				for (int x = 0; x < 4; x++) c.Set(x, y, new Color(1, 1, 1, U.Saturate(t)));
			}
			return c.Tex();
		}

		public static ImageTexture Scanlines()
		{
			var c = new Canv(4, 4);
			c.Clear();
			for (int y = 0; y < 4; y++)
				for (int x = 0; x < 4; x++) c.Set(x, y, new Color(1, 1, 1, y < 2 ? 0.5f : 0.0f));
			return c.Tex();
		}

		public static ImageTexture NoiseTile()
		{
			var c = Canv.Sq(64);
			c.Clear();
			for (int y = 0; y < 64; y++)
			{
				for (int x = 0; x < 64; x++)
				{
					float n = U.FbmTile(x / 64f, y / 64f, 4, 16, 0.6f, 17) * 0.5f + 0.5f;
					for (int ch = 0; ch < 3; ch++) { }
					c.Set(x, y, new Color(n, n, n, 1f));
				}
			}
			return c.Tex();
		}

		public static ImageTexture Vignette()
		{
			const int S = 128;
			var c = Canv.Sq(S);
			c.Clear();
			float cx = S * 0.5f, cy = S * 0.5f, R = S * 0.70f;
			for (int y = 0; y < S; y++)
			{
				for (int x = 0; x < S; x++)
				{
					float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
					float d = MathF.Sqrt(dx * dx + dy * dy) / R;
					float a = U.Saturate((d - 0.42f) / 0.62f);
					c.Set(x, y, new Color(0f, 0f, 0f, a * a * 0.92f));
				}
			}
			return c.Tex();
		}

		public static ImageTexture Arrow()
		{
			var c = Canv.Sq(32);
			c.Clear();
			c.Line(16, 4, 4, 24, 4f, Colors.White);
			c.Line(16, 4, 28, 24, 4f, Colors.White);
			return c.BlurAlpha(1, 0.3f).Tex();
		}

		public static ImageTexture Panel()
		{
			var c = new Canv(64, 64);
			c.Clear();
			c.Rect(0, 0, 64, 64, new Color(0.05f, 0.06f, 0.07f, 0.88f));
			c.Rect(0, 0, 64, 2, new Color(0.35f, 0.85f, 0.75f, 0.55f));
			c.Rect(0, 62, 64, 2, new Color(0.10f, 0.20f, 0.19f, 0.5f));
			return c.Tex();
		}
	}
}
