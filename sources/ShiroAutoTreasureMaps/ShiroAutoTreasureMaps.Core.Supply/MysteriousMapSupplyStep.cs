using System;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Core.Travel;
using ShiroAutoTreasureMaps.Core.Treasure;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Supply;

internal sealed class MysteriousMapSupplyStep : IMapSupplyStep
{
	private const int TaskTimeoutMs = 240000;

	public string Name => "mysterious map";

	public TreasurePhase Phase => TreasurePhase.Buying;

	public int TimeoutMs => 240000;

	public bool SuppliesHeldMap => false;

	public MapSupplyCheck Check(Plugin plugin)
	{
		Configuration configuration = plugin.Configuration;
		if (!configuration.BuyMysteriousMaps)
		{
			return MapSupplyCheck.NothingToGive(L.Maps.MysteriousReasonOff);
		}
		TreasureSession sessionSnapshot = plugin.Controller.SessionSnapshot;
		if (sessionSnapshot != null && sessionSnapshot.MysteriousMapGaveUp)
		{
			return MapSupplyCheck.NothingToGive(L.Maps.MysteriousReasonGaveUp);
		}
		TreasureCatalog catalog = plugin.Catalog;
		if (!catalog.TryGetByTimewornItem(MysteriousMapOps.MapItemId, out var tier) || !MapTierRules.IsEnabled(configuration, in tier))
		{
			return MapSupplyCheck.NothingToGive(L.Maps.MysteriousReasonTierOff);
		}
		if (MapBag.TryFind(catalog, tier.Rank, out var _))
		{
			return MapSupplyCheck.NothingToGive(L.Maps.MysteriousReasonHeld);
		}
		if (!DecipherOps.Unlocked())
		{
			return MapSupplyCheck.Unable(L.Decipher.NotUnlocked);
		}
		if (!MysteriousMapOps.QuestComplete())
		{
			return MapSupplyCheck.Unable(L.Maps.MysteriousReasonQuest);
		}
		int num = MysteriousMapOps.TomestonesHeld() / Math.Max(1, MysteriousMapOps.Price);
		if (num == 0)
		{
			return MapSupplyCheck.Unable(L.Maps.MysteriousReasonTomestones);
		}
		if (!GatherOps.HasFreeBagSlot())
		{
			return MapSupplyCheck.Unable(L.Gather.ReasonBagsFull);
		}
		if (Svc.ClientState.TerritoryType != 156 && !ZoneAetherytes.IsAttuned(24u))
		{
			return MapSupplyCheck.Unable(L.Maps.MysteriousReasonAetheryte);
		}
		return MapSupplyCheck.Ready(num);
	}

	public MapSupplyTask CreateTask()
	{
		return new MysteriousMapTask();
	}
}
