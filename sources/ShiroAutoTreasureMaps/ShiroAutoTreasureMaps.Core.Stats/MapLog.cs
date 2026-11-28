using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using ShiroAutoTreasureMaps.Core.Treasure;
using Newtonsoft.Json;

namespace ShiroAutoTreasureMaps.Core.Stats;

internal sealed class MapLog
{
	private const int MaxEntries = 2000;

	private const string FileName = "map-log.json";

	public List<MapLogEntry> Entries { get; private set; } = new List<MapLogEntry>();

	public int Revision { get; private set; }

	private static string FilePath => Path.Combine(Plugin.PluginInterface.ConfigDirectory.FullName, "map-log.json");

	public MapLog()
	{
		Load();
	}

	public MapLogEntry Add(uint mapItemId, bool portal, int deaths, TimeSpan duration, ImmutableArray<ItemGain> gains)
	{
		MapLogEntry mapLogEntry = new MapLogEntry();
		int num;
		if (Entries.Count != 0)
		{
			List<MapLogEntry> entries = Entries;
			num = entries[entries.Count - 1].Number;
		}
		else
		{
			num = 0;
		}
		mapLogEntry.Number = num + 1;
		mapLogEntry.AtUtc = DateTime.UtcNow;
		mapLogEntry.MapItemId = mapItemId;
		mapLogEntry.Portal = portal;
		mapLogEntry.Deaths = deaths;
		mapLogEntry.Seconds = (int)duration.TotalSeconds;
		MapLogEntry mapLogEntry2 = mapLogEntry;
		AddLoot(mapLogEntry2, gains);
		Entries.Add(mapLogEntry2);
		if (Entries.Count > 2000)
		{
			Entries.RemoveRange(0, Entries.Count - 2000);
		}
		Changed();
		return mapLogEntry2;
	}

	public void NoteDungeon(MapLogEntry entry, int floor, int rounds, bool died, ImmutableArray<ItemGain> gains)
	{
		entry.Seconds += (int)(DateTime.UtcNow - entry.AtUtc).TotalSeconds;
		entry.Portal = true;
		entry.Floor = Math.Max(entry.Floor, floor);
		entry.Rounds = rounds;
		if (died)
		{
			entry.Deaths++;
		}
		AddLoot(entry, gains);
		Changed();
	}

	public void Clear()
	{
		Entries.Clear();
		Changed();
	}

	private static void AddLoot(MapLogEntry entry, ImmutableArray<ItemGain> gains)
	{
		if (gains.IsDefaultOrEmpty)
		{
			return;
		}
		ReadOnlySpan<ItemGain> readOnlySpan = gains.AsSpan();
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			ItemGain itemGain = readOnlySpan[i];
			if (RareLoot.IsRare(itemGain.ItemId))
			{
				if (entry.Loot == null)
				{
					Dictionary<uint, int> dictionary = (entry.Loot = new Dictionary<uint, int>());
				}
				entry.Loot[itemGain.ItemId] = entry.Loot.GetValueOrDefault(itemGain.ItemId) + itemGain.Quantity;
			}
		}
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
				List<MapLogEntry> list = JsonConvert.DeserializeObject<List<MapLogEntry>>(File.ReadAllText(filePath));
				if (list != null)
				{
					Entries = list;
				}
			}
		}
		catch (Exception exception)
		{
			RunLog.Warning(exception, "MapLog load failed; starting empty and keeping the file as map-log.json.bak", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Stats\\MapLog.cs");
			try
			{
				File.Copy(FilePath, FilePath + ".bak", overwrite: true);
			}
			catch (Exception exception2)
			{
				RunLog.Warning(exception2, "MapLog: could not keep the unreadable file", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Stats\\MapLog.cs");
			}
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
			RunLog.Warning(exception, "MapLog save failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Stats\\MapLog.cs");
		}
	}
}
