using System;
using System.Text;
using ShiroAutoTreasureMaps.Core.Treasure;
using Dalamud.Game.ClientState.Objects.SubKinds;
using ECommons;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using InteropGenerator.Runtime;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace ShiroAutoTreasureMaps.Core.Game.Ops;

internal static class DecipherOps
{
	private sealed record Texts(uint ActionId, uint UnlockLink, string Title, string Description, string[] PromptFragments)
	{
		public static Texts Read()
		{
			GeneralAction? rowOrDefault = Svc.Data.GetExcelSheet<GeneralAction>().GetRowOrDefault(19u);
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
			num = 1694;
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
			ExcelSheet<Addon> excelSheet = Svc.Data.GetExcelSheet<Addon>();
			string text = GameText.Fold(excelSheet.GetRowOrDefault(8102u)?.Text.ExtractText() ?? string.Empty);
			string text2 = GameText.Fold(excelSheet.GetRowOrDefault(8104u)?.Text.ExtractText() ?? string.Empty);
			Addon? rowOrDefault2 = excelSheet.GetRowOrDefault(8101u);
			string[] array = ((!rowOrDefault2.HasValue) ? Array.Empty<string>() : GameText.FixedFragments(rowOrDefault2.GetValueOrDefault().Text));
			RunLog.Debug($"Decipher texts: action {num2}, unlock link {num4}, title '{text}', description '{text2}', prompt fragments '{string.Join("' '", array)}'.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\DecipherOps.cs");
			return new Texts(num2, num4, text, text2, array);
		}
	}

	public const string MenuAddon = "SelectIconString";

	public const int NoEntry = -1;

	private const uint DecipherGeneralActionId = 19u;

	private const uint KnownDecipherActionId = 1694u;

	private const uint KnownUnlockLink = 25u;

	private const uint PromptAddonRow = 8101u;

	private const uint TitleAddonRow = 8102u;

	private const uint DescriptionAddonRow = 8104u;

	private const int CloseMenuValue = -1;

	private const int AgentListOffset = 40;

	private const int AgentListCapacity = 32;

	private const int TextSearchDepth = 1;

	private static Texts? texts;

	private static string[] foldedTierNames = Array.Empty<string>();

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

	public unsafe static uint ActionStatus()
	{
		ActionManager* ptr = ActionManager.Instance();
		if (ptr != null)
		{
			return ptr->GetActionStatus(ActionType.GeneralAction, 19u, 3758096384uL, checkRecastActive: true, checkCastingActive: true, null);
		}
		return 0u;
	}

	public unsafe static bool UseFromMenu()
	{
		ActionManager* ptr = ActionManager.Instance();
		if (ptr != null)
		{
			return ptr->UseAction(ActionType.GeneralAction, 19u, 3758096384uL, 0u, ActionManager.UseActionMode.None, 0u, null);
		}
		return false;
	}

	public unsafe static bool UseDirect(InventoryType container, ushort slot)
	{
		ActionManager* ptr = ActionManager.Instance();
		if (ptr != null)
		{
			IPlayerCharacter localPlayer = Svc.Objects.LocalPlayer;
			if (localPlayer != null)
			{
				uint extraParam = ((uint)container << 16) | slot;
				return ptr->UseAction(ActionType.Action, Sheet.ActionId, localPlayer.GameObjectId, extraParam, ActionManager.UseActionMode.None, 0u, null);
			}
		}
		return false;
	}

	public unsafe static bool MenuOpen()
	{
		AddonSelectIconString* menu;
		return TryGetMenu(out menu);
	}

	public unsafe static DecipherMenuMatch IdentifyMenu(TreasureCatalog catalog)
	{
		if (!TryGetMenu(out var menu))
		{
			return DecipherMenuMatch.NotOpen;
		}
		AtkUnitBase* unit = (AtkUnitBase*)menu;
		if (AddonShows(unit, Sheet.Title, whole: true) || AddonShows(unit, Sheet.Description, whole: false))
		{
			return DecipherMenuMatch.Titled;
		}
		if (!ListsAnyMap(menu, catalog))
		{
			return DecipherMenuMatch.Unrelated;
		}
		return DecipherMenuMatch.ListsMaps;
	}

	public unsafe static int FindMenuEntry(in TreasureTier tier)
	{
		if (!TryGetMenu(out var menu))
		{
			return -1;
		}
		string folded = GameText.Fold(tier.Name);
		int entryCount = menu->PopupMenu.PopupMenu.EntryCount;
		for (int i = 0; i < entryCount; i++)
		{
			if (GameText.Same(folded, EntryText(menu, i)))
			{
				return i;
			}
		}
		return -1;
	}

	public unsafe static int FindListedItem(uint itemId)
	{
		if (!TryGetMenu(out var menu))
		{
			return -1;
		}
		AgentModule* ptr = AgentModule.Instance();
		AgentInterface* ptr2 = ((ptr == null) ? null : ptr->GetAgentByInternalId(AgentId.TreasureHunt));
		if (ptr2 == null)
		{
			return -1;
		}
		int num = Math.Min(menu->PopupMenu.PopupMenu.EntryCount, 32);
		InventoryItem** ptr3 = (InventoryItem**)((byte*)ptr2 + 40);
		for (int i = 0; i < num; i++)
		{
			InventoryItem* ptr4 = ptr3[i];
			if (ptr4 != null && ptr4->ItemId == itemId)
			{
				return i;
			}
		}
		return -1;
	}

	public unsafe static string DescribeMenu()
	{
		if (!TryGetMenu(out var menu))
		{
			return "no list open";
		}
		StringBuilder stringBuilder = new StringBuilder();
		int entryCount = menu->PopupMenu.PopupMenu.EntryCount;
		for (int i = 0; i < entryCount; i++)
		{
			stringBuilder.Append((i == 0) ? string.Empty : ", ").Append(i).Append(": ")
				.Append(EntryText(menu, i));
		}
		if (stringBuilder.Length != 0)
		{
			return stringBuilder.ToString();
		}
		return "an empty list";
	}

	public static bool SelectMenuEntry(int index)
	{
		return NpcInteraction.FireCallback("SelectIconString", index);
	}

	public static bool CloseMenu()
	{
		return NpcInteraction.FireCallback("SelectIconString", -1);
	}

	public static DecipherPromptMatch MatchPrompt(string promptText, in TreasureTier target, TreasureCatalog catalog)
	{
		string text = GameText.Fold(promptText);
		ReadOnlySpan<TreasureTier> tiers = catalog.Tiers;
		string[] array = FoldedTierNames(catalog);
		byte b = 0;
		int num = 0;
		for (int i = 0; i < tiers.Length; i++)
		{
			string text2 = array[i];
			if (text2.Length > num && GameText.Contains(text, text2))
			{
				b = tiers[i].Rank;
				num = text2.Length;
			}
		}
		if (num > 0)
		{
			if (b != target.Rank)
			{
				return DecipherPromptMatch.NamesOtherMap;
			}
			return DecipherPromptMatch.NamesTarget;
		}
		if (!ShowsTemplate(text))
		{
			return DecipherPromptMatch.Unrelated;
		}
		return DecipherPromptMatch.TemplateOnly;
	}

	private static bool ShowsTemplate(string prompt)
	{
		string[] promptFragments = Sheet.PromptFragments;
		if (promptFragments.Length == 0)
		{
			return false;
		}
		for (int i = 0; i < promptFragments.Length; i++)
		{
			if (!GameText.Contains(prompt, promptFragments[i]))
			{
				return false;
			}
		}
		return true;
	}

	private static string[] FoldedTierNames(TreasureCatalog catalog)
	{
		ReadOnlySpan<TreasureTier> tiers = catalog.Tiers;
		if (foldedTierNames.Length == tiers.Length)
		{
			return foldedTierNames;
		}
		string[] array = new string[tiers.Length];
		for (int i = 0; i < tiers.Length; i++)
		{
			array[i] = GameText.Fold(tiers[i].Name);
		}
		foldedTierNames = array;
		return array;
	}

	private unsafe static bool TryGetMenu(out AddonSelectIconString* menu)
	{
		if (GenericHelpers.TryGetAddonByName<AtkUnitBase>("SelectIconString", out var AddonPtr) && GenericHelpers.IsAddonReady(AddonPtr))
		{
			menu = (AddonSelectIconString*)AddonPtr;
			return true;
		}
		menu = null;
		return false;
	}

	private unsafe static string EntryText(AddonSelectIconString* menu, int index)
	{
		CStringPointer* entryNames = menu->PopupMenu.PopupMenu.EntryNames;
		if (entryNames == null || !entryNames[index].HasValue)
		{
			return string.Empty;
		}
		return new ReadOnlySeStringSpan(entryNames[index].AsSpan()).ExtractText();
	}

	private unsafe static bool ListsAnyMap(AddonSelectIconString* menu, TreasureCatalog catalog)
	{
		int entryCount = menu->PopupMenu.PopupMenu.EntryCount;
		string[] array = FoldedTierNames(catalog);
		for (int i = 0; i < entryCount; i++)
		{
			string a = GameText.Fold(EntryText(menu, i));
			for (int j = 0; j < array.Length; j++)
			{
				if (string.Equals(a, array[j], StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
		}
		return false;
	}

	private unsafe static bool AddonShows(AtkUnitBase* unit, string needle, bool whole)
	{
		if (needle.Length == 0)
		{
			return false;
		}
		int num = ((unit->AtkValues != null) ? unit->AtkValuesCount : 0);
		for (int i = 0; i < num; i++)
		{
			AtkValue atkValue = unit->AtkValues[i];
			AtkValueType type = atkValue.Type;
			bool flag = ((type == AtkValueType.String || type == AtkValueType.ConstString || type == AtkValueType.ManagedString) ? true : false);
			if (flag && atkValue.String.HasValue && Matches(atkValue.String.AsSpan(), needle, whole))
			{
				return true;
			}
		}
		return NodesShow(&unit->UldManager, needle, whole, 1);
	}

	private unsafe static bool NodesShow(AtkUldManager* manager, string needle, bool whole, int depth)
	{
		for (int i = 0; i < manager->NodeListCount; i++)
		{
			AtkResNode* ptr = manager->NodeList[i];
			if (ptr == null)
			{
				continue;
			}
			AtkTextNode* asAtkTextNode = ptr->GetAsAtkTextNode();
			if (asAtkTextNode != null)
			{
				if (Matches(asAtkTextNode->NodeText.AsSpan(), needle, whole))
				{
					return true;
				}
				continue;
			}
			AtkComponentNode* asAtkComponentNode = ptr->GetAsAtkComponentNode();
			if (depth > 0 && asAtkComponentNode != null && asAtkComponentNode->Component != null && NodesShow(&asAtkComponentNode->Component->UldManager, needle, whole, depth - 1))
			{
				return true;
			}
		}
		return false;
	}

	private static bool Matches(ReadOnlySpan<byte> utf8, string needle, bool whole)
	{
		if (utf8.IsEmpty)
		{
			return false;
		}
		string text = GameText.Fold(new ReadOnlySeStringSpan(utf8).ExtractText());
		if (!whole)
		{
			return GameText.Contains(text, needle);
		}
		return string.Equals(text, needle, StringComparison.OrdinalIgnoreCase);
	}
}
