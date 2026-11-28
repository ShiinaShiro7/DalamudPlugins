using System;
using System.Collections.Generic;
using System.Text;
using Lumina.Text.ReadOnly;

namespace ShiroAutoTreasureMaps.Core.Game;

internal static class GameText
{
	private const int StackLimit = 256;

	private const char SoftHyphen = '\u00ad';

	private const char ZeroWidthSpace = '\u200b';

	private const char WordJoiner = '\u2060';

	private const char NoBreakSpace = '\u00a0';

	private const char NarrowNoBreakSpace = '\u202f';

	public static string Fold(ReadOnlySpan<char> text)
	{
		Span<char> span = ((text.Length > 256) ? ((Span<char>)new char[text.Length]) : stackalloc char[text.Length]);
		Span<char> span2 = span;
		int length = 0;
		for (int i = 0; i < text.Length; i++)
		{
			char c = text[i];
			switch (c)
			{
			case '\n':
			case '\r':
			case '\u00a0':
			case '\u202f':
				span2[length++] = ' ';
				break;
			default:
				span2[length++] = c;
				break;
			case '\u00ad':
			case '\u200b':
			case '\u2060':
				break;
			}
		}
		return new string(span2.Slice(0, length).Trim());
	}

	public static bool Same(string folded, ReadOnlySpan<char> other)
	{
		return string.Equals(folded, Fold(other), StringComparison.OrdinalIgnoreCase);
	}

	public static bool Contains(string folded, string foldedPart)
	{
		if (foldedPart.Length > 0)
		{
			return folded.Contains(foldedPart, StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	public static string[] FixedFragments(ReadOnlySeString template)
	{
		List<string> list = new List<string>();
		ReadOnlySeStringSpan.Enumerator enumerator = template.AsSpan().GetEnumerator();
		while (enumerator.MoveNext())
		{
			ReadOnlySePayloadSpan current = enumerator.Current;
			if (current.Type == ReadOnlySePayloadType.Text)
			{
				string text = Fold(Encoding.UTF8.GetString(current.Body));
				if (text.Length > 0)
				{
					list.Add(text);
				}
			}
		}
		return list.ToArray();
	}
}
