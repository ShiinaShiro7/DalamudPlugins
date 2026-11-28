using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Tasks;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal interface ITransitStrategy
{
	Task<bool> Run(AutoCommon.DungeonContext context, AdvanceOutcome advance);
}
