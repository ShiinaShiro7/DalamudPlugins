using FFXIVClientStructs.FFXIV.Client.Game;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal readonly record struct OwnedMap(TreasureTier Tier, int Count, InventoryType Container, ushort Slot);
