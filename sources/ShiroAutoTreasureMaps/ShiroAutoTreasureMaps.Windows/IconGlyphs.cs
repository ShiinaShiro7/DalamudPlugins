using System.Collections.Generic;
using Dalamud.Interface;

namespace ShiroAutoTreasureMaps.Windows;

internal static class IconGlyphs
{
	private static readonly Dictionary<FontAwesomeIcon, string> glyphs = new Dictionary<FontAwesomeIcon, string>();

	public static string Of(FontAwesomeIcon icon)
	{
		if (glyphs.TryGetValue(icon, out string value))
		{
			return value;
		}
		value = icon.ToIconString();
		glyphs[icon] = value;
		return value;
	}
}
