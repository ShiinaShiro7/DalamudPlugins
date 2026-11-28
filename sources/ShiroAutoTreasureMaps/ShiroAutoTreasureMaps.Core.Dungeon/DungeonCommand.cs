using System;
using ShiroAutoTreasureMaps.Core.Localization;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal static class DungeonCommand
{
	private const string RecordWord = "record";

	private const string StopWord = "stop";

	private const string NearbyWord = "nearby";

	public static void Handle(string arguments, Plugin plugin)
	{
		if (arguments.Length == 0)
		{
			plugin.Controller.StartDungeon();
		}
		else if (CommandWords.StartsWith(arguments, "record"))
		{
			if (CommandWords.After(arguments, "record").Equals("stop", StringComparison.OrdinalIgnoreCase))
			{
				StopRecording();
			}
			else
			{
				StartRecording();
			}
		}
		else if (arguments.Equals("nearby", StringComparison.OrdinalIgnoreCase))
		{
			DungeonRecorder.DumpNearby();
		}
		else
		{
			Svc.Chat.PrintError("[ATM] " + Loc.T(L.Dungeon.CommandHelp));
		}
	}

	private static void StartRecording()
	{
		DungeonRecorder instance = DungeonRecorder.Instance;
		if (instance.Recording)
		{
			Svc.Chat.Print("[ATM] " + Loc.T(L.Dungeon.ChatRecording, instance.FilePath ?? string.Empty));
			return;
		}
		instance.Start();
		Svc.Chat.Print("[ATM] " + Loc.T(L.Dungeon.ChatRecordStarted, instance.FilePath ?? string.Empty));
	}

	private static void StopRecording()
	{
		DungeonRecorder instance = DungeonRecorder.Instance;
		if (!instance.Recording)
		{
			Svc.Chat.Print("[ATM] " + Loc.T(L.Dungeon.ChatNotRecording));
			return;
		}
		string arg = instance.FilePath ?? string.Empty;
		instance.Stop();
		Svc.Chat.Print("[ATM] " + Loc.T(L.Dungeon.ChatRecordStopped, arg));
	}
}
