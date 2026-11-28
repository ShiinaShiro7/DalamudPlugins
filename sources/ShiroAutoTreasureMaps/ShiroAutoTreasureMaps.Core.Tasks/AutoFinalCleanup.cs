using System.Threading.Tasks;

namespace ShiroAutoTreasureMaps.Core.Tasks;

public sealed class AutoFinalCleanup : AutoCommon
{
	private const int FinalCleanupWaitMs = 20000;

	protected override Task Execute()
	{
		return DiscardNotedLoot(20000, "Run end");
	}
}
