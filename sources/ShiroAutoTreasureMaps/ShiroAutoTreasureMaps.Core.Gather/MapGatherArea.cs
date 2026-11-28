using System.Collections.Immutable;
using System.Numerics;

namespace ShiroAutoTreasureMaps.Core.Gather;

internal readonly record struct MapGatherArea(ushort BaseId, ushort TerritoryId, ushort AetheryteId, Vector3 Centre, ushort Radius, ImmutableArray<uint> PointIds, ImmutableArray<Vector3> Nodes);
