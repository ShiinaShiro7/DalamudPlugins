using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Glasswork;
using Glasswork.Backend;
using Glasswork.Dalamud;

namespace ShiroAutoTreasureMaps.Windows;

internal static class Paint
{
	private const float AccentWash = 0.9f;

	private const float HoverWash = 0.06f;

	private const float SolidTileAlpha = 0.97f;

	private const int ShadowLayers = 5;

	public static uint Col(Vector4 color)
	{
		return ImGui.GetColorU32(color);
	}

	private static uint Opaque(Vector4 color)
	{
		Vector4 input = color;
		input.W = 1f;
		return ImGui.ColorConvertFloat4ToU32(input);
	}

	public static void Fill(ImDrawListPtr dl, Vector2 min, Vector2 max, Vector4 color, float rounding, ImDrawFlags flags = ImDrawFlags.RoundCornersAll)
	{
		dl.AddRectFilled(min, max, Col(color), rounding, flags);
	}

	public static void Stroke(ImDrawListPtr dl, Vector2 min, Vector2 max, Vector4 color, float rounding, float thickness = 1f, ImDrawFlags flags = ImDrawFlags.RoundCornersAll)
	{
		dl.AddRect(min, max, Col(color), rounding, flags, thickness);
	}

	public static void Gradient(ImDrawListPtr dl, Vector2 min, Vector2 max, Vector4 top, Vector4 bottom, float rounding, ImDrawFlags flags = ImDrawFlags.RoundCornersAll)
	{
		int size = dl.VtxBuffer.Size;
		dl.AddRectFilled(min, max, Col(new Vector4(1f, 1f, 1f, top.W)), rounding, flags);
		int size2 = dl.VtxBuffer.Size;
		ImGuiP.ShadeVertsLinearColorGradientKeepAlpha(dl, size, size2, min, new Vector2(min.X, max.Y), Opaque(top), Opaque(bottom));
	}

	public static void GradientH(ImDrawListPtr dl, Vector2 min, Vector2 max, Vector4 left, Vector4 right, float rounding, ImDrawFlags flags = ImDrawFlags.RoundCornersAll)
	{
		int size = dl.VtxBuffer.Size;
		dl.AddRectFilled(min, max, Col(new Vector4(1f, 1f, 1f, left.W)), rounding, flags);
		int size2 = dl.VtxBuffer.Size;
		ImGuiP.ShadeVertsLinearColorGradientKeepAlpha(dl, size, size2, min, new Vector2(max.X, min.Y), Opaque(left), Opaque(right));
	}

	public static void Shadow(ImDrawListPtr dl, Vector2 min, Vector2 max, float rounding, float spread, float alpha)
	{
		Vector2 vector = new Vector2(0f, spread * 0.4f);
		for (int num = 5; num >= 1; num--)
		{
			float num2 = (float)num / 5f;
			Vector2 vector2 = new Vector2(spread * num2, spread * num2);
			float w = alpha / 5f * (1.25f - num2);
			dl.AddRectFilled(min - vector2 + vector, max + vector2 + vector, Col(new Vector4(0f, 0f, 0f, w)), rounding + vector2.X);
		}
	}

	public static void Glow(ImDrawListPtr dl, Vector2 min, Vector2 max, float rounding, Vector4 color, float intensity)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		for (int num = 3; num >= 1; num--)
		{
			Vector2 vector = new Vector2((float)num * 3f * globalScale, (float)num * 3f * globalScale);
			float a = 0.04f * (float)(4 - num) * intensity;
			dl.AddRectFilled(min - vector, max + vector, Col(Styling.WithAlpha(color, a)), rounding + vector.X);
		}
	}

	public static void TopLight(ImDrawListPtr dl, Vector2 min, Vector2 max, float rounding, float alpha = 0.075f)
	{
		dl.AddLine(new Vector2(min.X + rounding, min.Y + 1f), new Vector2(max.X - rounding, min.Y + 1f), Col(new Vector4(1f, 1f, 1f, alpha)), 1f);
	}

	public static void Surface(ImDrawListPtr dl, Vector2 min, Vector2 max, float rounding, Vector4 tint, Vector4 border, bool topLight = true, float borderThickness = 1f)
	{
		Panel(dl, min, max, rounding);
		if (tint.W > 0f)
		{
			Fill(dl, min, max, tint, rounding);
		}
		if (topLight)
		{
			TopLight(dl, min, max, rounding);
		}
		Stroke(dl, min, max, border, rounding, borderThickness);
	}

	public static void Flat(ImDrawListPtr dl, Vector2 min, Vector2 max, float rounding, Vector4 fill, Vector4 border, bool topLight = true, float borderThickness = 1f)
	{
		Fill(dl, min, max, fill, rounding);
		if (topLight)
		{
			TopLight(dl, min, max, rounding);
		}
		Stroke(dl, min, max, border, rounding, borderThickness);
	}

	public static void Panel(ImDrawListPtr dl, Vector2 min, Vector2 max, float rounding)
	{
		GlassworkHost glassworkHost = Plugin.Instance.GlassworkHost;
		Look look = glassworkHost.Look;
		Glasswork.Backend.Paint.Material(dl, new Rect(min, max), new Corners(rounding, rounding, rounding, rounding), look.CornerStyle, in look.PanelMaterial, in look, glassworkHost.Glass, ImGuiHelpers.GlobalScale);
	}

	public static void Card(ImDrawListPtr dl, Vector2 min, Vector2 max, float rounding, Vector4 accent, float tint, float hover = 0f, bool elevated = false)
	{
		if (elevated)
		{
			Shadow(dl, min, max, rounding, 10f * ImGuiHelpers.GlobalScale, 0.5f);
		}
		Panel(dl, min, max, rounding);
		Fill(dl, min, max, Styling.WithAlpha(accent, tint * 0.9f + hover * 0.06f), rounding);
		TopLight(dl, min, max, rounding);
		Stroke(dl, min, max, AccentBorder(accent, tint, hover), rounding);
	}

	public static void Tile(ImDrawListPtr dl, Vector2 min, Vector2 max, float rounding, Vector4 accent, float tint, float hover = 0f, bool elevated = false)
	{
		if (elevated)
		{
			Shadow(dl, min, max, rounding, 10f * ImGuiHelpers.GlobalScale, 0.5f);
		}
		Vector4 vector = Vector4.Lerp(Styling.Surface1, accent, tint * 1.3f);
		Vector4 vector2 = Vector4.Lerp(Styling.Surface0, accent, tint * 0.8f);
		if (hover > 0f)
		{
			vector = Vector4.Lerp(vector, Styling.Surface2, hover * 0.6f);
			vector2 = Vector4.Lerp(vector2, Styling.Surface1, hover * 0.6f);
		}
		float w = (Themes.UsesGlass ? Styling.CardBg.W : 0.97f);
		Vector4 vector3 = vector;
		vector3.W = w;
		Vector4 top = vector3;
		vector3 = vector2;
		vector3.W = w;
		Gradient(dl, min, max, top, vector3, rounding);
		TopLight(dl, min, max, rounding);
		Stroke(dl, min, max, AccentBorder(accent, tint, hover), rounding);
	}

	private static Vector4 AccentBorder(Vector4 accent, float tint, float hover)
	{
		float amount = Math.Clamp(tint * 2.2f + hover * 0.4f, 0f, 1f);
		return Vector4.Lerp(Styling.WithAlpha(Styling.BorderDim, 0.75f), Styling.WithAlpha(accent, 0.9f), amount);
	}

	public static void Pill(ImDrawListPtr dl, Vector2 min, Vector2 max, Vector4 fill, Vector4 border)
	{
		float rounding = (max.Y - min.Y) * 0.5f;
		Fill(dl, min, max, fill, rounding);
		Stroke(dl, min, max, border, rounding);
	}

	public static void Bar(ImDrawListPtr dl, Vector2 origin, float width, float height, float fraction, Vector4 color)
	{
		float num = height * 0.5f;
		Vector2 max = origin + new Vector2(width, height);
		Fill(dl, origin, max, Styling.WithAlpha(Styling.Surface0, 0.9f), num);
		Stroke(dl, origin, max, Styling.WithAlpha(Styling.BorderDim, 0.55f), num);
		fraction = Math.Clamp(fraction, 0f, 1f);
		if (!(fraction <= 0f))
		{
			float num2 = MathF.Max(height, width * fraction);
			Vector2 max2 = new Vector2(origin.X + num2, max.Y);
			Gradient(dl, origin, max2, Styling.Lighten(color, 0.22f), color, num);
			dl.AddCircleFilled(new Vector2(max2.X - num, origin.Y + num), num * 1.7f, Col(Styling.WithAlpha(color, 0.22f)));
		}
	}

	public static void IndeterminateBar(ImDrawListPtr dl, Vector2 origin, float width, float height, Vector4 color, double periodMs = 1500.0)
	{
		float rounding = height * 0.5f;
		Vector2 vector = origin + new Vector2(width, height);
		Fill(dl, origin, vector, Styling.WithAlpha(Styling.Surface0, 0.9f), rounding);
		Stroke(dl, origin, vector, Styling.WithAlpha(Styling.BorderDim, 0.55f), rounding);
		float num = width * 0.3f;
		float num2 = Motion.EaseInOutCubic(Styling.Phase(periodMs));
		float num3 = origin.X - num + (width + num) * num2;
		Vector2 min = new Vector2(MathF.Max(origin.X, num3), origin.Y);
		Vector2 max = new Vector2(MathF.Min(vector.X, num3 + num), vector.Y);
		if (!(max.X - min.X < 1f))
		{
			dl.PushClipRect(origin, vector, intersectWithCurrentClipRect: true);
			GradientH(dl, min, max, Styling.WithAlpha(Styling.Lighten(color, 0.3f), 0.85f), Styling.WithAlpha(color, 0.85f), rounding);
			dl.PopClipRect();
		}
	}

	public static void Dot(ImDrawListPtr dl, Vector2 center, float radius, Vector4 color, float haloAlpha = 0.22f)
	{
		dl.AddCircleFilled(center, radius * 2.3f, Col(Styling.WithAlpha(color, haloAlpha)));
		dl.AddCircleFilled(center, radius, Col(color));
	}

	public static void Hairline(ImDrawListPtr dl, Vector2 from, Vector2 to)
	{
		dl.AddLine(from, to, Col(Styling.Hairline), 1f);
	}

	public static void Check(ImDrawListPtr dl, Vector2 center, float size, Vector4 color, float thickness)
	{
		Vector2 p = center + new Vector2((0f - size) * 0.42f, 0f);
		Vector2 vector = center + new Vector2((0f - size) * 0.1f, size * 0.32f);
		Vector2 p2 = center + new Vector2(size * 0.46f, (0f - size) * 0.34f);
		uint col = Col(color);
		dl.AddLine(p, vector, col, thickness);
		dl.AddLine(vector, p2, col, thickness);
	}
}
