using System;
using FFXIVClientStructs.FFXIV.Client.Game.UI;

namespace ShiroAutoTreasureMaps.Core.Game.Player;

internal static class EnmityList
{
	public unsafe static bool Contains(uint entityId)
	{
		UIState* ptr = UIState.Instance();
		if (ptr == null)
		{
			return false;
		}
		Hater* hater = &ptr->Hater;
		Span<HaterInfo> haters = hater->Haters;
		int num = Math.Min(hater->HaterCount, haters.Length);
		for (int i = 0; i < num; i++)
		{
			if (haters[i].EntityId == entityId)
			{
				return true;
			}
		}
		return false;
	}
}
