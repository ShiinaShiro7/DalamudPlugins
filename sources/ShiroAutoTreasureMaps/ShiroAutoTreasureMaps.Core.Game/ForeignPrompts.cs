using System;
using ECommons.DalamudServices;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Game;

internal static class ForeignPrompts
{
	private const uint JoinPartyRow = 120u;

	private const uint TeleportOfferRow = 1800u;

	private static string[][]? templates;

	public static bool Matches(string prompt)
	{
		if (templates == null)
		{
			templates = new string[2][]
			{
				Fragments(120u),
				Fragments(1800u)
			};
		}
		string folded = GameText.Fold(prompt);
		for (int i = 0; i < templates.Length; i++)
		{
			string[] array = templates[i];
			if (array.Length != 0 && AllIn(folded, array))
			{
				return true;
			}
		}
		return false;
	}

	private static string[] Fragments(uint row)
	{
		Addon? rowOrDefault = Svc.Data.GetExcelSheet<Addon>().GetRowOrDefault(row);
		if (!rowOrDefault.HasValue)
		{
			return Array.Empty<string>();
		}
		return GameText.FixedFragments(rowOrDefault.GetValueOrDefault().Text);
	}

	private static bool AllIn(string folded, string[] fragments)
	{
		for (int i = 0; i < fragments.Length; i++)
		{
			if (!GameText.Contains(folded, fragments[i]))
			{
				return false;
			}
		}
		return true;
	}
}
