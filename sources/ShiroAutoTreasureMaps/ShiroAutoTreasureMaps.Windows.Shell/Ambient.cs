using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ShiroAutoTreasureMaps.Windows.Shell;

internal static class Ambient
{
	private const int Layers = 5;

	public static void Draw(ImDrawListPtr dl, Vector2 min, Vector2 max)
	{
		float num = max.X - min.X;
		float num2 = max.Y - min.Y;
		dl.PushClipRect(min, max, intersectWithCurrentClipRect: true);
		Blob(dl, min + new Vector2(num * (0.2f + 0.08f * Motion.Wave(16000.0)), num2 * (0.14f + 0.06f * Motion.Wave(21000.0))), num * 0.45f, Styling.AccentGlow, 0.055f);
		Blob(dl, min + new Vector2(num * (0.86f + 0.06f * Motion.Wave(19000.0)), num2 * (0.32f + 0.08f * Motion.Wave(14000.0))), num * 0.4f, Styling.AccentBlue, 0.04f);
		Blob(dl, min + new Vector2(num * (0.55f + 0.1f * Motion.Wave(23000.0)), num2 * (0.96f + 0.05f * Motion.Wave(17000.0))), num * 0.42f, Styling.AccentNebula, 0.035f);
		dl.PopClipRect();
	}

	private static void Blob(ImDrawListPtr dl, Vector2 center, float radius, Vector4 color, float peak)
	{
		for (int num = 5; num >= 1; num--)
		{
			float radius2 = radius * (float)num / 5f;
			float a = peak * (1f - ((float)num - 1f) / 5f);
			dl.AddCircleFilled(center, radius2, Paint.Col(Styling.WithAlpha(color, a)), 48);
		}
	}
}
