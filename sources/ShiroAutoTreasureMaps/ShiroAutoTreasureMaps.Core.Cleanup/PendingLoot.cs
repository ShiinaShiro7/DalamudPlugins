namespace ShiroAutoTreasureMaps.Core.Cleanup;

internal readonly record struct PendingLoot(uint ItemId, int Quantity, bool HighQuality);
