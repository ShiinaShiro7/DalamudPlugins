using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace ShiroAutoTreasureMaps.Windows.Components;

internal static class ItemChip
{
	private const float PadX = 11f;

	private const float Gap = 7f;

	private const float IconPadX = 5f;

	private const float IconInset = 3f;

	private const float IconRounding = 4f;

	private const float IconDimAlpha = 0.45f;

	public static float Width(string label, float height)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		return 5f * globalScale + IconSide(height * globalScale) + 7f * globalScale + TextDraw.Measure(label).X + 11f * globalScale;
	}

	public static bool Draw(string id, string label, Vector4 accent, bool active, float height, uint iconId)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 vector = new Vector2(Width(label, height), height * globalScale);
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Vector2 max = cursorScreenPos + vector;
		Hit.Result result = Hit.Area(id, vector);
		float num = Motion.Hover(Motion.Key(id), result.Hovered);
		float num2 = Motion.Approach(Motion.Key(id, 1), active ? 1f : 0f, 18f);
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		Paint.Pill(fill: Vector4.Lerp(Styling.WithAlpha(Styling.Surface1, 0.5f + 0.4f * num), Styling.WithAlpha(accent, 0.16f + 0.08f * num), num2), border: Vector4.Lerp(Styling.WithAlpha(Styling.BorderDim, 0.45f + 0.3f * num), Styling.WithAlpha(accent, 0.5f + 0.25f * num), num2), dl: windowDrawList, min: cursorScreenPos, max: max);
		float num3 = cursorScreenPos.Y + vector.Y * 0.5f;
		float num4 = IconSide(vector.Y);
		float num5 = cursorScreenPos.X + 5f * globalScale;
		Vector2 vector2 = new Vector2(num5, num3 - num4 * 0.5f);
		ItemIcon.Draw(windowDrawList, iconId, vector2, vector2 + new Vector2(num4, num4), 4f * globalScale, highQuality: false, 0.45f + 0.55f * MathF.Max(num2, num * 0.6f));
		num5 += num4 + 7f * globalScale;
		Vector4 color = Vector4.Lerp(Vector4.Lerp(Styling.TextDim, Styling.TextSecondary, num), Styling.TextStrong, num2);
		TextDraw.At(label, new Vector2(num5, num3 - TextDraw.Measure(label).Y * 0.5f), color);
		return result.Clicked;
	}

	private static float IconSide(float scaledHeight)
	{
		return MathF.Max(1f, scaledHeight - 6f * ImGuiHelpers.GlobalScale);
	}
}
