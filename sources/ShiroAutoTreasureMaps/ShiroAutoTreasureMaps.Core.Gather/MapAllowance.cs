using System;
using Dalamud.Game.ClientState.Conditions;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.System.Framework;

namespace ShiroAutoTreasureMaps.Core.Gather;

internal static class MapAllowance
{
	private const long Pending = -1L;

	private const long ServerSlackSeconds = 5L;

	private const long NeverMs = -4611686018427387904L;

	private const int MinimumRequestGapMs = 10000;

	private const int RepeatRequestMs = 60000;

	private const int ViewedWindowMs = 2000;

	private static bool requestedThisLogin;

	private static bool markedUsed;

	private static bool askedSinceMarkedUsed;

	private static long lastKnown = -1L;

	private static long lastRequestAtMs = -4611686018427387904L;

	private static long viewedAtMs = -4611686018427387904L;

	public unsafe static bool ReplyPending
	{
		get
		{
			UIState* ptr = UIState.Instance();
			if (ptr != null)
			{
				return ptr->NextMapAllowanceTimestamp == -1;
			}
			return true;
		}
	}

	public unsafe static AllowanceReading Read()
	{
		UIState* ptr = UIState.Instance();
		if (!requestedThisLogin || ptr == null)
		{
			return new AllowanceReading(AllowanceState.Unknown, 0L, 0L);
		}
		long nextMapAllowanceTimestamp = ptr->NextMapAllowanceTimestamp;
		if (markedUsed)
		{
			if (!askedSinceMarkedUsed || nextMapAllowanceTimestamp == -1)
			{
				return new AllowanceReading(AllowanceState.Unknown, 0L, 0L);
			}
			markedUsed = false;
		}
		if (nextMapAllowanceTimestamp == -1)
		{
			nextMapAllowanceTimestamp = lastKnown;
		}
		else
		{
			lastKnown = nextMapAllowanceTimestamp;
		}
		if (nextMapAllowanceTimestamp == -1)
		{
			return new AllowanceReading(AllowanceState.Unknown, 0L, 0L);
		}
		long serverTime = Framework.GetServerTime();
		return new AllowanceReading(((ulong)nextMapAllowanceTimestamp <= (ulong)(serverTime + 5)) ? AllowanceState.Available : AllowanceState.Waiting, nextMapAllowanceTimestamp, serverTime);
	}

	public unsafe static bool Request(string reason)
	{
		UIState* ptr = UIState.Instance();
		if (ptr == null || !CanAsk())
		{
			return false;
		}
		long tickCount = Environment.TickCount64;
		if (tickCount - lastRequestAtMs < 10000)
		{
			return false;
		}
		lastRequestAtMs = tickCount;
		requestedThisLogin = true;
		askedSinceMarkedUsed = markedUsed;
		ptr->RequestResetTimestamps();
		RunLog.Debug("Daily map: asked the server for the next map allowance (" + reason + ").", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Gather\\MapAllowance.cs");
		return true;
	}

	public static void MarkUsed()
	{
		markedUsed = true;
		askedSinceMarkedUsed = false;
		lastKnown = -1L;
		RunLog.Debug("Daily map: today's map is gathered; the allowance counts as used until the server replies again.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Gather\\MapAllowance.cs");
	}

	public static void NoteViewed()
	{
		viewedAtMs = Environment.TickCount64;
	}

	public static void Tick(Configuration configuration)
	{
		if (!Svc.ClientState.IsLoggedIn)
		{
			Forget();
		}
		else
		{
			if (!configuration.GatherDailyMap)
			{
				return;
			}
			if (!requestedThisLogin)
			{
				Request("after login");
				return;
			}
			long tickCount = Environment.TickCount64;
			if (tickCount - lastRequestAtMs < 60000)
			{
				return;
			}
			switch (Read().State)
			{
			case AllowanceState.Unknown:
				Request("no reply yet");
				break;
			case AllowanceState.Available:
				if (tickCount - viewedAtMs <= 2000)
				{
					Request("window open");
				}
				break;
			}
		}
	}

	private static bool CanAsk()
	{
		if (Svc.Objects.LocalPlayer != null && !Svc.Condition[ConditionFlag.BetweenAreas])
		{
			return !Svc.Condition[ConditionFlag.BetweenAreas51];
		}
		return false;
	}

	private static void Forget()
	{
		requestedThisLogin = false;
		markedUsed = false;
		askedSinceMarkedUsed = false;
		lastKnown = -1L;
	}
}
