using System.Collections.Frozen;
using System.Collections.Generic;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class MapPatches
{
	private static readonly FrozenDictionary<uint, GamePatch> byItem = new Dictionary<uint, GamePatch>
	{
		[6688u] = new GamePatch(2, 1),
		[6689u] = new GamePatch(2, 1),
		[6690u] = new GamePatch(2, 1),
		[6691u] = new GamePatch(2, 1),
		[6692u] = new GamePatch(2, 1),
		[8156u] = new GamePatch(2, 3),
		[12241u] = new GamePatch(3, 0),
		[12242u] = new GamePatch(3, 0),
		[12243u] = new GamePatch(3, 0),
		[17835u] = new GamePatch(4, 0),
		[17836u] = new GamePatch(4, 0),
		[19770u] = new GamePatch(4, 1),
		[26744u] = new GamePatch(5, 0),
		[26745u] = new GamePatch(5, 0),
		[24794u] = new GamePatch(4, 5),
		[33328u] = new GamePatch(5, 5),
		[36611u] = new GamePatch(6, 0),
		[36612u] = new GamePatch(6, 0),
		[39591u] = new GamePatch(6, 3),
		[39593u] = new GamePatch(6, 3),
		[39918u] = new GamePatch(6, 4),
		[43556u] = new GamePatch(7, 0),
		[43557u] = new GamePatch(7, 0),
		[46185u] = new GamePatch(7, 3),
		[44349u] = new GamePatch(7, 5)
	}.ToFrozenDictionary();

	public static GamePatch Of(uint itemId)
	{
		if (!byItem.TryGetValue(itemId, out var value))
		{
			return default;
		}
		return value;
	}
}
