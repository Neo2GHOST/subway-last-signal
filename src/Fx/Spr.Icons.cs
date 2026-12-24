using System;
using Godot;

/// <summary>Spr: HUD icons drawn with the software canvas.</summary>
public static partial class Spr
{
	internal static class Icons
	{
		private static Color A => new Color(0.55f, 0.95f, 0.85f);
		private static Color B => new Color(0.95f, 0.75f, 0.30f);
		private static Color Rd => new Color(0.92f, 0.32f, 0.26f);

		private static Canv New(int size = 48)
		{
			var c = Canv.Sq(size);
			c.Clear();
			return c;
		}

		public static ImageTexture Ammo()
		{
			var c = New();
			for (int i = 0; i < 3; i++)
			{
				float x = 12 + i * 11;
				c.Rect(x, 18, 7, 18, B);
				c.Circle(x + 3.5f, 18, 3.5f, B, 0.3f);
				c.Rect(x, 12, 7, 7, new Color(B.R * 0.7f, B.G * 0.7f, B.B * 0.6f, 1f));
				c.Rect(x + 1, 36, 5, 3, new Color(0.3f, 0.25f, 0.12f, 1f));
			}
			return c.Tex();
		}

		public static ImageTexture Health()
		{
			var c = New();
			c.Rect(20, 10, 8, 28, Rd);
			c.Rect(10, 20, 28, 8, Rd);
			c.Rect(21, 11, 6, 26, new Color(1f, 0.55f, 0.5f, 1f));
			c.Rect(11, 21, 26, 6, new Color(1f, 0.55f, 0.5f, 1f));
			return c.Tex();
		}

		public static ImageTexture Coin()
		{
			var c = New();
			c.Circle(24, 24, 16, new Color(0.55f, 0.42f, 0.14f, 1f), 0.2f);
			c.Circle(24, 24, 13, B, 0.25f);
			c.Text("C", 18, 15, 3.4f, new Color(0.45f, 0.33f, 0.08f, 1f));
			return c.Tex();
		}

		public static ImageTexture Light()
		{
			var c = New();
			c.Circle(24, 20, 9, new Color(1f, 0.92f, 0.62f, 0.95f), 0.7f);
			for (int i = 0; i < 8; i++)
			{
				float a = i / 8f * U.Tau;
				c.Line(24 + MathF.Cos(a) * 12, 20 + MathF.Sin(a) * 12,
					24 + MathF.Cos(a) * 19, 20 + MathF.Sin(a) * 19, 2f, new Color(1f, 0.9f, 0.55f, 0.75f));
			}
			c.Rect(19, 28, 10, 5, new Color(0.6f, 0.6f, 0.62f, 1f));
			c.Rect(20, 33, 8, 4, new Color(0.45f, 0.45f, 0.47f, 1f));
			return c.Tex();
		}

		/// <summary>Side-profile silhouette: 0 pistol, 1 smg, 2 shotgun, 3 rifle.</summary>
		public static ImageTexture Weapon(int kind)
		{
			var c = New(64);
			var steel = new Color(0.72f, 0.76f, 0.79f, 1f);
			var dark = new Color(0.28f, 0.29f, 0.31f, 1f);
			if (kind == 1)
			{
				c.Rect(10, 26, 34, 9, steel);
				c.Rect(42, 28, 16, 5, dark);
				c.Rect(16, 34, 8, 14, dark);
				c.Rect(24, 33, 7, 9, new Color(0.4f, 0.42f, 0.44f, 1f));
				c.Rect(12, 22, 10, 4, dark);
			}
			else if (kind == 2)
			{
				c.Rect(8, 28, 44, 8, steel);
				c.Rect(10, 37, 40, 6, dark);
				c.Rect(50, 29, 12, 6, new Color(0.5f, 0.36f, 0.18f, 1f));
				c.Rect(14, 34, 9, 12, new Color(0.42f, 0.30f, 0.15f, 1f));
				c.Circle(24, 31, 2.4f, new Color(0.15f, 0.15f, 0.16f, 1f), 0.3f);
			}
			else if (kind == 3)
			{
				c.Rect(6, 27, 48, 7, steel);
				c.Rect(52, 28, 10, 4, dark);
				c.Rect(20, 33, 9, 13, dark);
				c.Rect(30, 32, 8, 6, new Color(0.38f, 0.40f, 0.42f, 1f));
				c.Rect(16, 20, 16, 6, dark);
				c.Rect(18, 22, 12, 2, new Color(0.45f, 0.85f, 0.75f, 0.8f));
			}
			else
			{
				c.Rect(14, 25, 26, 8, steel);
				c.Rect(38, 26, 12, 5, dark);
				c.Rect(16, 32, 9, 15, dark);
				c.Rect(24, 32, 12, 5, dark);
				c.Rect(14, 21, 8, 4, dark);
			}
			return c.Tex();
		}

		public static ImageTexture Melee()
		{
			var c = New();
			c.Line(12, 36, 34, 12, 5f, new Color(0.78f, 0.76f, 0.72f, 1f));
			c.Line(32, 14, 40, 10, 7f, new Color(0.55f, 0.57f, 0.60f, 1f));
			c.Line(10, 34, 16, 40, 6f, new Color(0.35f, 0.24f, 0.14f, 1f));
			return c.Tex();
		}

		public static ImageTexture Grenade()
		{
			var c = New();
			c.Circle(24, 28, 11, new Color(0.32f, 0.40f, 0.28f, 1f), 0.25f);
			c.Rect(20, 14, 8, 6, new Color(0.45f, 0.47f, 0.42f, 1f));
			c.Line(28, 15, 36, 12, 2.6f, new Color(0.6f, 0.62f, 0.58f, 1f));
			return c.Tex();
		}

		public static ImageTexture Armor()
		{
			var c = New();
			c.Line(24, 8, 24, 22, 22f, new Color(0.42f, 0.56f, 0.72f, 1f));
			c.Line(14, 12, 34, 12, 20f, new Color(0.36f, 0.50f, 0.66f, 1f));
			c.Line(24, 12, 24, 34, 16f, new Color(0.52f, 0.68f, 0.84f, 1f));
			return c.Tex();
		}

		public static ImageTexture Speed()
		{
			var c = New();
			for (int i = 0; i < 3; i++) c.Rect(8 + i * 4, 14 + i * 9, 26 - i * 5, 5, A);
			c.Line(34, 24, 42, 30, 3f, A);
			return c.Tex();
		}

		public static ImageTexture Damage()
		{
			var c = New();
			c.Line(14, 8, 22, 22, 6f, Rd);
			c.Line(34, 10, 26, 24, 6f, Rd);
			c.Circle(24, 30, 11, new Color(0.9f, 0.45f, 0.2f, 1f), 0.4f);
			c.Circle(24, 30, 5, new Color(1f, 0.85f, 0.45f, 1f), 0.5f);
			return c.Tex();
		}

		public static ImageTexture Shield()
		{
			var c = New();
			c.Line(24, 8, 24, 22, 20f, new Color(0.50f, 0.80f, 0.95f, 1f));
			c.Line(24, 22, 14, 30, 12f, new Color(0.50f, 0.80f, 0.95f, 1f));
			c.Line(24, 22, 34, 30, 12f, new Color(0.50f, 0.80f, 0.95f, 1f));
			c.Line(14, 30, 24, 40, 8f, new Color(0.35f, 0.62f, 0.80f, 1f));
			c.Line(34, 30, 24, 40, 8f, new Color(0.35f, 0.62f, 0.80f, 1f));
			return c.Tex();
		}

		public static ImageTexture Reload()
		{
			var c = New();
			c.Ring(24, 24, 14, 4f, A);
			c.Line(36, 14, 40, 10, 5f, A);
			c.Circle(24, 24, 4, A, 0.5f);
			return c.Tex();
		}

		public static ImageTexture Headshot()
		{
			var c = New();
			c.Circle(20, 20, 10, new Color(0.9f, 0.86f, 0.78f, 1f), 0.3f);
			c.Rect(26, 24, 14, 4, Rd);
			c.Ring(20, 20, 14, 2f, new Color(0.95f, 0.75f, 0.3f, 0.9f));
			return c.Tex();
		}
	}
}
