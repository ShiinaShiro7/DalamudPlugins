using System;
using System.Numerics;
using ShiroAutoTreasureMaps.Windows.Pages;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

namespace ShiroAutoTreasureMaps.Windows.Shell;

public sealed class AppWindow : Window, IDisposable
{
	public enum Page
	{
		Treasure,
		Settings,
		History,
		Plugins,
		Log,
		Changelog,
		About
	}

	private const float PageRevealMs = 260f;

	private const float PageSlide = 12f;

	private const float CollapseMs = 280f;

	private const float GripSize = 12f;

	private const float GripInset = 4f;

	private const float HeaderHeight = 52f;

	private const float MinimizedWidth = 164f;

	private const float MinimumBodyHeight = 260f;

	private const ImGuiWindowFlags BaseFlags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoCollapse;

	private static readonly Vector2 DefaultSize = new Vector2(1040f, 780f);

	private static readonly Vector2 Unbounded = new Vector2(float.MaxValue, float.MaxValue);

	private static readonly WindowSizeConstraints CompactConstraints = new WindowSizeConstraints
	{
		MinimumSize = new Vector2(136f, HeaderHeight),
		MaximumSize = Unbounded
	};

	private static readonly WindowSizeConstraints ExpandedConstraints = new WindowSizeConstraints
	{
		MinimumSize = new Vector2(136f, 390f),
		MaximumSize = Unbounded
	};

	private readonly Plugin plugin;

	private readonly TreasurePage treasurePage = new TreasurePage();

	private readonly SettingsPage settingsPage = new SettingsPage();

	private readonly HistoryPage historyPage = new HistoryPage();

	private readonly PluginsPage pluginsPage = new PluginsPage();

	private readonly LogPage logPage = new LogPage();

	private readonly ChangelogPage changelogPage = new ChangelogPage();

	private readonly AboutPage aboutPage = new AboutPage();

	private Page page;

	private long pageShownTick = Environment.TickCount64;

	private bool resetScroll;

	private bool compact;

	private float collapse;

	private float collapseFrom;

	private long collapseTick;

	private bool sizeDriven;

	private Vector2 expandedSize = DefaultSize;

	private Vector2 posStashPx;

	private Vector2 sizeStashPx;

	private bool minAnchored;

	private float minAnchorRightPx;

	private IDisposable? chrome;

	private IDisposable? bodyFont;

	public Page Current => page;

	public bool Compact => compact;

	public AppWindow(Plugin plugin)
		: base("SATM###ShiroAutoTreasureMapsMain", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoCollapse)
	{
		this.plugin = plugin;
		Size = DefaultSize;
		SizeCondition = ImGuiCond.FirstUseEver;
		SizeConstraints = ExpandedConstraints;
		AllowPinning = false;
		AllowClickthrough = false;
	}

	public void Dispose()
	{
		ItemTooltip.Hide();
	}

	public void Show(Page target)
	{
		if (page != target)
		{
			page = target;
			pageShownTick = Environment.TickCount64;
			resetScroll = true;
		}
		if (compact)
		{
			ToggleCompact();
		}
		IsOpen = true;
	}

	public void TogglePage(Page target)
	{
		if (IsOpen && page == target && !compact)
		{
			IsOpen = false;
		}
		else
		{
			Show(target);
		}
	}

	public void ToggleCompact()
	{
		compact = !compact;
		collapseFrom = collapse;
		collapseTick = Environment.TickCount64;
	}

	public override void OnOpen()
	{
		pageShownTick = Environment.TickCount64;
	}

	public override void OnClose()
	{
		ItemTooltip.Hide();
	}

	public override void Update()
	{
		ItemTooltip.Update();
	}

	public override void PreDraw()
	{
		bodyFont = Fonts.PushBody();
		chrome = Styling.PushChrome(Vector2.Zero);
		AdvanceCollapse();
		float globalScale = ImGuiHelpers.GlobalScale;
		Position = null;
		bool flag = sizeDriven;
		sizeDriven = compact || collapse > 0f;
		Flags = (sizeDriven ? (ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoScrollWithMouse) : (ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoCollapse));
		SizeConstraints = (sizeDriven ? CompactConstraints : ExpandedConstraints);
		if (!plugin.Configuration.DragWindowFromAnywhere)
		{
			Flags |= ImGuiWindowFlags.NoMove;
		}
		if (sizeDriven)
		{
			bool minimize = plugin.Configuration.MinimizeInsteadOfCollapse;
			float targetW = (minimize ? MinimizedWidth : expandedSize.X);
			float w = expandedSize.X + (targetW - expandedSize.X) * collapse;
			float h = expandedSize.Y + (HeaderHeight - expandedSize.Y) * collapse;
			float wPx = MathF.Round(w * globalScale);
			Size = new Vector2(wPx / globalScale, h);
			SizeCondition = ImGuiCond.Always;
			bool animating = collapse is > 0.0001f and < 0.9999f;
			if (minimize && animating)
			{
				if (!minAnchored)
				{
					minAnchored = true;
					minAnchorRightPx = posStashPx.X + sizeStashPx.X;
				}
				Position = new Vector2(MathF.Round(minAnchorRightPx - wPx), posStashPx.Y);
				PositionCondition = ImGuiCond.Always;
			}
			else if (minimize && collapse >= 0.9999f && minAnchored)
			{
				Position = new Vector2(MathF.Round(minAnchorRightPx - wPx), posStashPx.Y);
				PositionCondition = ImGuiCond.Always;
				minAnchored = false;
			}
			else
			{
				minAnchored = false;
			}
		}
		else if (flag)
		{
			Size = expandedSize;
			SizeCondition = ImGuiCond.Always;
		}
		else
		{
			SizeCondition = ImGuiCond.FirstUseEver;
		}
	}

	private void AdvanceCollapse()
	{
		float num = (compact ? 1f : 0f);
		if (Motion.Reduced)
		{
			collapse = num;
			return;
		}
		float num2 = MathF.Abs(num - collapseFrom);
		if (num2 <= 0.0001f)
		{
			collapse = num;
			return;
		}
		float t = Math.Clamp((float)(Environment.TickCount64 - collapseTick) / (280f * num2), 0f, 1f);
		collapse = collapseFrom + (num - collapseFrom) * Motion.EaseInOutCubic(t);
	}

	public override void PostDraw()
	{
		chrome?.Dispose();
		chrome = null;
		bodyFont?.Dispose();
		bodyFont = null;
	}

	public override void Draw()
	{
		if (Themes.UsesGlass)
		{
			plugin.GlassworkHost.DrawWindowBackground(14f, Themes.GlassAmount, Themes.IsLight);
		}
		posStashPx = ImGui.GetWindowPos();
		sizeStashPx = ImGui.GetWindowSize();
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = HeaderHeight * globalScale;
		Vector2 windowSize = ImGui.GetWindowSize();
		if (HeaderBar.HandleDrag(ImGui.GetWindowPos(), windowSize.X, num))
		{
			ToggleCompact();
		}
		Vector2 windowPos = ImGui.GetWindowPos();
		float windowRounding = 14f * globalScale;
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		if (collapse >= 0.999f)
		{
			HeaderBar.Draw(this, plugin, windowPos, windowSize.X, num, windowRounding, compact: true);
			return;
		}
		if (!sizeDriven)
		{
			expandedSize = windowSize / globalScale;
		}
		Ambient.Draw(windowDrawList, windowPos, windowPos + windowSize);
		HeaderBar.Draw(this, plugin, windowPos, windowSize.X, num, windowRounding, compact: false);
		using (ImRaii.PushStyle(ImGuiStyleVar.Alpha, MathF.Max(0.001f, 1f - collapse)))
		{
			DrawBody(windowPos, windowSize, num, windowRounding);
			if (!sizeDriven)
			{
				DrawResizeGrip(windowDrawList, windowPos + windowSize);
			}
		}
	}

	private static void DrawResizeGrip(ImDrawListPtr dl, Vector2 corner)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = 12f * globalScale;
		float num2 = 4f * globalScale;
		Vector2 vector = corner - new Vector2(num2, num2);
		bool flag = ImGui.IsMouseHoveringRect(corner - new Vector2(num + num2, num + num2), corner);
		uint col = Paint.Col(Styling.WithAlpha(Styling.TextStrong, flag ? 0.38f : 0.14f));
		for (int i = 1; i <= 3; i++)
		{
			float num3 = (float)i * num / 3f;
			dl.AddLine(vector - new Vector2(num3, 0f), vector - new Vector2(0f, num3), col, 1.4f * globalScale);
		}
	}

	private void DrawBody(Vector2 windowPos, Vector2 windowSize, float headerHeight, float windowRounding)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		bool running = plugin.Controller.Running;
		float num;
		if (this.page != Page.Treasure)
		{
			num = (running ? (62f * globalScale) : 0f);
		}
		else
		{
			num = 78f * globalScale;
		}
		float num2 = 64f * globalScale;
		float num3 = windowPos.Y + headerHeight;
		float num4 = windowSize.Y - headerHeight - num;
		if (num4 < 1f)
		{
			return;
		}
		ImGui.SetCursorScreenPos(new Vector2(windowPos.X, num3));
		ImRaii.ChildDisposable childDisposable = ImRaii.Child("##atm_rail", new Vector2(num2, num4), border: false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
		try
		{
			if (childDisposable.Success)
			{
				Page? page = NavRail.Draw(this.page, plugin);
				if (page.HasValue)
				{
					Page valueOrDefault = page.GetValueOrDefault();
					Show(valueOrDefault);
				}
			}
		}
		finally
		{
			childDisposable.Dispose();
		}
		Paint.Hairline(windowDrawList, new Vector2(windowPos.X + num2, num3 + 10f * globalScale), new Vector2(windowPos.X + num2, num3 + num4 - 10f * globalScale));
		ImGui.SetCursorScreenPos(new Vector2(windowPos.X + num2, num3));
		float num5 = 26f * globalScale;
		float num6 = 6f * globalScale;
		using (ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, new Vector2(num5, num5 * 0.8f)))
		{
			using ImRaii.ChildDisposable childDisposable2 = ImRaii.Child("##atm_page", new Vector2(windowSize.X - num2 - num6, num4), border: false, ImGuiWindowFlags.AlwaysUseWindowPadding);
			if ((bool)childDisposable2)
			{
				DrawPage();
			}
		}
		if (!(num <= 0f))
		{
			ImGui.SetCursorScreenPos(new Vector2(windowPos.X, windowPos.Y + windowSize.Y - num));
			Vector2 size = new Vector2(windowSize.X, num);
			if (this.page == Page.Treasure)
			{
				ActionDock.Draw(plugin, size, windowRounding);
			}
			else if (MiniPlayer.Draw(plugin, size, windowRounding))
			{
				Show(Page.Treasure);
			}
		}
	}

	private void DrawPage()
	{
		if (resetScroll)
		{
			ImGui.SetScrollY(0f);
			resetScroll = false;
		}
		using (Motion.PushReveal(Motion.Reveal(pageShownTick, 260f), 12f))
		{
			switch (page)
			{
			case Page.Treasure:
				treasurePage.Draw(plugin, this);
				break;
			case Page.Settings:
				settingsPage.Draw(plugin);
				break;
			case Page.History:
				historyPage.Draw(plugin);
				break;
			case Page.Plugins:
				pluginsPage.Draw();
				break;
			case Page.Log:
				logPage.Draw();
				break;
			case Page.Changelog:
				changelogPage.Draw(plugin.Configuration, pageShownTick);
				break;
			case Page.About:
				aboutPage.Draw(pageShownTick);
				break;
			}
		}
	}
}
