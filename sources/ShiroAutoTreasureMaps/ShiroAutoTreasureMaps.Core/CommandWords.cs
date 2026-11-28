using System;

namespace ShiroAutoTreasureMaps.Core;

internal static class CommandWords
{
	public static bool StartsWith(string arguments, string word)
	{
		if (arguments.StartsWith(word, StringComparison.OrdinalIgnoreCase))
		{
			if (arguments.Length != word.Length)
			{
				return char.IsWhiteSpace(arguments[word.Length]);
			}
			return true;
		}
		return false;
	}

	public static string After(string arguments, string word)
	{
		int length = word.Length;
		return arguments.Substring(length, arguments.Length - length).Trim();
	}
}
