using System;

namespace ShiroAutoTreasureMaps.Core;

internal static class Humanizer
{
	public const float SecondsMin = 0f;

	public const float SecondsMax = 15f;

	public const float SecondsStep = 0.1f;

	public static int DrawDelayMs(HumanAction action)
	{
		Configuration configuration = Plugin.Instance.Configuration;
		if (!configuration.ReactionDelaysEnabled)
		{
			return 0;
		}
		DelayRange delayRange = configuration.DelayFor(action);
		float num = Math.Clamp(delayRange.MinSeconds, 0f, 15f);
		float num2 = Math.Max(num, Math.Clamp(delayRange.MaxSeconds, 0f, 15f));
		return (int)((num + (num2 - num) * Random.Shared.NextSingle()) * 1000f);
	}

	public static string Describe(HumanAction action)
	{
		return action switch
		{
			HumanAction.MoveOff => "setting out for the map", 
			HumanAction.Teleport => "casting the teleport", 
			HumanAction.Dig => "digging", 
			HumanAction.OpenCoffer => "opening the coffer", 
			_ => "engaging the guards", 
		};
	}
}
