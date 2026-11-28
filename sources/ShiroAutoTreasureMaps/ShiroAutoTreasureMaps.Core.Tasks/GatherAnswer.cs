using ShiroAutoTreasureMaps.Core.Localization;

namespace ShiroAutoTreasureMaps.Core.Tasks;

internal readonly record struct GatherAnswer(GatherOutcome Outcome, LocString Reason, uint MapItemId)
{
	public static GatherAnswer Cancelled => new GatherAnswer(GatherOutcome.Cancelled, default, 0u);

	public static GatherAnswer AllowanceUsed => new GatherAnswer(GatherOutcome.AllowanceUsed, L.Gather.ReasonLimitReached, 0u);

	public static GatherAnswer Gathered(uint mapItemId)
	{
		return new GatherAnswer(GatherOutcome.Gathered, default, mapItemId);
	}

	public static GatherAnswer NoMap(LocString reason)
	{
		return new GatherAnswer(GatherOutcome.NoMap, reason, 0u);
	}

	public static GatherAnswer Failed(LocString reason)
	{
		return new GatherAnswer(GatherOutcome.Failed, reason, 0u);
	}
}
