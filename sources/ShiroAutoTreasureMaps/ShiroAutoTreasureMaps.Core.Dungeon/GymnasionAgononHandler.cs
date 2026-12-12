namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal sealed class GymnasionAgononHandler : TreasureDungeonHandler
{
	public override DungeonProfile Profile => DungeonProfiles.GymnasionAgonon;

	protected override IAdvanceStrategy Advance => SlotAdvance.Instance;

	protected override ITransitStrategy Transit => StayInPlaceTransit.Instance;
}
