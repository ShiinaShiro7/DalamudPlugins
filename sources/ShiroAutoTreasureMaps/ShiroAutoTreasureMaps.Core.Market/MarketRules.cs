using System;
using System.Collections.Generic;
using System.Globalization;
using ShiroAutoTreasureMaps.Core.Game;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Game.Watchers;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Core.Treasure;
using Dalamud.Game.ClientState.Conditions;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Market;

internal static class MarketRules
{
	public const byte AnyTier = 0;

	public static int CapOf(Configuration configuration, byte rank)
	{
		if (!configuration.MarketPriceCaps.TryGetValue(rank, out var value))
		{
			return 0;
		}
		return Math.Max(0, value);
	}

	public static void SetCap(Configuration configuration, byte rank, int cap)
	{
		int value;
		if (cap <= 0)
		{
			if (configuration.MarketPriceCaps.Remove(rank))
			{
				configuration.SaveDebounced();
			}
		}
		else if (!configuration.MarketPriceCaps.TryGetValue(rank, out value) || value != cap)
		{
			configuration.MarketPriceCaps[rank] = cap;
			configuration.SaveDebounced();
		}
	}

	public static bool CanBeBought(in TreasureTier tier)
	{
		if (tier.Tradable)
		{
			return !tier.Undersea;
		}
		return false;
	}

	public static long BudgetLeft(Configuration configuration, TreasureSession? session)
	{
		return Math.Max(0L, (long)configuration.MarketRunBudget - (long)(session?.GilSpentOnMaps ?? 0));
	}

	public static long Spendable(Configuration configuration, TreasureSession? session)
	{
		return Math.Min(BudgetLeft(configuration, session), Math.Max(0L, MarketBoardOps.Gil() - configuration.MarketKeepGil));
	}

	public static MarketCheck Check(Plugin plugin, TreasureSession? session, byte onlyRank = 0)
	{
		Configuration configuration = plugin.Configuration;
		MarketBlocker marketBlocker = GateBlocker(configuration, session);
		if (marketBlocker != MarketBlocker.None)
		{
			return new MarketCheck(marketBlocker, 0);
		}
		ReadOnlySpan<OwnedMap> owned = MapBag.Read(plugin.Catalog);
		ReadOnlySpan<TreasureTier> tiers = plugin.Catalog.Tiers;
		int num = 0;
		int num2 = int.MaxValue;
		for (int i = 0; i < tiers.Length; i++)
		{
			TreasureTier tier = tiers[i];
			if (Considered(configuration, session, in tier, onlyRank))
			{
				num++;
				if (!Holds(owned, tier.Rank))
				{
					num2 = Math.Min(num2, CapOf(configuration, tier.Rank));
				}
			}
		}
		if (num == 0)
		{
			return new MarketCheck(MarketBlocker.NoCaps, 0);
		}
		if (num2 == int.MaxValue)
		{
			return new MarketCheck(MarketBlocker.AllHeld, 0);
		}
		long num3 = BudgetLeft(configuration, session);
		if (num3 < num2)
		{
			return new MarketCheck(MarketBlocker.BudgetSpent, 0);
		}
		long num4 = MarketBoardOps.Gil() - configuration.MarketKeepGil;
		if (num4 < num2)
		{
			return new MarketCheck(MarketBlocker.NotEnoughGil, 0);
		}
		if (MarketBoardOps.EmptyBagSlots() == 0)
		{
			return new MarketCheck(MarketBlocker.BagFull, 0);
		}
		if (!MarketBoards.Reachable(MarketBoards.Resolve(configuration.MarketBoard)))
		{
			return new MarketCheck(MarketBlocker.BoardLocked, 0);
		}
		return new MarketCheck(MarketBlocker.None, (int)Math.Clamp(Math.Min(num3, num4) / num2, 1L, 2147483647L));
	}

	public static List<TreasureTier> Candidates(Plugin plugin, TreasureSession? session, byte onlyRank)
	{
		Configuration configuration = plugin.Configuration;
		ReadOnlySpan<OwnedMap> owned = MapBag.Read(plugin.Catalog);
		ReadOnlySpan<TreasureTier> tiers = plugin.Catalog.Tiers;
		bool flag = configuration.MapOrder == MapOrder.HighestFirst;
		List<TreasureTier> list = new List<TreasureTier>();
		for (int i = 0; i < tiers.Length; i++)
		{
			TreasureTier tier = tiers[flag ? (tiers.Length - 1 - i) : i];
			if (Considered(configuration, session, in tier, onlyRank) && !Holds(owned, tier.Rank))
			{
				list.Add(tier);
			}
		}
		return list;
	}

	public static bool TryFindTier(TreasureCatalog catalog, string query, out TreasureTier found)
	{
		string text = GameText.Fold(query);
		if (uint.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var result))
		{
			return catalog.TryGetByTimewornItem(result, out found);
		}
		found = default;
		bool flag = false;
		ReadOnlySpan<TreasureTier> tiers = catalog.Tiers;
		for (int i = 0; i < tiers.Length; i++)
		{
			TreasureTier tier = tiers[i];
			string text2 = GameText.Fold(tier.Name);
			if (string.Equals(text2, text, StringComparison.OrdinalIgnoreCase))
			{
				found = tier;
				return true;
			}
			if (GameText.Contains(text2, text) && (!flag || (CanBeBought(in tier) && !CanBeBought(in found))))
			{
				found = tier;
				flag = true;
			}
		}
		return flag;
	}

	public static LocString Reason(MarketBlocker blocker)
	{
		return blocker switch
		{
			MarketBlocker.Off => L.Market.ReasonOff, 
			MarketBlocker.Unsupported => L.Market.ReasonUnsupported, 
			MarketBlocker.FreeTrial => L.Market.ReasonFreeTrial, 
			MarketBlocker.InDuty => L.Market.ReasonInDuty, 
			MarketBlocker.Stopped => L.Market.ReasonStopped, 
			MarketBlocker.NoCaps => L.Market.ReasonNoCaps, 
			MarketBlocker.AllHeld => L.Market.ReasonAllHeld, 
			MarketBlocker.BudgetSpent => L.Market.ReasonBudgetSpent, 
			MarketBlocker.NotEnoughGil => L.Market.ReasonNotEnoughGil, 
			MarketBlocker.BagFull => L.Market.ReasonBagFull, 
			_ => L.Market.ReasonBoardLocked, 
		};
	}

	private static MarketBlocker GateBlocker(Configuration configuration, TreasureSession? session)
	{
		if (!configuration.MarketBuyingEnabled)
		{
			return MarketBlocker.Off;
		}
		if (!MarketBoardOps.Supported() || MarketHooks.PlacementFailed)
		{
			return MarketBlocker.Unsupported;
		}
		if (Svc.Condition[ConditionFlag.OnFreeTrial])
		{
			return MarketBlocker.FreeTrial;
		}
		if (DutyWatcher.InContent())
		{
			return MarketBlocker.InDuty;
		}
		if (session == null || !session.MarketStopped)
		{
			return MarketBlocker.None;
		}
		return MarketBlocker.Stopped;
	}

	private static bool Considered(Configuration configuration, TreasureSession? session, in TreasureTier tier, byte onlyRank)
	{
		if (!CanBeBought(in tier) || CapOf(configuration, tier.Rank) == 0)
		{
			return false;
		}
		if (onlyRank != 0)
		{
			return tier.Rank == onlyRank;
		}
		if (MapTierRules.IsEnabled(configuration, in tier))
		{
			if (session == null)
			{
				return true;
			}
			return !session.MarketSkips(tier.Rank);
		}
		return false;
	}

	private static bool Holds(ReadOnlySpan<OwnedMap> owned, byte rank)
	{
		for (int i = 0; i < owned.Length; i++)
		{
			if (owned[i].Tier.Rank == rank)
			{
				return true;
			}
		}
		return false;
	}
}
