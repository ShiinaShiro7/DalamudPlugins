using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Glasswork;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Sections.Config;

internal static class ListRows
{
	private static readonly string removeGlyph = FontAwesomeIcon.Times.ToIconString();

	public static void Status(string text, Vector4 color)
	{
		float cursorPosY = ImGui.GetCursorPosY();
		float num = GlassworkSizes.HitHeight(ButtonSize.Small);
		ImGui.SetCursorPosY(cursorPosY + (num - TextPaint.LineHeight(TextRole.Body, Frame.Look, Frame.Scale)) * 0.5f);
		Gw.Text(text, TextRole.Body, Styling.ToGlasswork(color));
		ImGui.SameLine();
		ImGui.SetCursorPosY(cursorPosY);
	}

	public static bool RemoveButton(string tooltip)
	{
		return Gw.IconButton(removeGlyph, ButtonStyle.Plain, ButtonSize.Small, tooltip, Styling.ToGlasswork(Styling.AccentRose));
	}
}
