using ShiroAutoTreasureMaps.Core.Travel;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal readonly record struct TreasureTier(string Name, uint TimewornItemId, uint KeyItemId, uint PortalKeyItemId, byte Rank, byte MaxPartySize, byte SpotCount, ExpansionKind Expansion, bool Undersea, bool Tradable)
{
	public bool HasPortal => PortalKeyItemId != 0;

	public GamePatch Patch => MapPatches.Of(TimewornItemId);

	public bool TunedForFullParty => MaxPartySize >= 8;

	private const byte FullPartySize = 8;
}
