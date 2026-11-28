namespace ShiroAutoTreasureMaps.Core.Treasure;

internal readonly record struct HeldMap(byte Rank, ushort SpotIndex, HeldMapSource Source);
