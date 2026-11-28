using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace ShiroAutoTreasureMaps.Windows.Components;

internal static class Badge
{
	private const float PadX = 7f;

	private const float PadY = 2f;

	public static float Width(string label)
	{
		using (Fonts.PushCaption())
		{
			return TextDraw.Measure(label).X + 14f * ImGuiHelpers.GlobalScale;
		}
	}

	public static float DrawLeft(ImDrawListPtr drawList, string label, Vector4 color, float leftX, float midY)
	{
		return Draw(drawList, label, color, leftX + Width(label), midY);
	}

	public static float Draw(ImDrawListPtr drawList, string label, Vector4 color, float rightX, float midY)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		using (Fonts.PushCaption())
		{
			Vector2 vector = TextDraw.Measure(label);
			float num = 7f * globalScale;
			float num2 = 2f * globalScale;
			Vector2 min = new Vector2(rightX - vector.X - num * 2f, midY - vector.Y * 0.5f - num2);
			Vector2 max = new Vector2(rightX, midY + vector.Y * 0.5f + num2);
			Paint.Pill(drawList, min, max, Styling.WithAlpha(color, 0.16f), Styling.WithAlpha(color, 0.5f));
			TextDraw.At(label, new Vector2(min.X + num, midY - vector.Y * 0.5f), Styling.Emphasize(color, 0.25f));
			return max.X - min.X;
		}
	}
}
