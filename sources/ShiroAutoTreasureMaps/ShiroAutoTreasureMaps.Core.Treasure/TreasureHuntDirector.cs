using System;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.System.Framework;
using FFXIVClientStructs.Interop;
using FFXIVClientStructs.STD;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class TreasureHuntDirector
{
	private const long MaxPlausibleSeconds = 3600L;

	public unsafe static bool IsActive()
	{
		return Find() != null;
	}

	public unsafe static bool TryReadTimes(out long startTimestamp, out long endTimestamp)
	{
		startTimestamp = 0L;
		endTimestamp = 0L;
		Director* ptr = Find();
		if (ptr == null)
		{
			return false;
		}
		startTimestamp = ptr->DirectorStartTimestamp;
		endTimestamp = ptr->DirectorEndTimestamp;
		if (endTimestamp > startTimestamp)
		{
			return endTimestamp - startTimestamp <= 3600;
		}
		return false;
	}

	public static long SecondsUntil(long endTimestamp)
	{
		if (endTimestamp <= 0)
		{
			return -1L;
		}
		long num = endTimestamp - ServerNow();
		if (num > 3600)
		{
			return -1L;
		}
		return Math.Max(0L, num);
	}

	public static long ServerNow()
	{
		if (Framework.Addresses.GetServerTime.Value == 0)
		{
			return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		}
		return Framework.GetServerTime();
	}

	private unsafe static Director* Find()
	{
		UIState* ptr = UIState.Instance();
		if (ptr != null && IsTreasureHunt(ptr->DirectorTodo.Director))
		{
			return ptr->DirectorTodo.Director;
		}
		EventFramework* ptr2 = EventFramework.Instance();
		if (ptr2 == null)
		{
			return null;
		}
		ref StdVector<Pointer<Director>> reference = ref ptr2->DirectorModule.DirectorList;
		long longCount = reference.LongCount;
		for (long num = 0L; num < longCount; num++)
		{
			Director* value = reference[num].Value;
			if (IsTreasureHunt(value))
			{
				return value;
			}
		}
		return null;
	}

	private unsafe static bool IsTreasureHunt(Director* director)
	{
		if (director != null)
		{
			return director->Info.EventId.ContentId == EventHandlerContent.TreasureHuntDirector;
		}
		return false;
	}
}
