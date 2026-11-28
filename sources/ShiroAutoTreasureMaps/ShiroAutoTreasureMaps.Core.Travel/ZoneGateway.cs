using System.Numerics;

namespace ShiroAutoTreasureMaps.Core.Travel;

internal readonly record struct ZoneGateway(uint AetheryteId, uint TerritoryId, string Name, Vector3 Position);
