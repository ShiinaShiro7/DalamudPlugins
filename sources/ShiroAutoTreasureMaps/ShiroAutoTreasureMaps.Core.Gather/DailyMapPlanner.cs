using System;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Treasure;
using FFXIVClientStructs.FFXIV.Client.System.Framework;

namespace ShiroAutoTreasureMaps.Core.Gather;

internal static class DailyMapPlanner
{
	private const long NoFrame = -1L;

	private const int MinutesPerHour = 60;

	private const string FormattedWaitKey = "gather.reason.notYet.formatted";

	private static long cachedFrame = -1L;

	private static DailyMapRefusal cachedRefusal;

	private static DailyMapPlan cachedPlan;

	private static AllowanceReading cachedReading;

	private static long waitReasonMinutes = -1L;

	private static LanguageInfo? waitReasonLanguage;

	private static LocString waitReason;

	public static DailyMapRefusal CheckForRun(Plugin plugin, out DailyMapPlan plan, out AllowanceReading reading)
	{
		long num = CurrentFrame();
		if (num == -1 || num != cachedFrame)
		{
			cachedRefusal = Plan(plugin, honourSwitch: true, honourAllowance: true, out cachedPlan, out cachedReading);
			cachedFrame = num;
		}
		plan = cachedPlan;
		reading = cachedReading;
		return cachedRefusal;
	}

	public static DailyMapRefusal Plan(Plugin plugin, bool honourSwitch, bool honourAllowance, out DailyMapPlan plan, out AllowanceReading reading)
	{
		plan = default;
		reading = MapAllowance.Read();
		Configuration configuration = plugin.Configuration;
		if (honourSwitch && !configuration.GatherDailyMap)
		{
			return DailyMapRefusal.Off;
		}
		if (honourAllowance && reading.State != AllowanceState.Available)
		{
			if (reading.State != AllowanceState.Waiting)
			{
				return DailyMapRefusal.AllowanceUnknown;
			}
			return DailyMapRefusal.AllowanceNotYet;
		}
		DailyMapRefusal dailyMapRefusal = PickGatherer(configuration.DailyMapGatherer, out var gatherer, out var gearsetIndex, out var level);
		if (dailyMapRefusal != DailyMapRefusal.None)
		{
			return dailyMapRefusal;
		}
		dailyMapRefusal = PickGroup(plugin, gatherer, gearsetIndex, level, out plan);
		if (dailyMapRefusal != DailyMapRefusal.None || CanComeBack(plan.ClassJobId))
		{
			return dailyMapRefusal;
		}
		plan = default;
		return DailyMapRefusal.NoReturnGearset;
	}

	public static bool IsWanted(Plugin plugin, uint mapItemId)
	{
		TreasureCatalog catalog = plugin.Catalog;
		if (!catalog.TryGetByTimewornItem(mapItemId, out var tier) || !MapTierRules.IsEnabled(plugin.Configuration, in tier))
		{
			return false;
		}
		OwnedMap map;
		return !MapBag.TryFind(catalog, tier.Rank, out map);
	}

	public static LocString Reason(DailyMapRefusal refusal, in AllowanceReading reading)
	{
		return refusal switch
		{
			DailyMapRefusal.Off => L.Gather.ReasonOff, 
			DailyMapRefusal.AllowanceUnknown => L.Gather.ReasonUnknown, 
			DailyMapRefusal.AllowanceNotYet => WaitReason(reading.SecondsLeft), 
			DailyMapRefusal.NoGearset => L.Gather.ReasonNoGearset, 
			DailyMapRefusal.NoMinerGearset => L.Gather.ReasonNoMinerGearset, 
			DailyMapRefusal.NoBotanistGearset => L.Gather.ReasonNoBotanistGearset, 
			DailyMapRefusal.NoEnabledTier => L.Gather.ReasonNoEnabledTier, 
			DailyMapRefusal.LevelTooLow => L.Gather.ReasonLevelTooLow, 
			DailyMapRefusal.AlreadyHeld => L.Gather.ReasonAlreadyHeld, 
			DailyMapRefusal.NoReturnGearset => L.Gather.ReasonNoReturnGearset, 
			_ => default, 
		};
	}

	public static string Duration(long secondsLeft)
	{
		long num = Math.Max(1L, (secondsLeft + 60 - 1) / 60);
		long num2 = num / 60;
		if (num2 <= 0)
		{
			return Loc.T(L.Gather.Minutes, num);
		}
		return Loc.T(L.Gather.HoursMinutes, num2, num % 60);
	}

	public static LocString GathererName(Gatherer gatherer)
	{
		if (gatherer != Gatherer.Miner)
		{
			return L.Gather.GathererBotanistName;
		}
		return L.Gather.GathererMinerName;
	}

	private static bool CanComeBack(uint gathererClassJobId)
	{
		if (GatherGearsetReturn.TryGetOwed(out var owed))
		{
			return GearsetSwitcher.HasGearsetFor(owed.ClassJobId, owed.GearsetIndex);
		}
		uint num = GearsetSwitcher.CurrentClassJobId();
		if (num != gathererClassJobId)
		{
			return GearsetSwitcher.HasGearsetFor(num, GearsetSwitcher.CurrentGearsetIndex());
		}
		return true;
	}

	private static DailyMapRefusal PickGatherer(DailyMapGatherer preference, out Gatherer gatherer, out int gearsetIndex, out int level)
	{
		int num = GearsetSwitcher.FindBestGearset(MapGatherTable.ClassJobId(Gatherer.Miner));
		int num2 = GearsetSwitcher.FindBestGearset(MapGatherTable.ClassJobId(Gatherer.Botanist));
		bool flag = num != -1;
		bool flag2 = num2 != -1;
		gatherer = Gatherer.Miner;
		gearsetIndex = -1;
		level = 0;
		switch (preference)
		{
		case DailyMapGatherer.Miner:
			if (!flag)
			{
				return DailyMapRefusal.NoMinerGearset;
			}
			gatherer = Gatherer.Miner;
			break;
		case DailyMapGatherer.Botanist:
			if (!flag2)
			{
				return DailyMapRefusal.NoBotanistGearset;
			}
			gatherer = Gatherer.Botanist;
			break;
		case DailyMapGatherer.Automatic:
			if (!flag && !flag2)
			{
				return DailyMapRefusal.NoGearset;
			}
			goto default;
		default:
		{
			int num3 = (flag ? GearsetSwitcher.ClassLevel(MapGatherTable.ClassJobId(Gatherer.Miner)) : (-1));
			int num4 = (flag2 ? GearsetSwitcher.ClassLevel(MapGatherTable.ClassJobId(Gatherer.Botanist)) : (-1));
			gatherer = ((num4 >= num3) ? Gatherer.Botanist : Gatherer.Miner);
			break;
		}
		}
		gearsetIndex = ((gatherer == Gatherer.Miner) ? num : num2);
		level = GearsetSwitcher.ClassLevel(MapGatherTable.ClassJobId(gatherer));
		return DailyMapRefusal.None;
	}

	private static DailyMapRefusal PickGroup(Plugin plugin, Gatherer gatherer, int gearsetIndex, int level, out DailyMapPlan plan)
	{
		ReadOnlySpan<MapGatherGroup> groups = MapGatherTable.Groups;
		bool flag = false;
		bool flag2 = false;
		for (int i = 0; i < groups.Length; i++)
		{
			MapGatherGroup group = groups[i];
			if (!MapGatherTable.CanBeGatheredOut(group.AreaFor(gatherer)) || !AnyEnabled(plugin, in group))
			{
				continue;
			}
			flag = true;
			if (group.Level <= level)
			{
				flag2 = true;
				if (AnyWanted(plugin, in group))
				{
					plan = new DailyMapPlan(gatherer, gearsetIndex, level, i);
					return DailyMapRefusal.None;
				}
			}
		}
		plan = default;
		if (!flag)
		{
			return DailyMapRefusal.NoEnabledTier;
		}
		if (!flag2)
		{
			return DailyMapRefusal.LevelTooLow;
		}
		return DailyMapRefusal.AlreadyHeld;
	}

	private static bool AnyEnabled(Plugin plugin, in MapGatherGroup group)
	{
		ReadOnlySpan<uint> readOnlySpan = group.MapItemIds.AsSpan();
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			if (plugin.Catalog.TryGetByTimewornItem(readOnlySpan[i], out var tier) && MapTierRules.IsEnabled(plugin.Configuration, in tier))
			{
				return true;
			}
		}
		return false;
	}

	private static bool AnyWanted(Plugin plugin, in MapGatherGroup group)
	{
		ReadOnlySpan<uint> readOnlySpan = group.MapItemIds.AsSpan();
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			if (IsWanted(plugin, readOnlySpan[i]))
			{
				return true;
			}
		}
		return false;
	}

	private static LocString WaitReason(long secondsLeft)
	{
		long num = secondsLeft / 60;
		if (num != waitReasonMinutes || waitReasonLanguage != Loc.Current)
		{
			waitReasonMinutes = num;
			waitReasonLanguage = Loc.Current;
			waitReason = new LocString("gather.reason.notYet.formatted", Loc.T(L.Gather.ReasonNotYet, Duration(secondsLeft)));
		}
		return waitReason;
	}

	private unsafe static long CurrentFrame()
	{
		Framework* ptr = Framework.Instance();
		if (ptr != null)
		{
			return ptr->FrameCounter;
		}
		return -1L;
	}
}
