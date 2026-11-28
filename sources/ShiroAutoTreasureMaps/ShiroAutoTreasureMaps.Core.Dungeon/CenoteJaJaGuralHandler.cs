namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal sealed class CenoteJaJaGuralHandler : TreasureDungeonHandler
{
	public override DungeonProfile Profile => DungeonProfiles.CenoteJaJaGural;

	protected override IAdvanceStrategy Advance => GateAdvance.Instance;

	protected override ITransitStrategy Transit => WalkIntoCircleTransit.Instance;
}
