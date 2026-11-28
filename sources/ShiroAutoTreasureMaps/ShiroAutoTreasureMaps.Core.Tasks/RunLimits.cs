using System;

namespace ShiroAutoTreasureMaps.Core.Tasks;

internal static class RunLimits
{
	private const int KnockoutsBeforeStop = 2;

	public static RunEnd? Reached(TreasureSession session, Configuration configuration)
	{
		if (session.MapsKnockedOut >= 2)
		{
			return RunEnd.KnockedOutTwice;
		}
		if (session.FailedInARow >= Math.Max(1, configuration.RunFailureLimit))
		{
			return RunEnd.FailureStreak;
		}
		if (session.ActiveMap != null)
		{
			return null;
		}
		if (session.StopAfterMapDue)
		{
			return RunEnd.StopAfterMap;
		}
		if (configuration.RunMapLimit > 0 && session.MapsRun >= configuration.RunMapLimit)
		{
			return RunEnd.MapLimit;
		}
		if (configuration.RunMinuteLimit > 0 && session.Elapsed.TotalMinutes >= (double)configuration.RunMinuteLimit)
		{
			return RunEnd.TimeLimit;
		}
		return null;
	}
}
