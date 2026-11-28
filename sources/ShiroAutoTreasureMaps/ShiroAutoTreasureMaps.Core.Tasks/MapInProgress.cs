using System;
using System.Collections.Generic;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Treasure;

namespace ShiroAutoTreasureMaps.Core.Tasks;

internal sealed class MapInProgress(TreasureTier tier, DigSpot spot)
{
	public TreasureTier Tier { get; } = tier;

	public DigSpot Spot { get; set; } = spot;

	public long StartedAtMs { get; } = Environment.TickCount64;

	public ulong CofferId { get; set; }

	public uint CofferEntityId { get; set; }

	public Vector3 CofferPosition { get; set; }

	public long CofferOpenedAtMs { get; set; }

	public Dictionary<uint, int>? BagsBefore { get; set; }

	public bool PortalSeen { get; set; }

	public bool CleanupBlocked { get; set; }

	public ulong[] PortalsBefore { get; set; } = Array.Empty<ulong>();

	public int Wave { get; set; }

	public long WaveSeenAtMs { get; set; }

	public bool CofferOpened => CofferOpenedAtMs != 0;
}
