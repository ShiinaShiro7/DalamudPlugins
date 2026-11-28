using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ShiroAutoTreasureMaps.Windows.Components;

internal static class Hit
{
	public readonly record struct Result(bool Clicked, bool Hovered, bool Held);

	public static Result Area(string id, Vector2 size, bool enabled = true, bool handCursor = true)
	{
		size = new Vector2(MathF.Max(1f, size.X), MathF.Max(1f, size.Y));
		if (!enabled)
		{
			ImGui.Dummy(size);
			return default;
		}
		bool clicked = ImGui.InvisibleButton(id, size);
		bool flag = ImGui.IsItemHovered();
		if (flag & handCursor)
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}
		return new Result(clicked, flag, ImGui.IsItemActive());
	}

	public static bool HoveringRect(Vector2 min, Vector2 max)
	{
		if (ImGui.IsWindowHovered())
		{
			return ImGui.IsMouseHoveringRect(min, max);
		}
		return false;
	}
}
