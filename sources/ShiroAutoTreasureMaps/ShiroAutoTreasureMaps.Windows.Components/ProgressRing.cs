using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;

namespace ShiroAutoTreasureMaps.Windows.Components;

internal static class ProgressRing
{
	private const float Top = -(float)Math.PI / 2f;

	private static Vector2 Dir(float angle)
	{
		return new Vector2(MathF.Cos(angle), MathF.Sin(angle));
	}

	private static void Arc(Vector2 center, float radius, float thickness, float startAngle, float endAngle, uint color)
	{
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		float num = MathF.Abs(endAngle - startAngle);
		int num2 = Math.Max(2, (int)MathF.Ceiling(num / ((float)Math.PI / 48f)));
		Vector2 p = center + Dir(startAngle) * radius;
		for (int i = 1; i <= num2; i++)
		{
			float angle = startAngle + (endAngle - startAngle) * ((float)i / (float)num2);
			Vector2 vector = center + Dir(angle) * radius;
			windowDrawList.AddLine(p, vector, color, thickness);
			p = vector;
		}
		float radius2 = thickness * 0.5f;
		windowDrawList.AddCircleFilled(center + Dir(startAngle) * radius, radius2, color);
		windowDrawList.AddCircleFilled(center + Dir(endAngle) * radius, radius2, color);
	}

	public static void Glow(Vector2 center, float radius, Vector4 color, float intensity)
	{
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		for (int num = 4; num >= 1; num--)
		{
			float radius2 = radius * (0.72f + (float)num * 0.17f);
			float a = Math.Clamp(intensity * 0.05f * (float)(5 - num), 0f, 0.5f);
			windowDrawList.AddCircleFilled(center, radius2, Paint.Col(Styling.WithAlpha(color, a)));
		}
	}

	public static void Disc(Vector2 center, float radius, Vector4 color)
	{
		ImGui.GetWindowDrawList().AddCircleFilled(center, radius, Paint.Col(color));
	}

	public static void Track(Vector2 center, float radius, float thickness, Vector4 color)
	{
		Arc(center, radius, thickness, -(float)Math.PI / 2f, 4.712389f, Paint.Col(color));
	}

	public static void Sweep(Vector2 center, float radius, float thickness, Vector4 color, double periodMs, float arcLength, float headAlpha)
	{
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		float num = -(float)Math.PI / 2f + Styling.Phase(periodMs) * (float)Math.PI * 2f;
		float num2 = num - arcLength;
		int num3 = Math.Max(10, (int)MathF.Ceiling(arcLength / ((float)Math.PI / 36f)));
		Vector2 p = center + Dir(num2) * radius;
		for (int i = 1; i <= num3; i++)
		{
			float num4 = (float)i / (float)num3;
			float angle = num2 + (num - num2) * num4;
			Vector2 vector = center + Dir(angle) * radius;
			windowDrawList.AddLine(p, vector, Paint.Col(Styling.WithAlpha(color, headAlpha * num4 * num4)), thickness);
			p = vector;
		}
		windowDrawList.AddCircleFilled(center + Dir(num) * radius, thickness * 0.62f, Paint.Col(Styling.WithAlpha(color, headAlpha)));
	}

	public static void CenterValue(Vector2 center, string big, string? small, Vector4 bigColor, Vector4 smallColor)
	{
		Vector2 vector;
		using (Fonts.PushTitle())
		{
			vector = TextDraw.Measure(big);
		}
		bool flag = !string.IsNullOrEmpty(small);
		Vector2 vector2 = Vector2.Zero;
		if (flag)
		{
			using (Fonts.PushCaption())
			{
				vector2 = TextDraw.Measure(small);
			}
		}
		float num = (flag ? (1f * ImGuiHelpers.GlobalScale) : 0f);
		float num2 = center.Y - (vector.Y + num + vector2.Y) * 0.5f;
		using (Fonts.PushTitle())
		{
			TextDraw.At(big, new Vector2(center.X - vector.X * 0.5f, num2), bigColor);
		}
		if (!flag)
		{
			return;
		}
		using (Fonts.PushCaption())
		{
			TextDraw.At(small, new Vector2(center.X - vector2.X * 0.5f, num2 + vector.Y + num), smallColor);
		}
	}

	public static void CenterIcon(Vector2 center, FontAwesomeIcon icon, Vector4 color, float targetHeight)
	{
		string text = IconGlyphs.Of(icon);
		using (Fonts.PushIconFor(targetHeight))
		{
			Vector2 vector = ImGui.CalcTextSize(text);
			if (!(vector.Y <= 0f))
			{
				float num = targetHeight / vector.Y;
				Vector2 vector2 = vector * num;
				ImGui.GetWindowDrawList().AddText(ImGui.GetFont(), ImGui.GetFontSize() * num, center - vector2 * 0.5f, Paint.Col(color), text);
			}
		}
	}
}
