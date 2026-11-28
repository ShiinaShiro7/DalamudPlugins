using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core;

public static class RunLog
{
	public const int Capacity = 3000;

	public const int LevelCount = 5;

	private const string TimeFormat = "HH:mm:ss.fff";

	private static readonly object gate = new object();

	private static readonly RunLogLine[] lines = new RunLogLine[3000];

	private static readonly Dictionary<string, string> sourceNames = new Dictionary<string, string>(StringComparer.Ordinal);

	private static int start;

	private static int count;

	private static int version;

	private static long nextSequence = 1L;

	private static long latestWarningSequence;

	private static long latestErrorSequence;

	private static long seenSequence;

	public static int Version => Volatile.Read(in version);

	public static int Count
	{
		get
		{
			lock (gate)
			{
				return count;
			}
		}
	}

	public static RunLogLevel? Unseen
	{
		get
		{
			lock (gate)
			{
				if (latestErrorSequence > seenSequence)
				{
					return RunLogLevel.Error;
				}
				return (latestWarningSequence > seenSequence) ? new RunLogLevel?(RunLogLevel.Warning) : ((RunLogLevel?)null);
			}
		}
	}

	public static void Verbose(string message, [CallerFilePath] string callerFile = "")
	{
		Svc.Log.Verbose("[ATM] " + message);
		Push(RunLogLevel.Verbose, message, null, callerFile);
	}

	public static void Debug(string message, [CallerFilePath] string callerFile = "")
	{
		Svc.Log.Debug("[ATM] " + message);
		Push(RunLogLevel.Debug, message, null, callerFile);
	}

	public static void Info(string message, [CallerFilePath] string callerFile = "")
	{
		Svc.Log.Info("[ATM] " + message);
		Push(RunLogLevel.Info, message, null, callerFile);
	}

	public static void Warning(string message, [CallerFilePath] string callerFile = "")
	{
		Svc.Log.Warning("[ATM] " + message);
		Push(RunLogLevel.Warning, message, null, callerFile);
	}

	public static void Warning(Exception exception, string message, [CallerFilePath] string callerFile = "")
	{
		Svc.Log.Warning(exception, "[ATM] " + message);
		Push(RunLogLevel.Warning, message, exception.ToString(), callerFile);
	}

	public static void Error(string message, [CallerFilePath] string callerFile = "")
	{
		Svc.Log.Error("[ATM] " + message);
		Push(RunLogLevel.Error, message, null, callerFile);
	}

	public static void Error(Exception exception, string message, [CallerFilePath] string callerFile = "")
	{
		Svc.Log.Error(exception, "[ATM] " + message);
		Push(RunLogLevel.Error, message, exception.ToString(), callerFile);
	}

	public static void Record(RunLogLevel level, string message, [CallerFilePath] string callerFile = "")
	{
		Push(level, message, null, callerFile);
	}

	public static void Record(RunLogLevel level, Exception exception, string message, [CallerFilePath] string callerFile = "")
	{
		Push(level, message, exception.ToString(), callerFile);
	}

	public static void Clear()
	{
		lock (gate)
		{
			start = 0;
			count = 0;
			latestWarningSequence = 0L;
			latestErrorSequence = 0L;
			version++;
		}
	}

	public static void MarkSeen()
	{
		lock (gate)
		{
			seenSequence = nextSequence - 1;
		}
	}

	public static int Snapshot(in RunLogFilter filter, RunLogLine[] destination, Span<int> levelTotals)
	{
		levelTotals.Clear();
		lock (gate)
		{
			int result = 0;
			for (int i = 0; i < count; i++)
			{
				RunLogLine line = lines[(start + i) % 3000];
				levelTotals[(int)line.Level]++;
				if (filter.Matches(in line))
				{
					destination[result++] = line;
				}
			}
			return result;
		}
	}

	public static string Time(DateTime atUtc)
	{
		return atUtc.ToLocalTime().ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);
	}

	public static string Tag(RunLogLevel level)
	{
		return level switch
		{
			RunLogLevel.Verbose => "VERB", 
			RunLogLevel.Debug => "DBUG", 
			RunLogLevel.Warning => "WARN", 
			RunLogLevel.Error => "ERR ", 
			_ => "INFO", 
		};
	}

	private static void Push(RunLogLevel level, string message, string? detail, string callerFile)
	{
		lock (gate)
		{
			DateTime utcNow = DateTime.UtcNow;
			string text = SourceName(callerFile);
			long sequence = nextSequence++;
			switch (level)
			{
			case RunLogLevel.Warning:
				latestWarningSequence = sequence;
				break;
			case RunLogLevel.Error:
				latestErrorSequence = sequence;
				break;
			}
			if (count > 0)
			{
				int num = (start + count - 1) % 3000;
				RunLogLine runLogLine = lines[num];
				if (runLogLine.Level == level && (object)runLogLine.Source == text && string.Equals(runLogLine.Message, message, StringComparison.Ordinal) && string.Equals(runLogLine.Detail, detail, StringComparison.Ordinal))
				{
					lines[num] = runLogLine with
					{
						AtUtc = utcNow,
						Repeat = runLogLine.Repeat + 1
					};
					version++;
					return;
				}
			}
			int num2 = (start + count) % 3000;
			lines[num2] = new RunLogLine(sequence, utcNow, level, text, message, detail, 1);
			if (count < 3000)
			{
				count++;
			}
			else
			{
				start = (start + 1) % 3000;
			}
			version++;
		}
	}

	private static string SourceName(string callerFile)
	{
		if (sourceNames.TryGetValue(callerFile, out string value))
		{
			return value;
		}
		value = Path.GetFileNameWithoutExtension(callerFile);
		int num = value.IndexOf('.');
		if (num > 0)
		{
			value = value.Substring(0, num);
		}
		sourceNames[callerFile] = value;
		return value;
	}
}
