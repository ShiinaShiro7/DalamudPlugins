using System;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Localization;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ShiroAutoTreasureMaps.Windows;

internal static class TextDraw
{
	private readonly record struct TruncatedText(string Source, float MaxWidth, float FontSize, string Result);

	public const string Separator = "  ·  ";

	private const string Ellipsis = "…";

	private const int TruncateCacheSize = 16;

	private static readonly TruncatedText[] truncateCache = new TruncatedText[16];

	private static int truncateCacheNext;

	public static string Upper(string text)
	{
		return Loc.Upper(text);
	}

	public static Vector2 Measure(string text)
	{
		return ImGui.CalcTextSize(text);
	}

	public static Vector2 MeasureWrapped(string text, float wrapWidth)
	{
		return ImGui.CalcTextSize(text, hideTextAfterDoubleHash: false, wrapWidth);
	}

	public static void At(string text, Vector2 pos, Vector4 color)
	{
		ImGui.GetWindowDrawList().AddText(pos, Paint.Col(color), text);
	}

	public static void Right(string text, float rightX, float y, Vector4 color)
	{
		At(text, new Vector2(rightX - Measure(text).X, y), color);
	}

	public static void Center(string text, float centerX, float y, Vector4 color)
	{
		At(text, new Vector2(centerX - Measure(text).X * 0.5f, y), color);
	}

	public static void Middle(string text, Vector2 min, Vector2 max, Vector4 color)
	{
		Vector2 vector = Measure(text);
		At(text, new Vector2((min.X + max.X - vector.X) * 0.5f, (min.Y + max.Y - vector.Y) * 0.5f), color);
	}

	public static void Wrapped(string text, Vector2 pos, float wrapWidth, Vector4 color)
	{
		ImGui.GetWindowDrawList().AddText(ImGui.GetFont(), ImGui.GetFontSize(), pos, Paint.Col(color), text, wrapWidth);
	}

	public static void Hint(string text)
	{
		At(text, ImGui.GetCursorScreenPos(), Styling.TextMuted);
		ImGui.Dummy(new Vector2(ImGui.GetContentRegionAvail().X, ImGui.GetTextLineHeight()));
	}

	public static Vector2 IconSize(FontAwesomeIcon icon)
	{
		using (Fonts.PushIcon())
		{
			return Measure(IconGlyphs.Of(icon));
		}
	}

	public static void Icon(FontAwesomeIcon icon, Vector2 pos, Vector4 color)
	{
		using (Fonts.PushIcon())
		{
			At(IconGlyphs.Of(icon), pos, color);
		}
	}

	public static void IconCentered(FontAwesomeIcon icon, Vector2 center, Vector4 color)
	{
		using (Fonts.PushIcon())
		{
			string text = IconGlyphs.Of(icon);
			Vector2 vector = Measure(text);
			At(text, center - vector * 0.5f, color);
		}
	}

	public static void IconCentered(FontAwesomeIcon icon, Vector2 center, Vector4 color, float sizeScale)
	{
		using (Fonts.PushIcon())
		{
			string text = IconGlyphs.Of(icon);
			Vector2 vector = Measure(text) * sizeScale;
			ImGui.GetWindowDrawList().AddText(ImGui.GetFont(), ImGui.GetFontSize() * sizeScale, center - vector * 0.5f, Paint.Col(color), text);
		}
	}

	public static void IconRight(FontAwesomeIcon icon, float rightX, float centerY, Vector4 color)
	{
		using (Fonts.PushIcon())
		{
			string text = IconGlyphs.Of(icon);
			Vector2 vector = Measure(text);
			At(text, new Vector2(rightX - vector.X, centerY - vector.Y * 0.5f), color);
		}
	}

	public static string Truncate(string text, float maxWidth)
	{
		if (string.IsNullOrEmpty(text) || maxWidth <= 0f)
		{
			return string.Empty;
		}
		if (Measure(text).X <= maxWidth)
		{
			return text;
		}
		float fontSize = ImGui.GetFontSize();
		for (int i = 0; i < truncateCache.Length; i++)
		{
			TruncatedText truncatedText = truncateCache[i];
			if ((object)truncatedText.Source == text && truncatedText.MaxWidth == maxWidth && truncatedText.FontSize == fontSize)
			{
				return truncatedText.Result;
			}
		}
		string result = Cut(text, maxWidth);
		truncateCache[truncateCacheNext] = new TruncatedText(text, maxWidth, fontSize, result);
		truncateCacheNext = (truncateCacheNext + 1) % 16;
		return result;
	}

	private static string Cut(string text, float maxWidth)
	{
		float num = maxWidth - Measure("…").X;
		if (num <= 0f)
		{
			return "…";
		}
		int num2 = 1;
		int num3 = text.Length - 1;
		while (num2 < num3)
		{
			int num4 = (num2 + num3 + 1) / 2;
			if (ImGui.CalcTextSize(text.AsSpan(0, num4)).X <= num)
			{
				num2 = num4;
			}
			else
			{
				num3 = num4 - 1;
			}
		}
		return string.Concat(text.AsSpan(0, num2), "…");
	}

	public static void Trailing(string text, float x, float rightX, float y, Vector4 color)
	{
		float x2 = Measure("  ·  ").X;
		if (!string.IsNullOrWhiteSpace(text) && !(rightX - x <= x2))
		{
			At("  ·  ", new Vector2(x, y), color);
			At(Truncate(text, rightX - x - x2), new Vector2(x + x2, y), color);
		}
	}

	public static void SmallCaps(string label, Vector2 pos, Vector4 color)
	{
		using (Fonts.PushCaption())
		{
			At(Upper(label), pos, color);
		}
	}

	public static Vector2 SmallCapsSize(string label)
	{
		using (Fonts.PushCaption())
		{
			return Measure(Upper(label));
		}
	}

	public static void SectionTitle(string label, Vector2 pos, Vector4 color)
	{
		using (Fonts.PushHeadline())
		{
			At(label, pos, color);
		}
	}

	public static Vector2 SectionTitleSize(string label)
	{
		using (Fonts.PushHeadline())
		{
			return Measure(label);
		}
	}

	public static float LineHeight()
	{
		return ImGui.GetTextLineHeight();
	}
}
