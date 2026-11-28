using System.Numerics;

namespace ShiroAutoTreasureMaps.Core.Game.Ops;

internal readonly record struct RepairMender(uint TerritoryId, Vector3 Position, uint DataId, string Name);
