using System;
using System.Globalization;
using ShiroAutoTreasureMaps.Core.Game;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Game.Watchers;
using ShiroAutoTreasureMaps.Core.Tasks;
using Dalamud.Game.ClientState.Conditions;
using ECommons.DalamudServices;
using clib.Services;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class DecipherReadiness
{
	private const int ExactNameScore = 2;

	private const int EnabledScore = 1;

	public static DecipherIssue Blocker(Plugin plugin)
	{
		return Blocker(plugin.Catalog, plugin.Controller.SessionSnapshot != null);
	}

	public static DecipherIssue Blocker(TreasureCatalog catalog, bool runActive)
	{
		if (!ECommons.DalamudServices.Svc.ClientState.IsLoggedIn || ECommons.DalamudServices.Svc.Objects.LocalPlayer == null)
		{
			return DecipherIssue.NotLoggedIn;
		}
		AutoTask currentTask = clib.Services.Svc.Automation.CurrentTask;
		if (currentTask is AutoDecipher)
		{
			return DecipherIssue.Deciphering;
		}
		if (runActive)
		{
			return DecipherIssue.RunActive;
		}
		if (currentTask != null)
		{
			return DecipherIssue.TaskRunning;
		}
		if (HeldMapReader.TryRead(catalog, out var _))
		{
			return DecipherIssue.MapHeld;
		}
		if (!DecipherOps.Unlocked())
		{
			return DecipherIssue.NotUnlocked;
		}
		if (DutyWatcher.InContent())
		{
			return DecipherIssue.InDuty;
		}
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted])
		{
			return DecipherIssue.Mounted;
		}
		if (!NpcInteraction.PlayerReady())
		{
			return DecipherIssue.PlayerBusy;
		}
		return DecipherIssue.None;
	}

	public static DecipherIssue PickNext(TreasureCatalog catalog, Configuration configuration, out OwnedMap pick)
	{
		ReadOnlySpan<OwnedMap> owned = MapBag.Read(catalog);
		if (MapTierRules.TryPickNext(owned, configuration, out pick))
		{
			return DecipherIssue.None;
		}
		if (!owned.IsEmpty)
		{
			return DecipherIssue.NoEnabledMaps;
		}
		return DecipherIssue.NoMaps;
	}

	public static MapQueryResult Find(TreasureCatalog catalog, Configuration configuration, string query, out OwnedMap pick, out TreasureTier named)
	{
		string text = GameText.Fold(query);
		bool isItemId = uint.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var result);
		ReadOnlySpan<TreasureTier> tiers = catalog.Tiers;
		bool exactOnly = NamesTierExactly(tiers, isItemId, result, text);
		ReadOnlySpan<OwnedMap> readOnlySpan = MapBag.Read(catalog);
		bool flag = configuration.MapOrder == MapOrder.HighestFirst;
		int num = -1;
		pick = default;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			OwnedMap ownedMap = readOnlySpan[flag ? (readOnlySpan.Length - 1 - i) : i];
			int num2 = Score(ownedMap.Tier, configuration, isItemId, result, text, exactOnly);
			if (num2 > num)
			{
				num = num2;
				pick = ownedMap;
			}
		}
		if (num >= 0)
		{
			named = pick.Tier;
			return MapQueryResult.Found;
		}
		for (int j = 0; j < tiers.Length; j++)
		{
			if (Score(in tiers[j], configuration, isItemId, result, text, exactOnly) >= 0)
			{
				named = tiers[j];
				return MapQueryResult.NotInBags;
			}
		}
		named = default;
		return MapQueryResult.Unknown;
	}

	private static int Score(in TreasureTier tier, Configuration configuration, bool isItemId, uint itemId, string fragment, bool exactOnly)
	{
		bool flag = IsExact(in tier, isItemId, itemId, fragment);
		if (!flag && ((exactOnly | isItemId) || !GameText.Contains(GameText.Fold(tier.Name), fragment)))
		{
			return -1;
		}
		return (flag ? 2 : 0) + (MapTierRules.IsEnabled(configuration, in tier) ? 1 : 0);
	}

	private static bool NamesTierExactly(ReadOnlySpan<TreasureTier> tiers, bool isItemId, uint itemId, string fragment)
	{
		for (int i = 0; i < tiers.Length; i++)
		{
			if (IsExact(in tiers[i], isItemId, itemId, fragment))
			{
				return true;
			}
		}
		return false;
	}

	private static bool IsExact(in TreasureTier tier, bool isItemId, uint itemId, string fragment)
	{
		if (!isItemId)
		{
			return string.Equals(GameText.Fold(tier.Name), fragment, StringComparison.OrdinalIgnoreCase);
		}
		return tier.TimewornItemId == itemId;
	}
}
