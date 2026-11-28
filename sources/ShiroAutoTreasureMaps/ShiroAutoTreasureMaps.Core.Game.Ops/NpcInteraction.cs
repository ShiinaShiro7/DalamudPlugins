using System;
using System.Numerics;
using System.Text;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using ECommons;
using ECommons.Automation;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using ECommons.GameHelpers;
using ECommons.Throttlers;
using ECommons.UIHelpers.AddonMasterImplementations;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace ShiroAutoTreasureMaps.Core.Game.Ops;

internal static class NpcInteraction
{
	private readonly record struct BlockingFlag(ConditionFlag Flag, string Label);

	public const int NoEntry = -1;

	private const int AddonInteractThrottleMs = 500;

	private const string SelectStringAddon = "SelectString";

	private const string SelectYesnoAddon = "SelectYesno";

	private const string TalkAddon = "Talk";

	private const string SelectStringThrottleKey = "ATM.Npc.SelectString";

	private const string SelectYesnoThrottleKey = "ATM.Npc.SelectYesno";

	private const string TalkThrottleKey = "ATM.Npc.Talk";

	private const string CallbackThrottleKey = "ATM.Npc.Callback";

	private const string CloseThrottleKey = "ATM.Npc.Close";

	private static readonly BlockingFlag[] blockingFlags = new BlockingFlag[6]
	{
		new BlockingFlag(ConditionFlag.Mounted, "mounted"),
		new BlockingFlag(ConditionFlag.MountOrOrnamentTransition, "mount transition"),
		new BlockingFlag(ConditionFlag.Jumping, "jumping"),
		new BlockingFlag(ConditionFlag.Jumping61, "airborne"),
		new BlockingFlag(ConditionFlag.InCombat, "in combat"),
		new BlockingFlag(ConditionFlag.Casting, "casting")
	};

	public static bool PlayerReady()
	{
		if (Svc.Objects.LocalPlayer == null)
		{
			return false;
		}
		for (int i = 0; i < blockingFlags.Length; i++)
		{
			if (Svc.Condition[blockingFlags[i].Flag])
			{
				return false;
			}
		}
		if (!ECommons.GameHelpers.Player.IsAnimationLocked && !GenericHelpers.IsOccupied())
		{
			return ECommons.GameHelpers.Player.Interactable;
		}
		return false;
	}

	public static string DescribeBlockers()
	{
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < blockingFlags.Length; i++)
		{
			if (Svc.Condition[blockingFlags[i].Flag])
			{
				AppendBlocker(stringBuilder, blockingFlags[i].Label);
			}
		}
		if (ECommons.GameHelpers.Player.IsAnimationLocked)
		{
			AppendBlocker(stringBuilder, "animation lock");
		}
		if (GenericHelpers.IsOccupied())
		{
			AppendBlocker(stringBuilder, "occupied");
		}
		if (!ECommons.GameHelpers.Player.Interactable)
		{
			AppendBlocker(stringBuilder, "player not interactable");
		}
		if (stringBuilder.Length != 0)
		{
			return stringBuilder.ToString();
		}
		return "no blocker detected";
	}

	public static IGameObject? FindNearest(uint baseId)
	{
		IPlayerCharacter localPlayer = Svc.Objects.LocalPlayer;
		if (localPlayer == null)
		{
			return null;
		}
		IObjectTable objects = Svc.Objects;
		IGameObject result = null;
		float num = float.MaxValue;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject != null && gameObject.BaseId == baseId && gameObject.IsTargetable)
			{
				float num2 = Vector3.DistanceSquared(localPlayer.Position, gameObject.Position);
				if (!(num2 >= num))
				{
					num = num2;
					result = gameObject;
				}
			}
		}
		return result;
	}

	public static bool IsTargeted(IGameObject gameObject)
	{
		return Svc.Targets.Target?.GameObjectId == gameObject.GameObjectId;
	}

	public static void Target(IGameObject gameObject)
	{
		Svc.Targets.Target = gameObject;
	}

	public unsafe static ulong Interact(IGameObject gameObject)
	{
		return TargetSystem.Instance()->InteractWithObject(gameObject.Struct(), checkLineOfSight: false);
	}

	public unsafe static bool IsAddonReady(string addonName)
	{
		AtkUnitBase* addon;
		return AddonReady(addonName, out addon);
	}

	public unsafe static bool SelectStringOpen()
	{
		AtkUnitBase* addon;
		return AddonReady("SelectString", out addon);
	}

	public unsafe static bool SelectYesnoOpen()
	{
		AtkUnitBase* addon;
		return AddonReady("SelectYesno", out addon);
	}

	public unsafe static bool TalkOpen()
	{
		AtkUnitBase* addon;
		return AddonReady("Talk", out addon);
	}

	public static bool DialogAddonOpen()
	{
		if (!TalkOpen() && !SelectYesnoOpen())
		{
			return SelectStringOpen();
		}
		return true;
	}

	public unsafe static int SelectStringEntryCount()
	{
		if (!AddonReady("SelectString", out var addon))
		{
			return 0;
		}
		return new AddonMaster.SelectString(addon).EntryCount;
	}

	public unsafe static string SelectStringEntryText(int entryIndex)
	{
		if (!AddonReady("SelectString", out var addon))
		{
			return string.Empty;
		}
		AddonMaster.SelectString selectString = new AddonMaster.SelectString(addon);
		if (entryIndex < 0 || entryIndex >= selectString.EntryCount)
		{
			return string.Empty;
		}
		return selectString.Entries[entryIndex].Text;
	}

	public unsafe static int FindSelectStringEntry(string text)
	{
		if (text.Length == 0 || !AddonReady("SelectString", out var addon))
		{
			return -1;
		}
		AddonMaster.SelectString.Entry[] entries = new AddonMaster.SelectString(addon).Entries;
		for (int i = 0; i < entries.Length; i++)
		{
			if (string.Equals(entries[i].Text.Trim(), text, StringComparison.OrdinalIgnoreCase))
			{
				return i;
			}
		}
		return -1;
	}

	public unsafe static bool SelectEntry(int entryIndex)
	{
		if (!AddonReady("SelectString", out var addon) || entryIndex < 0 || entryIndex >= new AddonMaster.SelectString(addon).EntryCount)
		{
			return false;
		}
		if (!EzThrottler.Throttle("ATM.Npc.SelectString"))
		{
			return false;
		}
		RunLog.Debug($"SelectString: choosing entry {entryIndex}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\NpcInteraction.cs");
		Callback.Fire(addon, true, entryIndex);
		return true;
	}

	public static bool SelectLastEntry()
	{
		int num = SelectStringEntryCount();
		if (num > 0)
		{
			return SelectEntry(num - 1);
		}
		return false;
	}

	public unsafe static string SelectYesnoText()
	{
		if (!AddonReady("SelectYesno", out var addon))
		{
			return string.Empty;
		}
		return new AddonMaster.SelectYesno(addon).Text;
	}

	public unsafe static bool AnswerNo()
	{
		if (!AddonReady("SelectYesno", out var addon) || !EzThrottler.Throttle("ATM.Npc.SelectYesno"))
		{
			return false;
		}
		new AddonMaster.SelectYesno(addon).No();
		return true;
	}

	public unsafe static bool ProgressTalk()
	{
		if (!AddonReady("Talk", out var addon) || !EzThrottler.Throttle("ATM.Npc.Talk"))
		{
			return false;
		}
		new AddonMaster.Talk(addon).Click();
		return true;
	}

	public unsafe static bool FireCallback(string addonName, int value)
	{
		if (!AddonReady(addonName, out var addon) || !EzThrottler.Throttle("ATM.Npc.Callback"))
		{
			return false;
		}
		RunLog.Debug($"{addonName}: firing callback {value}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\NpcInteraction.cs");
		Callback.Fire(addon, true, value);
		return true;
	}

	public unsafe static bool Close(string addonName)
	{
		if (!AddonReady(addonName, out var addon) || !EzThrottler.Throttle("ATM.Npc.Close"))
		{
			return false;
		}
		addon->Close(fireCallback: true);
		return true;
	}

	private static void AppendBlocker(StringBuilder builder, string label)
	{
		if (builder.Length > 0)
		{
			builder.Append(", ");
		}
		builder.Append(label);
	}

	private unsafe static bool AddonReady(string addonName, out AtkUnitBase* addon)
	{
		if (GenericHelpers.TryGetAddonByName<AtkUnitBase>(addonName, out addon))
		{
			return GenericHelpers.IsAddonReady(addon);
		}
		return false;
	}
}
