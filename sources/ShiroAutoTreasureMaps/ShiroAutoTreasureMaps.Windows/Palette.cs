using System.Numerics;
using Glasswork;

namespace ShiroAutoTreasureMaps.Windows;

internal sealed class Palette
{
	private const float SoftLift = 0.3f;

	private const float DeepDrop = 0.3f;

	private const float Surface0Step = 0.033f;

	private const float Surface1Step = 0.061f;

	private const float Surface2Step = 0.098f;

	private const float Surface3Step = 0.139f;

	private const float SliderStep = 0.118f;

	private const float BorderStep = 0.198f;

	private const float SolidWindowAlpha = 0.985f;

	private const float GlassWindowAlpha = 0.35f;

	private const float SolidCardAlpha = 0.9f;

	private const float GlassCardAlpha = 0.55f;

	private const float SoftCardAlpha = 0.62f;

	private const float HoverCardAlpha = 0.95f;

	public Vector4 AccentGlow;

	public Vector4 AccentGlowSoft;

	public Vector4 AccentNebula;

	public Vector4 AccentMint;

	public Vector4 AccentMintSoft;

	public Vector4 AccentAmber;

	public Vector4 AccentAmberSoft;

	public Vector4 AccentRose;

	public Vector4 AccentRoseSoft;

	public Vector4 AccentBlue;

	public Vector4 AccentBlueSoft;

	public Vector4 WindowBg;

	public Vector4 Surface0;

	public Vector4 Surface1;

	public Vector4 Surface2;

	public Vector4 Surface3;

	public Vector4 CardBg;

	public Vector4 CardBgSoft;

	public Vector4 CardBgHover;

	public Vector4 SliderBg;

	public Vector4 BorderDim;

	public Vector4 TextStrong;

	public Vector4 TextSecondary;

	public Vector4 TextDim;

	public Vector4 TextMuted;

	public Vector4 Ink;

	public bool IsLight;

	public static Palette Grindless()
	{
		return new Palette
		{
			AccentGlow = new Vector4(0.98f, 0.955f, 0.935f, 1f),
			AccentGlowSoft = new Vector4(1f, 0.978f, 0.965f, 1f),
			AccentNebula = new Vector4(0.906f, 0.282f, 0.447f, 1f),
			AccentMint = new Vector4(0.46f, 0.86f, 0.66f, 1f),
			AccentMintSoft = new Vector4(0.66f, 0.96f, 0.8f, 1f),
			AccentAmber = new Vector4(0.92f, 0.74f, 0.34f, 1f),
			AccentAmberSoft = new Vector4(1f, 0.86f, 0.52f, 1f),
			AccentRose = new Vector4(0.93f, 0.42f, 0.5f, 1f),
			AccentRoseSoft = new Vector4(1f, 0.62f, 0.68f, 1f),
			AccentBlue = new Vector4(0.4f, 0.68f, 0.98f, 1f),
			AccentBlueSoft = new Vector4(0.62f, 0.82f, 1f, 1f),
			WindowBg = new Vector4(0.035f, 0.035f, 0.075f, 0.985f),
			Surface0 = new Vector4(0.059f, 0.055f, 0.11f, 1f),
			Surface1 = new Vector4(0.082f, 0.078f, 0.145f, 1f),
			Surface2 = new Vector4(0.11f, 0.106f, 0.188f, 1f),
			Surface3 = new Vector4(0.145f, 0.137f, 0.239f, 1f),
			CardBg = new Vector4(0.059f, 0.055f, 0.11f, 0.9f),
			CardBgSoft = new Vector4(0.082f, 0.078f, 0.145f, 0.62f),
			CardBgHover = new Vector4(0.11f, 0.106f, 0.188f, 0.95f),
			SliderBg = new Vector4(0.129f, 0.122f, 0.212f, 1f),
			BorderDim = new Vector4(0.22f, 0.2f, 0.33f, 1f),
			TextStrong = new Vector4(0.96f, 0.955f, 0.975f, 1f),
			TextSecondary = new Vector4(0.8f, 0.792f, 0.843f, 1f),
			TextDim = new Vector4(0.596f, 0.584f, 0.667f, 1f),
			TextMuted = new Vector4(0.42f, 0.408f, 0.502f, 1f),
			Ink = Vector4.One
		};
	}

	public static Palette From(Look look)
	{
		bool isLight = look.IsLight;
		Vector4 vector = look.Background.ToVector4();
		vector.W = 1f;
		Vector4 vector2 = vector;
		Vector4 vector3 = look.Label.ToVector4();
		bool isGlass = look.PanelMaterial.IsGlass;
		float w = (isGlass ? 0.55f : 0.9f);
		Vector4 vector4 = look.Accent.ToVector4();
		Vector4 vector5 = look.Success.ToVector4();
		Vector4 vector6 = look.Warning.ToVector4();
		Vector4 vector7 = look.Destructive.ToVector4();
		Vector4 vector8 = look.Info.ToVector4();
		Vector4 vector9 = Mix(vector2, vector3, 0.033f);
		Vector4 vector10 = Mix(vector2, vector3, 0.061f);
		Vector4 vector11 = Mix(vector2, vector3, 0.098f);
		Vector4 vector12 = look.SecondaryLabel.ToVector4();
		Palette palette = new Palette
		{
			AccentGlow = vector4,
			AccentGlowSoft = Soft(vector4, isLight),
			AccentNebula = Styling.Darken(vector4, 0.3f),
			AccentMint = vector5,
			AccentMintSoft = Soft(vector5, isLight),
			AccentAmber = vector6,
			AccentAmberSoft = Soft(vector6, isLight),
			AccentRose = vector7,
			AccentRoseSoft = Soft(vector7, isLight),
			AccentBlue = vector8,
			AccentBlueSoft = Soft(vector8, isLight)
		};
		vector = vector2;
		vector.W = (isGlass ? 0.35f : 0.985f);
		palette.WindowBg = vector;
		palette.Surface0 = vector9;
		palette.Surface1 = vector10;
		palette.Surface2 = vector11;
		palette.Surface3 = Mix(vector2, vector3, 0.139f);
		vector = vector9;
		vector.W = w;
		palette.CardBg = vector;
		vector = vector10;
		vector.W = 0.62f;
		palette.CardBgSoft = vector;
		vector = vector11;
		vector.W = 0.95f;
		palette.CardBgHover = vector;
		palette.SliderBg = Mix(vector2, vector3, 0.118f);
		palette.BorderDim = Mix(vector2, vector3, 0.198f);
		palette.TextStrong = vector3;
		palette.TextSecondary = Vector4.Lerp(vector3, vector12, 0.5f);
		palette.TextDim = vector12;
		palette.TextMuted = look.TertiaryLabel.ToVector4();
		Vector4 ink;
		if (!isLight)
		{
			ink = Vector4.One;
		}
		else
		{
			vector = vector3;
			vector.W = 1f;
			ink = vector;
		}
		palette.Ink = ink;
		palette.IsLight = isLight;
		return palette;
	}

	private static Vector4 Soft(Vector4 color, bool light)
	{
		if (!light)
		{
			return Styling.Lighten(color, 0.3f);
		}
		return Styling.Darken(color, 0.3f);
	}

	private static Vector4 Mix(Vector4 from, Vector4 to, float amount)
	{
		Vector4 result = Vector4.Lerp(from, to, amount);
		result.W = 1f;
		return result;
	}
}
