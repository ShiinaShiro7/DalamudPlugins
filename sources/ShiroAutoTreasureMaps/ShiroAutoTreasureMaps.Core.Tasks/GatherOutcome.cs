namespace ShiroAutoTreasureMaps.Core.Tasks;

internal enum GatherOutcome : byte
{
	Gathered,
	NoMap,
	AllowanceUsed,
	Failed,
	Cancelled
}
