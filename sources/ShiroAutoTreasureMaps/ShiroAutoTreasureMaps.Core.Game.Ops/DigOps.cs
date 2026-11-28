using System;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Game.Ops;

internal static class DigOps
{
	private sealed record Texts(uint ActionId, uint UnlockLink, string[] CofferPromptFragments)
	{
		public static Texts Read()
		{
			GeneralAction? rowOrDefault = Svc.Data.GetExcelSheet<GeneralAction>().GetRowOrDefault(20u);
			int num;
			if (rowOrDefault.HasValue)
			{
				GeneralAction valueOrDefault = rowOrDefault.GetValueOrDefault();
				if (valueOrDefault.Action.RowId != 0)
				{
					num = (int)valueOrDefault.Action.RowId;
					goto IL_0057;
				}
			}
			num = 1695;
			goto IL_0057;
			IL_0057:
			uint num2 = (uint)num;
			int num3;
			if (rowOrDefault.HasValue)
			{
				GeneralAction valueOrDefault2 = rowOrDefault.GetValueOrDefault();
				if (valueOrDefault2.UnlockLink != 0)
				{
					num3 = valueOrDefault2.UnlockLink;
					goto IL_007e;
				}
			}
			num3 = 25;
			goto IL_007e;
			IL_007e:
			uint num4 = (uint)num3;
			Addon? rowOrDefault2 = Svc.Data.GetExcelSheet<Addon>().GetRowOrDefault(8105u);
			string[] array = ((!rowOrDefault2.HasValue) ? Array.Empty<string>() : GameText.FixedFragments(rowOrDefault2.GetValueOrDefault().Text));
			RunLog.Debug($"Dig texts: action {num2}, unlock link {num4}, coffer prompt fragments '{string.Join("' '", array)}'.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\DigOps.cs");
			return new Texts(num2, num4, array);
		}
	}

	private const uint DigGeneralActionId = 20u;

	private const uint KnownDigActionId = 1695u;

	private const uint KnownUnlockLink = 25u;

	private const uint CofferPromptAddonRow = 8105u;

	private static Texts? texts;

	private static Texts Sheet => texts ?? (texts = Texts.Read());

	public static uint ActionId => Sheet.ActionId;

	public unsafe static bool Unlocked()
	{
		UIState* ptr = UIState.Instance();
		if (ptr != null)
		{
			return ptr->IsUnlockLinkUnlocked(Sheet.UnlockLink);
		}
		return false;
	}

	public unsafe static bool RecastActive()
	{
		ActionManager* ptr = ActionManager.Instance();
		if (ptr != null)
		{
			if (!ptr->IsRecastTimerActive(ActionType.Action, Sheet.ActionId))
			{
				return ptr->IsRecastTimerActive(ActionType.GeneralAction, 20u);
			}
			return true;
		}
		return false;
	}

	public unsafe static uint ActionStatus()
	{
		ActionManager* ptr = ActionManager.Instance();
		if (ptr != null)
		{
			return ptr->GetActionStatus(ActionType.GeneralAction, 20u, 3758096384uL, checkRecastActive: true, checkCastingActive: true, null);
		}
		return 0u;
	}

	public unsafe static bool Use()
	{
		ActionManager* ptr = ActionManager.Instance();
		if (ptr != null)
		{
			return ptr->UseAction(ActionType.GeneralAction, 20u, 3758096384uL, 0u, ActionManager.UseActionMode.None, 0u, null);
		}
		return false;
	}

	public static bool IsCofferPrompt(string promptText)
	{
		string[] cofferPromptFragments = Sheet.CofferPromptFragments;
		if (cofferPromptFragments.Length == 0)
		{
			return false;
		}
		string folded = GameText.Fold(promptText);
		for (int i = 0; i < cofferPromptFragments.Length; i++)
		{
			if (!GameText.Contains(folded, cofferPromptFragments[i]))
			{
				return false;
			}
		}
		return true;
	}
}
