using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Core.Treasure;

namespace ShiroAutoTreasureMaps.Core.Supply;

internal sealed class BagSupplyStep : IMapSupplyStep
{
	private const int TaskTimeoutMs = 120000;

	public string Name => "bags";

	public TreasurePhase Phase => TreasurePhase.Deciphering;

	public int TimeoutMs => 120000;

	public bool SuppliesHeldMap => true;

	public MapSupplyCheck Check(Plugin plugin)
	{
		if (!DecipherOps.Unlocked())
		{
			return MapSupplyCheck.Unable(L.Decipher.NotUnlocked);
		}
		DecipherIssue decipherIssue = DecipherReadiness.PickNext(plugin.Catalog, plugin.Configuration, out var _);
		if (decipherIssue != DecipherIssue.None)
		{
			return MapSupplyCheck.NothingToGive(DecipherIssues.Reason(decipherIssue));
		}
		return MapSupplyCheck.Ready(MapTierRules.EnabledCount(MapBag.Read(plugin.Catalog), plugin.Configuration));
	}

	public MapSupplyTask CreateTask()
	{
		return new BagDecipherTask();
	}
}
