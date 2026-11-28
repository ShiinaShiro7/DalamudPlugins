using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;

namespace ShiroAutoTreasureMaps.Core.Localization;

internal sealed class StringCatalog
{
	private const int FirstNonAsciiCodepoint = 128;

	public static readonly StringCatalog Empty = new StringCatalog(new Dictionary<string, string>(0, StringComparer.Ordinal));

	private readonly Dictionary<string, string> entries;

	public int Count => entries.Count;

	private StringCatalog(Dictionary<string, string> entries)
	{
		this.entries = entries;
	}

	public bool TryGet(string key, out string value)
	{
		return entries.TryGetValue(key, out value);
	}

	public bool Contains(string key)
	{
		return entries.ContainsKey(key);
	}

	public static StringCatalog Load(string path)
	{
		if (!File.Exists(path))
		{
			return Empty;
		}
		Dictionary<string, string> target = new Dictionary<string, string>(StringComparer.Ordinal);
		try
		{
			Flatten(JObject.Parse(File.ReadAllText(path)), null, target);
		}
		catch (Exception exception)
		{
			RunLog.Error(exception, "Failed to load language catalog '" + path + "'", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Localization\\StringCatalog.cs");
			return Empty;
		}
		return new StringCatalog(target);
	}

	public static ushort[] ScanGlyphRanges(string path)
	{
		if (!File.Exists(path))
		{
			return new ushort[1];
		}
		string text;
		try
		{
			text = File.ReadAllText(path);
		}
		catch (Exception exception)
		{
			RunLog.Error(exception, "Failed to scan glyphs from '" + path + "'", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Localization\\StringCatalog.cs");
			return new ushort[1];
		}
		bool[] array = new bool[65536];
		foreach (char c in text)
		{
			if (c >= '\u0080' && !char.IsSurrogate(c))
			{
				array[(uint)c] = true;
			}
		}
		List<ushort> list = new List<ushort>();
		int num = -1;
		for (int j = 128; j <= 65535; j++)
		{
			if (array[j])
			{
				if (num < 0)
				{
					num = j;
				}
			}
			else if (num >= 0)
			{
				list.Add((ushort)num);
				list.Add((ushort)(j - 1));
				num = -1;
			}
		}
		if (num >= 0)
		{
			list.Add((ushort)num);
			list.Add(ushort.MaxValue);
		}
		list.Add(0);
		return list.ToArray();
	}

	private static void Flatten(JObject node, string? prefix, Dictionary<string, string> target)
	{
		foreach (JProperty item in node.Properties())
		{
			string text = ((prefix == null) ? item.Name : (prefix + "." + item.Name));
			if (item.Value is JObject node2)
			{
				Flatten(node2, text, target);
			}
			else
			{
				target[text] = item.Value.ToString();
			}
		}
	}
}
