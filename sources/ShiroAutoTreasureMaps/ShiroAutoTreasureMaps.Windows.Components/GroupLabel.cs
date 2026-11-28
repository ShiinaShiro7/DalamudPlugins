using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace ShiroAutoTreasureMaps.Windows.Components;

internal static class GroupLabel
{
	public static void Draw(string label, float spaceBefore = 0f, float extraBelow = 0f)
	{
		if (spaceBefore > 0f)
		{
			Styling.VSpace(spaceBefore);
		}
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Vector2 vector = TextDraw.SmallCapsSize(label);
		TextDraw.SmallCaps(label, new Vector2(cursorScreenPos.X + 2f * globalScale, cursorScreenPos.Y), Styling.TextMuted);
		ImGui.Dummy(new Vector2(ImGui.GetContentRegionAvail().X, vector.Y + extraBelow * globalScale));
	}
}
