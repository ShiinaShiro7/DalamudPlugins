using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using ShiroAutoTreasureMaps.Core.Localization;

namespace ShiroAutoTreasureMaps.Core.Stats;

internal sealed class WorkLog
{
	private const int MaxEntries = 2000;

	private const string FileName = "work-log.json";

	public List<WorkLogEntry> Entries { get; private set; } = new List<WorkLogEntry>();

	public int Revision { get; private set; }

	private static string FilePath => Path.Combine(Plugin.PluginInterface.ConfigDirectory.FullName, "work-log.json");

	public WorkLog()
	{
		Load();
	}

	public void Add(string sender, string zoneName, uint territoryId, int gil, bool portal, int floor, int rounds, int seconds, Dictionary<uint, int>? loot)
	{
		WorkLogEntry entry = new WorkLogEntry();
		int number;
		if (Entries.Count != 0)
		{
			List<WorkLogEntry> entries = Entries;
			number = entries[entries.Count - 1].Number;
		}
		else
		{
			number = 0;
		}
		entry.Number = number + 1;
		entry.AtUtc = DateTime.UtcNow;
		entry.Sender = GameGlyphs.Cover(sender);
		entry.ZoneName = GameGlyphs.Cover(zoneName);
		entry.TerritoryId = territoryId;
		entry.Gil = gil;
		entry.Portal = portal;
		entry.Floor = floor;
		entry.Rounds = rounds;
		entry.Seconds = seconds;
		entry.Loot = loot;
		Entries.Add(entry);
		if (Entries.Count > 2000)
		{
			Entries.RemoveRange(0, Entries.Count - 2000);
		}
		Changed();
	}

	public void Clear()
	{
		Entries.Clear();
		Changed();
	}

	private void Changed()
	{
		Revision++;
		Save();
	}

	private void Load()
	{
		try
		{
			string filePath = FilePath;
			if (File.Exists(filePath))
			{
				List<WorkLogEntry> list = JsonConvert.DeserializeObject<List<WorkLogEntry>>(File.ReadAllText(filePath));
				if (list != null)
				{
					Entries = list;
				}
			}
		}
		catch (Exception exception)
		{
			RunLog.Warning(exception, "WorkLog load failed; starting empty", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Stats\\WorkLog.cs");
		}
	}

	private void Save()
	{
		try
		{
			DirectoryInfo configDirectory = Plugin.PluginInterface.ConfigDirectory;
			if (!configDirectory.Exists)
			{
				configDirectory.Create();
			}
			string text = FilePath + ".tmp";
			File.WriteAllText(text, JsonConvert.SerializeObject(Entries, Formatting.None));
			File.Move(text, FilePath, overwrite: true);
		}
		catch (Exception exception)
		{
			RunLog.Warning(exception, "WorkLog save failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Stats\\WorkLog.cs");
		}
	}
}
