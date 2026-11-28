using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Travel;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Game.Chat;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using ECommons.DalamudServices;
using ECommons.UIHelpers.AddonMasterImplementations;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal sealed class DungeonRecorder : IDisposable
{
	private readonly record struct SeenObject(Dalamud.Game.ClientState.Objects.Enums.ObjectKind Kind, uint BaseId, string Name, bool Targetable, bool Dead, int State);

	private const int ScanIntervalFrames = 10;

	private const float ScanMeters = 120f;

	private const string RecordingsFolder = "dungeon-recordings";

	private const string LinePrefix = "Record:";

	private static readonly string[] dialogAddons = new string[6] { "SelectYesno", "SelectString", "Talk", "TreasureHighLow", "NeedGreed", "ContentsFinderConfirm" };

	private readonly Dictionary<ulong, SeenObject> seen = new Dictionary<ulong, SeenObject>();

	private readonly HashSet<ulong> stillHere = new HashSet<ulong>();

	private StreamWriter? writer;

	private int framesUntilScan;

	private uint territoryId;

	private bool betweenAreas;

	private long startedAtMs;

	public static DungeonRecorder Instance { get; } = new DungeonRecorder();

	public bool Recording => writer != null;

	public string? FilePath { get; private set; }

	public void Start()
	{
		if (!Recording)
		{
			string text = Path.Combine(Plugin.PluginInterface.GetPluginConfigDirectory(), "dungeon-recordings");
			Directory.CreateDirectory(text);
			FilePath = Path.Combine(text, DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".txt");
			writer = new StreamWriter(FilePath, append: false, Encoding.UTF8)
			{
				AutoFlush = true
			};
			startedAtMs = Environment.TickCount64;
			seen.Clear();
			territoryId = 0u;
			framesUntilScan = 0;
			Svc.Framework.Update += OnUpdate;
			Svc.Chat.LogMessage += OnLogMessage;
			Svc.AddonLifecycle.RegisterListener(AddonEvent.PostSetup, dialogAddons, OnDialogSetup);
			Write($"start: client {Svc.ClientState.ClientLanguage}, plugin {Plugin.PluginInterface.Manifest.AssemblyVersion}");
			NoteTerritory();
		}
	}

	public void Stop()
	{
		if (Recording)
		{
			Write($"stop: {seen.Count} object(s) in sight");
			Svc.Framework.Update -= OnUpdate;
			Svc.Chat.LogMessage -= OnLogMessage;
			Svc.AddonLifecycle.UnregisterListener(AddonEvent.PostSetup, dialogAddons, OnDialogSetup);
			writer.Dispose();
			writer = null;
			seen.Clear();
		}
	}

	public void Dispose()
	{
		Stop();
	}

	public static void DumpNearby()
	{
		IPlayerCharacter localPlayer = Svc.Objects.LocalPlayer;
		List<string> list = new List<string> { DescribeTerritory(Svc.ClientState.TerritoryType) };
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject != null && Worth(gameObject) && (localPlayer == null || Vector3.Distance(localPlayer.Position, gameObject.Position) <= 120f))
			{
				list.Add(Describe(gameObject));
			}
		}
		for (int j = 0; j < list.Count; j++)
		{
			RunLog.Info("Record: dump: " + list[j], "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\DungeonRecorder.cs");
		}
		Svc.Chat.Print("[ATM] " + Loc.T(L.Dungeon.ChatNearbyWritten, list.Count - 1));
	}

	private void OnUpdate(IFramework framework)
	{
		bool flag = Svc.Condition[ConditionFlag.BetweenAreas] || Svc.Condition[ConditionFlag.BetweenAreas51];
		if (flag != betweenAreas)
		{
			betweenAreas = flag;
			Write(flag ? "zoning: started" : ("zoning: done at " + DescribePlayer()));
		}
		if (Svc.ClientState.TerritoryType != territoryId)
		{
			NoteTerritory();
		}
		if (--framesUntilScan <= 0)
		{
			framesUntilScan = 10;
			Scan();
		}
	}

	private void NoteTerritory()
	{
		territoryId = Svc.ClientState.TerritoryType;
		seen.Clear();
		Write("territory: " + DescribeTerritory(territoryId) + ", player at " + DescribePlayer());
	}

	private void Scan()
	{
		IPlayerCharacter localPlayer = Svc.Objects.LocalPlayer;
		if (localPlayer == null)
		{
			return;
		}
		stillHere.Clear();
		float num = 14400f;
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject != null && Worth(gameObject) && !(Vector3.DistanceSquared(localPlayer.Position, gameObject.Position) > num))
			{
				ulong gameObjectId = gameObject.GameObjectId;
				stillHere.Add(gameObjectId);
				SeenObject seenObject = Snapshot(gameObject);
				if (!seen.TryGetValue(gameObjectId, out var value))
				{
					seen[gameObjectId] = seenObject;
					Write("appear: " + Describe(gameObject));
				}
				else if (seenObject != value)
				{
					seen[gameObjectId] = seenObject;
					Write($"change: {Describe(gameObject)} (was targetable {value.Targetable}, dead {value.Dead}, state {value.State})");
				}
			}
		}
		if (stillHere.Count == seen.Count)
		{
			return;
		}
		KeyValuePair<ulong, SeenObject>[] array = seen.ToArray();
		for (int j = 0; j < array.Length; j++)
		{
			var (num3, seenObject3) = array[j];
			if (!stillHere.Contains(num3))
			{
				seen.Remove(num3);
				Write($"gone: {seenObject3.Kind} base {seenObject3.BaseId} '{seenObject3.Name}' ({num3:X})");
			}
		}
	}

	private void OnLogMessage(ILogMessage message)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("log ").Append(message.LogMessageId).Append(": params [");
		for (int i = 0; i < message.ParameterCount; i++)
		{
			if (i > 0)
			{
				stringBuilder.Append(", ");
			}
			ReadOnlySeString value2;
			if (message.TryGetIntParameter(i, out var value))
			{
				stringBuilder.Append(value.ToString(CultureInfo.InvariantCulture));
			}
			else if (message.TryGetStringParameter(i, out value2))
			{
				stringBuilder.Append('"').Append(value2.ExtractText()).Append('"');
			}
			else
			{
				stringBuilder.Append('?');
			}
		}
		stringBuilder.Append("] \"").Append(Flatten(message.FormatLogMessageForDebugging().ExtractText())).Append('"');
		Write(stringBuilder.ToString());
	}

	private unsafe void OnDialogSetup(AddonEvent type, AddonArgs args)
	{
		AtkUnitBase* address = (AtkUnitBase*)args.Addon.Address;
		StringBuilder stringBuilder = new StringBuilder("dialog ").Append(args.AddonName);
		string addonName = args.AddonName;
		if (!(addonName == "SelectYesno"))
		{
			if (addonName == "SelectString")
			{
				AddonMaster.SelectString.Entry[] entries = new AddonMaster.SelectString(address).Entries;
				stringBuilder.Append(": ");
				for (int i = 0; i < entries.Length; i++)
				{
					stringBuilder.Append(i).Append("=\"").Append(Flatten(entries[i].Text))
						.Append("\" ");
				}
			}
		}
		else
		{
			stringBuilder.Append(": \"").Append(Flatten(new AddonMaster.SelectYesno(address).Text)).Append('"');
		}
		Write(stringBuilder.ToString());
	}

	private void Write(string text)
	{
		double value = (double)(Environment.TickCount64 - startedAtMs) / 1000.0;
		string value2 = $"[{value,8:F1}s] {text}";
		writer?.WriteLine(value2);
		RunLog.Info("Record: " + text, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\DungeonRecorder.cs");
	}

	private static bool Worth(IGameObject candidate)
	{
		switch (candidate.ObjectKind)
		{
		case Dalamud.Game.ClientState.Objects.Enums.ObjectKind.EventNpc:
		case Dalamud.Game.ClientState.Objects.Enums.ObjectKind.Treasure:
		case Dalamud.Game.ClientState.Objects.Enums.ObjectKind.Aetheryte:
		case Dalamud.Game.ClientState.Objects.Enums.ObjectKind.EventObj:
			return true;
		case Dalamud.Game.ClientState.Objects.Enums.ObjectKind.BattleNpc:
			return candidate is IBattleNpc battleNpc && battleNpc.BattleNpcKind == Dalamud.Game.ClientState.Objects.Enums.BattleNpcSubKind.Combatant;
		default:
			return false;
		}
	}

	private static SeenObject Snapshot(IGameObject candidate)
	{
		return new SeenObject(candidate.ObjectKind, candidate.BaseId, candidate.Name.TextValue, candidate.IsTargetable, candidate.IsDead, TreasureState(candidate));
	}

	private unsafe static int TreasureState(IGameObject candidate)
	{
		if (candidate.ObjectKind != Dalamud.Game.ClientState.Objects.Enums.ObjectKind.Treasure || candidate.Address == 0)
		{
			return -1;
		}
		return (int)((FFXIVClientStructs.FFXIV.Client.Game.Object.Treasure*)candidate.Address)->State;
	}

	private unsafe static string Describe(IGameObject candidate)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(candidate.ObjectKind).Append(" base ").Append(candidate.BaseId)
			.Append(" '")
			.Append(candidate.Name.TextValue)
			.Append("' (")
			.Append(candidate.GameObjectId.ToString("X", CultureInfo.InvariantCulture))
			.Append(')')
			.Append(" at ")
			.Append(FormatVector(candidate.Position))
			.Append(" rot ")
			.Append(candidate.Rotation.ToString("F2", CultureInfo.InvariantCulture))
			.Append(", targetable ")
			.Append(candidate.IsTargetable);
		if (candidate.ObjectKind == Dalamud.Game.ClientState.Objects.Enums.ObjectKind.EventObj)
		{
			EObjName? rowOrDefault = Svc.Data.GetExcelSheet<EObjName>().GetRowOrDefault(candidate.BaseId);
			if (rowOrDefault.HasValue)
			{
				EObjName valueOrDefault = rowOrDefault.GetValueOrDefault();
				stringBuilder.Append(", eobj name '").Append(valueOrDefault.Singular.ExtractText()).Append('\'');
			}
		}
		if (candidate.ObjectKind == Dalamud.Game.ClientState.Objects.Enums.ObjectKind.Treasure && candidate.Address != 0)
		{
			FFXIVClientStructs.FFXIV.Client.Game.Object.Treasure* address = (FFXIVClientStructs.FFXIV.Client.Game.Object.Treasure*)candidate.Address;
			stringBuilder.Append(", coffer kind ").Append(address->CofferKind).Append(", state ")
				.Append(address->State)
				.Append(", flags ")
				.Append(address->Flags)
				.Append(", items ")
				.Append(address->ItemCount);
		}
		if (candidate is IBattleNpc battleNpc)
		{
			stringBuilder.Append(", hp ").Append(battleNpc.CurrentHp).Append('/')
				.Append(battleNpc.MaxHp)
				.Append(", dead ")
				.Append(battleNpc.IsDead)
				.Append(", name id ")
				.Append(battleNpc.NameId);
		}
		IPlayerCharacter localPlayer = Svc.Objects.LocalPlayer;
		if (localPlayer != null)
		{
			stringBuilder.Append(", ").Append(Vector3.Distance(localPlayer.Position, candidate.Position).ToString("F1", CultureInfo.InvariantCulture)).Append("m away");
		}
		return stringBuilder.ToString();
	}

	private static string DescribeTerritory(uint territory)
	{
		uint value = Svc.Data.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory)?.ContentFinderCondition.RowId ?? 0;
		return $"{territory} '{TerritoryNames.Of(territory)}', content finder condition {value}";
	}

	private static string DescribePlayer()
	{
		IPlayerCharacter localPlayer = Svc.Objects.LocalPlayer;
		if (localPlayer == null)
		{
			return "nowhere";
		}
		return FormatVector(localPlayer.Position);
	}

	private static string FormatVector(Vector3 position)
	{
		IFormatProvider invariantCulture = CultureInfo.InvariantCulture;
		DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(6, 3, invariantCulture);
		handler.AppendLiteral("(");
		handler.AppendFormatted(position.X, "F2");
		handler.AppendLiteral(", ");
		handler.AppendFormatted(position.Y, "F2");
		handler.AppendLiteral(", ");
		handler.AppendFormatted(position.Z, "F2");
		handler.AppendLiteral(")");
		return string.Create(invariantCulture, ref handler);
	}

	private static string Flatten(string text)
	{
		return text.Replace('\n', ' ').Replace('\r', ' ');
	}
}
