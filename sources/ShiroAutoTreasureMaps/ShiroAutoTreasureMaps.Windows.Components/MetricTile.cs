using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Glasswork;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Components;

internal static class MetricTile
{
	public const float DefaultHeight = 66f;

	private const float PadX = 13f;

	private const float PadY = 10f;

	private const float DotRadius = 3f;

	private const float DotGap = 6f;

	private const float DetailGap = 8f;

	private const float AccentTint = 0.05f;

	public static void Draw(string label, string value, string? detail, Vector4 accent, float width, float height = 66f)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Look look = Frame.Look;
		Vector2 vector = new Vector2(width, height * globalScale);
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Vector2 max = cursorScreenPos + vector;
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		Paint.Card(windowDrawList, cursorScreenPos, max, 10f * globalScale, accent, 0.05f);
		float num = 13f * globalScale;
		float num2 = 10f * globalScale;
		float num3 = TextPaint.LineHeight(TextRole.Footnote, in look, globalScale);
		float num4 = 3f * globalScale;
		windowDrawList.AddCircleFilled(new Vector2(cursorScreenPos.X + num + num4, cursorScreenPos.Y + num2 + num3 * 0.5f), num4, Paint.Col(accent));
		float x = cursorScreenPos.X + num + num4 * 2f + 6f * globalScale;
		TextPaint.DrawInBox(box: new Rect(new Vector2(x, cursorScreenPos.Y + num2), new Vector2(max.X - num, cursorScreenPos.Y + num2 + num3)), drawList: windowDrawList, text: TextDraw.Upper(label), style: TextRole.Footnote, color: look.SecondaryLabel, look: in look, scale: globalScale);
		float num5 = max.X - num;
		float num6 = TextPaint.LineHeight(TextRole.Headline, in look, globalScale);
		if (!string.IsNullOrEmpty(detail))
		{
			Vector2 vector2 = TextPaint.Measure(detail, TextRole.Footnote, in look, globalScale);
			float y = max.Y - num2 - vector2.Y;
			TextPaint.Draw(windowDrawList, new Vector2(max.X - num - vector2.X, y), detail, TextRole.Footnote, look.SecondaryLabel, in look, globalScale);
			num5 -= vector2.X + 8f * globalScale;
		}
		TextPaint.DrawInBox(box: new Rect(new Vector2(cursorScreenPos.X + num, max.Y - num2 - num6), new Vector2(num5, max.Y - num2)), drawList: windowDrawList, text: value, style: TextRole.Headline, color: look.Label, look: in look, scale: globalScale);
		ImGui.Dummy(vector);
	}
}
