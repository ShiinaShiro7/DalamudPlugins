using System;
using ShiroAutoTreasureMaps.Core.Localization;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class DecipherIssues
{
	public static ReadOnlySpan<uint> FailureMessages => new uint[4] { 3767u, 3758u, 3788u, 579u };

	public static DecipherIssue FromMessage(uint logMessageId)
	{
		return logMessageId switch
		{
			3767u => DecipherIssue.MapHeld, 
			3758u => DecipherIssue.NoMaps, 
			3788u => DecipherIssue.InDuty, 
			_ => DecipherIssue.Refused, 
		};
	}

	public static bool Retryable(DecipherIssue issue)
	{
		if (issue - 12 <= DecipherIssue.Deciphering || issue - 16 <= DecipherIssue.NotLoggedIn)
		{
			return true;
		}
		return false;
	}

	public static LocString Reason(DecipherIssue issue)
	{
		return issue switch
		{
			DecipherIssue.NotLoggedIn => L.Decipher.NotLoggedIn, 
			DecipherIssue.Deciphering => L.Decipher.Deciphering, 
			DecipherIssue.TaskRunning => L.Decipher.TaskRunning, 
			DecipherIssue.RunActive => L.Decipher.RunActive, 
			DecipherIssue.MapHeld => L.Decipher.MapHeld, 
			DecipherIssue.NotUnlocked => L.Decipher.NotUnlocked, 
			DecipherIssue.InDuty => L.Decipher.InDuty, 
			DecipherIssue.Mounted => L.Decipher.Mounted, 
			DecipherIssue.PlayerBusy => L.Decipher.PlayerBusy, 
			DecipherIssue.NoMaps => L.Decipher.NoMaps, 
			DecipherIssue.NoEnabledMaps => L.Decipher.NoEnabledMaps, 
			DecipherIssue.ListNotShown => L.Decipher.ListNotShown, 
			DecipherIssue.MapNotListed => L.Decipher.MapNotListed, 
			DecipherIssue.PromptNotShown => L.Decipher.PromptNotShown, 
			DecipherIssue.PromptMismatch => L.Decipher.PromptMismatch, 
			DecipherIssue.NotConfirmed => L.Decipher.NotConfirmed, 
			DecipherIssue.Refused => L.Decipher.Refused, 
			_ => L.Decipher.Cancelled, 
		};
	}
}
