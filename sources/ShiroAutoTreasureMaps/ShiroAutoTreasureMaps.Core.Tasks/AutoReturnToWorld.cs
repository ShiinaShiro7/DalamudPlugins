using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Ipc;
using ShiroAutoTreasureMaps.Core.Market;
using ShiroAutoTreasureMaps.Core.Travel;

namespace ShiroAutoTreasureMaps.Core.Tasks;

public sealed class AutoReturnToWorld(uint worldId) : AutoCommon
{
	private readonly uint worldId = worldId;

	protected override async Task Execute()
	{
		if (Worlds.Current == worldId)
		{
			return;
		}
		string name = Worlds.NameOf(worldId);
		if (!LifestreamIPC.Instance.CanVisit(name))
		{
			Warn($"Run end: Lifestream cannot visit {name} from here; staying on {Worlds.NameOf(Worlds.Current)}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoReturnToWorld.cs");
			return;
		}
		Diag("Run end: travelling back to " + name + ", the world the run started on.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoReturnToWorld.cs");
		await HoldCombatMovementAndSettle("world-back");
		try
		{
			uint aetheryteId = MarketBoards.Resolve(Plugin.Instance.Configuration.MarketBoard).AetheryteId;
			if (!(await ChangeWorld(worldId, "world-back", aetheryteId)) && !CancelToken.IsCancellationRequested)
			{
				Warn($"Run end: could not travel back to {name}; staying on {Worlds.NameOf(Worlds.Current)}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoReturnToWorld.cs");
			}
		}
		finally
		{
			ReleaseCombatMovement("world-back");
		}
	}
}
