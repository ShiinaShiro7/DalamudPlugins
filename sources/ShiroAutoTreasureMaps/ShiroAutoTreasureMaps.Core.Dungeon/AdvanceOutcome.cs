using System.Collections.Generic;
using System.Numerics;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal readonly record struct AdvanceOutcome(AdvanceResult Result, int NextRound, uint BaseId, Vector3 At, IReadOnlySet<ulong> ObjectsBefore, long SinceMs)
{
	private static readonly IReadOnlySet<ulong> None = new HashSet<ulong>();

	public static AdvanceOutcome Of(AdvanceResult result)
	{
		return new AdvanceOutcome(result, 0, 0u, Vector3.Zero, None, 0L);
	}
}
