using System;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Localization;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using ECommons;
using ECommons.DalamudServices;
using ECommons.Throttlers;
using ECommons.UIHelpers.AddonMasterImplementations;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Common.Math;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Game.Ops;

internal static class RepairOps
{
	private const uint RepairGeneralActionId = 6u;

	private const float ConditionPerPercent = 300f;

	private const uint MaxConditionRaw = 30000u;

	private const float IntactConditionPercent = 100f;

	private const int EquippedGearSlotCount = 13;

	private const string RepairMenuKeyword = "repair";

	private const int FallbackRepairMenuIndex = 0;

	private const string RepairAddonName = "Repair";

	private const string SelectYesnoAddonName = "SelectYesno";

	private const string SelectIconStringAddonName = "SelectIconString";

	private const int InteractThrottleMs = 500;

	private const string TriggerThrottleKey = "ShiroAutoTreasureMaps.Repair.Trigger";

	private const string RepairAllThrottleKey = "ShiroAutoTreasureMaps.Repair.RepairAll";

	private const string YesnoThrottleKey = "ShiroAutoTreasureMaps.Repair.Yesno";

	private const string MenuThrottleKey = "ShiroAutoTreasureMaps.Repair.Menu";

	private const string MenderFallbackName = "the Grand Company mender";

	private const uint MaelstromMenderTerritoryId = 128u;

	private const uint MaelstromMenderDataId = 1003251u;

	private const uint TwinAdderMenderTerritoryId = 132u;

	private const uint TwinAdderMenderDataId = 1000394u;

	private const uint ImmortalFlamesMenderTerritoryId = 130u;

	private const uint ImmortalFlamesMenderDataId = 1004416u;

	private static readonly System.Numerics.Vector3 MaelstromMenderPosition = new System.Numerics.Vector3(17.715698f, 40.200005f, 3.9520264f);

	private static readonly System.Numerics.Vector3 TwinAdderMenderPosition = new System.Numerics.Vector3(24.826416f, -8f, 93.18677f);

	private static readonly System.Numerics.Vector3 ImmortalFlamesMenderPosition = new System.Numerics.Vector3(32.85266f, 6.999999f, -81.31531f);

	public unsafe static float LowestEquippedConditionPercent()
	{
		InventoryContainer* ptr = EquippedItems();
		if (ptr == null)
		{
			return 100f;
		}
		uint num = 30000u;
		bool flag = false;
		for (int i = 0; i < 13; i++)
		{
			InventoryItem* inventorySlot = ptr->GetInventorySlot(i);
			if (inventorySlot != null && inventorySlot->ItemId != 0)
			{
				flag = true;
				if (inventorySlot->Condition < num)
				{
					num = inventorySlot->Condition;
				}
			}
		}
		if (!flag)
		{
			return 100f;
		}
		return (float)num / 300f;
	}

	public static bool NeedsRepair(int thresholdPercent)
	{
		return LowestEquippedConditionPercent() <= (float)thresholdPercent;
	}

	public unsafe static bool HasDarkMatterForAllEquipped()
	{
		InventoryManager* ptr = InventoryManager.Instance();
		InventoryContainer* ptr2 = EquippedItems();
		if (ptr == null || ptr2 == null)
		{
			return false;
		}
		ExcelSheet<Item> excelSheet = Svc.Data.GetExcelSheet<Item>();
		for (int i = 0; i < 13; i++)
		{
			InventoryItem* inventorySlot = ptr2->GetInventorySlot(i);
			if (inventorySlot != null && inventorySlot->ItemId != 0 && excelSheet.TryGetRow(inventorySlot->ItemId, out var row))
			{
				uint num = row.ItemRepair.ValueNullable?.Item.RowId ?? 0;
				if (num != 0 && !HasDarkMatterOrBetter(num, ptr))
				{
					return false;
				}
			}
		}
		return true;
	}

	public unsafe static bool TriggerRepairAction()
	{
		if (!EzThrottler.Throttle("ShiroAutoTreasureMaps.Repair.Trigger"))
		{
			return false;
		}
		ActionManager* ptr = ActionManager.Instance();
		if (ptr == null)
		{
			return false;
		}
		ptr->UseAction(ActionType.GeneralAction, 6u, 3758096384uL, 0u, ActionManager.UseActionMode.None, 0u, null);
		return true;
	}

	public static bool RepairWindowOpen()
	{
		return AddonReady("Repair");
	}

	public static bool SelectYesnoOpen()
	{
		return AddonReady("SelectYesno");
	}

	public static bool TalkMenuOpen()
	{
		return AddonReady("SelectIconString");
	}

	public static bool MenuOrWindowOpen()
	{
		if (!RepairWindowOpen())
		{
			return TalkMenuOpen();
		}
		return true;
	}

	public unsafe static bool ClickRepairAll()
	{
		if (!EzThrottler.Throttle("ShiroAutoTreasureMaps.Repair.RepairAll") || !TryGetReadyAddon("Repair", out var addon))
		{
			return false;
		}
		new AddonMaster.Repair(addon).RepairAll();
		return true;
	}

	public unsafe static bool ClickSelectYesno()
	{
		if (!EzThrottler.Throttle("ShiroAutoTreasureMaps.Repair.Yesno") || !TryGetReadyAddon("SelectYesno", out var addon))
		{
			return false;
		}
		new AddonMaster.SelectYesno(addon).Yes();
		return true;
	}

	public unsafe static bool ClickMenuEntry(int index)
	{
		if (!EzThrottler.Throttle("ShiroAutoTreasureMaps.Repair.Menu") || !TryGetReadyAddon("SelectIconString", out var addon))
		{
			return false;
		}
		AddonMaster.SelectIconString.Entry[] entries = new AddonMaster.SelectIconString(addon).Entries;
		if (index < 0 || index >= entries.Length)
		{
			return false;
		}
		entries[index].Select();
		return true;
	}

	public unsafe static int RepairMenuEntryIndex(out bool matchedByText)
	{
		matchedByText = false;
		if (!TryGetReadyAddon("SelectIconString", out var addon))
		{
			return 0;
		}
		AddonMaster.SelectIconString.Entry[] entries = new AddonMaster.SelectIconString(addon).Entries;
		for (int i = 0; i < entries.Length; i++)
		{
			string text = entries[i].Text;
			if (!string.IsNullOrEmpty(text) && text.Contains("repair", StringComparison.OrdinalIgnoreCase))
			{
				matchedByText = true;
				return i;
			}
		}
		return 0;
	}

	public unsafe static void HideRepairWindow()
	{
		AgentInterface* agentByInternalId = AgentModule.Instance()->GetAgentByInternalId(AgentId.Repair);
		if (agentByInternalId != null)
		{
			agentByInternalId->Hide();
		}
	}

	public unsafe static RepairMender? ResolveMender(Configuration configuration)
	{
		RepairNpc preferredRepairNpc = configuration.PreferredRepairNpc;
		if (preferredRepairNpc != null)
		{
			return new RepairMender(preferredRepairNpc.TerritoryId, new System.Numerics.Vector3(preferredRepairNpc.X, preferredRepairNpc.Y, preferredRepairNpc.Z), preferredRepairNpc.DataId, preferredRepairNpc.Name);
		}
		PlayerState* ptr = PlayerState.Instance();
		if (ptr == null)
		{
			return null;
		}
		return ptr->GrandCompany switch
		{
			1 => (RepairMender?)GrandCompanyMender(128u, MaelstromMenderPosition, 1003251u), 
			2 => GrandCompanyMender(132u, TwinAdderMenderPosition, 1000394u), 
			3 => GrandCompanyMender(130u, ImmortalFlamesMenderPosition, 1004416u), 
			_ => null, 
		};
	}

	public static IGameObject? FindNearestObjectByBaseId(uint baseId)
	{
		IObjectTable objects = Svc.Objects;
		System.Numerics.Vector3 value = objects.LocalPlayer?.Position ?? System.Numerics.Vector3.Zero;
		IGameObject result = null;
		float num = float.MaxValue;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject != null && gameObject.BaseId == baseId)
			{
				float num2 = System.Numerics.Vector3.DistanceSquared(gameObject.Position, value);
				if (!(num2 >= num))
				{
					result = gameObject;
					num = num2;
				}
			}
		}
		return result;
	}

	public unsafe static RepairNpc? CaptureTargetAsRepairNpc()
	{
		TargetSystem* ptr = TargetSystem.Instance();
		GameObject* ptr2 = ((ptr == null) ? null : ptr->Target);
		if (ptr2 == null || ptr2->ObjectKind != ObjectKind.EventNpc)
		{
			return null;
		}
		uint baseId = ptr2->BaseId;
		string text = NpcName(baseId);
		if (string.IsNullOrEmpty(text))
		{
			text = ptr2->NameString;
		}
		FFXIVClientStructs.FFXIV.Common.Math.Vector3 position = ptr2->Position;
		return new RepairNpc
		{
			TerritoryId = Svc.ClientState.TerritoryType,
			X = position.X,
			Y = position.Y,
			Z = position.Z,
			DataId = baseId,
			Name = text
		};
	}

	private static RepairMender GrandCompanyMender(uint territoryId, System.Numerics.Vector3 position, uint dataId)
	{
		string text = NpcName(dataId);
		return new RepairMender(territoryId, position, dataId, string.IsNullOrEmpty(text) ? "the Grand Company mender" : text);
	}

	private static string NpcName(uint dataId)
	{
		return GameGlyphs.Cover(Svc.Data.GetExcelSheet<ENpcResident>().GetRowOrDefault(dataId)?.Singular.ExtractText() ?? string.Empty);
	}

	private unsafe static bool HasDarkMatterOrBetter(uint requiredDarkMatterId, InventoryManager* inventory)
	{
		ExcelSheet<ItemRepairResource> excelSheet = Svc.Data.GetExcelSheet<ItemRepairResource>();
		for (int i = 0; i < excelSheet.Count; i++)
		{
			uint rowId = excelSheet.GetRowAt(i).Item.RowId;
			if (rowId >= requiredDarkMatterId && inventory->GetInventoryItemCount(rowId, isHq: false, checkEquipped: true, checkArmory: true, 0) > 0)
			{
				return true;
			}
		}
		return false;
	}

	private unsafe static InventoryContainer* EquippedItems()
	{
		InventoryManager* ptr = InventoryManager.Instance();
		if (ptr == null)
		{
			return null;
		}
		InventoryContainer* inventoryContainer = ptr->GetInventoryContainer(InventoryType.EquippedItems);
		if (inventoryContainer == null || !inventoryContainer->IsLoaded)
		{
			return null;
		}
		return inventoryContainer;
	}

	private unsafe static bool AddonReady(string addonName)
	{
		AtkUnitBase* addon;
		return TryGetReadyAddon(addonName, out addon);
	}

	private unsafe static bool TryGetReadyAddon(string addonName, out AtkUnitBase* addon)
	{
		if (GenericHelpers.TryGetAddonByName<AtkUnitBase>(addonName, out addon))
		{
			return GenericHelpers.IsAddonReady(addon);
		}
		return false;
	}
}
