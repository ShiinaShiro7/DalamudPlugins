using System;
using System.Text;
using Dalamud.Plugin.Services;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game.UI;

namespace ShiroAutoTreasureMaps.Core.Game.Ops;

internal static class LootRolls
{
	private const string RollRequestCallSite = "48 8D 0D ?? ?? ?? ?? BA 05 00 00 00 E8 ?? ?? ?? ?? EB 4A 48 8D 4F 10";

	private const int LoadLootListLength = 7;

	private const int PassArgumentLength = 5;

	private const int CallLength = 5;

	private static bool resolved;

	private unsafe static delegate* unmanaged<Loot*, uint, uint, void> rollRequest;

	public unsafe static bool Available
	{
		get
		{
			if (Resolve())
			{
				return LootList() != null;
			}
			return false;
		}
	}

	public unsafe static int Pending(Func<uint, bool> fromChest)
	{
		Loot* ptr = LootList();
		if (ptr == null)
		{
			return 0;
		}
		Span<LootItem> items = ptr->Items;
		int num = 0;
		for (int i = 0; i < items.Length; i++)
		{
			if (AwaitsRoll(in items[i]) && fromChest(items[i].ChestObjectId))
			{
				num++;
			}
		}
		return num;
	}

	public unsafe static int PendingChests(Span<uint> into)
	{
		Loot* ptr = LootList();
		if (ptr == null)
		{
			return 0;
		}
		Span<LootItem> items = ptr->Items;
		int num = 0;
		for (int i = 0; i < items.Length; i++)
		{
			if (num >= into.Length)
			{
				break;
			}
			uint chestObjectId = items[i].ChestObjectId;
			if (AwaitsRoll(in items[i]) && !((ReadOnlySpan<uint>)into.Slice(0, num)).Contains(chestObjectId))
			{
				into[num++] = chestObjectId;
			}
		}
		return num;
	}

	public unsafe static int Roll(LootRoll choice, Func<uint, bool> fromChest)
	{
		if (choice == LootRoll.Manual || !Available)
		{
			return 0;
		}
		Loot* ptr = LootList();
		if (ptr == null)
		{
			return 0;
		}
		Span<LootItem> items = ptr->Items;
		int num = 0;
		for (int i = 0; i < items.Length; i++)
		{
			ref LootItem reference = ref items[i];
			if (AwaitsRoll(in reference) && fromChest(reference.ChestObjectId))
			{
				RollResult rollResult = RollFor(choice, reference.RollState);
				RunLog.Info($"Loot: rolling {rollResult} on item {reference.ItemId} x{reference.ItemCount} (slot {i}, chest {reference.ChestObjectId:X}, state {reference.RollState}, {reference.Time:F0}s of {reference.MaxTime:F0}s left).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\LootRolls.cs");
				rollRequest(ptr, (uint)rollResult, (uint)i);
				num++;
			}
		}
		return num;
	}

	public unsafe static string Describe()
	{
		Loot* ptr = LootList();
		if (ptr == null)
		{
			return "the loot list is not available";
		}
		Span<LootItem> items = ptr->Items;
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < items.Length; i++)
		{
			ref LootItem reference = ref items[i];
			if (reference.ItemId != 0)
			{
				StringBuilder stringBuilder2 = stringBuilder.Append((stringBuilder.Length == 0) ? string.Empty : ", ");
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(38, 7, stringBuilder2);
				handler.AppendLiteral("slot ");
				handler.AppendFormatted(i);
				handler.AppendLiteral(": item ");
				handler.AppendFormatted(reference.ItemId);
				handler.AppendLiteral(" x");
				handler.AppendFormatted(reference.ItemCount);
				handler.AppendLiteral(" from chest ");
				handler.AppendFormatted(reference.ChestObjectId, "X");
				handler.AppendLiteral(" (");
				handler.AppendFormatted(reference.RollState);
				handler.AppendLiteral(", ");
				handler.AppendFormatted(reference.RollResult);
				handler.AppendLiteral(", mode ");
				handler.AppendFormatted(reference.LootMode);
				handler.AppendLiteral(")");
				stringBuilder2.Append(ref handler);
			}
		}
		if (stringBuilder.Length != 0)
		{
			return stringBuilder.ToString();
		}
		return "no items";
	}

	private unsafe static Loot* LootList()
	{
		if (Loot.Addresses.Instance.Value != 0)
		{
			return Loot.Instance();
		}
		return null;
	}

	private static bool AwaitsRoll(in LootItem item)
	{
		bool flag = item.ItemId != 0 && item.RollResult == RollResult.UnAwarded;
		if (flag)
		{
			RollState rollState = item.RollState;
			bool flag2 = rollState <= RollState.UpToPass;
			flag = flag2;
		}
		return flag;
	}

	private static RollResult RollFor(LootRoll choice, RollState state)
	{
		if (state != RollState.UpToPass)
		{
			switch (choice)
			{
			case LootRoll.Need:
				if (state != RollState.UpToNeed)
				{
					break;
				}
				return RollResult.Needed;
			case LootRoll.Pass:
				return RollResult.Passed;
			}
			return RollResult.Greeded;
		}
		return RollResult.Passed;
	}

	private unsafe static bool Resolve()
	{
		if (resolved)
		{
			return rollRequest != (delegate* unmanaged<Loot*, uint, uint, void>)null;
		}
		resolved = true;
		ISigScanner sigScanner = Svc.SigScanner;
		if (!sigScanner.TryScanText("48 8D 0D ?? ?? ?? ?? BA 05 00 00 00 E8 ?? ?? ?? ?? EB 4A 48 8D 4F 10", out var result))
		{
			RunLog.Warning("Loot: the client's roll request was not found, so loot rolls are left to you.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\LootRolls.cs");
			return false;
		}
		nint num = RelativeTarget(result, 7);
		nint num2 = RelativeTarget(result + 7 + 5, 5);
		nint num3 = sigScanner.Module.BaseAddress + (nint)sigScanner.TextSectionOffset;
		if (num != Loot.Addresses.Instance.Value || num2 < num3 || num2 >= num3 + sigScanner.TextSectionSize)
		{
			RunLog.Warning($"Loot: the call at 0x{result:X} does not pass the loot list to a roll request, so loot rolls are left to you.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\LootRolls.cs");
			return false;
		}
		rollRequest = (delegate* unmanaged<Loot*, uint, uint, void>)num2;
		RunLog.Debug($"Loot: roll request resolved at 0x{num2:X}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\LootRolls.cs");
		return true;
	}

	private unsafe static nint RelativeTarget(nint instruction, int length)
	{
		return instruction + length + *(int*)(instruction + length - 4);
	}
}
