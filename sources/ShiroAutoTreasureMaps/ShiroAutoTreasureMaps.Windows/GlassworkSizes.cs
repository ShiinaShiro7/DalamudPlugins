using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Glasswork;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows;

internal static class GlassworkSizes
{
	private static readonly TextStyle SelectedSegment = new TextStyle(TextRole.Subheadline, FontWeight.Semibold);

	public static float Height(ButtonSize size)
	{
		Look look = Frame.Look;
		return size switch
		{
			ButtonSize.Small => look.ControlHeightSmall, 
			ButtonSize.Large => look.ControlHeightLarge, 
			_ => look.ControlHeight, 
		} * ImGuiHelpers.GlobalScale;
	}

	public static float HitHeight(ButtonSize size)
	{
		return MathF.Max(Height(size), Frame.Look.MinHit * ImGuiHelpers.GlobalScale);
	}

	public static HitFit FitHit(float slotHeight)
	{
		return new HitFit(slotHeight / ImGuiHelpers.GlobalScale);
	}

	public static void CenterInSlot(float slotHeight, float hitHeight)
	{
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Vector2 cursorScreenPos2 = cursorScreenPos;
		cursorScreenPos2.Y = cursorScreenPos.Y + (slotHeight - hitHeight) * 0.5f;
		ImGui.SetCursorScreenPos(cursorScreenPos2);
	}

	public static float SegmentedWidth(ReadOnlySpan<string> labels)
	{
		Look look = Frame.Look;
		float scale = Frame.Scale;
		float num = 0f;
		for (int i = 0; i < labels.Length; i++)
		{
			num = MathF.Max(num, TextPaint.Measure(labels[i], SelectedSegment, in look, scale).X);
		}
		return (num + look.SpaceLarge * 2f * scale) * (float)labels.Length + look.SwitchKnobInset * 2f * scale;
	}
}
