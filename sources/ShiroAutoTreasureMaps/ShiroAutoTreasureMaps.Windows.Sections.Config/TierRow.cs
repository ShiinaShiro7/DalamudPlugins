using System;
using System.Numerics;
using ShiroAutoTreasureMaps.Windows.Components;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Glasswork;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Sections.Config;

internal static class TierRow
{
	private const float BadgeGap = 8f;

	public static void Begin(string title, string id, uint itemId, string? patch)
	{
		Gw.BeginRow(title, default, id);
		Vector2 itemRectMin = ImGui.GetItemRectMin();
		Vector2 itemRectMax = ImGui.GetItemRectMax();
		bool flag = ImGui.IsItemHovered();
		float x = ImGui.GetCursorScreenPos().X;
		Look look = Frame.Look;
		float scale = Frame.Scale;
		float num = 8f * ImGuiHelpers.GlobalScale;
		float midY = (itemRectMin.Y + itemRectMax.Y) * 0.5f;
		float num2 = itemRectMin.X + look.SpaceLarge * scale;
		float num3 = MathF.Min(num2 + TextPaint.Measure(title, TextRole.Body, in look, scale).X, x - num);
		if (flag && itemId != 0 && ImGui.IsMouseHoveringRect(new Vector2(num2, itemRectMin.Y), new Vector2(num3, itemRectMax.Y)))
		{
			ItemTooltip.Hover(itemId);
		}
		if (patch != null && !(num3 + num + Badge.Width(patch) > x - num))
		{
			Badge.DrawLeft(ImGui.GetWindowDrawList(), patch, Styling.AccentNebula, num3 + num, midY);
		}
	}

	public static void TrailingBadge(string label, Vector4 color)
	{
		float num = Slot();
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float num2 = Badge.Width(label);
		Badge.Draw(ImGui.GetWindowDrawList(), label, color, cursorScreenPos.X + num2, cursorScreenPos.Y + num * 0.5f);
		ImGui.Dummy(new Vector2(num2, num));
		ImGui.SameLine();
	}

	public static void Lock(string help)
	{
		float num = Slot();
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Vector2 vector = TextDraw.IconSize(FontAwesomeIcon.Lock);
		TextDraw.Icon(FontAwesomeIcon.Lock, new Vector2(cursorScreenPos.X, cursorScreenPos.Y + (num - vector.Y) * 0.5f), Styling.TextMuted);
		ImGui.Dummy(new Vector2(vector.X, num));
		Gw.Tooltip(help);
	}

	private static float Slot()
	{
		return Frame.Look.MinHit * Frame.Scale;
	}
}
