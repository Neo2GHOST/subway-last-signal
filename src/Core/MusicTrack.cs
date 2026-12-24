using System;
using Godot;

/// <summary>Generates the four looping music beds: dark, minor, industrial.</summary>
public static class MusicTrack
{
	private static readonly float[] Min = { 55f, 65.41f, 73.42f, 82.41f, 98f, 110f, 130.81f, 146.83f, 164.81f, 196f };
	private static readonly float[] Dim = { 55f, 65.41f, 77.78f, 82.41f, 103.83f, 110f, 130.81f, 155.56f, 164.81f, 207.65f };

	public static AudioStreamWav Menu()
	{
		const double Len = 16.0;
		var a = Ab.Of((float)Len);
		Drone(a, Len, 55, 0.3, 0.5);
		int[] order = { 0, 4, 2, 6, 1, 5, 3, 7 };
		for (int i = 0; i < 9; i++)
		{
			double t = 0.6 + i * 1.7 + U.Hash01(i, 3, 21) * 0.4;
			float f = Min[(order[i % order.Length] * 3) % Min.Length] * 4f;
			a.Ping(t, f, 2.6, 0.1, 5, 0.55);
			a.Ping(t + 0.06, f * 1.005, 2.2, 0.05, 3, 0.6);
		}
		a.Noise(0, Len, 0.045, 900, 0.9);
		a.Lowpass(2200, 2).Highpass(38).Comb(0.5f, 0.5f).Fade(0.4f, 0.6f).Normalize(0.6f);
		return a.StereoWav(0.42f, 17f);
	}

	public static AudioStreamWav Calm()
	{
		const double Len = 15.0;
		var a = Ab.Of((float)Len);
		Drone(a, Len, 55, 0.26, 0.45);
		float[] notes = { Min[0] * 2, Min[4] * 2, Min[5] * 2, Min[2] * 2 };
		for (int i = 0; i < 4; i++)
			a.Sin(notes[i], notes[i] * 1.001, i * 3.7, 3.4, 0.075, 1, 4, 0.6, 1.0);
		for (int i = 0; i < 5; i++)
			a.Ping(1.3 + i * 3.0, Min[(i * 5) % Min.Length] * 6f, 1.6, 0.05, 3, 0.8);
		a.Lowpass(1600, 2).Highpass(40).Comb(0.45f, 0.5f).Fade(0.3f, 0.5f).Normalize(0.5f);
		return a.StereoWav(0.4f, 15f);
	}

	public static AudioStreamWav Tense()
	{
		const double Len = 12.0;
		var a = Ab.Of((float)Len);
		Drone(a, Len, 49, 0.22, 0.5);
		for (double t = 0; t < Len; t += 1.0)
		{
			a.Sin(96, 42, t, 0.16, 0.5, 0.5, 0, 0.002, 2.4);
			a.Sin(96, 42, t + 0.28, 0.13, 0.34, 0.5, 0, 0.002, 2.4);
			a.Noise(t + 0.5, 0.05, 0.08, 9000, 3.2);
		}
		for (int i = 0; i < 8; i++)
		{
			double t = 0.5 + i * 1.5;
			float f = Dim[(i * 3) % Dim.Length] * 4f;
			a.Sin(f, f, t, 0.55, 0.06, 1, 4, 0.02, 1.4);
		}
		a.Lowpass(2600, 2).Highpass(42).SoftClip(1.4).Comb(0.35f, 0.45f).Fade(0.2f, 0.4f).Normalize(0.6f);
		return a.StereoWav(0.34f, 12f);
	}

	public static AudioStreamWav Horde()
	{
		const double Len = 9.6;
		double beat = 0.4;
		var full = Ab.Of((float)Len);
		Drone(full, Len, 46.25f, 0.2, 0.6);
		int[] pat = { 0, 0, 3, 0, 2, 0, 5, 1 };
		for (int i = 0; i < (int)(Len / beat); i++)
		{
			double t = i * beat;
			float f = Dim[pat[i % pat.Length]] * (i % 8 >= 4 ? 2f : 1f);
			full.Sin(f, f * 0.985, t, beat * 0.8, 0.3, 1.4, 5, 0.002, 1.8);
		}
		for (double t = 0; t < Len; t += beat * 2)
		{
			full.Sin(120, 44, t, 0.18, 0.62, 0.45, 0, 0.001, 2.6);
			full.Noise(t + beat, 0.06, 0.16, 8000, 3.0);
			full.Noise(t + beat * 1.5, 0.09, 0.11, 5200, 2.2);
		}
		for (int i = 0; i < 6; i++)
		{
			double t = 0.8 + i * 1.6;
			float f = Dim[(i * 7) % Dim.Length] * 4f;
			full.Sin(f, f * 1.06, t, 0.4, 0.1, 1, 3, 0.01, 1.2);
			full.Ping(t, f * 1.5, 0.3, 0.05, 2, 1.6);
		}
		full.Lowpass(3400, 2).Highpass(44).SoftClip(2.4).Comb(0.3f, 0.42f).Fade(0.15f, 0.3f).Normalize(0.72f);
		return full.StereoWav(0.3f, 10f);
	}

	/// <summary>Layered detuned drone (the glue of every track).</summary>
	private static void Drone(Ab a, double len, double f0, double amp, double detune)
	{
		a.Sin(f0, f0, 0, len, amp, 1, 4, 0.9, 1.0);
		a.Sin(f0 * (1.0 + 0.005 * detune * 20), f0, 0, len, amp * 0.72, 1, 0, 1.1, 1.0);
		a.Sin(f0 * 1.5, f0 * 1.499, 0, len, amp * 0.34, 1, 0, 1.3, 1.0);
		a.Sin(f0 * 2.0, f0 * 2.002, 0, len, amp * 0.18, 1, 0, 1.5, 1.0);
		a.Noise(0, len, amp * 0.14, 220, 0.8);
	}
}
