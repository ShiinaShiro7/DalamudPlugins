using System;
using System.Numerics;
using Dalamud.Interface;

namespace ShiroAutoTreasureMaps.Windows.Components;

internal static class FilterChip
{
	private readonly record struct ChipText(string Label, string Count, string Text);

	private const string CountSeparator = "  ";

	private const int CacheSize = 16;

	private static readonly ChipText[] cache = new ChipText[16];

	private static int cacheNext;

	public static float Width(string label, string? count, FontAwesomeIcon? trailingIcon = null)
	{
		return PillButton.Width(Text(label, count), trailingIcon);
	}

	public static bool Draw(string id, string label, string? count, Vector4 accent, bool active, float height, FontAwesomeIcon? trailingIcon = null, string? tooltip = null)
	{
		return PillButton.Draw(id, Text(label, count), accent, active ? PillButton.Emphasis.Tinted : PillButton.Emphasis.Ghost, trailingIcon, enabled: true, height, tooltip);
	}

	private static string Text(string label, string? count)
	{
		if (count == null)
		{
			return label;
		}
		for (int i = 0; i < cache.Length; i++)
		{
			ChipText chipText = cache[i];
			if (chipText.Text != null && (object)chipText.Label == label && string.Equals(chipText.Count, count, StringComparison.Ordinal))
			{
				return chipText.Text;
			}
		}
		string text = label + "  " + count;
		cache[cacheNext] = new ChipText(label, count, text);
		cacheNext = (cacheNext + 1) % 16;
		return text;
	}
}
