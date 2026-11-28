using ShiroAutoTreasureMaps.Core.Tasks;

namespace ShiroAutoTreasureMaps.Core.Supply;

internal interface IMapSupplyStep
{
	string Name { get; }

	TreasurePhase Phase { get; }

	int TimeoutMs { get; }

	bool SuppliesHeldMap { get; }

	MapSupplyCheck Check(Plugin plugin);

	MapSupplyTask CreateTask();
}
