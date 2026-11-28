using System;
using System.Numerics;
using ShiroAutoTreasureMaps.Core;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Windows.Components;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Windows.Pages;

internal sealed class AboutPage
{
	private readonly record struct CommunityLink(string Id, FontAwesomeIcon Icon, LocString Title, LocString Body, string Url);

	private readonly record struct FactCategory(FontAwesomeIcon Icon, LocString Header, LocString[] Lines);

	private readonly record struct SupportButtonStyle(string Id, string Url, LocString Label, LocString Hint, FontAwesomeIcon Icon, FontAwesomeIcon BurstIcon, Vector4 Left, Vector4 Right, Vector4 Ink, Vector4 Burst);

	private const float TileHeight = 96f;

	private const float TileGap = 14f;

	private const float TileStackBelow = 540f;

	private const float TilePad = 18f;

	private const float TileMedallion = 26f;

	private const float TileTextGap = 16f;

	private const float TileLift = 3f;

	private const float ArrowSlide = 5f;

	private static readonly CommunityLink[] communityLinks = new CommunityLink[2]
	{
		new CommunityLink("##atm_about_discord", FontAwesomeIcon.Comments, L.About.DiscordTitle, L.About.DiscordBody, "https://discord.gg/hppkAvdBEE"),
		new CommunityLink("##atm_about_github", FontAwesomeIcon.CodeBranch, L.About.GitHubTitle, L.About.GitHubBody, "https://github.com/XeldarAlz/FFXIV-ShiroAutoTreasureMaps")
	};

	private const string Name = "Auto Treasure Maps";

	private const string Author = "XeldarAlz,ShiinaShiro7";

	private const string RepoUrl = "https://github.com/XeldarAlz/FFXIV-ShiroAutoTreasureMaps";

	private const string DiscordUrl = "https://discord.gg/hppkAvdBEE";

	private const string PatreonUrl = "https://www.patreon.com/XeldarAlz";

	private const string BuyMeACoffeeUrl = "https://buymeacoffee.com/xeldaralz";

	private const float MaxColumnWidth = 860f;

	private const float SectionGap = 22f;

	private const float RevealMs = 460f;

	private const float RevealStaggerMs = 110f;

	private const float RevealSlide = 14f;

	private const float HeroHeight = 184f;

	private const float HeroPad = 26f;

	private const float HeroIconSize = 108f;

	private const float HeroTextGap = 26f;

	private const float HeroLineGap = 6f;

	private const float ChipPadX = 10f;

	private const float ChipPadY = 4f;

	private const float ChipIconGap = 6f;

	private const float FooterGap = 6f;

	private static readonly Vector2[] BloomOffsets = new Vector2[4]
	{
		new Vector2(1.6f, 0f),
		new Vector2(-1.6f, 0f),
		new Vector2(0f, 1.6f),
		new Vector2(0f, -1.6f)
	};

	private static readonly string version = typeof(AboutPage).Assembly.GetName().Version?.ToString() ?? "?";

	private long openTick = -4611686018427387904L;

	private float columnX;

	private float columnWidth;

	private static readonly FactCategory[] Categories = new FactCategory[4]
	{
		new FactCategory(FontAwesomeIcon.Heart, L.About.ReminderTitle, L.About.Reminders),
		new FactCategory(FontAwesomeIcon.Lightbulb, L.About.FactsTitle, L.About.Facts),
		new FactCategory(FontAwesomeIcon.Star, L.About.QuotesTitle, L.About.Quotes),
		new FactCategory(FontAwesomeIcon.GrinBeam, L.About.JokesTitle, L.About.Jokes)
	};

	private static readonly int[][] factBags = new int[Categories.Length][];

	private static readonly int[] factBagPositions = new int[Categories.Length];

	private static readonly int[] factLastServed = new int[Categories.Length];

	private static int factCategory = -1;

	private static int factLine;

	private static bool iconHovered;

	private const float SupportPad = 24f;

	private const float SupportMedallion = 30f;

	private const float SupportTextGap = 20f;

	private const float SupportButtonGap = 20f;

	private const float SupportButtonSpacing = 12f;

	private const float SupportButtonHeight = 52f;

	private const float ButtonGrow = 3f;

	private const float ButtonContentGap = 10f;

	private const int FloatingIcons = 10;

	private const int CometTrail = 26;

	private const double CometPeriodMs = 5200.0;

	private const int BurstIcons = 14;

	private const float BurstMs = 950f;

	private const float BurstDistance = 90f;

	private const float GoldenRatio = 0.618034f;

	private static readonly SupportButtonStyle Patreon = new SupportButtonStyle("##atm_about_patreon", "https://www.patreon.com/XeldarAlz", L.About.SupportButton, L.About.PatreonHint, FontAwesomeIcon.HandHoldingHeart, FontAwesomeIcon.Heart, Styling.AccentPatreon, Styling.AccentPatreonDeep, Styling.InkOnDark, Styling.AccentPatreonSoft);

	private static readonly SupportButtonStyle Coffee = new SupportButtonStyle("##atm_about_coffee", "https://buymeacoffee.com/xeldaralz", L.About.CoffeeButton, L.About.CoffeeHint, FontAwesomeIcon.MugHot, FontAwesomeIcon.MugHot, Styling.AccentCoffee, Styling.AccentCoffeeDeep, Styling.InkOnCoffee, Styling.AccentCoffee);

	private long patreonBurstTick = -4611686018427387904L;

	private long coffeeBurstTick = -4611686018427387904L;

	private static string Punchline => Svc.PluginInterface.Manifest.Punchline ?? string.Empty;

	private void DrawCommunity()
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		SectionHeader(FontAwesomeIcon.Users, Loc.T(L.About.Community), Styling.AccentDiscord, columnWidth);
		Vector2 vector = new Vector2(columnX, ImGui.GetCursorScreenPos().Y);
		float num = 14f * globalScale;
		bool flag = columnWidth < 540f * globalScale;
		Vector2 size = new Vector2(flag ? columnWidth : ((columnWidth - num) * 0.5f), 96f * globalScale);
		for (int i = 0; i < communityLinks.Length; i++)
		{
			Vector2 vector2 = (flag ? new Vector2(0f, (float)i * (size.Y + num)) : new Vector2((float)i * (size.X + num), 0f));
			DrawTile(in communityLinks[i], LinkAccent(i), vector + vector2, size);
		}
		int num2 = ((!flag) ? 1 : communityLinks.Length);
		ImGui.SetCursorScreenPos(vector);
		ImGui.Dummy(new Vector2(columnWidth, (float)num2 * size.Y + (float)(num2 - 1) * num));
	}

	private static Vector4 LinkAccent(int index)
	{
		if (index != 0)
		{
			return Styling.AccentNebula;
		}
		return Styling.AccentDiscord;
	}

	private static void DrawTile(in CommunityLink link, Vector4 accent, Vector2 slot, Vector2 size)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		ImGui.SetCursorScreenPos(slot);
		Hit.Result hit = Hit.Area(link.Id, size);
		float num = Motion.Hover(Motion.Key(link.Id), hit.Hovered);
		float num2 = Motion.Approach(Motion.Key(link.Id, 1), hit.Held ? 1f : 0f, 30f);
		OpenOrCopy(hit, link.Url);
		float y = (3f * num - num2 * 1.5f) * globalScale;
		Vector2 vector = slot - new Vector2(0f, y);
		Vector2 max = vector + size;
		float rounding = 14f * globalScale;
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		if (num > 0.01f)
		{
			Paint.Shadow(windowDrawList, vector, max, rounding, 12f * globalScale, 0.35f * num);
			Paint.Glow(windowDrawList, vector, max, rounding, accent, num);
		}
		Paint.Tile(windowDrawList, vector, max, rounding, accent, 0.09f + 0.1f * num);
		Paint.Stroke(windowDrawList, vector, max, Styling.WithAlpha(accent, 0.28f + 0.5f * num), rounding, 1.2f * globalScale);
		float num3 = 18f * globalScale;
		float num4 = 26f * globalScale;
		Vector2 center = new Vector2(vector.X + num3 + num4, vector.Y + size.Y * 0.5f);
		windowDrawList.AddCircleFilled(center, num4 * (1.25f + 0.1f * num), Paint.Col(Styling.WithAlpha(accent, 0.1f + 0.1f * num)), 40);
		windowDrawList.AddCircleFilled(center, num4, Paint.Col(Vector4.Lerp(accent, Styling.Lighten(accent, 0.15f), num)), 40);
		windowDrawList.AddCircle(center, num4, Paint.Col(Styling.WithAlpha(Styling.Lighten(accent, 0.5f), 0.55f)), 40, 1.2f * globalScale);
		TextDraw.IconCentered(link.Icon, center, Styling.ForegroundOn(accent), 1.1f + 0.12f * num);
		Vector2 vector2 = TextDraw.IconSize(FontAwesomeIcon.ArrowRight);
		float num5 = max.X - num3 - vector2.X - 5f * globalScale * (1f - num);
		TextDraw.Icon(FontAwesomeIcon.ArrowRight, new Vector2(num5, vector.Y + (size.Y - vector2.Y) * 0.5f), Vector4.Lerp(Styling.WithAlpha(Styling.TextDim, 0.7f), Styling.Emphasize(accent, 0.35f), num));
		float num6 = center.X + num4 + 16f * globalScale;
		float num7 = MathF.Max(1f, num5 - 16f * globalScale - num6);
		string text = Loc.T(link.Title);
		string text2 = Loc.T(link.Body);
		float num8;
		using (Fonts.PushHeadline())
		{
			num8 = TextDraw.LineHeight();
		}
		float y2;
		using (Fonts.PushCaption())
		{
			y2 = TextDraw.MeasureWrapped(text2, num7).Y;
		}
		float num9 = vector.Y + (size.Y - num8 - 4f * globalScale - y2) * 0.5f;
		using (Fonts.PushHeadline())
		{
			TextDraw.At(TextDraw.Truncate(text, num7), new Vector2(num6, num9), Styling.TextStrong);
		}
		using (Fonts.PushCaption())
		{
			TextDraw.Wrapped(text2, new Vector2(num6, num9 + num8 + 4f * globalScale), num7, Vector4.Lerp(Styling.TextDim, Styling.TextSecondary, num));
		}
	}

	public void Draw(long shownTick)
	{
		openTick = shownTick;
		float globalScale = ImGuiHelpers.GlobalScale;
		float x = ImGui.GetContentRegionAvail().X;
		columnWidth = MathF.Min(x, 860f * globalScale);
		columnX = ImGui.GetCursorScreenPos().X + (x - columnWidth) * 0.5f;
		Styling.VSpace(6f);
		RevealSection(0, DrawHero);
		Styling.VSpace(22f);
		RevealSection(1, DrawCommunity);
		Styling.VSpace(22f);
		RevealSection(2, DrawSupport);
		Styling.VSpace(22f);
		RevealSection(3, DrawFooter);
		Styling.VSpace(22f);
	}

	private void RevealSection(int index, Action draw)
	{
		long num = Environment.TickCount64 - openTick;
		float num2 = (Motion.Reduced ? 1f : Motion.EaseOutCubic(Math.Clamp(((float)num - (float)index * 110f) / 460f, 0f, 1f)));
		float y = ImGui.GetCursorScreenPos().Y + (1f - num2) * 14f * ImGuiHelpers.GlobalScale;
		ImGui.SetCursorScreenPos(new Vector2(columnX, y));
		using (Motion.PushAlpha(num2))
		{
			draw();
		}
	}

	private void DrawHero()
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float num = 184f * globalScale;
		Vector2 max = cursorScreenPos + new Vector2(columnWidth, num);
		float rounding = 16f * globalScale;
		Paint.Shadow(windowDrawList, cursorScreenPos, max, rounding, 16f * globalScale, 0.5f);
		Paint.Gradient(windowDrawList, cursorScreenPos, max, Styling.Tint(Styling.Surface2, Styling.AccentGlow, 0.2f), Styling.Tint(Styling.Surface0, Styling.AccentGlow, 0.05f), rounding);
		DrawAurora(windowDrawList, cursorScreenPos, max);
		Paint.TopLight(windowDrawList, cursorScreenPos, max, rounding, 0.14f);
		Paint.Stroke(windowDrawList, cursorScreenPos, max, Styling.WithAlpha(Styling.AccentGlow, 0.35f), rounding, 1.2f * globalScale);
		float num2 = 26f * globalScale;
		float num3 = MathF.Min(108f * globalScale, num - num2 * 2f);
		float num4 = 26f * globalScale;
		float num5 = MathF.Min(HeroTextWidth(), MathF.Max(1f, columnWidth - num2 * 2f - num3 - num4));
		float num6 = cursorScreenPos.X + (columnWidth - num3 - num4 - num5) * 0.5f;
		float num7 = (Motion.Reduced ? 0f : (Motion.Wave(3200.0) * 3f * globalScale));
		Vector2 center = new Vector2(num6 + num3 * 0.5f, cursorScreenPos.Y + num * 0.5f + num7);
		DrawHeroIcon(windowDrawList, center, num3);
		DrawHeroText(num6 + num3 + num4, num5, cursorScreenPos.Y, num);
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(new Vector2(columnWidth, num));
	}

	private static void DrawAurora(ImDrawListPtr dl, Vector2 min, Vector2 max)
	{
		float num = max.X - min.X;
		float num2 = max.Y - min.Y;
		dl.PushClipRect(min, max, intersectWithCurrentClipRect: true);
		SoftBlob(dl, min + new Vector2(num * (0.18f + 0.08f * Motion.Wave(11000.0)), num2 * (0.3f + 0.2f * Motion.Wave(13700.0))), num2 * 1.3f, Styling.AccentGlow, 0.1f);
		SoftBlob(dl, min + new Vector2(num * (0.72f + 0.1f * Motion.Wave(15500.0)), num2 * (0.1f + 0.25f * Motion.Wave(9300.0))), num2 * 1.1f, Styling.AccentNebula, 0.08f);
		SoftBlob(dl, min + new Vector2(num * (0.95f + 0.05f * Motion.Wave(17900.0)), num2 * (0.95f + 0.1f * Motion.Wave(12100.0))), num2 * 1.2f, Styling.AccentBlue, 0.06f);
		dl.PopClipRect();
	}

	private static void SoftBlob(ImDrawListPtr dl, Vector2 center, float radius, Vector4 color, float peak)
	{
		float num = peak * 2f / 18f;
		for (int num2 = 18; num2 >= 1; num2--)
		{
			float num3 = (float)num2 / 18f;
			float a = num * (1f - Motion.Smoothstep(num3)) + num * 0.15f;
			dl.AddCircleFilled(center, radius * num3, Paint.Col(Styling.WithAlpha(color, a)), 64);
		}
	}

	private static void DrawHeroIcon(ImDrawListPtr dl, Vector2 center, float size)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = size * 0.5f;
		ProgressRing.Glow(center, num * 1.05f, Styling.AccentGlow, 0.5f + 0.45f * Styling.Pulse(2600.0));
		ProgressRing.Sweep(center, num * 1.28f, 2f * globalScale, Styling.AccentGlowSoft, 3400.0, (float)Math.PI / 2f, 0.9f);
		OrbitParticles(dl, center, num * 1.28f, 3, 4600.0, 1, Styling.AccentGlowSoft, 2.2f * globalScale);
		Vector2 min = center - new Vector2(num, num);
		Vector2 max = center + new Vector2(num, num);
		float rounding = size * 0.22f;
		AppIcon.Draw(dl, min, max, rounding);
		Paint.Stroke(dl, min, max, Styling.WithAlpha(Styling.AccentGlowSoft, 0.55f), rounding, 1.5f * globalScale);
		IconEasterEgg(min, max, globalScale);
	}

	private static void OrbitParticles(ImDrawListPtr dl, Vector2 center, float radius, int count, double periodMs, int direction, Vector4 color, float dotRadius)
	{
		float num = -(float)Math.PI / 2f + (float)direction * Styling.Phase(periodMs) * (float)Math.PI * 2f;
		for (int i = 0; i < count; i++)
		{
			float x = num + (float)i * ((float)Math.PI * 2f / (float)count);
			Vector2 center2 = center + new Vector2(MathF.Cos(x), MathF.Sin(x)) * radius;
			dl.AddCircleFilled(center2, dotRadius * 2.4f, Paint.Col(Styling.WithAlpha(color, 0.16f)));
			dl.AddCircleFilled(center2, dotRadius, Paint.Col(color));
		}
	}

	private static float HeroTextWidth()
	{
		float x;
		using (Fonts.PushTitle())
		{
			x = TextDraw.Measure("Auto Treasure Maps").X;
		}
		x = MathF.Max(x, TextDraw.Measure(Punchline).X);
		using (Fonts.PushCaption())
		{
			return MathF.Max(x, ChipWidth(FontAwesomeIcon.Tag, Loc.T(L.About.Version, version)));
		}
	}

	private static void DrawHeroText(float x, float width, float top, float height)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		string punchline = Punchline;
		float num;
		using (Fonts.PushTitle())
		{
			num = TextDraw.LineHeight();
		}
		float num2 = ((punchline.Length > 0) ? (TextDraw.LineHeight() + 6f * globalScale) : 0f);
		float num3;
		using (Fonts.PushCaption())
		{
			num3 = TextDraw.LineHeight() + 8f * globalScale;
		}
		float num4 = num + 6f * globalScale + num2 + 6f * globalScale + num3;
		float num5 = top + (height - num4) * 0.5f;
		DrawShimmerTitle("Auto Treasure Maps", new Vector2(x, num5), width);
		num5 += num + 6f * globalScale;
		if (punchline.Length > 0)
		{
			TextDraw.At(TextDraw.Truncate(punchline, width), new Vector2(x, num5), Styling.TextSecondary);
			num5 += num2;
		}
		num5 += 6f * globalScale;
		using (Fonts.PushCaption())
		{
			StaticChip(FontAwesomeIcon.Tag, Loc.T(L.About.Version, version), Styling.AccentGlow, new Vector2(x, num5), num3);
		}
	}

	private static void DrawShimmerTitle(string text, Vector2 position, float width)
	{
		using (Fonts.PushTitle())
		{
			Vector2 vector = TextDraw.Measure(text);
			ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
			windowDrawList.PushClipRect(position, position + new Vector2(width, vector.Y), intersectWithCurrentClipRect: true);
			Vector4 color = Styling.WithAlpha(Styling.AccentGlow, 0.22f);
			for (int i = 0; i < BloomOffsets.Length; i++)
			{
				TextDraw.At(text, position + BloomOffsets[i] * ImGuiHelpers.GlobalScale, color);
			}
			TextDraw.At(text, position, Styling.TextStrong);
			float num = vector.X * 0.4f;
			float num2 = position.X - num + Styling.Phase(3400.0) * (vector.X + num * 2f);
			windowDrawList.PushClipRect(new Vector2(num2 - num * 0.5f, position.Y), new Vector2(num2 + num * 0.5f, position.Y + vector.Y), intersectWithCurrentClipRect: true);
			TextDraw.At(text, position, Styling.AccentGlowSoft);
			windowDrawList.PopClipRect();
			windowDrawList.PopClipRect();
		}
	}

	private static float ChipWidth(FontAwesomeIcon icon, string label)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		return 20f * globalScale + TextDraw.IconSize(icon).X + 6f * globalScale + TextDraw.Measure(label).X;
	}

	private static float StaticChip(FontAwesomeIcon icon, string label, Vector4 accent, Vector2 origin, float height)
	{
		float num = ChipWidth(icon, label);
		Vector2 max = origin + new Vector2(num, height);
		Paint.Pill(ImGui.GetWindowDrawList(), origin, max, Styling.WithAlpha(accent, 0.12f), Styling.WithAlpha(accent, 0.38f));
		DrawChipContent(icon, label, accent, Styling.TextSecondary, origin, height);
		return num;
	}

	private static void DrawChipContent(FontAwesomeIcon icon, string label, Vector4 iconColor, Vector4 textColor, Vector2 origin, float height)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = origin.Y + height * 0.5f;
		Vector2 vector = TextDraw.IconSize(icon);
		float num2 = origin.X + 10f * globalScale;
		TextDraw.Icon(icon, new Vector2(num2, num - vector.Y * 0.5f), iconColor);
		num2 += vector.X + 6f * globalScale;
		TextDraw.At(label, new Vector2(num2, num - TextDraw.LineHeight() * 0.5f), textColor);
	}

	private void DrawFooter()
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		using (Fonts.PushCaption())
		{
			string text = Loc.T(L.About.MadeBy, "XeldarAlz,ShiinaShiro7");
			Vector2 vector = TextDraw.IconSize(FontAwesomeIcon.Code);
			Vector2 vector2 = TextDraw.Measure(text);
			float num = 6f * globalScale;
			float num2 = cursorScreenPos.X + (columnWidth - vector.X - num - vector2.X) * 0.5f;
			float amount = Styling.Pulse(2600.0);
			TextDraw.Icon(FontAwesomeIcon.Code, new Vector2(num2, cursorScreenPos.Y + (vector2.Y - vector.Y) * 0.5f), Vector4.Lerp(Styling.AccentBlue, Styling.Lighten(Styling.AccentBlueSoft, 0.3f), amount));
			TextDraw.At(text, new Vector2(num2 + vector.X + num, cursorScreenPos.Y), Styling.TextDim);
			ImGui.Dummy(new Vector2(columnWidth, vector2.Y));
		}
	}

	private static void SectionHeader(FontAwesomeIcon icon, string label, Vector4 accent, float width)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Vector2 vector = TextDraw.IconSize(icon);
		Vector2 vector2 = TextDraw.SmallCapsSize(label);
		float num = cursorScreenPos.Y + vector.Y * 0.5f;
		TextDraw.Icon(icon, cursorScreenPos, accent);
		float num2 = cursorScreenPos.X + vector.X + 8f * globalScale;
		TextDraw.SmallCaps(label, new Vector2(num2, num - vector2.Y * 0.5f), Styling.TextDim);
		float x = num2 + vector2.X + 12f * globalScale;
		Paint.GradientH(ImGui.GetWindowDrawList(), new Vector2(x, num), new Vector2(cursorScreenPos.X + width, num + 1f), Styling.WithAlpha(accent, 0.5f), Styling.WithAlpha(accent, 0f), 0f);
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(new Vector2(width, vector.Y));
		Styling.VSpace(4f);
	}

	private static bool OpenOrCopy(Hit.Result hit, string url)
	{
		if (!hit.Hovered)
		{
			return false;
		}
		Tooltip.Show(Loc.T(L.About.LinkHint));
		if (ImGui.IsMouseClicked(ImGuiMouseButton.Right))
		{
			ImGui.SetClipboardText(url);
		}
		if (!hit.Clicked)
		{
			return false;
		}
		OpenUrl(url);
		return true;
	}

	private static void OpenUrl(string url)
	{
		UrlActions.OpenInBrowser(url, (Exception exception) =>
		{
			RunLog.Warning(exception, "failed to launch browser for " + url + ", copied to clipboard instead", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Windows\\Pages\\AboutPage.cs");
		});
	}

	private static void IconEasterEgg(Vector2 min, Vector2 max, float scale)
	{
		if (!Hit.HoveringRect(min, max))
		{
			iconHovered = false;
			return;
		}
		if (!iconHovered)
		{
			iconHovered = true;
			AboutPage.factCategory = (AboutPage.factCategory + 1) % Categories.Length;
			factLine = NextLineInCategory(AboutPage.factCategory);
		}
		int num = Math.Max(0, AboutPage.factCategory);
		FactCategory factCategory = Categories[num];
		Vector4 color = CategoryColor(num);
		ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		using (Tooltip.Begin())
		{
			using (Fonts.PushIcon())
			{
				using (ImRaii.PushColor(ImGuiCol.Text, color))
				{
					ImGui.TextUnformatted(IconGlyphs.Of(factCategory.Icon));
				}
			}
			ImGui.SameLine(0f, 8f * scale);
			using (ImRaii.PushColor(ImGuiCol.Text, color))
			{
				ImGui.TextUnformatted(Loc.T(factCategory.Header));
			}
			ImGui.Spacing();
			Tooltip.Text(Loc.T(factCategory.Lines[factLine]));
		}
	}

	private static Vector4 CategoryColor(int category)
	{
		return category switch
		{
			0 => Styling.AccentRose, 
			1 => Styling.AccentAmberSoft, 
			2 => Styling.AccentMintSoft, 
			_ => Styling.AccentBlueSoft, 
		};
	}

	private static int NextLineInCategory(int category)
	{
		int num = Categories[category].Lines.Length;
		if (factBags[category] == null || factBagPositions[category] >= num)
		{
			int avoidFirst = ((factBags[category] == null) ? (-1) : factLastServed[category]);
			factBags[category] = Shuffle(num, avoidFirst);
			factBagPositions[category] = 0;
		}
		int num2 = factBags[category][factBagPositions[category]++];
		factLastServed[category] = num2;
		return num2;
	}

	private static int[] Shuffle(int count, int avoidFirst)
	{
		int[] array = new int[count];
		for (int i = 0; i < count; i++)
		{
			array[i] = i;
		}
		for (int num = count - 1; num > 0; num--)
		{
			int num2 = Random.Shared.Next(num + 1);
			ref int reference = ref array[num];
			ref int reference2 = ref array[num2];
			int num3 = array[num2];
			int num4 = array[num];
			reference = num3;
			reference2 = num4;
		}
		if (count > 1 && array[0] == avoidFirst)
		{
			int num5 = 1 + Random.Shared.Next(count - 1);
			ref int reference2 = ref array[0];
			ref int reference = ref array[num5];
			int num4 = array[num5];
			int num3 = array[0];
			reference2 = num4;
			reference = num3;
		}
		return array;
	}

	private void DrawSupport()
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float num = 24f * globalScale;
		float num2 = 30f * globalScale;
		float num3 = cursorScreenPos.X + num + num2 * 2f + 20f * globalScale;
		float wrapWidth = MathF.Max(1f, cursorScreenPos.X + columnWidth - num - num3);
		string text = Loc.T(L.About.SupportTitle);
		string text2 = Loc.T(L.About.SupportBody);
		float num4;
		using (Fonts.PushHeadline())
		{
			num4 = TextDraw.LineHeight();
		}
		float y = TextDraw.MeasureWrapped(text2, wrapWidth).Y;
		float num5 = num4 + 6f * globalScale + y;
		float num6 = MathF.Max(num2 * 2f, num5);
		float num7 = 52f * globalScale;
		float num8 = 12f * globalScale;
		float y2 = num + num6 + 20f * globalScale + num7 * 2f + num8 + num;
		Vector2 vector = cursorScreenPos + new Vector2(columnWidth, y2);
		float rounding = 16f * globalScale;
		Paint.Shadow(windowDrawList, cursorScreenPos, vector, rounding, 16f * globalScale, 0.5f);
		Paint.Gradient(windowDrawList, cursorScreenPos, vector, Styling.Tint(Styling.Surface2, Styling.AccentPatreon, 0.16f), Styling.Tint(Styling.Surface0, Styling.AccentCoffee, 0.1f), rounding);
		windowDrawList.PushClipRect(cursorScreenPos, vector, intersectWithCurrentClipRect: true);
		DrawFloatingIcons(cursorScreenPos, vector);
		windowDrawList.PopClipRect();
		Paint.TopLight(windowDrawList, cursorScreenPos, vector, rounding, 0.14f);
		Paint.Stroke(windowDrawList, cursorScreenPos, vector, Styling.WithAlpha(Styling.AccentPatreon, 0.35f), rounding, 1.2f * globalScale);
		DrawComet(windowDrawList, cursorScreenPos, vector, rounding);
		Vector2 center = new Vector2(cursorScreenPos.X + num + num2, cursorScreenPos.Y + num + num6 * 0.5f);
		float num9 = (Motion.Reduced ? 0f : Heartbeat(1400.0));
		ProgressRing.Glow(center, num2, Styling.AccentPatreon, 0.45f + 0.7f * num9);
		windowDrawList.AddCircleFilled(center, num2, Paint.Col(Vector4.Lerp(Styling.Surface1, Styling.AccentPatreon, 0.3f)), 48);
		ProgressRing.Track(center, num2, 1.5f * globalScale, Styling.WithAlpha(Styling.AccentPatreonSoft, 0.85f));
		ProgressRing.CenterIcon(center, FontAwesomeIcon.Heart, Styling.AccentPatreonSoft, num2 * (0.82f + 0.22f * num9));
		float num10 = cursorScreenPos.Y + num + (num6 - num5) * 0.5f;
		using (Fonts.PushHeadline())
		{
			TextDraw.At(text, new Vector2(num3, num10), Styling.TextStrong);
		}
		TextDraw.Wrapped(text2, new Vector2(num3, num10 + num4 + 6f * globalScale), wrapWidth, Styling.TextSecondary);
		Vector2 size = new Vector2(columnWidth - num * 2f, num7);
		Vector2 vector2 = new Vector2(cursorScreenPos.X + num, vector.Y - num - num7 * 2f - num8);
		DrawSupportButton(in Patreon, vector2, size, ref patreonBurstTick);
		DrawSupportButton(in Coffee, vector2 + new Vector2(0f, num7 + num8), size, ref coffeeBurstTick);
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(new Vector2(columnWidth, y2));
	}

	private static void DrawFloatingIcons(Vector2 min, Vector2 max)
	{
		if (!Motion.Reduced)
		{
			float num = max.X - min.X;
			float num2 = max.Y - min.Y;
			float globalScale = ImGuiHelpers.GlobalScale;
			for (int i = 0; i < 10; i++)
			{
				float num3 = (float)i * 0.618034f % 1f;
				float num4 = (Styling.Phase(6200.0 + (double)i * 870.0) + num3) % 1f;
				float num5 = MathF.Sin(num4 * (float)Math.PI * 2.6f + (float)i) * 10f * globalScale;
				Vector2 center = new Vector2(min.X + num * (0.06f + 0.88f * num3) + num5, max.Y + 12f * globalScale - num4 * (num2 + 24f * globalScale));
				float a = 0.16f * MathF.Sin(num4 * (float)Math.PI);
				bool flag = i % 2 == 0;
				FontAwesomeIcon icon = (flag ? FontAwesomeIcon.Heart : FontAwesomeIcon.MugHot);
				Vector4 c = (flag ? Styling.AccentPatreonSoft : Styling.AccentCoffee);
				TextDraw.IconCentered(icon, center, Styling.WithAlpha(c, a), 0.55f + 0.45f * ((float)i * 0.37f % 1f));
			}
		}
	}

	private static void DrawComet(ImDrawListPtr dl, Vector2 min, Vector2 max, float rounding)
	{
		if (!Motion.Reduced)
		{
			float globalScale = ImGuiHelpers.GlobalScale;
			float num = rounding * 0.29f;
			Vector2 min2 = min + new Vector2(num, num);
			Vector2 max2 = max - new Vector2(num, num);
			float num2 = 2f * (max2.X - min2.X + max2.Y - min2.Y);
			float num3 = Styling.Phase(5200.0) * num2;
			float num4 = 5f * globalScale;
			for (int num5 = 25; num5 >= 0; num5--)
			{
				float num6 = 1f - (float)num5 / 26f;
				Vector2 center = PerimeterPoint(min2, max2, num3 - (float)num5 * num4, num2);
				Vector4 c = Vector4.Lerp(Styling.AccentCoffee, Styling.AccentPatreonSoft, num6);
				dl.AddCircleFilled(center, (1f + 1.6f * num6) * globalScale, Paint.Col(Styling.WithAlpha(c, 0.85f * num6 * num6)));
			}
			Vector2 center2 = PerimeterPoint(min2, max2, num3, num2);
			dl.AddCircleFilled(center2, 7f * globalScale, Paint.Col(Styling.WithAlpha(Styling.AccentPatreon, 0.18f)));
		}
	}

	private static Vector2 PerimeterPoint(Vector2 min, Vector2 max, float distance, float perimeter)
	{
		float num = max.X - min.X;
		float num2 = max.Y - min.Y;
		distance %= perimeter;
		if (distance < 0f)
		{
			distance += perimeter;
		}
		if (distance < num)
		{
			return new Vector2(min.X + distance, min.Y);
		}
		distance -= num;
		if (distance < num2)
		{
			return new Vector2(max.X, min.Y + distance);
		}
		distance -= num2;
		if (distance < num)
		{
			return new Vector2(max.X - distance, max.Y);
		}
		return new Vector2(min.X, max.Y - (distance - num));
	}

	private static void DrawSupportButton(in SupportButtonStyle style, Vector2 slot, Vector2 size, ref long burstTick)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		ImGui.SetCursorScreenPos(slot);
		Hit.Result result = Hit.Area(style.Id, size);
		float num = Motion.Hover(Motion.Key(style.Id), result.Hovered);
		float num2 = Motion.Approach(Motion.Key(style.Id, 1), result.Held ? 1f : 0f, 30f);
		if (result.Hovered)
		{
			Tooltip.Show(Loc.T(style.Hint));
			if (ImGui.IsMouseClicked(ImGuiMouseButton.Right))
			{
				ImGui.SetClipboardText(style.Url);
			}
		}
		if (result.Clicked)
		{
			OpenUrl(style.Url);
			burstTick = Environment.TickCount64;
		}
		float num3 = (3f * num - 2f * num2) * globalScale;
		Vector2 vector = slot - new Vector2(num3, num3);
		Vector2 vector2 = slot + size + new Vector2(num3, num3);
		float num4 = (vector2.Y - vector.Y) * 0.5f;
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		float num5 = 0.55f + 0.45f * Styling.Pulse(2600.0);
		for (int num6 = 4; num6 >= 1; num6--)
		{
			float num7 = (float)num6 * 3f * globalScale;
			float a = 0.05f * (float)num6 * num5 * (1f + 1.2f * num);
			windowDrawList.AddRectFilled(vector - new Vector2(num7, num7), vector2 + new Vector2(num7, num7), Paint.Col(Styling.WithAlpha(style.Left, a)), num4 + num7);
		}
		Vector4 left = Styling.Darken(Styling.Lighten(style.Left, 0.14f * num), 0.12f * num2);
		Vector4 right = Styling.Darken(Styling.Lighten(style.Right, 0.14f * num), 0.12f * num2);
		Paint.GradientH(windowDrawList, vector, vector2, left, right, num4);
		Paint.TopLight(windowDrawList, vector, vector2, num4, 0.3f);
		Sheen(windowDrawList, vector, vector2 - vector, num);
		Paint.Stroke(windowDrawList, vector, vector2, new Vector4(1f, 1f, 1f, 0.18f + 0.3f * num), num4, 1.2f * globalScale);
		DrawButtonContent(in style, vector, vector2, num);
		DrawBurst(in style, (vector + vector2) * 0.5f, burstTick);
	}

	private static void DrawButtonContent(in SupportButtonStyle style, Vector2 min, Vector2 max, float hover)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		string text = Loc.T(style.Label);
		using (Fonts.PushHeadline())
		{
			Vector2 vector = TextDraw.Measure(text);
			Vector2 vector2 = TextDraw.IconSize(style.Icon);
			Vector2 vector3 = TextDraw.IconSize(FontAwesomeIcon.ArrowRight);
			float num = 10f * globalScale;
			float num2 = vector2.X + num + vector.X + num + vector3.X;
			float num3 = (min.X + max.X - num2) * 0.5f;
			float num4 = (min.Y + max.Y) * 0.5f;
			float num5 = (Motion.Reduced ? 0f : Heartbeat(1400.0));
			TextDraw.IconCentered(style.Icon, new Vector2(num3 + vector2.X * 0.5f, num4), style.Ink, 1f + 0.12f * num5);
			num3 += vector2.X + num;
			TextDraw.At(text, new Vector2(num3, num4 - vector.Y * 0.5f), style.Ink);
			num3 += vector.X + num;
			TextDraw.Icon(FontAwesomeIcon.ArrowRight, new Vector2(num3 + 5f * globalScale * hover, num4 - vector3.Y * 0.5f), Styling.WithAlpha(style.Ink, 0.55f + 0.45f * hover));
		}
	}

	private static void Sheen(ImDrawListPtr dl, Vector2 origin, Vector2 size, float hover)
	{
		double periodMs = ((hover > 0.5f) ? 1400.0 : 3200.0);
		float num = ((hover > 0.5f) ? 0.8f : 0.35f);
		float num2 = Styling.Phase(periodMs);
		if (!Motion.Reduced && !(num2 > num))
		{
			float globalScale = ImGuiHelpers.GlobalScale;
			float num3 = num2 / num;
			float num4 = size.Y * 0.6f;
			float num5 = 18f * globalScale;
			float num6 = origin.X - num5 - num4 + num3 * (size.X + num4 + num5 * 2f);
			dl.PushClipRect(origin, origin + size, intersectWithCurrentClipRect: true);
			for (int i = -18; i <= 18; i++)
			{
				float w = 0.18f * (1f - MathF.Abs(i) / 18f);
				float num7 = num6 + (float)i * num5 / 18f;
				dl.AddLine(new Vector2(num7 + num4, origin.Y), new Vector2(num7, origin.Y + size.Y), Paint.Col(new Vector4(1f, 1f, 1f, w)), 1.4f * globalScale);
			}
			dl.PopClipRect();
		}
	}

	private static void DrawBurst(in SupportButtonStyle style, Vector2 center, long burstTick)
	{
		long num = Environment.TickCount64 - burstTick;
		if (!Motion.Reduced && !((float)num >= 950f))
		{
			float globalScale = ImGuiHelpers.GlobalScale;
			float num2 = (float)num / 950f;
			float num3 = Motion.EaseOutCubic(num2);
			for (int i = 0; i < 14; i++)
			{
				float x = (float)i * (float)Math.PI * 2f / 14f + (float)i * 0.35f;
				float num4 = 90f * globalScale * num3 * (0.7f + 0.3f * ((float)i * 0.618034f % 1f));
				Vector2 center2 = center + new Vector2(MathF.Cos(x) * 1.6f, MathF.Sin(x)) * num4;
				Vector4 c = ((i % 2 == 0) ? style.Burst : Styling.Lighten(style.Right, 0.3f));
				TextDraw.IconCentered(style.BurstIcon, center2, Styling.WithAlpha(c, 1f - num2), 0.6f + 0.5f * (1f - num2));
			}
		}
	}

	private static float Heartbeat(double periodMs)
	{
		float phase = Styling.Phase(periodMs);
		return MathF.Max(Bump(phase, 0.06f, 0.06f), Bump(phase, 0.2f, 0.06f) * 0.6f);
	}

	private static float Bump(float phase, float center, float width)
	{
		float num = (phase - center) / width;
		if (num < -1f || num > 1f)
		{
			return 0f;
		}
		return 0.5f * (1f + MathF.Cos(num * (float)Math.PI));
	}
}
