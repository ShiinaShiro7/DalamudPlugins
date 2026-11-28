using System;

namespace ShiroAutoTreasureMaps.Core.Gather;

internal readonly record struct AllowanceReading(AllowanceState State, long AvailableAt, long ServerNow)
{
	public long SecondsLeft => Math.Max(0L, AvailableAt - ServerNow);
}
