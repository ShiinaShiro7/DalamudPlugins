using System;
using System.Globalization;
using System.Text;
using Dalamud.Plugin;
using Dalamud.Plugin.Internal.Types.Manifest;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core;

public static class RunLogReport
{
	private const int MaxSourceWidth = 24;

	private const string DetailIndent = "    ";

	private const string Separator = " | ";

	private static readonly string[] levelNames = new string[5] { "Verbose", "Debug", "Info", "Warning", "Error" };

	public static string WithHeader(ReadOnlySpan<RunLogLine> lines, in RunLogFilter filter, int bufferedCount)
	{
		StringBuilder stringBuilder = new StringBuilder(256 + lines.Length * 112);
		AppendEnvironment(stringBuilder);
		AppendScope(stringBuilder, lines.Length, in filter, bufferedCount);
		stringBuilder.AppendLine();
		AppendLines(stringBuilder, lines);
		return stringBuilder.ToString();
	}

	public static string Plain(ReadOnlySpan<RunLogLine> lines)
	{
		StringBuilder stringBuilder = new StringBuilder(lines.Length * 112);
		AppendLines(stringBuilder, lines);
		return stringBuilder.ToString();
	}

	private static void AppendEnvironment(StringBuilder builder)
	{
		IPluginManifest manifest = Svc.PluginInterface.Manifest;
		Version version = typeof(IDalamudPluginInterface).Assembly.GetName().Version;
		DateTimeOffset now = DateTimeOffset.Now;
		builder.Append(manifest.Name).Append(' ').Append(manifest.AssemblyVersion)
			.Append(" | ")
			.Append("Dalamud ")
			.Append(version)
			.Append(" | ")
			.Append(now.ToString("yyyy-MM-dd HH:mm:ss 'UTC'zzz", CultureInfo.InvariantCulture))
			.Append(" | ")
			.Append("Territory ")
			.Append(Svc.ClientState.TerritoryType)
			.AppendLine();
	}

	private static void AppendScope(StringBuilder builder, int shown, in RunLogFilter filter, int bufferedCount)
	{
		builder.Append(shown).Append(" of ").Append(bufferedCount)
			.Append(" lines");
		if (filter.LevelMask != 31)
		{
			builder.Append(" | ").Append("levels: ");
			bool flag = true;
			for (int i = 0; i < 5; i++)
			{
				if (filter.Shows((RunLogLevel)i))
				{
					if (!flag)
					{
						builder.Append(", ");
					}
					builder.Append(levelNames[i]);
					flag = false;
				}
			}
		}
		if (filter.Search.Length > 0)
		{
			builder.Append(" | ").Append("search: \"").Append(filter.Search)
				.Append('"');
		}
		if (filter.Source != null)
		{
			builder.Append(" | ").Append("source: ").Append(filter.Source);
		}
		builder.AppendLine();
	}

	private static void AppendLines(StringBuilder builder, ReadOnlySpan<RunLogLine> lines)
	{
		int val = 0;
		for (int i = 0; i < lines.Length; i++)
		{
			val = Math.Max(val, lines[i].Source.Length);
		}
		val = Math.Min(val, 24);
		for (int j = 0; j < lines.Length; j++)
		{
			AppendLine(builder, in lines[j], val);
		}
	}

	private static void AppendLine(StringBuilder builder, in RunLogLine line, int sourceWidth)
	{
		builder.Append(RunLog.Time(line.AtUtc)).Append(' ').Append(RunLog.Tag(line.Level))
			.Append(' ')
			.Append(line.Source.PadRight(sourceWidth))
			.Append("  ")
			.Append(line.Message);
		if (line.Repeat > 1)
		{
			builder.Append(" (x").Append(line.Repeat).Append(')');
		}
		builder.AppendLine();
		if (line.Detail == null)
		{
			return;
		}
		SpanLineEnumerator enumerator = line.Detail.EnumerateLines().GetEnumerator();
		while (enumerator.MoveNext())
		{
			ReadOnlySpan<char> current = enumerator.Current;
			builder.Append("    ").Append(current).AppendLine();
		}
	}
}
