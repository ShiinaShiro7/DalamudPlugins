using System;

namespace ShiroAutoTreasureMaps.Windows;

internal static class Formatting
{
	public static string Exp(long exp)
	{
		if (exp >= 1000000)
		{
			return $"{(double)exp / 1000000.0:0.0}M";
		}
		if (exp >= 1000)
		{
			return $"{(double)exp / 1000.0:0.0}K";
		}
		return exp.ToString();
	}

	public static string Elapsed(TimeSpan t)
	{
		if (!(t.TotalHours >= 1.0))
		{
			return $"{t.Minutes}m {t.Seconds:D2}s";
		}
		return $"{(int)t.TotalHours}h {t.Minutes:D2}m";
	}

	public static string Time(float secs)
	{
		if (secs <= 0f)
		{
			return "--:--";
		}
		int num = (int)secs;
		return $"{num / 60}:{num % 60:D2}";
	}
}
