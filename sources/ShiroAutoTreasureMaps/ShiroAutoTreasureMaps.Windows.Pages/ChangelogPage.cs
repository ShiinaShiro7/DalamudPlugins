using System;
using System.Globalization;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Changelog;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Windows.Components;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace ShiroAutoTreasureMaps.Windows.Pages;

internal sealed class ChangelogPage
{
	private const float RailWidth = 26f;

	private const float RailDotRadius = 5f;

	private const float CardGap = 14f;

	private const float CardPadX = 18f;

	private const float CardPadY = 16f;

	private const float HeaderGap = 10f;

	private const float SeparatorGap = 12f;

	private const float BulletColumn = 18f;

	private const float BulletRadius = 2.5f;

	private const float BulletGap = 8f;

	private const float PillPadX = 8f;

	private const float PillPadY = 3f;

	private const float PillGap = 10f;

	private const float RevealMs = 360f;

	private const float RevealStaggerMs = 80f;

	private const float RevealSlide = 10f;

	private const string DateFormat = "d MMM yyyy";

	private const string MetaSeparator = " · ";

	private readonly string[] versionLabels = new string[ChangelogData.Entries.Length];

	private readonly string[] metaLabels = new string[ChangelogData.Entries.Length];

	private LanguageInfo? labelsLanguage;

	private long visitTick = long.MinValue;

	private int unseenAtVisit;

	public void Draw(Configuration configuration, long shownTick)
	{
		BeginVisit(configuration, shownTick);
		RefreshLabels();
		PageHeader.Draw(Loc.T(L.Changelog.Title), Loc.T(L.Changelog.Subtitle));
		ChangelogEntry[] entries = ChangelogData.Entries;
		for (int i = 0; i < entries.Length; i++)
		{
			using (Motion.PushReveal(Motion.Reveal(shownTick, 360f, (float)i * 80f)))
			{
				DrawEntry(i, i == entries.Length - 1);
			}
		}
	}

	private void BeginVisit(Configuration configuration, long shownTick)
	{
		if (visitTick != shownTick)
		{
			visitTick = shownTick;
			unseenAtVisit = ChangelogData.UnseenCount(configuration.LastSeenChangelogVersion);
			configuration.MarkChangelogSeen();
		}
	}

	private void RefreshLabels()
	{
		if (labelsLanguage != Loc.Current)
		{
			labelsLanguage = Loc.Current;
			ChangelogEntry[] entries = ChangelogData.Entries;
			for (int i = 0; i < entries.Length; i++)
			{
				ChangelogEntry changelogEntry = entries[i];
				versionLabels[i] = Loc.T(L.Changelog.Version, changelogEntry.Version);
				metaLabels[i] = FormatDate(changelogEntry.Date) + " · " + Loc.Plural(L.Changelog.Changes, changelogEntry.Highlights.Length);
			}
		}
	}

	private void DrawEntry(int index, bool isLast)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		ChangelogEntry changelogEntry = ChangelogData.Entries[index];
		bool flag = index < unseenAtVisit;
		bool flag2 = index == 0;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float x = ImGui.GetContentRegionAvail().X;
		float num = 26f * globalScale;
		Vector2 min = new Vector2(cursorScreenPos.X + num, cursorScreenPos.Y);
		float num2 = x - num;
		float num3 = 18f * globalScale;
		float num4 = 16f * globalScale;
		float num5 = min.X + num3 + 18f * globalScale;
		float textWidth = MathF.Max(1f, min.X + num2 - num3 - num5);
		float num6;
		using (Fonts.PushHeadline())
		{
			num6 = TextDraw.LineHeight();
		}
		float num7 = MeasureBody(changelogEntry.Highlights, textWidth);
		float num8 = min.Y + num4 + num6 + 12f * globalScale;
		float num9 = num8 - min.Y + 12f * globalScale + num7 + num4;
		Vector2 max = new Vector2(min.X + num2, min.Y + num9);
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		float rounding = 10f * globalScale;
		float num10 = min.Y + num4 + num6 * 0.5f;
		DrawRail(windowDrawList, cursorScreenPos, num10, num9, flag | flag2, isLast);
		if (flag)
		{
			Paint.Glow(windowDrawList, min, max, rounding, Styling.AccentGlow, 0.8f);
		}
		if (flag2)
		{
			Paint.Tile(windowDrawList, min, max, rounding, Styling.AccentGlow, 0.08f);
			Paint.Stroke(windowDrawList, min, max, Styling.WithAlpha(Styling.AccentGlow, flag ? 0.55f : 0.3f), rounding);
		}
		else
		{
			Paint.Flat(windowDrawList, min, max, rounding, Styling.WithAlpha(Styling.Surface1, 0.75f), Styling.WithAlpha(Styling.BorderDim, 0.5f));
		}
		float num11 = min.X + num3;
		using (Fonts.PushHeadline())
		{
			TextDraw.At(versionLabels[index], new Vector2(num11, min.Y + num4), flag2 ? Styling.AccentGlowSoft : Styling.TextStrong);
			num11 += TextDraw.Measure(versionLabels[index]).X + 10f * globalScale;
		}
		if (flag | flag2)
		{
			num11 += DrawPill(windowDrawList, flag ? L.Changelog.New : L.Changelog.Latest, num11, num10, flag) + 10f * globalScale;
		}
		using (Fonts.PushCaption())
		{
			string text = metaLabels[index];
			Vector2 vector = TextDraw.Measure(text);
			float num12 = max.X - num3 - vector.X;
			if (num12 > num11)
			{
				TextDraw.At(text, new Vector2(num12, num10 - vector.Y * 0.5f), Styling.TextMuted);
			}
		}
		Paint.Hairline(windowDrawList, new Vector2(min.X + num3, num8), new Vector2(max.X - num3, num8));
		DrawBody(windowDrawList, changelogEntry.Highlights, min.X + num3, num5, textWidth, num8 + 12f * globalScale);
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(new Vector2(x, num9 + (isLast ? 0f : (14f * globalScale))));
	}

	private static void DrawRail(ImDrawListPtr dl, Vector2 origin, float dotY, float cardHeight, bool highlighted, bool isLast)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 vector = new Vector2(origin.X + 26f * globalScale * 0.5f - 2f * globalScale, dotY);
		float num = 5f * globalScale;
		if (!isLast)
		{
			float y = origin.Y + cardHeight + 14f * globalScale + (dotY - origin.Y) - num;
			dl.AddLine(vector + new Vector2(0f, num + 2f * globalScale), new Vector2(vector.X, y), Paint.Col(Styling.WithAlpha(Styling.BorderDim, 0.8f)), 1.5f * globalScale);
		}
		if (highlighted)
		{
			Paint.Dot(dl, vector, num, Styling.AccentGlow, 0.28f);
		}
		else
		{
			dl.AddCircle(vector, num, Paint.Col(Styling.WithAlpha(Styling.TextDim, 0.8f)), 0, 1.5f * globalScale);
		}
	}

	private static float DrawPill(ImDrawListPtr dl, LocString label, float x, float midY, bool filled)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		using (Fonts.PushCaption())
		{
			string text = TextDraw.Upper(Loc.T(label));
			Vector2 vector = TextDraw.Measure(text);
			Vector2 min = new Vector2(x, midY - vector.Y * 0.5f - 3f * globalScale);
			Vector2 max = new Vector2(x + vector.X + 16f * globalScale, midY + vector.Y * 0.5f + 3f * globalScale);
			if (filled)
			{
				Paint.Pill(dl, min, max, Styling.AccentGlow, Styling.WithAlpha(Styling.AccentGlowSoft, 0.6f));
				TextDraw.At(text, new Vector2(min.X + 8f * globalScale, midY - vector.Y * 0.5f), Styling.ForegroundOn(Styling.AccentGlow));
			}
			else
			{
				Paint.Pill(dl, min, max, Styling.WithAlpha(Styling.AccentGlow, 0.16f), Styling.WithAlpha(Styling.AccentGlow, 0.4f));
				TextDraw.At(text, new Vector2(min.X + 8f * globalScale, midY - vector.Y * 0.5f), Styling.AccentGlowSoft);
			}
			return max.X - min.X;
		}
	}

	private static float MeasureBody(LocString[] highlights, float textWidth)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = 0f;
		for (int i = 0; i < highlights.Length; i++)
		{
			if (i > 0)
			{
				num += 8f * globalScale;
			}
			num += TextDraw.MeasureWrapped(Loc.T(highlights[i]), textWidth).Y;
		}
		return num;
	}

	private static void DrawBody(ImDrawListPtr dl, LocString[] highlights, float bulletX, float textLeft, float textWidth, float top)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = TextDraw.LineHeight();
		float num2 = top;
		for (int i = 0; i < highlights.Length; i++)
		{
			if (i > 0)
			{
				num2 += 8f * globalScale;
			}
			string text = Loc.T(highlights[i]);
			dl.AddCircleFilled(new Vector2(bulletX + 2.5f * globalScale, num2 + num * 0.5f), 2.5f * globalScale, Paint.Col(Styling.AccentGlow));
			TextDraw.Wrapped(text, new Vector2(textLeft, num2), textWidth, Styling.TextSecondary);
			num2 += TextDraw.MeasureWrapped(text, textWidth).Y;
		}
	}

	private static string FormatDate(string isoDate)
	{
		if (!DateTime.TryParse(isoDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result))
		{
			return isoDate;
		}
		return result.ToString("d MMM yyyy", Loc.Culture);
	}
}
