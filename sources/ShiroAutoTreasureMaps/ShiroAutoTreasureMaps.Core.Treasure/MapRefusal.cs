namespace ShiroAutoTreasureMaps.Core.Treasure;

internal enum MapRefusal : byte
{
	None,
	NotLoggedIn,
	RunActive,
	TaskRunning,
	NeedsPlugins,
	NoMap,
	Unresolved,
	PortalMap,
	Undersea,
	NotUnlocked,
	InDuty,
	PartyNotInArea,
	BoundByDuty,
	PartyBoundByDuty,
	PortalDug,
	CofferPrompt,
	NotCombatClass
}
