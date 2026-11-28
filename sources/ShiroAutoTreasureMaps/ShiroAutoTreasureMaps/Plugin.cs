using System;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core;
using ShiroAutoTreasureMaps.Core.Cleanup;
using ShiroAutoTreasureMaps.Core.Debug;
using ShiroAutoTreasureMaps.Core.Dungeon;
using ShiroAutoTreasureMaps.Core.Game.Watchers;
using ShiroAutoTreasureMaps.Core.Gather;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Market;
using ShiroAutoTreasureMaps.Core.Stats;
using ShiroAutoTreasureMaps.Core.Supply;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Core.Treasure;
using ShiroAutoTreasureMaps.Core.Work;
using ShiroAutoTreasureMaps.Windows;
using ShiroAutoTreasureMaps.Windows.Shell;
using Dalamud.Bindings.ImGui;
using Dalamud.Game;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using ECommons;
using ECommons.DalamudServices;
using Glasswork.Dalamud;
using clib;

namespace ShiroAutoTreasureMaps;

public sealed class Plugin : IDalamudPlugin, IDisposable
{
	private const string GotoSubcommand = "goto";

	private const string SpotSubcommand = "spot";

	private const string DecipherSubcommand = "decipher";

	private const string DigSubcommand = "dig";

	private const string BuySubcommand = "buy";

	private const string GatherSubcommand = "gather";

	private const string DungeonSubcommand = "dungeon";

	private const string NavmeshIpcProviderMarker = "Navmesh.IPCProvider";

	private readonly DutyWatcher dutyWatcher;

	private readonly GmAlertWatcher gmAlertWatcher;

	private readonly PartyInviteWatcher partyInviteWatcher;

	private readonly TankbusterWatcher tankbusterWatcher;

	private readonly CleanupContextMenu cleanupContextMenu;

	private readonly AppWindow appWindow;

	private readonly CommandInfo primaryCommand;

	private readonly CommandInfo aliasCommand;

	[PluginService]
	internal static IDalamudPluginInterface PluginInterface { get; private set; }

	[PluginService]
	internal static ICommandManager CommandManager { get; private set; }

	internal static Plugin Instance { get; private set; }

	internal Configuration Configuration { get; }

	internal WindowSystem WindowSystem { get; } = new WindowSystem("ShiroAutoTreasureMaps");

	internal RunHistory History { get; }

	internal MapLog MapLog { get; }

	internal WorkLog WorkLog { get; }

	internal PartySpotWatcher WorkWatcher { get; }

	internal TreasureController Controller { get; }

	internal TreasureCatalog Catalog { get; }

	internal TreasureMessageWatcher Messages { get; }

	internal GlassworkHost GlassworkHost { get; }

	private static string PluginDirectory => PluginInterface.AssemblyLocation.DirectoryName ?? string.Empty;

	public Plugin()
	{
		Instance = this;
		ECommonsMain.Init(PluginInterface, this);
		CLibMain.Init(PluginInterface, this, CLibModule.Automation);
		TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
		Configuration = (PluginInterface.GetPluginConfig() as Configuration) ?? ShiroAutoTreasureMaps.Configuration.CreateFresh();
		if (Configuration.Migrate())
		{
			Configuration.Save();
		}
		History = new RunHistory();
		MapLog = new MapLog();
		WorkLog = new WorkLog();
		WorkWatcher = new PartySpotWatcher();
		WorkWatcher.Start();
		Catalog = TreasureCatalog.Build();
		Messages = new TreasureMessageWatcher(Catalog);
		Controller = new TreasureController();
		dutyWatcher = new DutyWatcher();
		gmAlertWatcher = new GmAlertWatcher();
		partyInviteWatcher = new PartyInviteWatcher();
		tankbusterWatcher = new TankbusterWatcher();
		cleanupContextMenu = new CleanupContextMenu();
		InitializeLocalization();
		GameGlyphs.Enabled = Configuration.DynamicGlyphs;
		Fonts.Initialize(PluginInterface.UiBuilder, PluginDirectory, () => appWindow?.IsOpen == true);
		GlassworkHost = new GlassworkHost(PluginInterface, Svc.Log);
		GlassworkHost.Glass.PointerLight = false;
		GlassworkHost.Inspector.Hotkey = ImGuiKey.None;
		Fonts.ShareWith(GlassworkHost.Fonts, PluginDirectory);
		GameGlyphs.Cover(Configuration.ExtraGlyphText);
		ApplyTheme();
		appWindow = new AppWindow(this);
		WindowSystem.AddWindow(appWindow);
		primaryCommand = new CommandInfo(OnCommand)
		{
			HelpMessage = CommandHelp()
		};
		aliasCommand = new CommandInfo(OnCommand)
		{
			HelpMessage = Loc.T(L.Plugin.CommandHelpAlias)
		};
		CommandManager.AddHandler("/atm", primaryCommand);
		CommandManager.AddHandler("/treasuremaps", aliasCommand);
		PluginInterface.UiBuilder.Draw += OnDraw;
		PluginInterface.UiBuilder.OpenConfigUi += ToggleConfigUi;
		PluginInterface.UiBuilder.OpenMainUi += ToggleMainUi;
		Svc.Framework.Update += OnFrameworkUpdate;
		VaultSpoiler.Install();
		Svc.ClientState.Login += OnLogin;
		Svc.ClientState.Logout += OnLogout;
		if (Svc.ClientState.IsLoggedIn)
		{
			OnLogin();
		}
	}

	public void Dispose()
	{
		Controller.Stop();
		GatherGearsetReturn.AskBeforeUnload();
		MarketHooks.DisposeShared();
		TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
		PluginInterface.UiBuilder.Draw -= OnDraw;
		PluginInterface.UiBuilder.OpenConfigUi -= ToggleConfigUi;
		PluginInterface.UiBuilder.OpenMainUi -= ToggleMainUi;
		Svc.Framework.Update -= OnFrameworkUpdate;
		VaultSpoiler.Dispose();
		Svc.ClientState.Login -= OnLogin;
		Svc.ClientState.Logout -= OnLogout;
		Configuration.SaveIfPending();
		WindowSystem.RemoveAllWindows();
		appWindow.Dispose();
		GlassworkHost.Dispose();
		Fonts.Dispose();
		CommandManager.RemoveHandler("/atm");
		CommandManager.RemoveHandler("/treasuremaps");
		DungeonRecorder.Instance.Dispose();
		dutyWatcher.Dispose();
		gmAlertWatcher.Dispose();
		partyInviteWatcher.Dispose();
		tankbusterWatcher.Dispose();
		cleanupContextMenu.Dispose();
		Messages.Dispose();
		WorkWatcher.Dispose();
		CLibMain.Dispose();
		ECommonsMain.Dispose();
	}

	public void ApplyTheme()
	{
		Themes.Apply(GlassworkHost, Configuration.Theme, Configuration.LightTheme);
	}

	public void OnLanguageChanged()
	{
		primaryCommand.HelpMessage = CommandHelp();
		aliasCommand.HelpMessage = Loc.T(L.Plugin.CommandHelpAlias);
	}

	public void ToggleMainUi()
	{
		appWindow.Toggle();
	}

	public void ToggleConfigUi()
	{
		appWindow.TogglePage(AppWindow.Page.Settings);
	}

	public void ToggleAboutUi()
	{
		appWindow.TogglePage(AppWindow.Page.About);
	}

	public void ToggleDependenciesUi()
	{
		appWindow.TogglePage(AppWindow.Page.Plugins);
	}

	public void ToggleHistoryUi()
	{
		appWindow.TogglePage(AppWindow.Page.History);
	}

	public void ToggleLogUi()
	{
		appWindow.TogglePage(AppWindow.Page.Log);
	}

	public void ToggleChangelogUi()
	{
		appWindow.TogglePage(AppWindow.Page.Changelog);
	}

	private void OnCommand(string command, string args)
	{
		string text = args.Trim();
		if (text.Equals("config", StringComparison.OrdinalIgnoreCase))
		{
			ToggleConfigUi();
		}
		else if (text.Equals("about", StringComparison.OrdinalIgnoreCase))
		{
			ToggleAboutUi();
		}
		else if (text.Equals("deps", StringComparison.OrdinalIgnoreCase) || text.Equals("dependencies", StringComparison.OrdinalIgnoreCase))
		{
			ToggleDependenciesUi();
		}
		else if (text.Equals("stats", StringComparison.OrdinalIgnoreCase) || text.Equals("history", StringComparison.OrdinalIgnoreCase))
		{
			ToggleHistoryUi();
		}
		else if (text.Equals("log", StringComparison.OrdinalIgnoreCase))
		{
			ToggleLogUi();
		}
		else if (text.Equals("changelog", StringComparison.OrdinalIgnoreCase))
		{
			ToggleChangelogUi();
		}
		else if (text.Equals("start", StringComparison.OrdinalIgnoreCase))
		{
			Controller.Start();
		}
		else if (text.Equals("work", StringComparison.OrdinalIgnoreCase))
		{
			Controller.StartWork();
		}
		else if (text.Equals("stop", StringComparison.OrdinalIgnoreCase))
		{
			StopFromCommand();
		}
		else if (text.Equals("stopafter", StringComparison.OrdinalIgnoreCase))
		{
			Controller.ToggleStopAfterMap();
		}
		else if (text.Equals("pause", StringComparison.OrdinalIgnoreCase) || text.Equals("resume", StringComparison.OrdinalIgnoreCase))
		{
			Controller.TogglePause();
		}
		else if (text.Equals("target", StringComparison.OrdinalIgnoreCase))
		{
			TargetDumper.Dump();
		}
		else if (text.Equals("spot", StringComparison.OrdinalIgnoreCase))
		{
			SpotActions.PrintHeld(Catalog);
		}
		else if (text.Equals("flag", StringComparison.OrdinalIgnoreCase))
		{
			SpotActions.Flag(Catalog);
		}
		else if (text.Equals("share", StringComparison.OrdinalIgnoreCase))
		{
			PartySpotShare.ShareHeld(Catalog);
		}
		else if (text.Equals("tiers", StringComparison.OrdinalIgnoreCase))
		{
			SpotActions.ListTiers(Catalog);
		}
		else if (text.Equals("dig", StringComparison.OrdinalIgnoreCase))
		{
			AutoMapRun.Start(this);
		}
		else if (CommandWords.StartsWith(text, "dungeon"))
		{
			DungeonCommand.Handle(CommandWords.After(text, "dungeon"), this);
		}
		else if (CommandWords.StartsWith(text, "gather"))
		{
			GatherMapTask.HandleCommand(CommandWords.After(text, "gather"), this);
		}
		else if (CommandWords.StartsWith(text, "decipher"))
		{
			AutoDecipher.HandleCommand(CommandWords.After(text, "decipher"), this);
		}
		else if (CommandWords.StartsWith(text, "buy"))
		{
			AutoBuyMap.HandleCommand(CommandWords.After(text, "buy"), this);
		}
		else if (CommandWords.StartsWith(text, "glyphs"))
		{
			AddGlyphs(CommandWords.After(text, "glyphs"));
		}
		else if (IsGotoCommand(text))
		{
			string text2 = text;
			int length = "goto".Length;
			HandleGoto(text2.Substring(length, text2.Length - length).Trim());
		}
		else
		{
			ToggleMainUi();
		}
	}

	private void AddGlyphs(string text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			Svc.Chat.Print("[ATM] /atm glyphs <字符>");
			return;
		}
		string known = Configuration.ExtraGlyphText ?? string.Empty;
		var added = new System.Text.StringBuilder();
		foreach (char c in text)
		{
			if (c < '\u0080' || char.IsSurrogate(c) || known.IndexOf(c) >= 0)
			{
				continue;
			}
			added.Append(c);
		}
		if (added.Length > 0)
		{
			Configuration.ExtraGlyphText = known + added.ToString();
			Configuration.Save();
		}
		GameGlyphs.Cover(text);
		Svc.Chat.Print("[ATM] " + Loc.T(L.Plugin.GlyphsAdded, added.Length));
	}

	private void StopFromCommand()
	{
		if (!Controller.Running)
		{
			Svc.Chat.Print("[ATM] " + Loc.T(L.Run.ChatNothingToStop));
			return;
		}
		Controller.Stop(travelBack: true);
		Svc.Chat.Print("[ATM] " + Loc.T(L.Run.ChatStopped));
	}

	private void OnDraw()
	{
		GameGlyphs.Enabled = Configuration.DynamicGlyphs;
		Themes.SyncTextScale(GlassworkHost);
		GlassworkHost.BeginFrame();
		WindowSystem.Draw();
		GlassworkHost.EndFrame();
		Configuration.FlushPendingSave();
	}

	private void OnFrameworkUpdate(IFramework framework)
	{
		Controller.Tick();
		MapAllowance.Tick(Configuration);
		GatherGearsetReturn.Tick();
		LootPrices.Tick();
		LootCleanup.Tick();
		VaultSpoiler.Tick();
	}

	private static string CommandHelp()
	{
		InlineArray5<string> buffer = default;
		buffer[0] = Loc.T(L.Plugin.CommandHelp);
		buffer[1] = Loc.T(L.Gather.CommandHelp);
		buffer[2] = Loc.T(L.Dungeon.CommandHelp);
		buffer[3] = Loc.T(L.Plugin.CommandHelpShare);
		buffer[4] = Loc.T(L.Plugin.CommandGlyphs);
		return string.Join("\n", (ReadOnlySpan<string?>)buffer);
	}

	private void HandleGoto(string arguments)
	{
		if (arguments.Equals("spot", StringComparison.OrdinalIgnoreCase))
		{
			SpotActions.GoTo(Catalog, Controller.Running);
		}
		else
		{
			AutoGoto.HandleCommand(arguments, Controller.Running);
		}
	}

	private static bool IsGotoCommand(string arguments)
	{
		if (arguments.StartsWith("goto", StringComparison.OrdinalIgnoreCase))
		{
			if (arguments.Length != "goto".Length)
			{
				return char.IsWhiteSpace(arguments["goto".Length]);
			}
			return true;
		}
		return false;
	}

	private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs eventArgs)
	{
		if (!eventArgs.Observed && eventArgs.Exception.ToString().Contains("Navmesh.IPCProvider", StringComparison.Ordinal))
		{
			eventArgs.SetObserved();
			RunLog.Debug("Observed a navmesh IPC task fault: " + eventArgs.Exception.GetBaseException().Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Plugin.cs");
		}
	}

	private void InitializeLocalization()
	{
		string localizationDirectory = Path.Combine(PluginDirectory, "Localization");
		if (string.IsNullOrEmpty(Configuration.Language))
		{
			Configuration.Language = DetectLanguage();
			Configuration.Save();
		}
		Loc.Initialize(Configuration.Language, localizationDirectory);
	}

	private static string DetectLanguage()
	{
		string uiLanguage = PluginInterface.UiLanguage;
		if (Languages.IsKnown(uiLanguage))
		{
			return Languages.Resolve(uiLanguage).Code;
		}
		switch (Svc.ClientState.ClientLanguage)
		{
		case ClientLanguage.German:
			return Languages.German.Code;
		case ClientLanguage.French:
			return Languages.French.Code;
		case ClientLanguage.Japanese:
			return Languages.Japanese.Code;
		default:
		{
			string twoLetterISOLanguageName = CultureInfo.InstalledUICulture.TwoLetterISOLanguageName;
			if (!Languages.IsKnown(twoLetterISOLanguageName))
			{
				return Languages.English.Code;
			}
			return Languages.Resolve(twoLetterISOLanguageName).Code;
		}
		}
	}

	private static void OnLogout(int type, int code)
	{
		LootCleanup.Clear();
	}

	private void OnLogin()
	{
		if (Configuration.AutoShowOnLogin)
		{
			appWindow.Show(AppWindow.Page.Treasure);
		}
	}
}
