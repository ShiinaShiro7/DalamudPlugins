using System.Threading;

namespace ShiroAutoTreasureMaps.Core.Localization;

internal static class GameGlyphs
{
	private static readonly object Gate = new object();

	private static readonly bool[] Present = new bool[65536];

	private static int version;

	public static int Version => Volatile.Read(in version);

	public static bool Enabled = true;

	public static string Cover(string text)
	{
		if (!Enabled || string.IsNullOrEmpty(text) || !HasNewGlyph(text))
		{
			return text;
		}
		lock (Gate)
		{
			if (GlyphRanges.MarkText(Present, text))
			{
				Interlocked.Increment(ref version);
			}
		}
		return text;
	}

	public static void SeedBaked(bool[] baked)
	{
		lock (Gate)
		{
			for (int i = 128; i < 65536; i++)
			{
				if (baked[i])
				{
					Present[i] = true;
				}
			}
		}
	}

	public static void MarkInto(bool[] target)
	{
		lock (Gate)
		{
			for (int i = 128; i < 65536; i++)
			{
				if (Present[i])
				{
					target[i] = true;
				}
			}
		}
	}

	private static bool HasNewGlyph(string text)
	{
		foreach (char c in text)
		{
			if (c >= '\u0080' && !char.IsSurrogate(c) && !Volatile.Read(in Present[(uint)c]))
			{
				return true;
			}
		}
		return false;
	}
}
