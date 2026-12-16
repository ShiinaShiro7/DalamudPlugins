using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Core.Treasure;

namespace ShiroAutoTreasureMaps.Core.Supply;

internal sealed class SaddlebagSupplyStep : IMapSupplyStep
{
	private const int TaskTimeoutMs = 120000;

	public string Name => "saddlebag";

	public TreasurePhase Phase => TreasurePhase.Deciphering;

	public int TimeoutMs => 120000;

	public bool SuppliesHeldMap => false;

	public MapSupplyCheck Check(Plugin plugin)
	{
		if (!plugin.Configuration.SaddlebagMaps)
		{
			return MapSupplyCheck.NothingToGive(L.Maps.SaddlebagReasonOff);
		}
		TreasureSession sessionSnapshot = plugin.Controller.SessionSnapshot;
		if (sessionSnapshot != null && sessionSnapshot.SaddlebagGaveUp)
		{
			return MapSupplyCheck.NothingToGive(L.Maps.SaddlebagReasonGaveUp);
		}
		if (!DecipherOps.Unlocked())
		{
			return MapSupplyCheck.Unable(L.Decipher.NotUnlocked);
		}
		if (!SaddlebagMaps.Loaded(plugin.Catalog))
		{
			return MapSupplyCheck.Ready(0);
		}
		int num = SaddlebagMaps.EnabledCount(plugin.Catalog, plugin.Configuration);
		if (num == 0)
		{
			return MapSupplyCheck.NothingToGive(L.Maps.SaddlebagReasonNone);
		}
		if (!InventoryOps.HasFreeBagSlot())
		{
			return MapSupplyCheck.Unable(L.Maps.SaddlebagReasonBagsFull);
		}
		return MapSupplyCheck.Ready(num);
	}

	public MapSupplyTask CreateTask()
	{
		return new SaddlebagMapTask();
	}
}
