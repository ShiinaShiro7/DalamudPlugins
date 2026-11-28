namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal sealed class VaultOneironHandler : TreasureDungeonHandler
{
	public override DungeonProfile Profile => DungeonProfiles.VaultOneiron;

	protected override IAdvanceStrategy Advance => SlotAdvance.Instance;

	protected override ITransitStrategy Transit => StayInPlaceTransit.Instance;
}
