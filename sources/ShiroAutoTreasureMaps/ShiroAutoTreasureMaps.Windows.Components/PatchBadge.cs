using System.Collections.Generic;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Treasure;

namespace ShiroAutoTreasureMaps.Windows.Components;

internal static class PatchBadge
{
	private static readonly Dictionary<GamePatch, string> labels = new Dictionary<GamePatch, string>();

	private static LanguageInfo? labelLanguage;

	public static string? Label(GamePatch patch)
	{
		if (!patch.IsKnown)
		{
			return null;
		}
		if (labelLanguage != Loc.Current)
		{
			labels.Clear();
			labelLanguage = Loc.Current;
		}
		if (!labels.TryGetValue(patch, out string value))
		{
			value = Loc.T(L.Maps.PatchBadge, patch.ToString());
			labels[patch] = value;
		}
		return value;
	}
}
