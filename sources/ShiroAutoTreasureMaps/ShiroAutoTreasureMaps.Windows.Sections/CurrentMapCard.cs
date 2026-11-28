using System;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Core.Travel;
using ShiroAutoTreasureMaps.Core.Treasure;
using ShiroAutoTreasureMaps.Windows.Components;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;

namespace ShiroAutoTreasureMaps.Windows.Sections;

internal static class CurrentMapCard
{
	private readonly record struct Identity(byte Rank, ushort SpotIndex, bool FlyingUnlocked);

	private const float PadX = 18f;

	private const float PadY = 16f;

	private const float EmblemSize = 46f;

	private const float EmblemGap = 14f;

	private const float TitleGap = 3f;

	private const float BadgeGap = 10f;

	private const float SectionGap = 12f;

	private const float FactRowHeight = 26f;

	private const float FactIconColumn = 26f;

	private const float FactLabelGap = 14f;

	private const float ButtonGap = 8f;

	private const int LiveFactCount = 2;

	private static Identity cachedIdentity;

	private static LanguageInfo? cachedLanguage;

	private static string location = string.Empty;

	private static string party = string.Empty;

	private static string flying = string.Empty;

	public static void Draw(in TreasureTier tier, in DigSpot spot, MapRefusal runBlocker, bool setupNeeded, bool runRunning)
	{
		DrawCard(in tier, in spot, null, runBlocker, setupNeeded, runRunning);
	}

	public static void DrawLive(TreasureProgress progress)
	{
		DrawCard(progress.Tier, progress.Spot, progress, MapRefusal.RunActive, setupNeeded: false, runRunning: true);
	}

	private static void DrawCard(in TreasureTier tier, in DigSpot spot, TreasureProgress? live, MapRefusal runBlocker, bool setupNeeded, bool runRunning)
	{
		Compose(in tier, in spot);
		float globalScale = ImGuiHelpers.GlobalScale;
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float x = ImGui.GetContentRegionAvail().X;
		float textLineHeight;
		using (Fonts.PushHeadline())
		{
			textLineHeight = ImGui.GetTextLineHeight();
		}
		float textLineHeight2 = ImGui.GetTextLineHeight();
		float num = MathF.Max(46f * globalScale, textLineHeight + 3f * globalScale + textLineHeight2);
		float num2 = MathF.Max(26f * globalScale, textLineHeight2);
		int num3 = (tier.HasPortal ? 3 : 2) + ((live != null) ? 2 : 0);
		float num4 = ((live == null) ? (30f * globalScale) : 0f);
		float num5 = 12f * globalScale;
		float num6 = ((live == null) ? num5 : 0f);
		float num7 = 16f * globalScale;
		Vector2 vector = new Vector2(x, num7 + num + num5 * 2f + num2 * (float)num3 + num6 + num4 + num7);
		Vector2 max = cursorScreenPos + vector;
		Paint.Card(windowDrawList, cursorScreenPos, max, 12f * globalScale, Styling.AccentNebula, 0.06f, 0f, elevated: true);
		float num8 = cursorScreenPos.X + 18f * globalScale;
		float num9 = max.X - 18f * globalScale;
		float num10 = cursorScreenPos.Y + num7;
		DrawHeader(windowDrawList, in tier, num8, num9, num10, num, textLineHeight, textLineHeight2);
		num10 += num + num5;
		Paint.Hairline(windowDrawList, new Vector2(num8, num10), new Vector2(num9, num10));
		num10 += num5;
		num10 = DrawFacts(in tier, in spot, live, num8, num9, num10, num2);
		if (live == null)
		{
			DrawButtons(in tier, in spot, num9, num10 + num5, num4, runBlocker, setupNeeded, runRunning);
		}
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(vector);
	}

	private static void DrawHeader(ImDrawListPtr drawList, in TreasureTier tier, float left, float right, float top, float headerHeight, float titleHeight, float lineHeight)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = 46f * globalScale * 0.5f;
		Vector2 center = new Vector2(left + num, top + headerHeight * 0.5f);
		ProgressRing.Disc(center, num, Styling.WithAlpha(Styling.AccentNebula, 0.18f));
		drawList.AddCircle(center, num, Paint.Col(Styling.WithAlpha(Styling.AccentNebula, 0.55f)), 0, 1f);
		ProgressRing.CenterIcon(center, FontAwesomeIcon.MapMarkedAlt, Styling.AccentGlowSoft, num * 0.85f);
		float num2 = center.X + num + 14f * globalScale;
		float num3 = top + (headerHeight - titleHeight - 3f * globalScale - lineHeight) * 0.5f;
		float num4 = Badge.Draw(drawList, ExpansionLabels.Name(tier.Expansion), Styling.AccentNebula, right, num3 + titleHeight * 0.5f);
		using (Fonts.PushHeadline())
		{
			TextDraw.At(TextDraw.Truncate(tier.Name, right - num4 - 10f * globalScale - num2), new Vector2(num2, num3), Styling.TextStrong);
		}
		TextDraw.At(TextDraw.Truncate(location, right - num2), new Vector2(num2, num3 + titleHeight + 3f * globalScale), Styling.TextDim);
	}

	private static float DrawFacts(in TreasureTier tier, in DigSpot spot, TreasureProgress? live, float left, float right, float top, float rowHeight)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		string label = Loc.T(L.Spot.Party);
		string label2 = Loc.T(L.Spot.Portal);
		string label3 = Loc.T(L.Spot.Flying);
		string label4 = Loc.T(L.MapRun.FactStep);
		string label5 = Loc.T(L.MapRun.FactHuntTime);
		float num = MathF.Max(TextDraw.SmallCapsSize(label).X, MathF.Max(TextDraw.SmallCapsSize(label2).X, TextDraw.SmallCapsSize(label3).X));
		if (live != null)
		{
			num = MathF.Max(num, MathF.Max(TextDraw.SmallCapsSize(label4).X, TextDraw.SmallCapsSize(label5).X));
		}
		float valueX = left + 26f * globalScale + num + 14f * globalScale;
		float num2 = top;
		if (live != null)
		{
			DrawFact(FontAwesomeIcon.ShoePrints, label4, MapRunText.Step(live), Styling.AccentGlowSoft, null, left, valueX, right, num2, rowHeight);
			num2 += rowHeight;
			Vector4 valueColor = (MapRunText.HasHuntTime(live) ? Styling.TextSecondary : Styling.TextMuted);
			DrawFact(FontAwesomeIcon.HourglassHalf, label5, MapRunText.HuntTime(live), valueColor, null, left, valueX, right, num2, rowHeight);
			num2 += rowHeight;
		}
		string hint = (tier.TunedForFullParty ? Loc.T(L.Spot.FullPartyHint) : null);
		DrawFact(FontAwesomeIcon.Users, label, party, Styling.TextSecondary, hint, left, valueX, right, num2, rowHeight);
		num2 += rowHeight;
		if (tier.HasPortal)
		{
			DrawFact(FontAwesomeIcon.DoorOpen, label2, Loc.T(L.Spot.PortalAvailable), Styling.TextSecondary, null, left, valueX, right, num2, rowHeight);
			num2 += rowHeight;
		}
		Vector4 valueColor2 = (spot.FlyingUnlocked ? Styling.AccentMintSoft : Styling.AccentAmberSoft);
		DrawFact(FontAwesomeIcon.Feather, label3, flying, valueColor2, null, left, valueX, right, num2, rowHeight);
		return num2 + rowHeight;
	}

	private static void DrawFact(FontAwesomeIcon icon, string label, string value, Vector4 valueColor, string? hint, float left, float valueX, float right, float top, float rowHeight)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = top + rowHeight * 0.5f;
		TextDraw.Icon(icon, new Vector2(left, num - TextDraw.IconSize(icon).Y * 0.5f), Styling.TextDim);
		TextDraw.SmallCaps(label, new Vector2(left + 26f * globalScale, num - TextDraw.SmallCapsSize(label).Y * 0.5f), Styling.TextMuted);
		string text = TextDraw.Truncate(value, right - valueX);
		Vector2 vector = TextDraw.Measure(text);
		float y = num - vector.Y * 0.5f;
		TextDraw.At(text, new Vector2(valueX, y), valueColor);
		if (hint != null)
		{
			TextDraw.Trailing(hint, valueX + vector.X, right, y, Styling.AccentAmberSoft);
		}
	}

	private static void DrawButtons(in TreasureTier tier, in DigSpot spot, float right, float top, float buttonHeight, MapRefusal runBlocker, bool setupNeeded, bool runRunning)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		string label = Loc.T(L.MapRun.Run);
		string label2 = Loc.T(L.Spot.GoTo);
		string label3 = Loc.T(L.Spot.Flag);
		float num = right - PillButton.Width(label, FontAwesomeIcon.Play);
		float num2 = num - 8f * globalScale;
		float num3 = num2 - PillButton.Width(label2, FontAwesomeIcon.LocationArrow);
		ImGui.SetCursorScreenPos(new Vector2(num3 - 8f * globalScale - PillButton.Width(label3, FontAwesomeIcon.MapMarkerAlt), top));
		if (PillButton.Draw("##atm_spot_flag", label3, Styling.AccentBlue, PillButton.Emphasis.Tinted, FontAwesomeIcon.MapMarkerAlt, enabled: true, 30f, Loc.T(L.Spot.FlagHint)))
		{
			SpotActions.PlaceFlag(in tier, in spot);
		}
		ImGui.SetCursorScreenPos(new Vector2(num3, top));
		if (PillButton.Draw("##atm_spot_goto", label2, Styling.AccentGlow, PillButton.Emphasis.Tinted, FontAwesomeIcon.LocationArrow, !setupNeeded, 30f, Loc.T(L.Spot.GoToHint)))
		{
			AutoGoto.StartToSpot(in spot, runRunning);
		}
		if (setupNeeded && Hit.HoveringRect(new Vector2(num3, top), new Vector2(num2, top + buttonHeight)))
		{
			Tooltip.Show(Loc.T(L.Goto.NeedsPlugins));
		}
		bool flag = runBlocker == MapRefusal.None;
		ImGui.SetCursorScreenPos(new Vector2(num, top));
		if (PillButton.Draw("##atm_map_run", label, Styling.AccentGlow, PillButton.Emphasis.Filled, FontAwesomeIcon.Play, flag, 30f, Loc.T(L.MapRun.RunHint)))
		{
			AutoMapRun.Start(Plugin.Instance);
		}
		if (!flag && Hit.HoveringRect(new Vector2(num, top), new Vector2(right, top + buttonHeight)))
		{
			Tooltip.Show(Loc.T(MapOutcomes.Reason(runBlocker)));
		}
	}

	private static void Compose(in TreasureTier tier, in DigSpot spot)
	{
		Identity identity = new Identity(tier.Rank, spot.SpotIndex, spot.FlyingUnlocked);
		if (!(identity == cachedIdentity) || Loc.Current != cachedLanguage)
		{
			cachedIdentity = identity;
			cachedLanguage = Loc.Current;
			string text = Loc.T(L.Spot.Coordinates, MapCoordinates.Format(spot.MapCoordinates.X), MapCoordinates.Format(spot.MapCoordinates.Y));
			location = spot.ZoneName + "  ·  " + text;
			party = ((tier.MaxPartySize > 1) ? Loc.T(L.Spot.PartyGroup, tier.MaxPartySize) : Loc.T(L.Spot.PartySolo));
			flying = Loc.T(spot.FlyingUnlocked ? L.Spot.FlyingUnlocked : L.Spot.FlyingLocked);
		}
	}
}
