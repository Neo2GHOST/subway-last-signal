using System;
using Godot;

/// <summary>Every one-shot in the game, synthesised from primitives.</summary>
public static class SfxFactory
{
	public static AudioStreamWav Get(string key) => key switch
	{
		"pistol_fire" => PistolFire(),
		"smg_fire" => SmgFire(),
		"shotgun_fire" => ShotgunFire(),
		"rifle_fire" => RifleFire(),
		"reload_pick" => MagOut(),
		"reload_insert" => MagIn(),
		"reload_chamber" => Chamber(),
		"dryfire" => DryFire(),
		"melee" => MeleeSwing(),
		"melee_hit" => MeleeHit(),
		"hit_flesh" => HitFlesh(),
		"hit_concrete" => HitConcrete(),
		"hit_metal" => HitMetal(),
		"hit_glass" => HitGlass(),
		"headshot" => Headshot(),
		"zombie_die" => ZombieDie(),
		"zombie_pain" => ZombiePain(),
		"zombie_growl" => ZombieGrowl(),
		"zombie_roar" => BruteRoar(),
		"zombie_step" => ZombieStep(),
		"brute_step" => BruteStep(),
		"brute_swing" => BruteSwing(),
		"brute_slam" => BruteSlam(),
		"player_hurt" => PlayerHurt(),
		"player_low" => LowHealth(),
		"pickup_ammo" => PickupAmmo(),
		"pickup_health" => PickupHealth(),
		"pickup_coin" => PickupCoin(),
		"shop_open" => ShopOpen(),
		"shop_buy" => ShopBuy(),
		"shop_deny" => ShopDeny(),
		"ui_move" => UiMove(),
		"ui_accept" => UiAccept(),
		"wave_start" => WaveStart(),
		"wave_clear" => WaveClear(),
		"gate_buzz" => GateBuzz(),
		"gate_open" => GateOpen(),
		"light_on" => LightSwitch(false),
		"light_off" => LightSwitch(true),
		"flashlight" => Flashlight(),
		"transform" => TransformSound(),
		"unlock" => Unlock(),
		"metal_drag" => MetalDrag(),
		"steam" => Steam(),
		"water_drop" => WaterDrop(),
		"debris" => Debris(),
		"power" => PowerUp(),
		"amb_hum" => AmbHum(),
		"amb_tunnel" => AmbTunnel(),
		"amb_drips" => AmbDrips(),
		"amb_far" => AmbFar(),
		"music_menu" => MusicTrack.Menu(),
		"music_calm" => MusicTrack.Calm(),
		"music_tense" => MusicTrack.Tense(),
		"music_horde" => MusicTrack.Horde(),
		_ => null
	};

	// ------------------------------------------------------------------ guns

	/// <summary>Shared gunshot recipe: click + body sweep + crack + tail rumble.</summary>
	private static AudioStreamWav Gun(double dur, double f0, double f1, double body, double crack,
		double tail, double tailAmp, double lowcut, double drive, double noiseCut)
	{
		var a = Ab.Of(dur);
		a.Click(0.0, 0.85, 0.75, 0.0035);
		a.Sin(f0, f1, 0.0, dur * 0.42, body, 0.55, 0, 0.0008, 2.1);
		a.Noise(0.0, dur * 0.3, crack, noiseCut, 2.6);
		a.Noise(dur * 0.16, tail, tailAmp, 260, 1.25);
		a.Sin(f1 * 0.4, 34, 0.004, tail * 0.8, body * 0.5, 0.8, 0, 0.004, 1.5);
		a.Lowpass(lowcut, 2).Highpass(58).SoftClip(drive).Normalize(0.9f);
		return a.Wav();
	}

	public static AudioStreamWav PistolFire() => Gun(0.30, 330, 96, 0.95, 0.62, 0.2, 0.22, 9800, 2.3, 5600);
	public static AudioStreamWav SmgFire() => Gun(0.20, 400, 130, 0.72, 0.5, 0.11, 0.16, 10500, 2.0, 6500);

	public static AudioStreamWav ShotgunFire()
	{
		var a = Ab.Of(0.62);
		a.Click(0.0, 1.0, 0.55, 0.006);
		a.Sin(210, 46, 0.0, 0.2, 1.0, 0.45, 0, 0.001, 2.3);
		a.Noise(0.0, 0.1, 0.85, 3400, 2.2);
		a.Noise(0.03, 0.5, 0.34, 190, 1.15);
		a.Sin(90, 30, 0.01, 0.42, 0.6, 0.7, 0, 0.002, 1.6);
		// mechanical bolt tick just after the shot
		a.Click(0.13, 0.18, 0.9, 0.004);
		a.Ping(0.14, 1750, 0.06, 0.1, 2, 0.8);
		a.Lowpass(9200, 2).Highpass(46).SoftClip(2.9).Normalize(0.93f);
		return a.Wav();
	}

	public static AudioStreamWav RifleFire()
	{
		var a = Ab.Of(0.5);
		a.Click(0.0, 1.0, 0.85, 0.0025);
		a.Sin(520, 180, 0.0, 0.06, 0.8, 0.5, 0, 0.0006, 2.6);
		a.Noise(0.0, 0.045, 0.7, 8500, 3.0);
		// sharp supersonic crack that arrives late
		a.Noise(0.028, 0.09, 0.42, 4200, 1.6);
		a.Sin(150, 42, 0.02, 0.3, 0.55, 0.75, 0, 0.003, 1.5);
		a.Lowpass(11500, 2).Highpass(62).SoftClip(2.6).Normalize(0.92f);
		return a.Wav();
	}

	// -------------------------------------------------------------- mechanics

	public static AudioStreamWav MagOut()
	{
		var a = Ab.Of(0.28);
		a.Click(0.01, 0.45, 0.35, 0.012);
		a.Ping(0.012, 620, 0.08, 0.3, 3);
		a.Noise(0.03, 0.12, 0.18, 2600, 2.2);
		a.Sin(180, 120, 0.02, 0.06, 0.16, 1, 0, 0.002, 2);
		a.Highpass(160).Normalize(0.7f);
		return a.Wav();
	}

	public static AudioStreamWav MagIn()
	{
		var a = Ab.Of(0.34);
		a.Noise(0.0, 0.05, 0.3, 1800, 2.0);
		a.Click(0.055, 0.8, 0.4, 0.01);
		a.Ping(0.06, 430, 0.11, 0.45, 3);
		a.Sin(150, 88, 0.05, 0.09, 0.4, 1, 0, 0.001, 2.4);
		a.Highpass(120).SoftClip(1.6).Normalize(0.78f);
		return a.Wav();
	}

	public static AudioStreamWav Chamber()
	{
		var a = Ab.Of(0.32);
		a.Click(0.0, 0.55, 0.75, 0.007);
		a.Ping(0.002, 1450, 0.07, 0.3, 4, 0.9);
		a.Noise(0.014, 0.035, 0.22, 5200, 2.6);
		a.Click(0.075, 0.7, 0.45, 0.009);
		a.Ping(0.076, 980, 0.09, 0.34, 3, 0.9);
		a.Highpass(200).Normalize(0.8f);
		return a.Wav();
	}

	public static AudioStreamWav DryFire()
	{
		var a = Ab.Of(0.16);
		a.Click(0.0, 0.5, 0.9, 0.004);
		a.Ping(0.001, 2400, 0.035, 0.22, 2, 1.4);
		a.Highpass(400).Normalize(0.55f);
		return a.Wav();
	}

	public static AudioStreamWav MeleeSwing()
	{
		var a = Ab.Of(0.32);
		a.Noise(0.02, 0.19, 0.3, 720, 1.5);
		a.Sin(320, 140, 0.05, 0.14, 0.12, 1.4, 0, 0.02, 1.2);
		a.Highpass(120).Normalize(0.5f);
		return a.Wav();
	}

	public static AudioStreamWav MeleeHit()
	{
		var a = Ab.Of(0.4);
		a.Click(0.0, 0.9, 0.6, 0.005);
		a.Sin(190, 62, 0.0, 0.13, 0.75, 0.7, 0, 0.001, 2.2);
		a.Ping(0.0, 780, 0.09, 0.26, 3);
		a.Noise(0.0, 0.06, 0.35, 1400, 2.4);
		a.Lowpass(7000, 1).Highpass(90).SoftClip(2.0).Normalize(0.85f);
		return a.Wav();
	}

	// ------------------------------------------------------------------ impacts

	private static Rng Sfx => U.Rand;

	public static AudioStreamWav HitFlesh()
	{
		var a = Ab.Of(0.34);
		a.Noise(0.0, 0.055, 0.62, 950, 2.4);
		a.Sin(150, 58, 0.0, 0.1, 0.5, 0.8, 0, 0.001, 2.2);
		a.Ping(0.004, 260, 0.07, 0.16, 2, 1.4);
		a.Lowpass(4200, 2).Highpass(80).Normalize(0.8f);
		return a.Wav();
	}

	public static AudioStreamWav HitConcrete()
	{
		var a = Ab.Of(0.42);
		a.Click(0.0, 0.8, 0.85, 0.004);
		a.Noise(0.0, 0.075, 0.7, 6200, 2.8);
		a.Noise(0.02, 0.3, 0.16, 900, 1.4);
		a.Sin(240, 90, 0.0, 0.06, 0.3, 0.9, 0, 0.001, 2.4);
		a.Lowpass(9500, 1).Highpass(140).Normalize(0.82f);
		return a.Wav();
	}

	public static AudioStreamWav HitMetal()
	{
		var a = Ab.Of(0.62);
		a.Click(0.0, 0.7, 0.9, 0.003);
		a.Ping(0.0, 1180, 0.26, 0.4, 6, 1.1);
		a.Ping(0.001, 2630, 0.14, 0.2, 3, 1.4);
		a.Noise(0.0, 0.03, 0.4, 9000, 3.2);
		a.Highpass(220).Normalize(0.8f);
		return a.Wav();
	}

	public static AudioStreamWav HitGlass()
	{
		var a = Ab.Of(0.75);
		a.Click(0.0, 0.55, 0.95, 0.002);
		for (int i = 0; i < 9; i++)
		{
			double t = 0.01 + Sfx.Val * 0.42;
			a.Ping(t, 1800 + Sfx.Float(3400), 0.09 + Sfx.Val * 0.13, 0.16, 2, 2.2);
		}
		a.Noise(0.0, 0.05, 0.3, 11000, 3.4);
		a.Highpass(500).Normalize(0.72f);
		return a.Wav();
	}

	public static AudioStreamWav Headshot()
	{
		var a = Ab.Of(0.4);
		a.Click(0.0, 1.0, 0.95, 0.003);
		a.Sin(420, 140, 0.0, 0.075, 0.8, 0.6, 0, 0.0008, 2.4);
		a.Noise(0.0, 0.05, 0.55, 7000, 3.0);
		a.Ping(0.003, 3100, 0.07, 0.16, 2, 2.0);
		a.Lowpass(11000, 1).Highpass(180).SoftClip(2.2).Normalize(0.86f);
		return a.Wav();
	}

	// ------------------------------------------------------------------ voices

	/// <summary>Growling voice: sawtooth fundamental + throat formants + breath.</summary>
	// ------------------------------------------------------------------ voices
	/// <summary>
	/// A little throat for the dead. A glottal pulse (pitch glide, per-cycle jitter,
	/// creaky fry tail) feeds five vocal-tract resonators: three formants that drift
	/// like a moving jaw, plus a second distorted "scream" pulse at 2.5x pitch driven
	/// through the upper two - their beating is the rasp. Aspiration hiss rides the
	/// closure slams and a tanh pre-clip smeares on fresh harmonics, so the energy
	/// spreads across 300-6000 Hz like a real cry instead of humming in the bass.
	/// Voices carry formants, not fundamentals: the pulse only feeds them.
	/// </summary>
	private static AudioStreamWav Voice(double dur, double fStart, double fPeak, double fEnd,
		double f1, double f2, double f3, double vowel, double breath, double wobble, int seed)
	{
		var a = Ab.Of(dur);
		Rng r = new Rng(seed);
		double rate = Ab.Rate;

		static double Resonator(ref double re, ref double im, double x, double f, double bw, double rate)
		{
			double th = 2.0 * Math.PI * Math.Min(f, rate * 0.42) / rate;
			double rho = Math.Exp(-Math.PI * bw / rate);
			double cos = Math.Cos(th), sin = Math.Sin(th);
			double nre = rho * (re * cos - im * sin);
			double nim = rho * (re * sin + im * cos) + (1.0 - rho) * x;
			re = nre; im = nim;
			return im;
		}
		static double Pulse(ref double phase, double f, double rate, double loud)
		{
			phase += 2.0 * Math.PI * f / rate;
			if (phase >= 2.0 * Math.PI) phase -= 2.0 * Math.PI;
			double pw = phase / (2.0 * Math.PI);
			return (pw < 0.28
				? -Math.Sin(pw / 0.28 * 1.5708) * 0.5
				: Math.Sin((pw - 0.28) / 0.72 * 3.1416)) * loud;
		}

		double reA = 0, imA = 0, reB = 0, imB = 0, reC = 0, imC = 0;
		double reS = 0, imS = 0, reT = 0, imT = 0;
		double phase = 0, sPhase = 0, wPh = 0, jP = 1.0, cycleLoud = 1, hissLp = 0;

		for (int i = 0; i < a.Cap; i++)
		{
			double t = i / rate;
			double tt = t / dur;

			// pitch arc: wound-up snarl, then the wind leaves it; jitter never repeats
			double f = tt < 0.18
				? fStart + (fPeak - fStart) * (tt / 0.18)
				: fPeak + (fEnd - fPeak) * Math.Pow((tt - 0.18) / 0.82, 0.85);
			wPh += 2.0 * Math.PI * wobble / rate;
			jP += (1.0 + (r.Val * 2.0 - 1.0) * 0.10 - jP) * 0.03;
			jP = Math.Clamp(jP, 0.82, 1.22);
			bool creak = tt > 0.6 && ((i / 97) & 3) == 0;
			double fEff = Math.Max(22, f * jP * (1.0 + 0.06 * Math.Sin(wPh))) * (creak ? 0.5 : 1.0);

			if (phase + 2.0 * Math.PI * fEff / rate >= 2.0 * Math.PI)
				cycleLoud = 0.62 + 0.55 * r.Val;   // no two cycles identical
			double src = Pulse(ref phase, fEff, rate, cycleLoud);

			// scream register: 2.5x pitch flickered like a tearing larynx, beaten
			// through the upper tract against the normal pulse - that beat is the rasp
			double src2 = Pulse(ref sPhase, Math.Min(9000.0, fEff * 2.5), rate, 1.0);
			src2 *= 0.55 + 0.45 * Math.Abs(Math.Sin(t * (17.0 + 9.0 * (fStart / 200.0))));

			// the tract: resonances that crawl against each other like a jaw moving
			double drift = 1.0 + vowel * 0.22 * Math.Sin(t * 2.3 + seed * 0.7);
			double fa = f1 * drift, fb = f2 * (2.0 - drift), fc = f3 * (2.0 - drift);
			double voice =
				1.9 * Resonator(ref reA, ref imA, src, fa, 90, rate)                // chest vowel
				+ 2.7 * Resonator(ref reB, ref imB, src, fb, 130, rate)             // the cry band
				+ 2.5 * Resonator(ref reC, ref imC, src, fc, 250, rate)             // the rasp band
				+ 3.4 * Resonator(ref reS, ref imS, src2, fb * 1.02, 160, rate)     // scream vowel
				+ 3.0 * Resonator(ref reT, ref imT, src2, fc * 1.12, 380, rate);    // scream rasp

			// aspiration: breath escaping the fold closure, brightest right after a slam
			double n = r.Val * 2.0 - 1.0;
			hissLp += (n - hissLp) * 0.28;
			double asp = (n - hissLp) * (0.30 + 0.9 * Math.Abs(src)) * breath;

			// loudness: breathy bell, slow wobble, a little grind
			double env = Math.Sin(Math.PI * Math.Pow(Math.Min(1.0, tt * 1.02), 0.8));
			env *= 0.82 + 0.18 * Math.Sin(wPh * 1.7 + Math.Sin(t * 23.0) * 0.3);
			double s = (voice + src * 0.28 + asp) * env;
			s = Math.Tanh(s * 1.35) * 0.78;   // pre-clip smears fresh harmonics everywhere
			a[i] += (float)s;
		}
		a.Highpass(95).Highpass(95).Lowpass(7500).SoftClip(1.35).Fade(0.015f, 0.06f).Normalize(0.85f);
		return a.Wav();
	}

	// two throats per sound, imperfectly in tune: the beating they beat against
	// each other sells "crowd of rotten lungs" better than any filter can
	public static AudioStreamWav ZombieGrowl()
	{
		var a = Ab.Of(1.05);
		a.Add(AbWav(Voice(0.9, 132, 104, 60, 500, 1500, 2700, 0.9, 0.5, 5.5, 11)), 0, 1.0);
		a.Add(AbWav(Voice(0.78, 197, 155, 88, 640, 1950, 3200, 1.1, 0.3, 7.5, 12)), 0.15, 0.45);
		a.Add(AbWav(Voice(0.4, 74, 62, 46, 300, 880, 1650, 0.5, 0.2, 3.0, 14)), 0.55, 0.4);
		a.Lowpass(6000).Highpass(110).SoftClip(1.5).Normalize(0.94f);
		return a.Wav();
	}

	public static AudioStreamWav ZombiePain()
	{
		var a = Ab.Of(0.62);
		a.Add(AbWav(Voice(0.5, 240, 430, 140, 780, 1800, 2900, 1.25, 0.6, 7.0, 23)), 0, 1.0);
		a.Add(AbWav(Voice(0.42, 355, 640, 210, 950, 2200, 3400, 1.5, 0.4, 9.0, 27)), 0.05, 0.4);
		a.Lowpass(7000).Highpass(150).SoftClip(1.4).Normalize(0.93f);
		return a.Wav();
	}

	public static AudioStreamWav ZombieDie()
	{
		var a = Ab.Of(1.6);
		a.Add(AbWav(Voice(1.35, 230, 270, 40, 620, 1500, 2650, 0.7, 0.7, 4.2, 31)), 0, 1.0);
		a.Add(AbWav(Voice(0.9, 115, 96, 44, 420, 1050, 1900, 0.5, 0.35, 3.0, 34)), 0.5, 0.55);   // the drop
		a.Add(AbWav(Voice(0.5, 80, 68, 42, 320, 760, 1400, 0.4, 0.6, 2.2, 37)), 1.05, 0.45);     // final gurgle
		a.Noise(0.55, 0.7, 0.22, 1900, 1.2);
		a.Sin(84, 34, 0.9, 0.5, 0.22, 0.8, 0, 0.02, 1.4);
		a.Lowpass(5200).Highpass(105).Normalize(0.9f);
		return a.Wav();
	}

	public static AudioStreamWav BruteRoar()
	{
		var a = Ab.Of(2.3);
		a.Add(AbWav(Voice(1.9, 92, 128, 50, 420, 1080, 2100, 0.55, 0.5, 3.6, 41)), 0.02, 1.0);
		a.Add(AbWav(Voice(1.75, 150, 196, 70, 600, 1500, 2800, 0.8, 0.35, 5.2, 43)), 0.1, 0.65);
		a.Sin(56, 34, 0.1, 1.7, 0.34, 0.75, 0, 0.05, 1.2);
		a.Noise(0.12, 1.5, 0.3, 2400, 1.1);
		a.Lowpass(5600).Highpass(70).SoftClip(1.6).Normalize(0.96f);
		return a.Wav();
	}

	/// <summary>Bridge: wrap a finished wav as a builder so it can be layered.</summary>
	private static Ab AbWav(AudioStreamWav w)
	{
		int n = w.Data.Length / 2;
		var a = Ab.Of(n / (float)Ab.Rate + 0.01f);
		for (int i = 0; i < n; i++)
		{
			short s = (short)(w.Data[i * 2] | (w.Data[i * 2 + 1] << 8));
			a[i] = s / 32000f;
		}
		return a;
	}

	// ---------------------------------------------------------------- footsteps

	public static AudioStreamWav ZombieStep()
	{
		var a = Ab.Of(0.3);
		a.Noise(0.0, 0.07, 0.35, 1100, 2.6);
		a.Sin(120, 60, 0.0, 0.06, 0.3, 1, 0, 0.001, 2.4);
		a.Click(0.002, 0.12, 0.3, 0.006);
		a.Highpass(90).Lowpass(5200, 1).Normalize(0.55f);
		return a.Wav();
	}

	public static AudioStreamWav BruteStep()
	{
		var a = Ab.Of(0.55);
		a.Sin(96, 38, 0.0, 0.16, 0.75, 0.6, 0, 0.001, 2.4);
		a.Noise(0.0, 0.1, 0.4, 700, 2.2);
		a.Ping(0.01, 155, 0.2, 0.16, 2, 1.2);
		a.Lowpass(2600, 2).Highpass(42).Normalize(0.8f);
		return a.Wav();
	}

	public static AudioStreamWav BruteSwing()
	{
		var a = Ab.Of(0.5);
		a.Noise(0.0, 0.28, 0.34, 480, 1.2);
		a.Sin(260, 90, 0.05, 0.22, 0.16, 1.5, 0, 0.03, 1.1);
		a.Highpass(70).Normalize(0.55f);
		return a.Wav();
	}

	public static AudioStreamWav BruteSlam()
	{
		var a = Ab.Of(0.9);
		a.Sin(140, 33, 0.0, 0.3, 1.0, 0.45, 0, 0.001, 2.4);
		a.Noise(0.0, 0.12, 0.75, 1600, 2.4);
		a.Noise(0.05, 0.6, 0.24, 420, 1.15);
		a.Ping(0.01, 620, 0.14, 0.18, 3, 1.2);
		a.Lowpass(6000, 2).Highpass(38).SoftClip(2.6).Normalize(0.95f);
		return a.Wav();
	}

	public static AudioStreamWav PlayerHurt()
	{
		var a = Ab.Of(0.6);
		a.Sin(200, 96, 0.0, 0.18, 0.5, 0.8, 5, 0.002, 1.8);
		a.Noise(0.0, 0.09, 0.4, 900, 2.2);
		a.Lowpass(1800, 2).Highpass(120).Normalize(0.62f);
		return a.Wav();
	}

	public static AudioStreamWav LowHealth()
	{
		var a = Ab.Of(0.85);
		a.Ping(0.0, 118, 0.4, 0.5, 3, 1.1);
		a.Ping(0.26, 96, 0.42, 0.36, 3, 1.1);
		a.Sin(70, 52, 0.0, 0.6, 0.24, 1, 0, 0.02, 1.3);
		a.Lowpass(900, 2).Normalize(0.6f);
		return a.Wav();
	}

	// ------------------------------------------------------------- pickups / ui

	public static AudioStreamWav PickupAmmo()
	{
		var a = Ab.Of(0.32);
		a.Click(0.0, 0.28, 0.6, 0.004);
		a.Ping(0.0, 880, 0.1, 0.22, 3, 1.6);
		a.Ping(0.05, 1320, 0.1, 0.16, 2, 1.8);
		a.Sin(420, 660, 0.0, 0.08, 0.1, 1, 4, 0.004, 1.6);
		a.Highpass(200).Normalize(0.6f);
		return a.Wav();
	}

	public static AudioStreamWav PickupHealth()
	{
		var a = Ab.Of(0.6);
		a.Sin(330, 494, 0.0, 0.16, 0.16, 1, 4, 0.01, 1.2);
		a.Sin(494, 660, 0.14, 0.22, 0.13, 1, 4, 0.01, 1.2);
		a.Ping(0.0, 660, 0.3, 0.1, 3, 2.2);
		a.Lowpass(4200, 1).Highpass(180).Normalize(0.5f);
		return a.Wav();
	}

	public static AudioStreamWav PickupCoin()
	{
		var a = Ab.Of(0.42);
		a.Ping(0.0, 1560, 0.14, 0.2, 3, 2.2);
		a.Ping(0.035, 2340, 0.16, 0.15, 2, 2.4);
		a.Click(0.0, 0.16, 0.9, 0.003);
		a.Highpass(500).Normalize(0.5f);
		return a.Wav();
	}

	public static AudioStreamWav UiMove()
	{
		var a = Ab.Of(0.1);
		a.Sin(1400, 1750, 0.0, 0.035, 0.13, 1, 3, 0.001, 2.2);
		a.Highpass(600).Normalize(0.35f);
		return a.Wav();
	}

	public static AudioStreamWav UiAccept()
	{
		var a = Ab.Of(0.24);
		a.Sin(700, 1050, 0.0, 0.06, 0.16, 1, 4, 0.002, 1.8);
		a.Ping(0.0, 1050, 0.1, 0.1, 2, 2.4);
		a.Highpass(400).Normalize(0.42f);
		return a.Wav();
	}

	public static AudioStreamWav ShopOpen()
	{
		var a = Ab.Of(0.85);
		a.Noise(0.0, 0.25, 0.16, 2200, 1.4);
		a.Sin(180, 132, 0.02, 0.4, 0.18, 0.8, 4, 0.02, 1.2);
		a.Ping(0.05, 262, 0.4, 0.12, 3, 2.0);
		a.Ping(0.12, 392, 0.4, 0.09, 2, 2.2);
		a.Lowpass(3000, 2).Highpass(120).Normalize(0.55f);
		return a.Wav();
	}

	public static AudioStreamWav ShopBuy()
	{
		var a = Ab.Of(0.55);
		a.Ping(0.0, 1046, 0.16, 0.14, 3, 2.4);
		a.Ping(0.08, 1568, 0.24, 0.12, 2, 2.6);
		a.Click(0.0, 0.14, 0.7, 0.003);
		a.Highpass(300).Normalize(0.45f);
		return a.Wav();
	}

	public static AudioStreamWav ShopDeny()
	{
		var a = Ab.Of(0.35);
		a.Sin(220, 150, 0.0, 0.16, 0.2, 1, 3, 0.004, 1.6);
		a.Sin(146, 110, 0.1, 0.16, 0.16, 1, 3, 0.004, 1.6);
		a.Lowpass(1600, 2).Normalize(0.42f);
		return a.Wav();
	}

	public static AudioStreamWav WaveStart()
	{
		var a = Ab.Of(2.6);
		a.Sin(100, 100, 0.0, 0.35, 0.26, 1, 3, 0.01, 1.0);
		a.Noise(0.0, 0.2, 0.1, 3400, 2.2);
		a.Sin(72, 46, 0.35, 1.4, 0.5, 0.55, 0, 0.05, 1.3);
		a.Sin(36, 27, 0.4, 1.6, 0.4, 0.6, 0, 0.06, 1.2);
		a.Noise(0.36, 0.9, 0.3, 620, 1.15);
		a.Ping(0.38, 118, 0.6, 0.2, 4, 1.0);
		a.Lowpass(2200, 3).Highpass(34).SoftClip(1.8).Fade(0.02f, 0.3f).Normalize(0.9f);
		return a.Wav();
	}

	public static AudioStreamWav WaveClear()
	{
		var a = Ab.Of(2.2);
		a.Sin(320, 240, 0.0, 0.5, 0.12, 1, 4, 0.06, 1.1);
		a.Ping(0.05, 320, 0.7, 0.1, 3, 2.0);
		a.Sin(214, 160, 0.4, 0.9, 0.1, 1, 4, 0.08, 1.1);
		a.Lowpass(2400, 2).Normalize(0.5f);
		return a.Wav();
	}

	public static AudioStreamWav GateBuzz()
	{
		var a = Ab.Of(1.1);
		a.Sin(118, 112, 0.0, 0.85, 0.3, 1, 3, 0.01, 1.0);
		a.Sin(59, 57, 0.0, 0.85, 0.2, 1, 2, 0.02, 1.0);
		a.Noise(0.0, 0.85, 0.1, 1400, 1.0);
		a.Lowpass(1800, 2).Highpass(90).Fade(0.02f, 0.1f).Normalize(0.66f);
		return a.Wav();
	}

	public static AudioStreamWav GateOpen()
	{
		var a = Ab.Of(2.4);
		a.Noise(0.0, 1.9, 0.2, 900, 0.9);
		for (int i = 0; i < 11; i++)
		{
			double t = 0.05 + i * 0.16;
			a.Click(t, 0.1 + 0.05 * U.Hash01(i, 3, 5), 0.4 + 0.4 * U.Hash01(i, 9, 2), 0.01);
		}
		a.Ping(1.95, 108, 0.3, 0.3, 3, 1.2);
		a.Sin(140, 60, 1.9, 0.3, 0.35, 0.7, 0, 0.002, 2.0);
		a.Lowpass(2600, 2).Highpass(60).Fade(0.05f, 0.25f).Normalize(0.72f);
		return a.Wav();
	}

	public static AudioStreamWav LightSwitch(bool off)
	{
		var a = Ab.Of(0.4);
		a.Click(0.0, 0.3, 0.85, 0.004);
		a.Ping(0.002, off ? 620 : 980, 0.05, 0.14, 2, 2.2);
		if (!off) a.Sin(50, 50, 0.02, 0.3, 0.05, 1, 3, 0.02, 1.0);
		a.Highpass(300).Normalize(0.44f);
		return a.Wav();
	}

	public static AudioStreamWav Flashlight()
	{
		var a = Ab.Of(0.18);
		a.Click(0.0, 0.34, 0.8, 0.005);
		a.Ping(0.0, 1500, 0.04, 0.1, 2, 3);
		a.Highpass(500).Normalize(0.4f);
		return a.Wav();
	}

	public static AudioStreamWav TransformSound()
	{
		var a = Ab.Of(3.4);
		a.Sin(58, 220, 0.2, 2.2, 0.4, 0.7, 4, 0.2, 1.0);
		a.Sin(116, 440, 0.3, 2.0, 0.2, 0.7, 2, 0.25, 1.0);
		a.Noise(0.1, 2.6, 0.28, 2600, 0.9);
		for (int i = 0; i < 14; i++)
			a.Click(0.2 + i * 0.14 + U.Hash01(i, 2, 9) * 0.04, 0.12, 0.5 + 0.5 * U.Hash01(i, 4, 1), 0.012);
		a.Sin(330, 66, 2.4, 0.9, 0.36, 0.5, 0, 0.01, 1.6);
		a.Ping(2.45, 82, 0.6, 0.24, 4, 1.0);
		a.Lowpass(3400, 3).Highpass(36).SoftClip(2.0).Fade(0.05f, 0.5f).Normalize(0.92f);
		return a.Wav();
	}

	public static AudioStreamWav Unlock()
	{
		var a = Ab.Of(0.9);
		a.Click(0.0, 0.24, 0.7, 0.005);
		a.Ping(0.02, 420, 0.2, 0.16, 3, 1.8);
		a.Ping(0.18, 630, 0.35, 0.14, 3, 2.0);
		a.Sin(160, 320, 0.16, 0.3, 0.1, 1, 4, 0.02, 1.2);
		a.Highpass(160).Normalize(0.6f);
		return a.Wav();
	}

	public static AudioStreamWav PowerUp()
	{
		var a = Ab.Of(1.6);
		a.Sin(40, 120, 0.0, 1.1, 0.34, 0.6, 4, 0.15, 1.0);
		a.Sin(20, 60, 0.05, 1.2, 0.3, 0.6, 0, 0.2, 1.0);
		a.Noise(0.0, 1.1, 0.14, 1200, 1.0);
		a.Lowpass(900, 3).Normalize(0.7f);
		return a.Wav();
	}

	public static AudioStreamWav MetalDrag()
	{
		var a = Ab.Of(1.5);
		for (int i = 0; i < 26; i++)
		{
			double t = i * 0.055;
			double h = U.Hash01(i, 1, 3);
			a.Ping(t, 320 + 900 * h * h, 0.06, 0.1, 3, 1.2);
		}
		a.Noise(0.0, 1.3, 0.14, 3400, 1.0);
		a.Highpass(300).Fade(0.05f, 0.3f).Normalize(0.6f);
		return a.Wav();
	}

	public static AudioStreamWav Steam()
	{
		var a = Ab.Of(1.9);
		a.Noise(0.0, 1.6, 0.34, 5200, 0.75);
		a.Noise(0.1, 1.4, 0.14, 900, 0.9);
		a.Highpass(240).Lowpass(8000, 1).Fade(0.25f, 0.6f).Normalize(0.5f);
		return a.Wav();
	}

	public static AudioStreamWav WaterDrop()
	{
		var a = Ab.Of(0.35);
		a.Sin(1500, 520, 0.0, 0.05, 0.4, 0.4, 0, 0.001, 2.6);
		a.Ping(0.0, 780, 0.09, 0.14, 2, 2.4);
		a.Highpass(300).Normalize(0.42f);
		return a.Wav();
	}

	public static AudioStreamWav Debris()
	{
		var a = Ab.Of(0.9);
		for (int i = 0; i < 7; i++)
		{
			double t = 0.02 + i * 0.09 + U.Hash01(i, 7, 4) * 0.03;
			a.Click(t, 0.16 + 0.1 * U.Hash01(i, 3, 2), 0.3 + 0.5 * U.Hash01(i, 5, 8), 0.008);
			a.Ping(t, 700 + 1600 * U.Hash01(i, 11, 6), 0.05, 0.08, 2, 2.5);
		}
		a.Noise(0.0, 0.4, 0.12, 2600, 1.4);
		a.Highpass(360).Normalize(0.5f);
		return a.Wav();
	}

	// ------------------------------------------------------------- ambient beds

	public static AudioStreamWav AmbHum()
	{
		var a = Ab.Of(4.0);
		a.Sin(50, 49.2, 0, 4.0, 0.34, 1, 4, 0.4, 1.0);
		a.Sin(100, 99.4, 0, 4.0, 0.16, 1, 0, 0.4, 1.0);
		a.Sin(151, 150.1, 0, 4.0, 0.07, 1, 0, 0.4, 1.0);
		a.Noise(0, 4.0, 0.05, 260, 1.0);
		a.Lowpass(600, 3).Normalize(0.5f);
		return a.Comb(0.25f, 0.3f).Wav(true);
	}

	public static AudioStreamWav AmbTunnel()
	{
		var a = Ab.Of(6.0);
		a.Noise(0, 6.0, 0.3, 320, 0.85);
		a.Sin(38, 34, 0, 6.0, 0.2, 1, 0, 0.6, 1.0);
		a.Noise(0, 6.0, 0.06, 2400, 0.9);
		for (int i = 0; i < 5; i++)
			a.Click(0.4 + i * 1.15 + U.Hash01(i, 3, 12) * 0.3, 0.05, 0.3, 0.03);
		a.Lowpass(900, 3).Normalize(0.45f);
		return a.Comb(0.4f, 0.42f).Wav(true);
	}

	public static AudioStreamWav AmbDrips()
	{
		var a = Ab.Of(7.0);
		AudioStreamWav drop = WaterDrop();
		for (int i = 0; i < 13; i++)
			a.Add(AbWav(drop), U.Hash01(i, 21, 5) * 6.4, 0.4 + 0.5 * U.Hash01(i, 8, 3));
		return a.Comb(0.5f, 0.5f).Wav(true);
	}

	public static AudioStreamWav AmbFar()
	{
		var a = Ab.Of(8.0);
		AudioStreamWav growl = ZombieGrowl();
		for (int i = 0; i < 4; i++)
			a.Add(AbWav(growl), U.Hash01(i, 44, 9) * 7.0, 0.16);
		a.Add(AbWav(MetalDrag()), 2.4, 0.18);
		a.Lowpass(1200, 3).Normalize(0.4f);
		return a.Comb(0.55f, 0.5f).Wav(true);
	}
}





