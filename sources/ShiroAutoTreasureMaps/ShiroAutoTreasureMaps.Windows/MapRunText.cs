using System;
using System.Collections.Generic;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Core.Treasure;
using ShiroAutoTreasureMaps.Windows.Sections;

namespace ShiroAutoTreasureMaps.Windows;

internal static class MapRunText
{
	private const int SecondsPerMinute = 60;

	private static CachedText step;

	private static CachedText fightStep;

	private static CachedText fight;

	private static CachedText huntTime;

	private static LanguageInfo? lastMapLanguage;

	private static MapResult lastMapFor;

	private static string lastMapLine = string.Empty;

	public static string Step(TreasureProgress progress)
	{
		TreasurePhase phase = progress.Phase;
		if (phase != TreasurePhase.Fighting || Plugin.Instance.Controller.WorkModeActive)
		{
			return step.Get((long)phase, (long key) => ((int)key != 11) ? ReadyState.PhaseLabel((TreasurePhase)key) : Loc.T(L.Run.PhasePaused));
		}
		return fightStep.Get(FightKey(progress), (long key) => ReadyState.PhaseLabel(TreasurePhase.Fighting) + "  ·  " + FightLine(key));
	}

	public static string Fight(TreasureProgress progress)
	{
		if (progress.Phase != TreasurePhase.Fighting || Plugin.Instance.Controller.WorkModeActive)
		{
			return string.Empty;
		}
		return fight.Get(FightKey(progress), (long key) => FightLine(key));
	}

	public static bool HasHuntTime(TreasureProgress progress)
	{
		return TreasureHuntDirector.SecondsUntil(progress.HuntEndsAt) >= 0;
	}

	public static string HuntTime(TreasureProgress progress)
	{
		long key = TreasureHuntDirector.SecondsUntil(progress.HuntEndsAt);
		return huntTime.Get(key, (long num) => (num >= 0) ? Loc.T(L.MapRun.HuntTimeLeft, (num / 60).ToString(Loc.Culture) + ":" + (num % 60).ToString("D2", Loc.Culture)) : Loc.T(L.MapRun.HuntTimeUnknown));
	}

	public static string Outcome(MapResult? result)
	{
		if (!result.HasValue)
		{
			return Loc.T(L.MapRun.LastMapNone);
		}
		return Loc.T(MapOutcomes.Label(result.GetValueOrDefault().Outcome));
	}

	public static string LastMap(in MapResult result)
	{
		if (result == lastMapFor && lastMapLanguage == Loc.Current && lastMapLine.Length > 0)
		{
			return lastMapLine;
		}
		lastMapFor = result;
		lastMapLanguage = Loc.Current;
		List<string> list = new List<string>(6) { result.HasTier ? result.Tier.Name : Loc.T(MapOutcomes.Cause(in result)) };
		if (result.HasTier || result.Refusal != MapRefusal.None)
		{
			list.Add(Loc.T(MapOutcomes.Label(result.Outcome)));
		}
		if (result.Gil > 0)
		{
			list.Add(Loc.T(L.MapRun.Gil, result.Gil.ToString("N0", Loc.Culture)));
		}
		if (result.ItemCount > 0)
		{
			list.Add(Loc.Plural(L.MapRun.Items, result.ItemCount));
		}
		if (result.Duration > TimeSpan.Zero)
		{
			list.Add(Formatting.Elapsed(result.Duration));
		}
		if (result.PortalSeen)
		{
			list.Add(Loc.T(L.MapRun.PortalSeen));
		}
		lastMapLine = string.Join("  ·  ", list);
		return lastMapLine;
	}

	private static long FightKey(TreasureProgress progress)
	{
		return ((long)progress.Wave << 32) | (uint)progress.GuardsLeft;
	}

	private static string FightLine(long key)
	{
		return Loc.T(L.MapRun.Wave, (int)(key >> 32)) + "  ·  " + Loc.Plural(L.MapRun.GuardsLeft, (int)(key & 0xFFFFFFFFu));
	}
}
