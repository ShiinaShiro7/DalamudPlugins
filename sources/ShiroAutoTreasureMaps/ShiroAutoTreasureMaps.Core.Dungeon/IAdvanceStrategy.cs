using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Tasks;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal interface IAdvanceStrategy
{
	Task<AdvanceOutcome> Run(AutoCommon.DungeonContext context);
}
