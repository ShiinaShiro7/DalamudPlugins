using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace ShiroAutoTreasureMaps.Windows.Components;

internal static class LibraryHeader
{
	public static void Draw(string label, bool scrollIntoView)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float x = ImGui.GetContentRegionAvail().X;
		float num = 36f * globalScale;
		Vector2 vector = TextDraw.SectionTitleSize(label);
		TextDraw.SectionTitle(label, new Vector2(cursorScreenPos.X, cursorScreenPos.Y + (num - vector.Y) * 0.5f), Styling.TextStrong);
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(new Vector2(x, num));
		if (scrollIntoView)
		{
			ImGui.SetScrollHereY(0f);
		}
	}
}
