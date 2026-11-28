namespace ShiroAutoTreasureMaps;

public sealed class ConsumableEntry
{
	public uint ItemId { get; set; }

	public string Name { get; set; } = "";

	public uint StatusId { get; set; }

	public bool CanBeHq { get; set; }
}
