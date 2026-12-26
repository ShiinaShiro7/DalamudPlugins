using System;

namespace ShiroAutoTreasureMaps.Core.Localization;

internal static class Languages
{
	private static readonly ushort[] ChineseGlyphRanges = new ushort[4] { 12288, 12351, 65280, 65519 };

	public static readonly LanguageInfo English = new LanguageInfo("en", "English", "English", "en-US", PluralKind.EnglishLike, null);

	public static readonly LanguageInfo Chinese = new LanguageInfo("zh", "中文", "Chinese", "zh-CN", PluralKind.EnglishLike, ChineseGlyphRanges);

	public static readonly LanguageInfo[] All = new LanguageInfo[2] { English, Chinese };

	public static LanguageInfo Resolve(string? code)
	{
		if (string.IsNullOrEmpty(code))
		{
			return English;
		}
		for (int i = 0; i < All.Length; i++)
		{
			if (string.Equals(All[i].Code, code, StringComparison.OrdinalIgnoreCase))
			{
				return All[i];
			}
		}
		return English;
	}

	public static bool IsKnown(string? code)
	{
		if (string.IsNullOrEmpty(code))
		{
			return false;
		}
		for (int i = 0; i < All.Length; i++)
		{
			if (string.Equals(All[i].Code, code, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}
}
