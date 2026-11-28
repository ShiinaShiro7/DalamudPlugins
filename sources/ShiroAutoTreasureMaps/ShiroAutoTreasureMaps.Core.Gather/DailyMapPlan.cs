namespace ShiroAutoTreasureMaps.Core.Gather;

internal readonly record struct DailyMapPlan(Gatherer Gatherer, int GearsetIndex, int ClassLevel, int GroupIndex)
{
	public MapGatherGroup Group => MapGatherTable.Groups[GroupIndex];

	public MapGatherArea Area => Group.AreaFor(Gatherer);

	public uint ClassJobId => MapGatherTable.ClassJobId(Gatherer);
}
