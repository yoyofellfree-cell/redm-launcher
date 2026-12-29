using System;
using System.IO;
using System.Media;

namespace RedZLauncher;

internal static class Sfx
{
	private const int Rate = 44100;

	public static bool Enabled = true;

	private static SoundPlayer click;

	private static SoundPlayer cock;

	private static SoundPlayer whoosh;

	private static readonly Random rnd = new Random(7);

	private static double lp;

	public static void Init()
	{
		try
		{
			click = Make(0.05, Click);
			cock = Make(0.22, Cock);
			whoosh = Make(1.1, Whoosh);
		}
		catch
		{
			Enabled = false;
		}
	}

	public static void Click()
	{
		Play(click);
	}

	public static void Play()
	{
		Play(cock);
	}

	public static void Intro()
	{
		Play(whoosh);
	}

	private static void Play(SoundPlayer p)
	{
		if (!Enabled || p == null)
		{
			return;
		}
		try
		{
			p.Play();
		}
		catch
		{
		}
	}

	private static double Click(double t)
	{
		double num = Math.Exp((0.0 - t) / 0.0035);
		double num2 = Math.Sin(Math.PI * 340.0 * t) * Math.Exp((0.0 - t) / 0.012) * 0.5;
		return ((rnd.NextDouble() * 2.0 - 1.0) * 0.55 + Math.Sin(Math.PI * 4600.0 * t) * 0.45) * num * 0.5 + num2 * 0.35;
	}

	private static double Cock(double t)
	{
		return Hit(t, 0.0, 0.8) + Hit(t, 0.085, 1.0);
	}

	private static double Hit(double t, double at, double gain)
	{
		double num = t - at;
		if (num < 0.0)
		{
			return 0.0;
		}
		double num2 = Math.Exp((0.0 - num) / 0.006);
		double num3 = (Math.Sin(Math.PI * 6200.0 * num) + Math.Sin(Math.PI * 9300.0 * num) * 0.6) * Math.Exp((0.0 - num) / 0.03) * 0.25;
		return ((rnd.NextDouble() * 2.0 - 1.0) * num2 * 0.7 + num3 + Math.Sin(Math.PI * 240.0 * num) * Math.Exp((0.0 - num) / 0.02) * 0.4) * gain * 0.55;
	}

	private static double Whoosh(double t)
	{
		double num = Math.Pow(Math.Sin(Math.PI * Math.Min(1.0, t / 1.1)), 2.0);
		double num2 = 0.02 + 0.1 * num;
		lp += (rnd.NextDouble() * 2.0 - 1.0 - lp) * num2;
		return lp * num * 0.53;
	}

	private static SoundPlayer Make(double seconds, Func<double, double> gen)
	{
		int num = (int)(seconds * 44100.0);
		MemoryStream memoryStream = new MemoryStream();
		BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
		binaryWriter.Write(new char[4] { 'R', 'I', 'F', 'F' });
		binaryWriter.Write(36 + num * 2);
		binaryWriter.Write(new char[8] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
		binaryWriter.Write(16);
		binaryWriter.Write((short)1);
		binaryWriter.Write((short)1);
		binaryWriter.Write(44100);
		binaryWriter.Write(88200);
		binaryWriter.Write((short)2);
		binaryWriter.Write((short)16);
		binaryWriter.Write(new char[4] { 'd', 'a', 't', 'a' });
		binaryWriter.Write(num * 2);
		for (int i = 0; i < num; i++)
		{
			double num2 = Math.Min(1.0, (double)(num - i) / 200.0);
			double num3 = Math.Max(-1.0, Math.Min(1.0, gen((double)i / 44100.0) * num2));
			binaryWriter.Write((short)(num3 * 30000.0));
		}
		memoryStream.Position = 0L;
		SoundPlayer soundPlayer = new SoundPlayer(memoryStream);
		soundPlayer.Load();
		return soundPlayer;
	}
}
