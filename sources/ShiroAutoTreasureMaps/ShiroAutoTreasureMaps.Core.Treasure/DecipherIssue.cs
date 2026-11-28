namespace ShiroAutoTreasureMaps.Core.Treasure;

internal enum DecipherIssue : byte
{
	None,
	NotLoggedIn,
	Deciphering,
	TaskRunning,
	RunActive,
	MapHeld,
	NotUnlocked,
	InDuty,
	Mounted,
	PlayerBusy,
	NoMaps,
	NoEnabledMaps,
	ListNotShown,
	MapNotListed,
	PromptNotShown,
	PromptMismatch,
	NotConfirmed,
	Refused,
	Cancelled
}
