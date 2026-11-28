using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace ShiroAutoTreasureMaps.Core.Stats;

internal sealed class RunHistory
{
	public struct LifetimeTotals
	{
		public int Runs;

		public int Maps;

		public int MapsRun;

		public long GilLooted;

		public long GilSpent;

		public int Portals;

		public int Tomestones;

		public double Seconds;

		public readonly double MapsPerHour
		{
			get
			{
				if (!(Seconds > 0.0))
				{
					return 0.0;
				}
				return (double)Maps / (Seconds / 3600.0);
			}
		}

		public readonly TimeSpan Duration => TimeSpan.FromSeconds(Seconds);
	}

	private const int MaxRecords = 500;

	private const string FileName = "run-history.json";

	public List<RunRecord> Records { get; private set; } = new List<RunRecord>();

	public LifetimeTotals Lifetime { get; private set; }

	public Dictionary<uint, MapTally> LifetimeTallies { get; private set; } = new Dictionary<uint, MapTally>();

	public int Revision { get; private set; }

	private static string FilePath => Path.Combine(Plugin.PluginInterface.ConfigDirectory.FullName, "run-history.json");

	public RunHistory()
	{
		Load();
		RecomputeLifetime();
	}

	public void Append(RunRecord record)
	{
		Records.Add(record);
		Records.Sort((RunRecord left, RunRecord right) => right.EndedAtUtc.CompareTo(left.EndedAtUtc));
		if (Records.Count > 500)
		{
			Records.RemoveRange(500, Records.Count - 500);
		}
		RecomputeLifetime();
		Save();
	}

	public void Clear()
	{
		Records.Clear();
		RecomputeLifetime();
		Save();
	}

	private void Load()
	{
		try
		{
			string filePath = FilePath;
			if (File.Exists(filePath))
			{
				List<RunRecord> list = JsonConvert.DeserializeObject<List<RunRecord>>(File.ReadAllText(filePath));
				if (list != null)
				{
					Records = list;
					UpgradeOldRecords(list);
				}
			}
		}
		catch (Exception exception)
		{
			RunLog.Warning(exception, "RunHistory load failed; starting empty", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Stats\\RunHistory.cs");
		}
	}

	private static void UpgradeOldRecords(List<RunRecord> records)
	{
		for (int i = 0; i < records.Count; i++)
		{
			RunRecord runRecord = records[i];
			runRecord.MapsRun = Math.Max(runRecord.MapsRun, runRecord.MapsCompleted);
		}
	}

	private void RecomputeLifetime()
	{
		LifetimeTotals lifetime = new LifetimeTotals
		{
			Runs = Records.Count
		};
		Dictionary<uint, MapTally> dictionary = new Dictionary<uint, MapTally>();
		for (int i = 0; i < Records.Count; i++)
		{
			RunRecord runRecord = Records[i];
			lifetime.Maps += runRecord.MapsCompleted;
			lifetime.MapsRun += runRecord.MapsRun;
			lifetime.GilLooted += runRecord.Gil;
			lifetime.GilSpent += runRecord.GilSpentOnMaps;
			lifetime.Portals += runRecord.PortalsSeen;
			lifetime.Tomestones += runRecord.Tomestones;
			lifetime.Seconds += runRecord.DurationSeconds;
			if (runRecord.Tallies != null)
			{
				MapTally.AddAll(dictionary, runRecord.Tallies);
			}
		}
		Lifetime = lifetime;
		LifetimeTallies = dictionary;
		Revision++;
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
			File.WriteAllText(FilePath, JsonConvert.SerializeObject(Records, Formatting.Indented));
		}
		catch (Exception exception)
		{
			RunLog.Warning(exception, "RunHistory save failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Stats\\RunHistory.cs");
		}
	}
}
