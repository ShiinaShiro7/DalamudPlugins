using System;
using System.Collections.Generic;

namespace ShiroAutoTreasureMaps.Core.Stats;

[Serializable]
internal sealed class MapLogEntry
{
	public int Number { get; set; }

	public DateTime AtUtc { get; set; }

	public uint MapItemId { get; set; }

	public bool Portal { get; set; }

	public int Floor { get; set; }

	public int Rounds { get; set; }

	public int Deaths { get; set; }

	public int Seconds { get; set; }

	public Dictionary<uint, int>? Loot { get; set; }
}
