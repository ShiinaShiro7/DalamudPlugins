using System.Numerics;

namespace ShiroAutoTreasureMaps.Core.Tasks;

internal readonly record struct PortalLead(Vector3 Near, ulong[] Before);
