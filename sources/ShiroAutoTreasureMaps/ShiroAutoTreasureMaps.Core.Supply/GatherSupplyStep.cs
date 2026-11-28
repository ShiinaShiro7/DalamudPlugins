using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Gather;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Tasks;

namespace ShiroAutoTreasureMaps.Core.Supply;

internal sealed class GatherSupplyStep : IMapSupplyStep
{
	private const int TaskTimeoutMs = 900000;

	private const int OneMap = 1;

	public string Name => "gather";

	public TreasurePhase Phase => TreasurePhase.Gathering;

	public int TimeoutMs => 900000;

	public bool SuppliesHeldMap => true;

	public MapSupplyCheck Check(Plugin plugin)
	{
		DailyMapRefusal dailyMapRefusal = DailyMapPlanner.CheckForRun(plugin, out var _, out var reading);
		switch (dailyMapRefusal)
		{
		case DailyMapRefusal.Off:
			return MapSupplyCheck.NothingToGive(L.Gather.ReasonOff);
		default:
			return MapSupplyCheck.Unable(DailyMapPlanner.Reason(dailyMapRefusal, in reading));
		case DailyMapRefusal.None:
		{
			TreasureSession sessionSnapshot = plugin.Controller.SessionSnapshot;
			if (sessionSnapshot != null && sessionSnapshot.DailyGatherTried)
			{
				return MapSupplyCheck.NothingToGive(L.Gather.ReasonNoMap);
			}
			if (!DecipherOps.Unlocked())
			{
				return MapSupplyCheck.Unable(L.Decipher.NotUnlocked);
			}
			return MapSupplyCheck.Ready(1);
		}
		}
	}

	public MapSupplyTask CreateTask()
	{
		return new GatherMapTask(forRun: true);
	}
}
