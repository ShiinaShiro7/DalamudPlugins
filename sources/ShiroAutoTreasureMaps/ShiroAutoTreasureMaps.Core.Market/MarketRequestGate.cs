using System;

namespace ShiroAutoTreasureMaps.Core.Market;

internal static class MarketRequestGate
{
	public const int SpacingMs = 2500;

	private static long lastRequestAtMs;

	public static int WaitMs()
	{
		return (int)Math.Clamp(lastRequestAtMs + 2500 - Environment.TickCount64, 0L, 2500L);
	}

	public static void NoteRequest()
	{
		lastRequestAtMs = Environment.TickCount64;
	}
}
