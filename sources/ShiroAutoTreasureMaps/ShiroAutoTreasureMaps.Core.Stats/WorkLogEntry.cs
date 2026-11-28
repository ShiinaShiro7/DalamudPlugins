using System;
using System.Collections.Generic;

namespace ShiroAutoTreasureMaps.Core.Stats;

[Serializable]
internal sealed class WorkLogEntry
{
	public int Number { get; set; }

	public DateTime AtUtc { get; set; }

	public string Sender { get; set; } = string.Empty;

	public string ZoneName { get; set; } = string.Empty;

	public uint TerritoryId { get; set; }

	public int Gil { get; set; }

	public bool Portal { get; set; }

	public int Floor { get; set; }

	public int Rounds { get; set; }

	public int Seconds { get; set; }

	public Dictionary<uint, int>? Loot { get; set; }
}
