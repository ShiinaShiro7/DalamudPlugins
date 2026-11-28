using System;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Game.ClientState.Conditions;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Game.Ops;

internal static class GearsetSwitcher
{
	public const int NoGearset = -1;

	private const int MaxGearsetCount = 100;

	private const int SwitchTimeoutMs = 10000;

	private const int SwitchPollFrames = 5;

	private const byte LinkedGlamourPlate = 0;

	private const uint FirstCrafterClassJobId = 8u;

	private const uint LastGathererClassJobId = 18u;

	public static uint CurrentClassJobId()
	{
		return Svc.Objects.LocalPlayer?.ClassJob.RowId ?? 0;
	}

	public static bool OnCombatClass()
	{
		bool flag;
		switch (CurrentClassJobId())
		{
		case 0u:
		case 8u:
		case 9u:
		case 10u:
		case 11u:
		case 12u:
		case 13u:
		case 14u:
		case 15u:
		case 16u:
		case 17u:
		case 18u:
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		return !flag;
	}

	public unsafe static int CurrentGearsetIndex()
	{
		RaptureGearsetModule* ptr = RaptureGearsetModule.Instance();
		if (ptr != null)
		{
			return ptr->CurrentGearsetIndex;
		}
		return -1;
	}

	public static int ClassLevel(uint classJobId)
	{
		if (!Svc.Data.GetExcelSheet<ClassJob>().TryGetRow(classJobId, out var row))
		{
			return 0;
		}
		return Svc.PlayerState.GetClassJobLevel(row);
	}

	public unsafe static int FindBestGearset(uint classJobId)
	{
		RaptureGearsetModule* ptr = RaptureGearsetModule.Instance();
		if (ptr == null || classJobId == 0)
		{
			return -1;
		}
		int result = -1;
		int num = -1;
		for (int i = 0; i < 100; i++)
		{
			if (ptr->IsValidGearset(i))
			{
				RaptureGearsetModule.GearsetEntry* gearset = ptr->GetGearset(i);
				if (gearset != null && gearset->ClassJob == classJobId && !gearset->Flags.HasFlag(RaptureGearsetModule.GearsetFlag.MainHandMissing) && gearset->ItemLevel > num)
				{
					result = i;
					num = gearset->ItemLevel;
				}
			}
		}
		return result;
	}

	public static async Task<GearsetSwitchResult> EquipFor(uint classJobId, int preferredIndex, CancellationToken cancelToken)
	{
		if (CurrentClassJobId() == classJobId)
		{
			return GearsetSwitchResult.AlreadyOnClass;
		}
		int gearsetIndex = PickGearset(classJobId, preferredIndex);
		if (gearsetIndex == -1)
		{
			Log("Gearset: no gearset holds " + ClassJobLabel(classJobId));
			return GearsetSwitchResult.NoGearset;
		}
		if (Svc.Condition[ConditionFlag.InCombat])
		{
			Log($"Gearset: in combat, so gearset {gearsetIndex + 1} for {ClassJobLabel(classJobId)} waits");
			return GearsetSwitchResult.InCombat;
		}
		if (!TryEquip(gearsetIndex))
		{
			return GearsetSwitchResult.Refused;
		}
		long deadline = Environment.TickCount64 + 10000;
		while (Environment.TickCount64 < deadline)
		{
			if (cancelToken.IsCancellationRequested)
			{
				return GearsetSwitchResult.Cancelled;
			}
			if (CurrentClassJobId() == classJobId)
			{
				Log("Gearset: now on " + ClassJobLabel(classJobId));
				return GearsetSwitchResult.Switched;
			}
			try
			{
				await Svc.Framework.DelayTicks(5L, cancelToken);
			}
			catch (OperationCanceledException)
			{
				return GearsetSwitchResult.Cancelled;
			}
		}
		Log($"Gearset: the class did not change within {10}s of equipping gearset {gearsetIndex + 1} (still {ClassJobLabel(CurrentClassJobId())})");
		return GearsetSwitchResult.TimedOut;
	}

	public static bool EquipWithoutWaiting(uint classJobId, int preferredIndex)
	{
		if (CurrentClassJobId() == classJobId)
		{
			return true;
		}
		int num = PickGearset(classJobId, preferredIndex);
		if (num != -1 && !Svc.Condition[ConditionFlag.InCombat])
		{
			return TryEquip(num);
		}
		return false;
	}

	public static bool HasGearsetFor(uint classJobId, int preferredIndex)
	{
		return PickGearset(classJobId, preferredIndex) != -1;
	}

	public static string ClassJobLabel(uint classJobId)
	{
		string text = Svc.Data.GetExcelSheet<ClassJob>().GetRowOrDefault(classJobId)?.Abbreviation.ExtractText();
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		return $"class {classJobId}";
	}

	private unsafe static int PickGearset(uint classJobId, int preferredIndex)
	{
		RaptureGearsetModule* ptr = RaptureGearsetModule.Instance();
		if (ptr != null && preferredIndex != -1 && ptr->IsValidGearset(preferredIndex))
		{
			RaptureGearsetModule.GearsetEntry* gearset = ptr->GetGearset(preferredIndex);
			if (gearset != null && gearset->ClassJob == classJobId)
			{
				return preferredIndex;
			}
		}
		return FindBestGearset(classJobId);
	}

	private unsafe static bool TryEquip(int gearsetIndex)
	{
		RaptureGearsetModule* ptr = RaptureGearsetModule.Instance();
		RaptureGearsetModule.GearsetEntry* ptr2 = ((ptr == null) ? null : ptr->GetGearset(gearsetIndex));
		if (ptr2 == null)
		{
			return false;
		}
		Log($"Gearset: equipping gearset {gearsetIndex + 1} ({ClassJobLabel(ptr2->ClassJob)}) from {ClassJobLabel(CurrentClassJobId())}");
		int num = ptr->EquipGearset(gearsetIndex, 0);
		if (num == 0)
		{
			return true;
		}
		RunLog.Warning($"Gearset: the game refused gearset {gearsetIndex + 1} (EquipGearset returned {num})", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\GearsetSwitcher.cs");
		return false;
	}

	private static void Log(string message)
	{
		RunLog.Info(message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\GearsetSwitcher.cs");
	}
}
