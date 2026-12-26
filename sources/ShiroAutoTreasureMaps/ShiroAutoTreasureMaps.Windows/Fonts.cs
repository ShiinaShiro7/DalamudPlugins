using System;
using System.IO;
using ShiroAutoTreasureMaps.Core;
using ShiroAutoTreasureMaps.Core.Localization;
using Dalamud;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using Glasswork.Dalamud;

namespace ShiroAutoTreasureMaps.Windows;

internal static class Fonts
{
	private sealed class NoOpScope : IDisposable
	{
		public void Dispose()
		{
		}
	}

	private const float CaptionScale = 1f;

	private const float BodyScale = 1.125f;

	private const float HeadlineScale = 1.25f;

	private const float TitleScale = 1.625f;

	private const float IconScale = 1.125f;

	private const float IconLargeScale = 1.625f;

	private const float IconDisplayScale = 2.25f;

	private const string LatinFontFile = "NotoSans-Medium-Latin.ttf";

	private const int LatinBlocksEnd = 879;

	private const int LatinAdditionalStart = 7680;

	private const int LatinAdditionalEnd = 7935;

	private const int NotoCjkJapaneseFace = 0;

	private const int NotoCjkSimplifiedChineseFace = 2;

	private static readonly ushort[] LatinBlocks = new ushort[8] { 32, 255, 256, 383, 384, 591, 8192, 8303 };

	private static readonly ushort[] SymbolBlocks = new ushort[4] { 8592, 8703, 8704, 8959 };

	private static readonly NoOpScope noOp = new NoOpScope();

	private static IUiBuilder? builder;

	private static IFontAtlas? atlas;

	private static byte[]? latinFont;

	private static ushort[] latinRanges = new ushort[1];

	private static ushort[] mergeRanges = new ushort[1];

	private static int cjkFace = 0;

	private static float unitPx = UiBuilder.DefaultFontSizePx;

	private static int bakedGameGlyphs = -1;

	private static Func<bool>? glyphsVisible;

	private static long lastGlyphRebuildAt = long.MinValue;

	private const long GlyphRebuildMinIntervalMs = 2000;

	private static IFontHandle? body;

	private static IFontHandle? title;

	private static IFontHandle? headline;

	private static IFontHandle? caption;

	private static IFontHandle? icon;

	private static IFontHandle? iconLarge;

	private static IFontHandle? iconDisplay;

	public static float BodyPixels => unitPx * 1.125f;

	public static void Initialize(IUiBuilder uiBuilder, string pluginDirectory, Func<bool>? isWindowVisible = null)
	{
		builder = uiBuilder;
		atlas = uiBuilder.FontAtlas;
		glyphsVisible = isWindowVisible;
		latinFont = LoadLatinFont(Path.Combine(pluginDirectory, "Fonts", "NotoSans-Medium-Latin.ttf"));
		RefreshRanges();
		body = TextHandle(1.125f);
		title = TextHandle(1.625f);
		headline = TextHandle(1.25f);
		caption = TextHandle(1f);
		icon = IconHandle(1.125f);
		iconLarge = IconHandle(1.625f);
		iconDisplay = IconHandle(2.25f);
		uiBuilder.DefaultFontChanged += Rebuild;
		uiBuilder.Draw += RebuildForGameGlyphs;
		if (atlas.AutoRebuildMode == FontAtlasAutoRebuildMode.Disable)
		{
			atlas.BuildFontsAsync();
		}
	}

	public static void OnLanguageChanged()
	{
		Rebuild();
	}

	public static void ShareWith(DalamudFontSource source, string pluginDirectory)
	{
		string path = Path.Combine(pluginDirectory, "Fonts", "NotoSans-Medium-Latin.ttf");
		if (File.Exists(path))
		{
			for (FontWeight fontWeight = FontWeight.Regular; fontWeight <= FontWeight.Bold; fontWeight++)
			{
				source.AddFontFile(fontWeight, path, LatinBlocks);
			}
		}
	}

	public static void Dispose()
	{
		if (builder != null)
		{
			builder.DefaultFontChanged -= Rebuild;
			builder.Draw -= RebuildForGameGlyphs;
		}
		body?.Dispose();
		title?.Dispose();
		headline?.Dispose();
		caption?.Dispose();
		icon?.Dispose();
		iconLarge?.Dispose();
		iconDisplay?.Dispose();
		body = (title = (headline = (caption = (icon = (iconLarge = (iconDisplay = null))))));
		builder = null;
		atlas = null;
		latinFont = null;
		glyphsVisible = null;
	}

	public static IDisposable PushBody()
	{
		return body?.Push() ?? noOp;
	}

	public static IDisposable PushTitle()
	{
		return title?.Push() ?? noOp;
	}

	public static IDisposable PushHeadline()
	{
		return headline?.Push() ?? noOp;
	}

	public static IDisposable PushCaption()
	{
		return caption?.Push() ?? noOp;
	}

	public static IDisposable PushIcon()
	{
		return icon?.Push() ?? ImRaii.PushFont(UiBuilder.IconFont);
	}

	public static IDisposable PushIconLarge()
	{
		return iconLarge?.Push() ?? ImRaii.PushFont(UiBuilder.IconFont);
	}

	public static IDisposable PushIconDisplay()
	{
		return iconDisplay?.Push() ?? ImRaii.PushFont(UiBuilder.IconFont);
	}

	public static IDisposable PushIconFor(float targetHeight)
	{
		float num = unitPx * ImGuiHelpers.GlobalScale;
		if (targetHeight > num * 1.625f)
		{
			return PushIconDisplay();
		}
		if (targetHeight > num * 1.125f)
		{
			return PushIconLarge();
		}
		return PushIcon();
	}

	private static byte[]? LoadLatinFont(string path)
	{
		try
		{
			if (File.Exists(path))
			{
				return File.ReadAllBytes(path);
			}
			RunLog.Warning("Latin font missing at '" + path + "'; falling back to the Dalamud default font, Latin Extended letters will not render", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Windows\\Fonts.cs");
		}
		catch (Exception exception)
		{
			RunLog.Error(exception, "Failed to read the Latin font", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Windows\\Fonts.cs");
		}
		return null;
	}

	private static IFontHandle TextHandle(float scale)
	{
		return atlas.NewDelegateFontHandle((IFontAtlasBuildToolkit e) =>
		{
			e.OnPreBuild((IFontAtlasBuildToolkitPreBuild tk) =>
			{
				float sizePx = unitPx * scale;
				ImFontPtr imFontPtr;
				if (latinFont == null)
				{
					imFontPtr = tk.AddDalamudDefaultFont(sizePx, latinRanges);
				}
				else
				{
					ReadOnlySpan<byte> span = latinFont;
					SafeFontConfig fontConfig = new SafeFontConfig
					{
						SizePx = sizePx,
						GlyphRanges = latinRanges
					};
					imFontPtr = tk.AddFontFromMemory(span, in fontConfig, "NotoSans-Medium-Latin.ttf");
				}
				ImFontPtr mergeFont = (tk.Font = imFontPtr);
				if (mergeRanges.Length > 1)
				{
					SafeFontConfig fontConfig = new SafeFontConfig
					{
						SizePx = sizePx,
						GlyphRanges = mergeRanges,
						MergeFont = mergeFont,
						FontNo = cjkFace
					};
					tk.AddDalamudAssetFont(DalamudAsset.NotoSansCjkRegular, in fontConfig);
				}
			});
		});
	}

	private static IFontHandle IconHandle(float scale)
	{
		return atlas.NewDelegateFontHandle((IFontAtlasBuildToolkit e) =>
		{
			e.OnPreBuild((IFontAtlasBuildToolkitPreBuild tk) =>
			{
				SafeFontConfig fontConfig = new SafeFontConfig
				{
					SizePx = unitPx * scale
				};
				tk.AddFontAwesomeIconFont(in fontConfig);
			});
		});
	}

	private static void RebuildForGameGlyphs()
	{
		if (GameGlyphs.Version == bakedGameGlyphs || !GameGlyphs.Enabled)
		{
			return;
		}
		if (glyphsVisible != null && !glyphsVisible())
		{
			return;
		}
		long now = Environment.TickCount64;
		if (now - lastGlyphRebuildAt < GlyphRebuildMinIntervalMs)
		{
			return;
		}
		lastGlyphRebuildAt = now;
		Rebuild();
	}

	private static void Rebuild()
	{
		RefreshRanges();
		if (atlas != null)
		{
			atlas.BuildFontsAsync();
		}
	}

	private static void RefreshRanges()
	{
		unitPx = builder?.DefaultFontSpec.SizePx ?? UiBuilder.DefaultFontSizePx;
		bool[] array = new bool[65536];
		bool[] array2 = new bool[65536];
		bool[] array3 = new bool[65536];
		GlyphRanges.MarkRanges(array, LatinBlocks);
		GlyphRanges.MarkRanges(array2, SymbolBlocks);
		if (GameGlyphs.Enabled)
		{
			GlyphRanges.MarkText(array2, CommonChinese.Chars);
		}
		GameGlyphs.SeedBaked(array);
		GameGlyphs.SeedBaked(array2);
		GlyphRanges.MarkText(array3, DefaultGlyphs.ExtraChars);
		GlyphRanges.MarkRanges(array3, Loc.Current.ExtraGlyphRanges);
		GlyphRanges.MarkRanges(array3, Loc.CatalogGlyphRanges);
		bakedGameGlyphs = GameGlyphs.Version;
		GameGlyphs.MarkInto(array3);
		MarkNativeNames(array3);
		for (int i = 128; i < 65536; i++)
		{
			if (!array[i] && array3[i])
			{
				if (IsLatinCodepoint(i))
				{
					array[i] = true;
				}
				else
				{
					array2[i] = true;
				}
			}
		}
		latinRanges = GlyphRanges.ToRanges(array);
		mergeRanges = GlyphRanges.ToRanges(array2);
		cjkFace = ((Loc.Current == Languages.Chinese) ? 2 : 0);
		int mergeGlyphs = 0;
		for (int i = 0; i + 1 < mergeRanges.Length && mergeRanges[i] != 0; i += 2)
		{
			mergeGlyphs += mergeRanges[i + 1] - mergeRanges[i] + 1;
		}
		RunLog.Debug("Font atlas: " + mergeGlyphs + " merge glyph(s) baked.");
	}

	private static bool IsLatinCodepoint(int codepoint)
	{
		if (codepoint > 879)
		{
			if (codepoint >= 7680)
			{
				return codepoint <= 7935;
			}
			return false;
		}
		return true;
	}

	private static void MarkNativeNames(bool[] extra)
	{
		LanguageInfo[] all = Languages.All;
		for (int i = 0; i < all.Length; i++)
		{
			GlyphRanges.MarkText(extra, all[i].NativeName);
		}
	}
}
