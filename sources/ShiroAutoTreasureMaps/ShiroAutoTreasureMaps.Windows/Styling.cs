using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork;

namespace ShiroAutoTreasureMaps.Windows;

internal static class Styling
{
	private sealed class ChromeScope(IDisposable style, IDisposable color) : IDisposable
	{
		public void Dispose()
		{
			color.Dispose();
			style.Dispose();
		}
	}

	private static Palette palette = Palette.Grindless();

	public static readonly Vector4 InkOnGlow = new Vector4(0.09f, 0.063f, 0.125f, 1f);

	public static readonly Vector4 AccentDiscord = new Vector4(0.345f, 0.396f, 0.949f, 1f);

	public static readonly Vector4 AccentPatreon = new Vector4(1f, 0.259f, 0.302f, 1f);

	public static readonly Vector4 AccentPatreonSoft = new Vector4(1f, 0.58f, 0.6f, 1f);

	public static readonly Vector4 AccentPatreonDeep = new Vector4(0.906f, 0.282f, 0.447f, 1f);

	public static readonly Vector4 AccentCoffee = new Vector4(1f, 0.867f, 0f, 1f);

	public static readonly Vector4 AccentCoffeeDeep = new Vector4(1f, 0.69f, 0.13f, 1f);

	public static readonly Vector4 InkOnCoffee = new Vector4(0.13f, 0.09f, 0.04f, 1f);

	public static readonly Vector4 InkOnDark = new Vector4(0.96f, 0.955f, 0.975f, 1f);

	public const float WindowRounding = 14f;

	public const float PanelRounding = 12f;

	public const float CardRounding = 10f;

	public const float FrameRounding = 7f;

	public const double PulseFast = 600.0;

	public const double PulseMedium = 800.0;

	public const double PulseBreath = 2600.0;

	public const double PulseCalm = 1900.0;

	public const double PulseOrbit = 3400.0;

	public static Vector4 AccentGlow => palette.AccentGlow;

	public static Vector4 AccentGlowSoft => palette.AccentGlowSoft;

	public static Vector4 AccentNebula => palette.AccentNebula;

	public static Vector4 AccentMint => palette.AccentMint;

	public static Vector4 AccentMintSoft => palette.AccentMintSoft;

	public static Vector4 AccentAmber => palette.AccentAmber;

	public static Vector4 AccentAmberSoft => palette.AccentAmberSoft;

	public static Vector4 AccentRose => palette.AccentRose;

	public static Vector4 AccentRoseSoft => palette.AccentRoseSoft;

	public static Vector4 AccentBlue => palette.AccentBlue;

	public static Vector4 AccentBlueSoft => palette.AccentBlueSoft;

	public static Vector4 WindowBg => palette.WindowBg;

	public static Vector4 Surface0 => palette.Surface0;

	public static Vector4 Surface1 => palette.Surface1;

	public static Vector4 Surface2 => palette.Surface2;

	public static Vector4 Surface3 => palette.Surface3;

	public static Vector4 CardBg => palette.CardBg;

	public static Vector4 CardBgSoft => palette.CardBgSoft;

	public static Vector4 CardBgHover => palette.CardBgHover;

	public static Vector4 SliderBg => palette.SliderBg;

	public static Vector4 BorderDim => palette.BorderDim;

	public static Vector4 TextStrong => palette.TextStrong;

	public static Vector4 TextSecondary => palette.TextSecondary;

	public static Vector4 TextDim => palette.TextDim;

	public static Vector4 TextMuted => palette.TextMuted;

	public static Vector4 Hairline
	{
		get
		{
			Vector4 ink = palette.Ink;
			ink.W = 0.055f;
			return ink;
		}
	}

	public static Vector4 Highlight
	{
		get
		{
			Vector4 ink = palette.Ink;
			ink.W = 0.075f;
			return ink;
		}
	}

	public static void Use(Palette next)
	{
		palette = next;
	}

	public static Vector4 Ink(float alpha)
	{
		Vector4 ink = palette.Ink;
		ink.W = alpha;
		return ink;
	}

	public static float Pulse(double periodMs = 800.0)
	{
		return (float)((Math.Sin((double)Environment.TickCount % periodMs / periodMs * Math.PI * 2.0) + 1.0) * 0.5);
	}

	public static Vector4 PulseColor(Vector4 a, Vector4 b, double periodMs = 800.0)
	{
		return Vector4.Lerp(a, b, Pulse(periodMs));
	}

	public static float Phase(double periodMs)
	{
		return (float)((double)Environment.TickCount % periodMs / periodMs);
	}

	public static Vector4 WithAlpha(Vector4 c, float a)
	{
		Vector4 result = c;
		result.W = a;
		return result;
	}

	public static Vector4 Lighten(Vector4 c, float t)
	{
		Vector4 result = Vector4.Lerp(c, Vector4.One, t);
		result.W = c.W;
		return result;
	}

	public static Vector4 Darken(Vector4 c, float t)
	{
		Vector4 result = Vector4.Lerp(c, Vector4.Zero, t);
		result.W = c.W;
		return result;
	}

	public static Vector4 Emphasize(Vector4 c, float t)
	{
		if (!palette.IsLight)
		{
			return Lighten(c, t);
		}
		return Darken(c, t);
	}

	public static Color ToGlasswork(Vector4 color)
	{
		return new Color(color.X, color.Y, color.Z, color.W);
	}

	public static Vector4 Tint(Vector4 baseColor, Vector4 accent, float amount)
	{
		Vector4 result = Vector4.Lerp(baseColor, accent, amount);
		result.W = baseColor.W;
		return result;
	}

	public static Vector4 ForegroundOn(Vector4 fill)
	{
		if (!(Luminance(fill) > 0.65f))
		{
			return InkOnDark;
		}
		return InkOnGlow;
	}

	private static float Luminance(Vector4 color)
	{
		return 0.2126f * Linear(color.X) + 0.7152f * Linear(color.Y) + 0.0722f * Linear(color.Z);
	}

	private static float Linear(float channel)
	{
		if (!(channel <= 0.04045f))
		{
			return MathF.Pow((channel + 0.055f) / 1.055f, 2.4f);
		}
		return channel / 12.92f;
	}

	public static void TextCentered(string text, Vector4 color)
	{
		float x = ImGui.CalcTextSize(text).X;
		float x2 = ImGui.GetContentRegionAvail().X;
		if (x2 > x)
		{
			ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (x2 - x) * 0.5f);
		}
		using (ImRaii.PushColor(ImGuiCol.Text, color))
		{
			ImGui.TextUnformatted(text);
		}
	}

	public static void VSpace(float pixels)
	{
		ImGui.Dummy(new Vector2(0f, pixels * ImGuiHelpers.GlobalScale));
	}

	public static void CenterNextItem(float width)
	{
		float x = ImGui.GetContentRegionAvail().X;
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, (x - width) * 0.5f));
	}

	public static IDisposable PushChrome(Vector2 windowPadding)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		ImRaii.StyleDisposable style = ImRaii.PushStyle(ImGuiStyleVar.WindowRounding, 14f * globalScale).Push(ImGuiStyleVar.WindowBorderSize, 1f).Push(ImGuiStyleVar.WindowPadding, windowPadding * globalScale)
			.Push(ImGuiStyleVar.ChildRounding, 10f * globalScale)
			.Push(ImGuiStyleVar.ChildBorderSize, 0f)
			.Push(ImGuiStyleVar.PopupRounding, 10f * globalScale)
			.Push(ImGuiStyleVar.PopupBorderSize, 1f)
			.Push(ImGuiStyleVar.FrameRounding, 7f * globalScale)
			.Push(ImGuiStyleVar.FramePadding, new Vector2(10f, 6f) * globalScale)
			.Push(ImGuiStyleVar.FrameBorderSize, 0f)
			.Push(ImGuiStyleVar.ItemSpacing, new Vector2(10f, 8f) * globalScale)
			.Push(ImGuiStyleVar.ItemInnerSpacing, new Vector2(6f, 4f) * globalScale)
			.Push(ImGuiStyleVar.ScrollbarSize, 9f * globalScale)
			.Push(ImGuiStyleVar.ScrollbarRounding, 9f * globalScale)
			.Push(ImGuiStyleVar.GrabRounding, 6f * globalScale)
			.Push(ImGuiStyleVar.GrabMinSize, 12f * globalScale);
		ImRaii.ColorDisposable colorDisposable = ImRaii.PushColor(ImGuiCol.WindowBg, WindowBg).Push(ImGuiCol.ChildBg, Vector4.Zero);
		Vector4 surface = Surface1;
		surface.W = 0.985f;
		ImRaii.ColorDisposable color = colorDisposable.Push(ImGuiCol.PopupBg, surface).Push(ImGuiCol.Border, Ink(0.09f)).Push(ImGuiCol.BorderShadow, Vector4.Zero)
			.Push(ImGuiCol.FrameBg, SliderBg)
			.Push(ImGuiCol.FrameBgHovered, Surface2)
			.Push(ImGuiCol.FrameBgActive, Surface3)
			.Push(ImGuiCol.ScrollbarBg, Vector4.Zero)
			.Push(ImGuiCol.ScrollbarGrab, Ink(0.12f))
			.Push(ImGuiCol.ScrollbarGrabHovered, Ink(0.2f))
			.Push(ImGuiCol.ScrollbarGrabActive, Ink(0.28f))
			.Push(ImGuiCol.Button, Surface1)
			.Push(ImGuiCol.ButtonHovered, Surface2)
			.Push(ImGuiCol.ButtonActive, Tint(Surface2, AccentGlow, 0.35f))
			.Push(ImGuiCol.Header, Tint(Surface1, AccentGlow, 0.3f))
			.Push(ImGuiCol.HeaderHovered, Surface2)
			.Push(ImGuiCol.HeaderActive, Tint(Surface2, AccentGlow, 0.4f))
			.Push(ImGuiCol.CheckMark, AccentGlowSoft)
			.Push(ImGuiCol.SliderGrab, AccentGlow)
			.Push(ImGuiCol.SliderGrabActive, AccentGlowSoft)
			.Push(ImGuiCol.Text, TextStrong)
			.Push(ImGuiCol.TextDisabled, TextMuted)
			.Push(ImGuiCol.Separator, Hairline)
			.Push(ImGuiCol.ResizeGrip, Vector4.Zero)
			.Push(ImGuiCol.ResizeGripHovered, Vector4.Zero)
			.Push(ImGuiCol.ResizeGripActive, Vector4.Zero)
			.Push(ImGuiCol.TextSelectedBg, WithAlpha(AccentNebula, 0.4f));
		return new ChromeScope(style, color);
	}
}
