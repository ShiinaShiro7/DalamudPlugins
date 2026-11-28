using System.Collections.Generic;

namespace ShiroAutoTreasureMaps.Core.Localization;

internal static class GlyphRanges
{
	public const int CodepointCount = 65536;

	public const int FirstNonAsciiCodepoint = 128;

	public static bool MarkText(bool[] present, string? text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		bool result = false;
		foreach (char c in text)
		{
			if (c >= '\u0080' && !char.IsSurrogate(c) && !present[(uint)c])
			{
				present[(uint)c] = true;
				result = true;
			}
		}
		return result;
	}

	public static void MarkRanges(bool[] present, ushort[]? ranges)
	{
		if (ranges == null)
		{
			return;
		}
		for (int i = 0; i + 1 < ranges.Length && ranges[i] != 0; i += 2)
		{
			for (int j = ranges[i]; j <= ranges[i + 1]; j++)
			{
				present[j] = true;
			}
		}
	}

	public static ushort[] ToRanges(bool[] present)
	{
		List<ushort> list = new List<ushort>();
		int num = -1;
		for (int i = 1; i < 65536; i++)
		{
			if (present[i])
			{
				if (num < 0)
				{
					num = i;
				}
			}
			else if (num >= 0)
			{
				list.Add((ushort)num);
				list.Add((ushort)(i - 1));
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
}
