namespace ShiroAutoTreasureMaps.Core.Localization;

internal static class L
{
	internal static class Cleanup
	{
		public static readonly LocString Cat = new LocString("cleanup.cat", "Loot cleanup");

		public static readonly LocString Group = new LocString("cleanup.group", "Auto-discard");

		public static readonly LocString Enable = new LocString("cleanup.enable", "Auto-discard loot");

		public static readonly LocString EnableHelp = new LocString("cleanup.enableHelp", "Every item a coffer or a treasure dungeon gives is noted. Between maps, before walking into a portal, and once a run finishes, the noted items that are not kept are discarded from your bags. Maps and anything on the whitelist are never discarded, rare loot is kept unless you pick it below, and notable items are kept unless you turn that off. The noted list belongs to the run and the character: it is forgotten when the run stops or ends and when you log out.");

		public static readonly LocString Safety = new LocString("cleanup.safety", "Only an item the bags held none of before the coffer opened can be discarded, unless it does not stack (each copy then has a slot of its own), and never more copies than the coffer or dungeon gave. A map or dungeon you paused the run in after its coffer opened is left alone, since what you did meanwhile would look like its loot.");

		public static readonly LocString Off = new LocString("cleanup.off", "Auto-discard is off. Nothing is noted or discarded.");

		public static readonly LocString MaxQuantity = new LocString("cleanup.maxQuantity", "Keep large stacks");

		public static readonly LocString HighQualityName = new LocString("cleanup.highQualityName", "{0} (HQ)");

		public static readonly LocString KeepNotable = new LocString("cleanup.keepNotable", "Keep notable items");

		public static readonly LocString KeepNotableHelp = new LocString("cleanup.keepNotableHelp", "Never discard an item of green rarity or above, a unique item, equipment, a furnishing, or an item with a use other than a meal or a medicine (minions, mounts, orchestrion rolls, cards, hairstyles and the like). This keeps the rare loot of the maps the list below does not cover. On by default.");

		public static readonly LocString MaxQuantityHelp = new LocString("cleanup.maxQuantityHelp", "An item looted in a larger quantity than this is kept instead of discarded, such as a big stack of whetstones from a treasure dungeon. 0 sets no limit.");

		public static readonly LocString MaxQuantityFormat = new LocString("cleanup.maxQuantityFormat", "over %d");

		public static readonly LocString Whitelist = new LocString("cleanup.whitelist", "Whitelist");

		public static readonly LocString AddItem = new LocString("cleanup.addItem", "Add an item");

		public static readonly LocString AddItemHelp = new LocString("cleanup.addItemHelp", "Search any item in the game by name or item ID. You can also right-click an item in your inventory or an item link in chat and choose \"Add to cleanup whitelist\".");

		public static readonly LocString SearchHint = new LocString("cleanup.searchHint", "Item name or ID");

		public static readonly LocString NoMatch = new LocString("cleanup.noMatch", "No item matches.");

		public static readonly LocPlural MoreMatches = new LocPlural("cleanup.moreMatches", "{0} more match; type more to narrow it down.", "{0} more matches; type more to narrow them down.");

		public static readonly LocString ResultLabel = new LocString("cleanup.resultLabel", "{0}  ({1})");

		public static readonly LocString KeptItems = new LocString("cleanup.keptItems", "Kept items");

		public static readonly LocString KeptItemsHelp = new LocString("cleanup.keptItemsHelp", "Never discarded.");

		public static readonly LocString NoKept = new LocString("cleanup.noKept", "The whitelist is empty, so all noted loot is discarded.");

		public static readonly LocString Rare = new LocString("cleanup.rare", "Rare loot");

		public static readonly LocString RareHelp = new LocString("cleanup.rareHelp", "Click an item to switch it: lit up is kept, dimmed is discarded. An item listed under more than one map or dungeon switches under all of them.");

		public static readonly LocString RareWarning = new LocString("cleanup.rareWarning", "Rare loot is kept by default. The lists below cover only the maps and dungeons shown; on any other map, Keep notable items is what keeps its minions, orchestrion rolls and furnishings, so leave it on unless you whitelist them. Some rare items do not stack, so each one takes a bag slot of its own, and keeping them all can fill up your bags.");

		public static readonly LocString RareKept = new LocString("cleanup.rareKept", "{0}/{1} kept");

		public static readonly LocString MenuAdd = new LocString("cleanup.menuAdd", "Add to cleanup whitelist");

		public static readonly LocString MenuRemove = new LocString("cleanup.menuRemove", "Remove from cleanup whitelist");

		public static readonly LocString ChatKept = new LocString("cleanup.chatKept", "{0} is on the cleanup whitelist and will not be discarded.");

		public static readonly LocString ChatUnkept = new LocString("cleanup.chatUnkept", "{0} was taken off the cleanup whitelist.");

		public static readonly LocPlural ChatDone = new LocPlural("cleanup.chatDone", "Discarded {0} slot of loot.", "Discarded {0} slots of loot.");

		public static readonly LocString ChatGaveUp = new LocString("cleanup.chatGaveUp", "Could not discard {0}; it was taken off the list.");

		public static readonly LocString ChatCapped = new LocString("cleanup.chatCapped", "Stopped after {0} discards; the rest waits for the next cleanup.");

		public static readonly LocString PendingTitle = new LocString("cleanup.pendingTitle", "Loot to discard");

		public static readonly LocPlural PendingKinds = new LocPlural("cleanup.pendingKinds", "{0} kind", "{0} kinds");

		public static readonly LocString DiscardNow = new LocString("cleanup.discardNow", "Discard now");

		public static readonly LocString Discarding = new LocString("cleanup.discarding", "Discarding…");

		public static readonly LocString Keep = new LocString("cleanup.keep", "Keep: add to the whitelist");

		public static readonly LocString ItemLine = new LocString("cleanup.itemLine", "{0} ×{1}");
	}

	internal static class Common
	{
		public static readonly LocString Close = new LocString("common.close", "Close");

		public static readonly LocString Cancel = new LocString("common.cancel", "Cancel");

		public static readonly LocString Clear = new LocString("common.clear", "Clear");

		public static readonly LocString Pause = new LocString("common.pause", "Pause");

		public static readonly LocString Resume = new LocString("common.resume", "Resume");

		public static readonly LocString StopRun = new LocString("common.stopRun", "Stop the run");

		public static readonly LocString Working = new LocString("common.working", "Working…");
	}

	internal static class Shell
	{
		public static readonly LocString NavTreasure = new LocString("shell.nav.treasure", "Treasure");

		public static readonly LocString NavSettings = new LocString("shell.nav.settings", "Settings");

		public static readonly LocString NavHistory = new LocString("shell.nav.history", "History");

		public static readonly LocString NavPlugins = new LocString("shell.nav.plugins", "Plugins");

		public static readonly LocString NavLog = new LocString("shell.nav.log", "Console");

		public static readonly LocString NavChangelog = new LocString("shell.nav.changelog", "Changelog");

		public static readonly LocString NavAbout = new LocString("shell.nav.about", "About");

		public static readonly LocString StatusRunning = new LocString("shell.status.running", "Running");

		public static readonly LocString StatusPaused = new LocString("shell.status.paused", "Paused");

		public static readonly LocString StatusSetupNeeded = new LocString("shell.status.setupNeeded", "Setup needed");

		public static readonly LocString StatusIdle = new LocString("shell.status.idle", "Idle");

		public static readonly LocString Minimize = new LocString("shell.minimize", "Minimize to the title strip");

		public static readonly LocString Restore = new LocString("shell.restore", "Restore the window");

		public static readonly LocString ResumeBlocked = new LocString("shell.resumeBlocked", "Resumes automatically once you leave the duty");

		public static readonly LocString GreetingMorning = new LocString("shell.greeting.morning", "Good morning");

		public static readonly LocString GreetingAfternoon = new LocString("shell.greeting.afternoon", "Good afternoon");

		public static readonly LocString GreetingEvening = new LocString("shell.greeting.evening", "Good evening");

		public static readonly LocString GreetingNight = new LocString("shell.greeting.night", "Late night");
	}

	internal static class Treasure
	{
		public static readonly LocString TitleSetupNeeded = new LocString("treasure.title.setupNeeded", "Setup needed");

		public static readonly LocString DetailSetupNeeded = new LocString("treasure.detail.setupNeeded", "Install the required plugins before your first run.");

		public static readonly LocString TitleBlocked = new LocString("treasure.title.blocked", "Not ready");

		public static readonly LocPlural DetailReady = new LocPlural("treasure.detail.ready", "{0} map ready to run", "{0} maps ready to run");

		public static readonly LocString TitleRunning = new LocString("treasure.title.running", "Hunting treasure");

		public static readonly LocString TitlePaused = new LocString("treasure.title.paused", "Paused");

		public static readonly LocString DetailPausedInContent = new LocString("treasure.detail.pausedInContent", "Resumes once you leave the duty");

		public static readonly LocString DetailPausedManual = new LocString("treasure.detail.pausedManual", "Resume whenever you're ready");

		public static readonly LocString OpenPlugins = new LocString("treasure.openPlugins", "Open plugins");

		public static readonly LocString NoRunsYet = new LocString("treasure.noRunsYet", "No runs yet");

		public static readonly LocString StatsAppearHere = new LocString("treasure.statsAppearHere", "your stats will appear here");

		public static readonly LocString LastRun = new LocString("treasure.lastRun", "Last run  ·  {0} maps");

		public static readonly LocString SentenceEnd = new LocString("treasure.sentence.end", ".");

		public static readonly LocString CurrentMap = new LocString("treasure.currentMap", "Current map");

		public static readonly LocString CurrentMapEmpty = new LocString("treasure.currentMapEmpty", "No deciphered map yet. Decipher a timeworn map from your inventory and its dig spot shows up here.");

		public static readonly LocString WhenDone = new LocString("treasure.whenDone", "When the run ends");

		public static readonly LocString WhenDoneHelp = new LocString("treasure.whenDoneHelp", "What to do once a run ends on its own. A manual Stop or a fault never triggers it.");

		public static readonly LocString AfterStayName = new LocString("treasure.after.stay.name", "Stay where you are");

		public static readonly LocString AfterStayDetail = new LocString("treasure.after.stay.detail", "Just stop. You're left standing wherever the last coffer was opened.");

		public static readonly LocString AfterInnName = new LocString("treasure.after.inn.name", "Return to the inn");

		public static readonly LocString AfterInnDetail = new LocString("treasure.after.inn.detail", "Travel to your Grand Company city and enter the inn room.");

		public static readonly LocString AfterLogoutName = new LocString("treasure.after.logout.name", "Log out to title");

		public static readonly LocString AfterLogoutDetail = new LocString("treasure.after.logout.detail", "Log out to the title screen.");

		public static readonly LocString AfterCloseName = new LocString("treasure.after.close.name", "Close the game");

		public static readonly LocString AfterCloseDetail = new LocString("treasure.after.close.detail", "Close FFXIV entirely (via XIVLauncher's /xlkill).");

		public static readonly LocString ExpansionArr = new LocString("treasure.expansion.arr", "A Realm Reborn");

		public static readonly LocString ExpansionHw = new LocString("treasure.expansion.hw", "Heavensward");

		public static readonly LocString ExpansionSb = new LocString("treasure.expansion.sb", "Stormblood");

		public static readonly LocString ExpansionShb = new LocString("treasure.expansion.shb", "Shadowbringers");

		public static readonly LocString ExpansionEw = new LocString("treasure.expansion.ew", "Endwalker");

		public static readonly LocString ExpansionDt = new LocString("treasure.expansion.dt", "Dawntrail");

		public static readonly LocString Start = new LocString("treasure.start", "START");

		public static readonly LocString Stop = new LocString("treasure.stop", "STOP");

		public static readonly LocString PauseCaps = new LocString("treasure.pause", "PAUSE");

		public static readonly LocString ResumeCaps = new LocString("treasure.resume", "RESUME");

		public static readonly LocString InContent = new LocString("treasure.inContent", "in content");

		public static readonly LocString ReasonInstall = new LocString("treasure.reason.install", "install the required plugins");

		public static readonly LocString ReasonNoMaps = new LocString("treasure.reason.noMaps", "no maps to run");

		public static readonly LocString ReasonHeldMap = new LocString("treasure.reason.heldMap", "the held map cannot be run");

		public static readonly LocString ReasonNotReady = new LocString("treasure.reason.notReady", "not ready yet");

		public static readonly LocPlural StartMaps = new LocPlural("treasure.startMaps", "{0} map to run", "{0} maps to run");

		public static readonly LocString StateRunning = new LocString("treasure.state.running", "running");

		public static readonly LocString StatePaused = new LocString("treasure.state.paused", "paused");

		public static readonly LocString StopSub = new LocString("treasure.stopSub", "{0} · {1}");

		public static readonly LocString StopAfterMap = new LocString("treasure.stopAfterMap", "AFTER MAP");

		public static readonly LocString StopAfterMapSub = new LocString("treasure.stopAfterMapSub", "stop after this one");

		public static readonly LocString StopAfterMapArmedSub = new LocString("treasure.stopAfterMapArmedSub", "set · click to undo");

		public static readonly LocString StopAfterMapTooltip = new LocString("treasure.stopAfterMapTooltip", "Stop once this map is done");

		public static readonly LocString StopAfterMapArmedTooltip = new LocString("treasure.stopAfterMapArmedTooltip", "Stops once this map is done. Click to keep going.");
	}

	internal static class Run
	{
		public static readonly LocString PhasePreparing = new LocString("run.phase.preparing", "Getting ready");

		public static readonly LocString PhaseDeciphering = new LocString("run.phase.deciphering", "Deciphering");

		public static readonly LocString PhaseBuying = new LocString("run.phase.buying", "Buying a map");

		public static readonly LocString PhaseTravelling = new LocString("run.phase.travelling", "Travelling");

		public static readonly LocString PhaseFighting = new LocString("run.phase.fighting", "Fighting");

		public static readonly LocString PhaseFinishing = new LocString("run.phase.finishing", "Finishing up");

		public static readonly LocString PhaseStandingBy = new LocString("run.phase.standingBy", "Standing by");

		public static readonly LocString PhaseReady = new LocString("run.phase.ready", "Ready");

		public static readonly LocString PhasePaused = new LocString("run.phase.paused", "Paused");

		public static readonly LocString PhasePausedInContent = new LocString("run.phase.pausedInContent", "Paused (in content)");

		public static readonly LocString StopAfterMapChip = new LocString("run.stopAfterMapChip", "Last map");

		public static readonly LocString SomewhereElse = new LocString("run.somewhereElse", "Somewhere else");

		public static readonly LocPlural MapsDone = new LocPlural("run.mapsDone", "{0} map done", "{0} maps done");

		public static readonly LocString MapsOfLimit = new LocString("run.mapsOfLimit", "{0} of {1} maps done");

		public static readonly LocString TileElapsed = new LocString("run.tile.elapsed", "Elapsed");

		public static readonly LocString TileLooted = new LocString("run.tile.looted", "Looted");

		public static readonly LocString TileGil = new LocString("run.tile.gil", "Gil");

		public static readonly LocString TilePortals = new LocString("run.tile.portals", "Portals");

		public static readonly LocPlural Failed = new LocPlural("run.failed", "{0} failed", "{0} failed");

		public static readonly LocString MinutesLeft = new LocString("run.minutesLeft", "{0} min left");

		public static readonly LocString TooltipMapsRun = new LocString("run.tooltip.mapsRun", "Maps run: {0}");

		public static readonly LocString TooltipCount = new LocString("run.tooltip.count", "{0}: {1}");

		public static readonly LocString TooltipNotable = new LocString("run.tooltip.notable", "Notable items:");

		public static readonly LocString TooltipItem = new LocString("run.tooltip.item", "{0} ×{1}");

		public static readonly LocString SettingsGroup = new LocString("run.settings.group", "Run");

		public static readonly LocString MapLimit = new LocString("run.settings.mapLimit", "Stop after maps");

		public static readonly LocString MapLimitHelp = new LocString("run.settings.mapLimitHelp", "End the run once this many maps have been run, whatever came of them. At 0 it goes on until no enabled map is left.");

		public static readonly LocString MinuteLimit = new LocString("run.settings.minuteLimit", "Stop after minutes");

		public static readonly LocString MinuteLimitHelp = new LocString("run.settings.minuteLimitHelp", "End the run once it has gone this long, pauses not counted. A map under way is finished first. At 0 there is no time limit.");

		public static readonly LocString FailureLimit = new LocString("run.settings.failureLimit", "Stop after failed maps in a row");

		public static readonly LocString FailureLimitHelp = new LocString("run.settings.failureLimitHelp", "End the run once this many maps in a row end with nothing dug up, the spot out of reach or an error, so it never loops on a bad spot.");

		public static readonly LocString NoLimit = new LocString("run.settings.noLimit", "No limit");

		public static readonly LocString AlsoStops = new LocString("run.settings.alsoStops", "A run also stops once no enabled map is left, when a map is refused (a portal map, an undersea spot, a duty, or a party member who stays out of the area for a minute) and after a second knockout.");

		public static readonly LocPlural ChatStarted = new LocPlural("run.chat.started", "Run started with {0} map to go.", "Run started with {0} maps to go.");

		public static readonly LocString ChatCannotStart = new LocString("run.chat.cannotStart", "Cannot start the run. {0}");

		public static readonly LocString ChatStopped = new LocString("run.chat.stopped", "Stopped.");

		public static readonly LocString ChatNothingToStop = new LocString("run.chat.nothingToStop", "Nothing to stop.");

		public static readonly LocPlural ChatStopAfterMapOn = new LocPlural("run.chat.stopAfterMapOn", "The run stops once this map is done, its treasure dungeon included ({0} map run so far).", "The run stops once this map is done, its treasure dungeon included ({0} maps run so far).");

		public static readonly LocString ChatStopAfterMapOff = new LocString("run.chat.stopAfterMapOff", "Taken back: the run goes on after this map.");

		public static readonly LocString ChatStopAfterMapSingle = new LocString("run.chat.stopAfterMapSingle", "This run is a single map or dungeon and stops after it anyway.");

		public static readonly LocString ChatPartyWait = new LocString("run.chat.partyWait", "A party member is not in the area, so the game will not allow the dig. Waiting up to {0} seconds for the party.");

		public static readonly LocString ChatOutOfMaps = new LocString("run.chat.outOfMaps", "Run over: no maps left to run.");

		public static readonly LocString ChatOutOfMapsReason = new LocString("run.chat.outOfMapsReason", "Run over: no maps left to run. {0}");

		public static readonly LocPlural ChatMapLimit = new LocPlural("run.chat.mapLimit", "Run over: {0} map run, the limit you set.", "Run over: {0} maps run, the limit you set.");

		public static readonly LocPlural ChatTimeLimit = new LocPlural("run.chat.timeLimit", "Run over: the {0} minute limit you set is up.", "Run over: the {0} minute limit you set is up.");

		public static readonly LocPlural ChatFailureStreak = new LocPlural("run.chat.failureStreak", "Run over: {0} map in a row failed, so the run stops before it loops on a bad spot.", "Run over: {0} maps in a row failed, so the run stops before it loops on a bad spot.");

		public static readonly LocPlural ChatStopAfterMapDone = new LocPlural("run.chat.stopAfterMapDone", "Run over: stopped after the map as you asked, {0} map run.", "Run over: stopped after the map as you asked, {0} maps run.");

		public static readonly LocString ChatKnockedOutTwice = new LocString("run.chat.knockedOutTwice", "Run over: knocked out twice in one run.");

		public static readonly LocString ChatRefused = new LocString("run.chat.refused", "Run over: the map was refused, for the reason above.");

		public static readonly LocString ChatSupplyFailed = new LocString("run.chat.supplyFailed", "Run over: the next map could not be readied.");

		public static readonly LocString ChatNavmeshInput = new LocString("run.chat.navmeshInput", "The pathfinder has \"Cancel current path on player movement input\" turned on, so any movement key you press stops the run's travel. Turn it off in the pathfinder's settings for smooth runs.");

		public static readonly LocString EndStopped = new LocString("run.end.stopped", "Stopped");

		public static readonly LocString EndOutOfMaps = new LocString("run.end.outOfMaps", "Out of maps");

		public static readonly LocString EndMapLimit = new LocString("run.end.mapLimit", "Map limit");

		public static readonly LocString EndTimeLimit = new LocString("run.end.timeLimit", "Time limit");

		public static readonly LocString EndFailureStreak = new LocString("run.end.failureStreak", "Failures in a row");

		public static readonly LocString EndKnockedOutTwice = new LocString("run.end.knockedOutTwice", "Knocked out twice");

		public static readonly LocString EndRefused = new LocString("run.end.refused", "Map refused");

		public static readonly LocString EndSupplyFailed = new LocString("run.end.supplyFailed", "No map readied");

		public static readonly LocString EndStillKnockedOut = new LocString("run.end.stillKnockedOut", "Could not get up");

		public static readonly LocString EndFaulted = new LocString("run.end.faulted", "Error");

		public static readonly LocString EndSingleMap = new LocString("run.end.singleMap", "One map");

		public static readonly LocString EndDungeon = new LocString("run.end.dungeon", "Treasure dungeon");

		public static readonly LocString EndDungeonHandedBack = new LocString("run.end.dungeonHandedBack", "Dungeon left to you");

		public static readonly LocString EndStopAfterMap = new LocString("run.end.stopAfterMap", "Stopped after the map");
	}

	internal static class History
	{
		public static readonly LocString Title = new LocString("history.title", "History");

		public static readonly LocString Empty = new LocString("history.empty", "Your finished runs will show up here.");

		public static readonly LocPlural Summary = new LocPlural("history.summary", "{0} recorded run  ·  {1} in total  ·  {2} maps/h average", "{0} recorded runs  ·  {1} in total  ·  {2} maps/h average");

		public static readonly LocString TileMaps = new LocString("history.tile.maps", "Maps");

		public static readonly LocString TileGil = new LocString("history.tile.gil", "Gil");

		public static readonly LocString TilePortals = new LocString("history.tile.portals", "Portals seen");

		public static readonly LocPlural TileRunsCount = new LocPlural("history.tile.runsCount", "{0} run", "{0} runs");

		public static readonly LocString TilePerMap = new LocString("history.tile.perMap", "{0} per map");

		public static readonly LocString TileCost = new LocString("history.tile.cost", "Cost");

		public static readonly LocString TileRevenue = new LocString("history.tile.revenue", "Revenue");

		public static readonly LocString TileNet = new LocString("history.tile.net", "Net {0}");

		public static readonly LocString Items = new LocString("history.items", "Items gained");

		public static readonly LocString TileTomestones = new LocString("history.tile.tomestones", "Tomestones");

		public static readonly LocString EndedBy = new LocString("history.endedBy", "Ended");

		public static readonly LocString NoRuns = new LocString("history.noRuns", "No runs recorded yet. Finish (or stop) a run and it'll show up here.");

		public static readonly LocString MapsPerRun = new LocString("history.mapsPerRun", "Maps per run");

		public static readonly LocString RecentRuns = new LocString("history.recentRuns", "Recent runs");

		public static readonly LocPlural ChartRange = new LocPlural("history.chartRange", "last run  ·  oldest to newest", "last {0} runs  ·  oldest to newest");

		public static readonly LocString ChartPeak = new LocString("history.chartPeak", "peak {0}");

		public static readonly LocString ChartTooltip = new LocString("history.chartTooltip", "{0}  ·  {1} maps  ·  {2}");

		public static readonly LocString RowDetail = new LocString("history.rowDetail", "{0}  ·  {1}");

		public static readonly LocString TooltipRate = new LocString("history.tooltip.rate", "Rate: {0} maps/h");

		public static readonly LocString JustNow = new LocString("history.time.justNow", "just now");

		public static readonly LocString MinutesAgo = new LocString("history.time.minutesAgo", "{0}m ago");

		public static readonly LocString HoursAgo = new LocString("history.time.hoursAgo", "{0}h ago");

		public static readonly LocString DaysAgo = new LocString("history.time.daysAgo", "{0}d ago");

		public static readonly LocString ClearHistory = new LocString("history.clear", "Clear history");

		public static readonly LocString ClearQuestion = new LocString("history.clearQuestion", "Delete all recorded runs and the map log?");

		public static readonly LocString ClearYes = new LocString("history.clearYes", "Yes, clear");

		public static readonly LocString MapLogTab = new LocString("history.mapLogTab", "Map log");

		public static readonly LocString NoMapLog = new LocString("history.noMapLog", "No maps logged yet. Every map a run finishes is added here.");

		public static readonly LocString LogNumber = new LocString("history.log.number", "No.");

		public static readonly LocString LogMap = new LocString("history.log.map", "Map");

		public static readonly LocString LogPortal = new LocString("history.log.portal", "Portal");

		public static readonly LocString LogFloor = new LocString("history.log.floor", "Floor");

		public static readonly LocString LogDeaths = new LocString("history.log.deaths", "Deaths");

		public static readonly LocString LogDuration = new LocString("history.log.duration", "Time");

		public static readonly LocString LogLoot = new LocString("history.log.loot", "Rare loot");

		public static readonly LocString LogYes = new LocString("history.log.yes", "Yes");

		public static readonly LocString LogLootItem = new LocString("history.log.lootItem", "{0}×{1}");

		public static readonly LocString LogLootSeparator = new LocString("history.log.lootSeparator", ", ");
	}

	internal static class Plugins
	{
		public static readonly LocString Title = new LocString("plugins.title", "Plugins");

		public static readonly LocString AllInstalled = new LocString("plugins.allInstalled", "All required plugins are installed and loaded.");

		public static readonly LocPlural Missing = new LocPlural("plugins.missing", "{0} required plugin is missing.", "{0} required plugins are missing.");

		public static readonly LocString Required = new LocString("plugins.required", "Required");

		public static readonly LocString Optional = new LocString("plugins.optional", "Optional");

		public static readonly LocString Installed = new LocString("plugins.installed", "Installed");

		public static readonly LocString Install = new LocString("plugins.install", "Install");

		public static readonly LocString Installing = new LocString("plugins.installing", "Installing…");

		public static readonly LocString RepoHint = new LocString("plugins.repoHint", "Repo: {0}\nLeft-click to open repo URL · right-click to copy");

		public static readonly LocString Footer = new LocString("plugins.footer", "Install adds the plugin's source repository to Dalamud and queues an install. If one-click install fails (URL drift, network), right-click a plugin name to copy its repo URL and add it manually via /xlsettings -> Experimental -> Custom Plugin Repositories.");

		public static readonly LocString PurposeVnavmesh = new LocString("plugins.purpose.vnavmesh", "Pathfinding, flying, and movement to each dig spot.");

		public static readonly LocString PurposeBossMod = new LocString("plugins.purpose.bossMod", "Auto-rotation, targeting, and dodging while fighting coffer guards.");

		public static readonly LocString PurposeLifestream = new LocString("plugins.purpose.lifestream", "World visits, to buy maps on the cheapest world of the data centre.");
	}

	internal static class Log
	{
		public static readonly LocString Title = new LocString("log.title", "Console");

		public static readonly LocPlural Entries = new LocPlural("log.entries", "{0} line in the buffer", "{0} lines in the buffer");

		public static readonly LocString Empty = new LocString("log.empty", "Nothing logged yet. Start a run and every step the plugin takes shows up here.");

		public static readonly LocString NoMatches = new LocString("log.noMatches", "No lines match the current filters.");

		public static readonly LocString Footer = new LocString("log.footer", "Every line also goes to the Dalamud log (/xllog) with the {0} prefix. When reporting a bug, press Copy log and paste the result into the issue.");

		public static readonly LocString SearchHint = new LocString("log.searchHint", "Search messages and sources");

		public static readonly LocString CopyAll = new LocString("log.copyAll", "Copy log");

		public static readonly LocPlural CopyFiltered = new LocPlural("log.copyFiltered", "Copy {0} line", "Copy {0} lines");

		public static readonly LocString CopyTooltip = new LocString("log.copyTooltip", "Copies the lines shown below with a header naming the plugin version, Dalamud version and zone, ready to paste into a bug report.");

		public static readonly LocString Copied = new LocString("log.copied", "Copied");

		public static readonly LocPlural CopiedLines = new LocPlural("log.copiedLines", "Copied {0} line to the clipboard", "Copied {0} lines to the clipboard");

		public static readonly LocString Clear = new LocString("log.clear", "Clear");

		public static readonly LocString ConfirmClear = new LocString("log.confirmClear", "Click again to clear");

		public static readonly LocString Close = new LocString("log.close", "Close");

		public static readonly LocString LevelVerbose = new LocString("log.level.verbose", "Verbose");

		public static readonly LocString LevelDebug = new LocString("log.level.debug", "Debug");

		public static readonly LocString LevelInfo = new LocString("log.level.info", "Info");

		public static readonly LocString LevelWarning = new LocString("log.level.warning", "Warnings");

		public static readonly LocString LevelError = new LocString("log.level.error", "Errors");

		public static readonly LocString LevelTooltip = new LocString("log.levelTooltip", "Click to show or hide these lines. Shift-click to show only this level.");

		public static readonly LocString SourceChip = new LocString("log.sourceChip", "Source: {0}");

		public static readonly LocString SourceChipTooltip = new LocString("log.sourceChipTooltip", "Click to stop filtering by source.");

		public static readonly LocString JumpLatest = new LocString("log.jumpLatest", "Jump to latest");

		public static readonly LocPlural NewLines = new LocPlural("log.newLines", "{0} new line", "{0} new lines");

		public static readonly LocString Showing = new LocString("log.showing", "Showing {0} of {1}");

		public static readonly LocString ResetFilters = new LocString("log.resetFilters", "Reset filters");

		public static readonly LocString Shortcuts = new LocString("log.shortcuts", "Ctrl+F search · Ctrl+C copy · Shift-click selects a range · Double-click copies a line");

		public static readonly LocPlural Selected = new LocPlural("log.selected", "{0} line selected", "{0} lines selected");

		public static readonly LocString CopySelection = new LocString("log.copySelection", "Copy selection");

		public static readonly LocString ClearSelection = new LocString("log.clearSelection", "Clear selection");

		public static readonly LocString CopyLine = new LocString("log.copyLine", "Copy line");

		public static readonly LocString CopyToEnd = new LocString("log.copyToEnd", "Copy from here to the end");

		public static readonly LocString OnlySource = new LocString("log.onlySource", "Show only {0}");

		public static readonly LocString Repeated = new LocString("log.repeated", "Repeated {0} times in a row");

		public static readonly LocString HasDetails = new LocString("log.hasDetails", "Has a stack trace. Select the line to read it.");
	}

	internal static class Changelog
	{
		public static readonly LocString Title = new LocString("changelog.title", "What's new");

		public static readonly LocString Subtitle = new LocString("changelog.subtitle", "Every update, newest first.");

		public static readonly LocString Version = new LocString("changelog.version", "Version {0}");

		public static readonly LocString Latest = new LocString("changelog.latest", "Latest");

		public static readonly LocString New = new LocString("changelog.new", "New");

		public static readonly LocPlural Changes = new LocPlural("changelog.changes", "{0} change", "{0} changes");

		public static readonly LocString[] Release1600 = new LocString[2]
		{
			new LocString("changelog.r1600.1", "A new look built on Glasswork, with a theme picker under Settings, General: Grindless (the default, the plugin's own colours) or any Glasswork theme (Neutral, Liquid, Eorzea, Catppuccin, Nord, the Clear themes and more), each dark or light"),
			new LocString("changelog.r1600.2", "Liquid, Eorzea, Aurora and the Clear themes are see-through glass over the game")
		};

		public static readonly LocString[] Release1500 = new LocString[2]
		{
			new LocString("changelog.r1500.1", "Added Use maps in the saddlebag under Settings, Maps (off by default): once your bags hold no enabled map, a run opens the chocobo saddlebag, takes out the next enabled map in the decipher order and deciphers it, and thief's and special maps come out a whole stack at a time. While an enabled map may still be waiting in the saddlebag, Buy a spare before the first dig buys none"),
			new LocString("changelog.r1500.2", "Added Buy Mysterious Maps with tomestones under Settings, Maps (off by default): when your bags hold no enabled map and none comes from the saddlebag or the daily map, a run teleports to Revenant's Toll, trades 75 Allagan Tomestones of Poetics with Auriana for a Mysterious Map, deciphers it and digs it up for alexandrite, before it turns to the market board. Auriana trades once you have reached the alexandrite step of the Zodiac weapon quests, and the run keeps trading until the tomestones run out or a stop condition is met")
		};

		public static readonly LocString[] Release1400 = new LocString[4]
		{
			new LocString("changelog.r1400.1", "Added an After map button between Pause and Stop, also in the minimized title strip: the run stops once the map under way is done, its treasure dungeon included, and the after-run action and chat commands follow as usual. Click it again to take it back, or use /atm stopafter from chat or a macro. Contributed by blackappleD"),
			new LocString("changelog.r1400.2", "Fixed the run giving up on a treasure dungeon gate after 5 seconds while the gate was still opening, as seen on the Chinese client, and then handing the dungeon back as stuck: it now waits for the gate to open and moves on to the next chamber"),
			new LocString("changelog.r1400.3", "Fixed the run getting stuck on the Return confirmation when teleports stop working: the plugin now answers Yes to it itself, so the run gets going again"),
			new LocString("changelog.r1400.4", "Fixed the plugin's icon not showing in the plugin installer")
		};

		public static readonly LocString[] Release1300 = new LocString[7]
		{
			new LocString("changelog.r1300.1", "The History totals now show Cost (the gil spent on maps) and Revenue (the gil looted, plus the rare loot's worth when loot prices are on, with the net below it), and they count the run under way map by map. Contributed by blackappleD"),
			new LocString("changelog.r1300.2", "Each map's loot list in the History stats now starts folded: click the map's card to open it. Contributed by blackappleD"),
			new LocString("changelog.r1300.3", "Mitigate tankbusters now answers a treasure dungeon boss's tankbuster in time with your short mitigation plus one bigger cooldown, strongest first. While it is on, it handles your personal mitigations itself, so a pack of mobs gets at most one bigger cooldown every 20 seconds instead of all of them. Contributed by blackappleD"),
			new LocString("changelog.r1300.4", "Fixed the Gambler's Lure: a tied guess no longer reads as the end of the lure, so the run waits for the new cards instead of walking off to the locked gate. Challenge by the loot now takes the treasure as it is when the coffer holds rare loot you keep, and only that choice guesses for you. Contributed by blackappleD"),
			new LocString("changelog.r1300.5", "With Kill the mandragora party in order off, mandragoras pulled in by an area attack are now left for last while other enemies are up, and a coffer or gate left targeted no longer stalls a fight. Contributed by blackappleD"),
			new LocString("changelog.r1300.6", "Auto-discard now also discards looted copies of an item that does not stack when your bags already held one, and an item link in chat can be added to the cleanup whitelist from its right-click menu. Contributed by blackappleD"),
			new LocString("changelog.r1300.7", "The chat now says the run is buying on another world only when it really travels there; when no other world qualifies, the run waits out the busy market board instead. Contributed by blackappleD")
		};

		public static readonly LocString[] Release1200 = new LocString[3]
		{
			new LocString("changelog.r1200.1", "Added Chat commands to the settings: list your own commands, one per line (such as /li home or /ays m), and they run when a run finishes on its own, before the after-run action, never after Stop or a failure"),
			new LocString("changelog.r1200.2", "Fixed a run waiting at a hub aetheryte forever when none of the aethernet stops into a zone are attuned, as with the Idyllshire gates to the Hinterlands: it now stops with a message saying a stop needs attuning"),
			new LocString("changelog.r1200.3", "The main window now moves only when you drag its top bar, so a drag inside it no longer moves it by accident; turn on Drag from anywhere in the settings for the old behaviour")
		};

		public static readonly LocString[] Release1100 = new LocString[11]
		{
			new LocString("changelog.r1100.1", "Added treasure dungeons (experimental): with Enter the portal on under Dungeons (off by default), a solo run walks into the portal a map turns up, clears Cenote Ja Ja Gural or the Vault Oneiron, then moves on to the next map; /atm dig does the same. Contributed by blackappleD"),
			new LocString("changelog.r1100.2", "In treasure dungeons the run follows the glowing gate hint or a gate side you pick, fights a boss's adds before the boss, collects the bonus round's sacks and leaves the mandragora party alone unless you ask; Attack bonus enemies first can now be set per dungeon. Contributed by blackappleD"),
			new LocString("changelog.r1100.3", "Added a Gambler's Lure choice for treasure dungeons: Let me choose (the default) waits out the whole lure and suggests the better guess in chat, Open the coffer skips the game, and Challenge by the loot plays it on each card's odds, more carefully when the coffer holds rare loot you keep. Contributed by blackappleD"),
			new LocString("changelog.r1100.4", "Added Buy on the cheapest world (off by default): with Lifestream installed, the run checks Universalis and buys maps on another world of your data centre when that saves enough gil, skips worlds whose listings are over 12 hours old, and goes back to its starting world when the run ends. Contributed by blackappleD"),
			new LocString("changelog.r1100.5", "Added Buy a map ahead and Buy a spare before the first dig (both off by default), so back-to-back maps need fewer trips to the market board, and a busy market board is now waited out instead of ending the visit. Contributed by blackappleD"),
			new LocString("changelog.r1100.6", "Coffer guards go down faster, as the combat preset now spreads area attacks over the whole wave, and the new Mitigate tankbusters setting (off by default) uses a tank's short mitigation near the end of a heavy cast. Contributed by blackappleD"),
			new LocString("changelog.r1100.7", "Added per-map stats on the Treasure and History pages, and a Map log in History with each map's portal, dungeon floor, deaths, time and rare loot; tomestones are now counted on their own, like gil. Contributed by blackappleD"),
			new LocString("changelog.r1100.8", "Added Loot cleanup (off by default): it discards the low-value items coffers and dungeons drop, never anything you already held, keeps whitelisted and notable items, and lets you pick per map and per dungeon which rare loot to keep. Contributed by blackappleD"),
			new LocString("changelog.r1100.9", "Hovering a map name in the map settings or the market price caps shows the game's item tooltip, each map shows the patch it arrived in, and the /atm help lists one command per line. Contributed by blackappleD"),
			new LocString("changelog.r1100.10", "Fixed digs attempted in mid-air after a flying dismount, and, on the Chinese client, coffers left unopened after their guards fell and missing characters in map, city and loot names. Contributed by blackappleD"),
			new LocString("changelog.r1100.11", "Fixed long sessions ending in a crash or a Start button that stops working; moving around no longer sets up new game hooks each time")
		};

		public static readonly LocString[] Release1000 = new LocString[9]
		{
			new LocString("changelog.r1000.1", "Runs your timeworn maps from start to finish: deciphers each one, flies to the dig spot, digs up the coffer, fights off its guards and loots it"),
			new LocString("changelog.r1000.2", "Reads the exact dig spot of the map you hold, shows it on the Treasure page and flags it on your map"),
			new LocString("changelog.r1000.3", "Lets you choose which map tiers a run uses and in what order; undersea maps stay off and 8-player maps carry a warning"),
			new LocString("changelog.r1000.4", "Gathers your daily timeworn map as a Miner or Botanist, switching gearsets there and back"),
			new LocString("changelog.r1000.5", "Buys maps on the market board under a price cap per tier, a budget per run and a gil reserve you set"),
			new LocString("changelog.r1000.6", "Ends a run when you are out of maps, after a set number of maps or minutes, or after repeated failures"),
			new LocString("changelog.r1000.7", "Repairs, eats and takes city breaks between maps, with random reaction delays from the Humanizer"),
			new LocString("changelog.r1000.8", "Records every run in History: maps, coffers, portals seen, gil gained and gil spent"),
			new LocString("changelog.r1000.9", "Leaves treasure dungeon portals alone for now")
		};
	}

	internal static class About
	{
		public static readonly LocString SupportTitle = new LocString("about.support.title", "Made with love and care");

		public static readonly LocString SupportBody = new LocString("about.support.body", "This plugin is a one-person project, built in my free time because I love this game and its community. Keeping it updated takes a lot of those hours. If it has helped you, supporting me on Patreon or buying me a coffee means I can keep giving it that time. Thank you for being here.");

		public static readonly LocString SupportButton = new LocString("about.support.button", "Support on Patreon");

		public static readonly LocString PatreonHint = new LocString("about.support.hint", "Open Patreon · right-click to copy");

		public static readonly LocString CoffeeButton = new LocString("about.support.coffeeButton", "Buy me a coffee");

		public static readonly LocString CoffeeHint = new LocString("about.support.coffeeHint", "Open Buy Me a Coffee · right-click to copy");

		public static readonly LocString LinkHint = new LocString("about.linkHint", "Click to open · right-click to copy");

		public static readonly LocString MadeBy = new LocString("about.madeBy", "Made by {0}");

		public static readonly LocString Version = new LocString("about.version", "v {0}");

		public static readonly LocString Community = new LocString("about.community", "Community");

		public static readonly LocString DiscordTitle = new LocString("about.discordTitle", "Join the Discord");

		public static readonly LocString DiscordBody = new LocString("about.discordBody", "Get help, report bugs, share ideas and hear about updates first.");

		public static readonly LocString GitHubTitle = new LocString("about.githubTitle", "View on GitHub");

		public static readonly LocString GitHubBody = new LocString("about.githubBody", "Browse the source code and every release.");

		public static readonly LocString ReminderTitle = new LocString("about.reminder.title", "A little reminder");

		public static readonly LocString FactsTitle = new LocString("about.facts.title", "Did you know?");

		public static readonly LocString QuotesTitle = new LocString("about.quotes.title", "Words to live by");

		public static readonly LocString JokesTitle = new LocString("about.jokes.title", "Just for fun");

		public static readonly LocString[] Reminders = new LocString[12]
		{
			new LocString("about.reminder.1", "Been at it a while? Roll your shoulders and take one slow breath."),
			new LocString("about.reminder.2", "Hydration check. When did you last drink some water?"),
			new LocString("about.reminder.3", "Blink a few times and let your eyes rest for a moment."),
			new LocString("about.reminder.4", "Stand up, stretch, and shake out your hands. Future you says thanks."),
			new LocString("about.reminder.5", "Sit up and settle in comfortably. Your back will thank you later."),
			new LocString("about.reminder.6", "Remember to eat something today. You matter more than any score."),
			new LocString("about.reminder.7", "Eyes feel tired? Look at something far away for twenty seconds."),
			new LocString("about.reminder.8", "Whatever you're chasing, you're allowed to take a break whenever."),
			new LocString("about.reminder.9", "You're doing great. Be a little kinder to yourself today."),
			new LocString("about.reminder.10", "A glass of water and a quick stretch can reset a long session."),
			new LocString("about.reminder.11", "Unclench your jaw and drop your shoulders. There you go."),
			new LocString("about.reminder.12", "Rest is part of the journey too. Step away whenever you need to.")
		};

		public static readonly LocString[] Facts = new LocString[12]
		{
			new LocString("about.facts.1", "Honey never spoils. Jars over 3,000 years old have been found still edible."),
			new LocString("about.facts.2", "Octopuses have three hearts and blue blood."),
			new LocString("about.facts.3", "A day on Venus is longer than a whole year on Venus."),
			new LocString("about.facts.4", "Bananas are berries, but strawberries aren't."),
			new LocString("about.facts.5", "There are more possible chess games than atoms in the observable universe."),
			new LocString("about.facts.6", "Sharks have been around longer than trees have."),
			new LocString("about.facts.7", "A group of flamingos is called a flamboyance."),
			new LocString("about.facts.8", "Honeybees can recognize individual human faces."),
			new LocString("about.facts.9", "Wombat droppings are cube shaped."),
			new LocString("about.facts.10", "The Eiffel Tower can grow over 15 cm taller on a hot day."),
			new LocString("about.facts.11", "Hot water can sometimes freeze faster than cold water."),
			new LocString("about.facts.12", "A bolt of lightning is roughly five times hotter than the surface of the Sun.")
		};

		public static readonly LocString[] Quotes = new LocString[10]
		{
			new LocString("about.quotes.1", "Done is better than perfect. You can always polish later."),
			new LocString("about.quotes.2", "Small steps every day add up to surprising distances."),
			new LocString("about.quotes.3", "Comparison is the thief of joy. Run your own race."),
			new LocString("about.quotes.4", "Progress, not perfection."),
			new LocString("about.quotes.5", "You don't have to be great to start, but you have to start to be great."),
			new LocString("about.quotes.6", "Be patient with yourself. Growth takes time."),
			new LocString("about.quotes.7", "The best time to begin was yesterday. The second best is right now."),
			new LocString("about.quotes.8", "Celebrate the small wins. They count too."),
			new LocString("about.quotes.9", "Slow progress is still progress."),
			new LocString("about.quotes.10", "Your only real competition is who you were yesterday.")
		};

		public static readonly LocString[] Jokes = new LocString[10]
		{
			new LocString("about.jokes.1", "Why don't scientists trust atoms? Because they make up everything."),
			new LocString("about.jokes.2", "I would tell you a chemistry joke, but I know I wouldn't get a reaction."),
			new LocString("about.jokes.3", "Why did the scarecrow win an award? He was outstanding in his field."),
			new LocString("about.jokes.4", "I'm reading a book about anti-gravity. It's impossible to put down."),
			new LocString("about.jokes.5", "Why don't skeletons fight each other? They don't have the guts."),
			new LocString("about.jokes.6", "What do you call fake spaghetti? An impasta."),
			new LocString("about.jokes.7", "Why did the bicycle fall over? It was two tired."),
			new LocString("about.jokes.8", "What do you call cheese that isn't yours? Nacho cheese."),
			new LocString("about.jokes.9", "I'm on a seafood diet. I see food, and I eat it."),
			new LocString("about.jokes.10", "I only know 25 letters of the alphabet. I don't know y.")
		};
	}

	internal static class Settings
	{
		public static readonly LocString Language = new LocString("settings.language", "Language");

		public static readonly LocString LanguageHelp = new LocString("settings.languageHelp", "The language of this plugin's windows. Zone and item names always follow the game client.");

		public static readonly LocString GroupTheme = new LocString("settings.group.theme", "Theme");

		public static readonly LocString Theme = new LocString("settings.theme", "Theme");

		public static readonly LocString ThemeHelp = new LocString("settings.themeHelp", "Colours for the whole window. Liquid, Eorzea, Aurora and the Clear themes are see-through glass over the game.");

		public static readonly LocString Appearance = new LocString("settings.appearance", "Appearance");

		public static readonly LocString AppearanceHelp = new LocString("settings.appearanceHelp", "The dark or light version of the theme.");

		public static readonly LocString AppearanceDark = new LocString("settings.appearanceDark", "Dark");

		public static readonly LocString AppearanceLight = new LocString("settings.appearanceLight", "Light");

		public static readonly LocString ThemesBy = new LocString("settings.themesBy", "Themes by Glasswork");

		public static readonly LocString DynamicGlyphs = new LocString("settings.dynamicGlyphs", "Dynamic glyphs");

		public static readonly LocString DynamicGlyphsHelp = new LocString("settings.dynamicGlyphsHelp", "Learn characters the game text uses that the font lacks and rebuild the font atlas so they render. Rebuilds are batched and only run while this window is open. Turn off on weaker PCs if font rebuilds cause hitches or crashes.");

		public static readonly LocString SearchHint = new LocString("settings.searchHint", "Search...");

		public static readonly LocString CatGeneral = new LocString("settings.cat.general", "General");

		public static readonly LocString GeneralWindow = new LocString("settings.general.window", "Window");

		public static readonly LocString OpenOnLogin = new LocString("settings.general.openOnLogin", "Open on login");

		public static readonly LocString OpenOnLoginHelp = new LocString("settings.general.openOnLoginHelp", "Pop the main window automatically the next time you log in.");

		public static readonly LocString DragAnywhere = new LocString("settings.general.dragAnywhere", "Drag from anywhere");

		public static readonly LocString DragAnywhereHelp = new LocString("settings.general.dragAnywhereHelp", "Move the window by dragging anywhere inside it. When off, only the top bar moves it.");

		public static readonly LocString GeneralBehavior = new LocString("settings.general.behavior", "Behavior");

		public static readonly LocString AutoPause = new LocString("settings.general.autoPause", "Auto-pause in content");

		public static readonly LocString AutoPauseHelp = new LocString("settings.general.autoPauseHelp", "Pause the run while you are inside a duty, trial, raid, or any other instanced content, then resume it once you are back outside. Your run and session stats are kept.");

		public static readonly LocString LootPrices = new LocString("settings.general.lootPrices", "Estimate loot prices");

		public static readonly LocString LootPricesHelp = new LocString("settings.general.lootPricesHelp", "Price the rare loot on the stat cards and in the tooltips from Universalis. While a run is going or the stats are on screen, the plugin sends Universalis your home data centre's name and the rare loot's item ids, at most every half hour. Off by default.");

		public static readonly LocString Tankbuster = new LocString("settings.general.tankbuster", "Mitigate tankbusters");

		public static readonly LocString TankbusterHelp = new LocString("settings.general.tankbusterHelp", "While a run is on and you play a tank, this plugin takes the personal mitigations over from the combat plugin, which then uses none by your HP. An enemy cast of 1.5 s or more aimed at you gets your job's short mitigation (Bloodwhetting, Holy Sheltron, The Blackest Night or Heart of Corundum) in the last 6 seconds of the cast. A treasure dungeon boss's tankbuster gets the short mitigation and one bigger cooldown, strongest first (Damnation before Rampart), as soon as their cooldowns allow. By your HP, the short mitigation is used under 80%, or under 50% while a boss is casting tankbusters, so it is ready for them. A bigger cooldown is used outside a tankbuster only when three or more enemies are hitting you and your HP is under 40%. Off by default.");

		public static readonly LocString PostRunGroup = new LocString("settings.postRun.group", "Chat commands");

		public static readonly LocString PostRunLabel = new LocString("settings.postRun.label", "Run when the run finishes");

		public static readonly LocString PostRunHelp = new LocString("settings.postRun.help", "One command per line, each starting with a slash. They run when a run ends on its own, before the after-run action, and never after Stop or a failure.");

		public static readonly LocString PostRunCaption = new LocString("settings.postRun.caption", "Lines that do not start with a slash are skipped, so nothing is ever said in chat. Try /li home to head home or /ays m to hand off to AutoRetainer.");
	}

	internal static class Plugin
	{
		public static readonly LocString CommandHelp = new LocString("plugin.commandHelp", "Toggle the Auto Treasure Maps window.\n/atm start - run your maps until a stop condition: decipher, travel, dig, fight and loot\n/atm stop - stop the run\n/atm stopafter - stop once the map under way is done, or take that back\n/atm pause - pause or resume the run\n/atm dig - run the held map: travel, dig, fight the guards and loot the coffer\n/atm decipher [map] - decipher the next timeworn map in your bags, or the one named\n/atm buy [map] - buy the next map under its price cap on the market board, or the one named\n/atm spot - show the held map's dig spot\n/atm flag - flag the dig spot on the map\n/atm goto spot - travel to the dig spot\n/atm goto <territory> <x> <y> <z> - travel to a point (debug helper)\n/atm goto stop - stop that travel\n/atm tiers - list every map tier in the console\n/atm target - dump the current target's BaseId\n/atm config - open the settings\n/atm stats - open the history\n/atm log - open the console\n/atm deps - open the plugins page\n/atm changelog - open the changelog\n/atm about - open the about page");

		public static readonly LocString CommandHelpAlias = new LocString("plugin.commandHelpAlias", "Alias for /atm.");

		public static readonly LocString CommandHelpShare = new LocString("plugin.commandHelpShare", "/atm share - send the held map's dig spot to party chat as a map link");

		public static readonly LocString CommandGlyphs = new LocString("plugin.commandGlyphs", "/atm glyphs <text> - register extra characters so they render (fixes rare missing glyphs)");

		public static readonly LocString GlyphsAdded = new LocString("plugin.glyphsAdded", "Registered {0} new glyph(s); they persist across restarts.");
	}

	internal static class Decipher
	{
		public static readonly LocString NotLoggedIn = new LocString("decipher.notLoggedIn", "Log in to a character first.");

		public static readonly LocString Deciphering = new LocString("decipher.deciphering", "A map is being deciphered right now.");

		public static readonly LocString TaskRunning = new LocString("decipher.taskRunning", "Another task is under way. Wait for it to finish.");

		public static readonly LocString RunActive = new LocString("decipher.runActive", "Stop the run first.");

		public static readonly LocString MapHeld = new LocString("decipher.mapHeld", "You already hold a deciphered map, and only one can be held at a time. Dig it up first.");

		public static readonly LocString NotUnlocked = new LocString("decipher.notUnlocked", "Decipher is not unlocked on this character yet.");

		public static readonly LocString InDuty = new LocString("decipher.inDuty", "Maps cannot be deciphered while you are bound by a duty.");

		public static readonly LocString Mounted = new LocString("decipher.mounted", "Dismount first.");

		public static readonly LocString PlayerBusy = new LocString("decipher.playerBusy", "You are busy right now: in combat, casting or in the middle of an action.");

		public static readonly LocString NoMaps = new LocString("decipher.noMaps", "There is no timeworn map in your bags.");

		public static readonly LocString NoEnabledMaps = new LocString("decipher.noEnabledMaps", "None of the maps in your bags is enabled. Settings, Maps chooses the tiers to use.");

		public static readonly LocString ListNotShown = new LocString("decipher.listNotShown", "The game's map list did not open.");

		public static readonly LocString MapNotListed = new LocString("decipher.mapNotListed", "The map was missing from the game's list.");

		public static readonly LocString PromptNotShown = new LocString("decipher.promptNotShown", "The game's confirmation did not open.");

		public static readonly LocString PromptMismatch = new LocString("decipher.promptMismatch", "The game's confirmation named a different map, so it was declined.");

		public static readonly LocString NotConfirmed = new LocString("decipher.notConfirmed", "The game never confirmed the decipher.");

		public static readonly LocString Refused = new LocString("decipher.refused", "The game refused the action right now.");

		public static readonly LocString Cancelled = new LocString("decipher.cancelled", "Cancelled.");

		public static readonly LocString ChatStarted = new LocString("decipher.chat.started", "Deciphering {0}.");

		public static readonly LocString ChatDone = new LocString("decipher.chat.done", "Deciphered {0}.");

		public static readonly LocString ChatFailed = new LocString("decipher.chat.failed", "Could not decipher {0}. {1}");

		public static readonly LocString ChatRefused = new LocString("decipher.chat.refused", "Cannot decipher right now. {0}");

		public static readonly LocString ChatUnknownTier = new LocString("decipher.chat.unknownTier", "No map tier matches “{0}”.");

		public static readonly LocString ChatNotInBags = new LocString("decipher.chat.notInBags", "There is no {0} in your bags.");
	}

	internal static class Dungeon
	{
		public static readonly LocString CommandHelp = new LocString("dungeon.commandHelp", "/atm dungeon - clear the treasure dungeon you stand in (solo only)\n/atm dungeon record - start writing what the dungeon shows to a file\n/atm dungeon record stop - stop the recording\n/atm dungeon nearby - list the objects around you in the console");

		public static readonly LocString ChatStarted = new LocString("dungeon.chat.started", "Clearing {0}.");

		public static readonly LocString ChatUnverified = new LocString("dungeon.chat.unverified", "This dungeon has not been checked in game yet. Stay close, and if it goes wrong, /atm dungeon record while you clear it by hand helps fix it.");

		public static readonly LocString ChatEnded = new LocString("dungeon.chat.ended", "{0}: {1} in round {2}, {3} gil and {4} items.");

		public static readonly LocString ChatNotInDungeon = new LocString("dungeon.chat.notInDungeon", "You are not in a treasure dungeon the plugin knows. It knows Cenote Ja Ja Gural and Vault Oneiron so far.");

		public static readonly LocString ChatInParty = new LocString("dungeon.chat.inParty", "Treasure dungeons are only cleared solo for now. Leave the party first.");

		public static readonly LocString ChatStuck = new LocString("dungeon.chat.stuck", "The dungeon shows nothing the plugin knows how to act on, so the rest is up to you.");

		public static readonly LocString ChatLure = new LocString("dungeon.chat.lure", "The Gambler's Lure is up. Make your choice; the run goes on once the lure is over.");

		public static readonly LocString ChatBonusRound = new LocString("dungeon.chat.bonusRound", "A bonus round began. Pick up the glowing sacks yourself; the run goes on once it ends.");

		public static readonly LocString ChatEnteringPortal = new LocString("dungeon.chat.enteringPortal", "A portal appeared. Entering it to clear the treasure dungeon.");

		public static readonly LocString ChatPortalNotEntered = new LocString("dungeon.chat.portalNotEntered", "The run could not get into the portal, so the dungeon is left to you.");

		public static readonly LocString ChatPortalInParty = new LocString("dungeon.chat.portalInParty", "A portal appeared, but you are in a party, so the dungeon is left to you.");

		public static readonly LocString ChatNotOurDungeon = new LocString("dungeon.chat.notOurDungeon", "The run did not enter this treasure dungeon, so it is up to you (/atm dungeon clears it). The run carries on once you are back outside.");

		public static readonly LocString ChatLootWaiting = new LocString("dungeon.chat.lootWaiting", "Items still wait on a roll, so the run leaves the dungeon to you rather than lose them.");

		public static readonly LocString ChatNearbyWritten = new LocString("dungeon.chat.nearbyWritten", "{0} object(s) nearby written to the console (/atm log).");

		public static readonly LocString ChatUnknownDungeon = new LocString("dungeon.chat.unknownDungeon", "This treasure dungeon is not one the plugin can clear yet, so it is up to you. The run carries on once you are back outside.");

		public static readonly LocString ChatRecordStarted = new LocString("dungeon.chat.recordStarted", "Recording the dungeon to {0}. Clear it by hand, then /atm dungeon record stop.");

		public static readonly LocString ChatRecording = new LocString("dungeon.chat.recording", "Already recording to {0}.");

		public static readonly LocString ChatRecordStopped = new LocString("dungeon.chat.recordStopped", "Recording saved to {0}.");

		public static readonly LocString ChatLureRare = new LocString("dungeon.chat.lureRare", "The coffer holds rare loot ({0}), so the treasure is taken as it is rather than challenged blind.");

		public static readonly LocString ChatLureChallenge = new LocString("dungeon.chat.lureChallenge", "Gambler's Lure: challenge {0} taken.");

		public static readonly LocString ChatLureTake = new LocString("dungeon.chat.lureTake", "Gambler's Lure: taking the treasure at {0}x.");

		public static readonly LocString ChatLureBlindGuess = new LocString("dungeon.chat.lureBlindGuess", "Gambler's Lure: no one guessed within a minute and the card could not be read, so the run guessed {0} at random to keep the treasure from being lost. The rest of this run takes the coffers as they are.");

		public static readonly LocString ChatLureCardHint = new LocString("dungeon.chat.lureCardHint", "Gambler's Lure: the card shows {0}; guess {1}.");

		public static readonly LocString LureHigh = new LocString("dungeon.lure.high", "high");

		public static readonly LocString LureLow = new LocString("dungeon.lure.low", "low");

		public static readonly LocString ChatNotRecording = new LocString("dungeon.chat.notRecording", "Nothing is being recorded.");

		public static readonly LocString OutcomeCleared = new LocString("dungeon.outcome.cleared", "Cleared");

		public static readonly LocString OutcomeExpelled = new LocString("dungeon.outcome.expelled", "Sent out");

		public static readonly LocString OutcomeDied = new LocString("dungeon.outcome.died", "Knocked out");

		public static readonly LocString OutcomeLeft = new LocString("dungeon.outcome.left", "Left the dungeon");

		public static readonly LocString OutcomeStuck = new LocString("dungeon.outcome.stuck", "Handed back to you");

		public static readonly LocString OutcomeInParty = new LocString("dungeon.outcome.inParty", "Not solo");

		public static readonly LocString Cat = new LocString("dungeon.cat", "Dungeons");

		public static readonly LocString GroupPortal = new LocString("dungeon.group.portal", "Portal");

		public static readonly LocString EnterPortal = new LocString("dungeon.enterPortal", "Enter the portal");

		public static readonly LocString EnterPortalHelp = new LocString("dungeon.enterPortalHelp", "When a coffer leaves a portal behind, or a dig turns one up, walk into it and clear the treasure dungeon, then carry on with the next map. Solo only; in a party the portal is left to you. Off by default.");

		public static readonly LocString PartyEnterPortal = new LocString("dungeon.partyEnterPortal", "Enter the portal in a party");

		public static readonly LocString PartyEnterPortalHelp = new LocString("dungeon.partyEnterPortalHelp", "Together with 'Enter the portal', lets the run walk into the sigil a coffer leaves even while in a party and clear the treasure dungeon alongside it. Every member still needs their own map and key for their share. Off by default.");

		public static readonly LocString GroupGates = new LocString("dungeon.group.gates", "Gates");

		public static readonly LocString GatePolicy = new LocString("dungeon.gatePolicy", "Gate to try");

		public static readonly LocString GatePolicyHelp = new LocString("dungeon.gatePolicyHelp", "Which gate the run opens in a dungeon that makes you choose one. It applies to every gate dungeon unless one is set on its own below.");

		public static readonly LocString GateRandomName = new LocString("dungeon.gate.random.name", "Random");

		public static readonly LocString GateRandomDetail = new LocString("dungeon.gate.random.detail", "Pick one of the gates at random each time.");

		public static readonly LocString GateLeftName = new LocString("dungeon.gate.left.name", "Left");

		public static readonly LocString GateLeftDetail = new LocString("dungeon.gate.left.detail", "Always the leftmost gate, as seen from the chamber.");

		public static readonly LocString GateRightName = new LocString("dungeon.gate.right.name", "Right");

		public static readonly LocString GateRightDetail = new LocString("dungeon.gate.right.detail", "Always the rightmost gate, as seen from the chamber.");

		public static readonly LocString GateDefaultName = new LocString("dungeon.gate.default.name", "As above");

		public static readonly LocString GateDefaultDetail = new LocString("dungeon.gate.default.detail", "Follow the gate to try set above.");

		public static readonly LocString FollowHint = new LocString("dungeon.followHint", "Follow a glowing gate");

		public static readonly LocString FollowHintHelp = new LocString("dungeon.followHintHelp", "When the game lights one of the gates, open that one whatever the setting above says.");

		public static readonly LocString PerDungeonHelp = new LocString("dungeon.perDungeonHelp", "The gate to try in this dungeon only.");

		public static readonly LocString GroupBonus = new LocString("dungeon.group.bonus", "Bonus enemies");

		public static readonly LocString PreferBonus = new LocString("dungeon.preferBonus", "Attack bonus enemies first");

		public static readonly LocString PreferBonusHelp = new LocString("dungeon.preferBonusHelp", "Rare enemies that drop extra loot and run off if left too long, such as the goldy cat and the vaultkeeper, are attacked before anything else.");

		public static readonly LocString PerDungeonBonus = new LocString("dungeon.perDungeonBonus", "Per dungeon");

		public static readonly LocString PerDungeonNone = new LocString("dungeon.perDungeonNone", "All attack first");

		public static readonly LocPlural PerDungeonCustom = new LocPlural("dungeon.perDungeonCustom", "{0} not first", "{0} not first");

		public static readonly LocString PerDungeonBonusHelp = new LocString("dungeon.perDungeonBonusHelp", "Not first leaves this dungeon's bonus enemies to the usual order, so the other enemies are not left hitting you.");

		public static readonly LocString BonusFirstName = new LocString("dungeon.bonus.first.name", "Attack first");

		public static readonly LocString BonusFirstDetail = new LocString("dungeon.bonus.first.detail", "Bonus enemies are attacked before anything else here.");

		public static readonly LocString BonusLastName = new LocString("dungeon.bonus.last.name", "Not first");

		public static readonly LocString BonusLastDetail = new LocString("dungeon.bonus.last.detail", "Bonus enemies are fought like the rest here, so the other enemies are not left hitting you.");

		public static readonly LocString MandragorasInOrder = new LocString("dungeon.mandragorasInOrder", "Kill the mandragora party in order");

		public static readonly LocString MandragorasInOrderHelp = new LocString("dungeon.mandragorasInOrderHelp", "The five mandragoras are killed by the numbers over their heads: onion, eggplant, garlic, tomato, then the queen. With both settings on, bonus enemies still come first.");

		public static readonly LocString MandragorasSoloNote = new LocString("dungeon.mandragorasSoloNote", "Not recommended solo: area attacks and the rotation's own picks can kill them out of order, which loses the full reward.");

		public static readonly LocString GroupLure = new LocString("dungeon.group.lure", "Gambler's Lure");

		public static readonly LocString LurePolicy = new LocString("dungeon.lurePolicy", "When the lure is set");

		public static readonly LocString LurePolicyHelp = new LocString("dungeon.lurePolicyHelp", "A coffer can come with the Gambler's Lure, a high-or-low game that can multiply its treasure or lose all of it.");

		public static readonly LocString LureAskName = new LocString("dungeon.lure.ask.name", "Let me choose");

		public static readonly LocString LureAskDetail = new LocString("dungeon.lure.ask.detail", "The run waits while you play it or open the coffer yourself.");

		public static readonly LocString LureOpenName = new LocString("dungeon.lure.open.name", "Open the coffer");

		public static readonly LocString LureOpenDetail = new LocString("dungeon.lure.open.detail", "Take the treasure as it is and skip the game.");

		public static readonly LocString LureAutoName = new LocString("dungeon.lure.auto.name", "Challenge by the loot");

		public static readonly LocString LureAutoDetail = new LocString("dungeon.lure.auto.detail", "Takes the first challenge and weighs each next one on its card, since the card turned over becomes the next one to guess on, playing for the most on average. When the coffer holds rare loot the cleanup keeps, it takes the treasure as it is instead of challenging. Each guess is made on the card: 1 to 4 high, 6 to 9 low.");

		public static readonly LocString GroupSpoiler = new LocString("dungeon.group.spoiler", "Spoiler");

		public static readonly LocString VaultSpoiler = new LocString("dungeon.vaultSpoiler", "Vault spoiler");

		public static readonly LocString VaultSpoilerHelp = new LocString("dungeon.vaultSpoilerHelp", "In the Vault of Oneiron, each pull of the slot machine is announced in chat before the result shows: the three symbols it lands on, in order. Reads the vault's own state, so it needs no setup.");

		public static readonly LocString ChatVaultSpoiler = new LocString("dungeon.chat.vaultSpoiler", "Vault round: {0}");

		public static readonly LocString VaultSymHeart = new LocString("dungeon.vaultSym.heart", "Heart Shard");

		public static readonly LocString VaultSymMinor = new LocString("dungeon.vaultSym.minor", "Minor Diamond");

		public static readonly LocString VaultSymTriple = new LocString("dungeon.vaultSym.triple", "Triple Diamond");

		public static readonly LocString VaultSymGrand = new LocString("dungeon.vaultSym.grand", "Grand Diamond");

		public static readonly LocString VaultSymCoffer = new LocString("dungeon.vaultSym.coffer", "Coffer");

		public static readonly LocString VaultSymPrism = new LocString("dungeon.vaultSym.prism", "Prismatic");

		public static readonly LocString GroupFever = new LocString("dungeon.group.fever", "Fever dream");

		public static readonly LocString FeverSacks = new LocString("dungeon.fever.sacks", "Collect fever-dream sacks");

		public static readonly LocString FeverSacksHelp = new LocString("dungeon.fever.sacksHelp", "When the Vault of Oneiron's slot lands three coffers, the fever dream rains shining sacks for about 90 seconds. With this on, this plugin picks them up itself — walking over each sack and dodging the Vault Yan's rushes — instead of leaving them to the combat plugin. Applies to auto treasure and auto work.");

		public static readonly LocString FeverPause = new LocString("dungeon.fever.pause", "Pause on three-coffer forecast");

		public static readonly LocString FeverPauseHelp = new LocString("dungeon.fever.pauseHelp", "When the vault spoiler announces three coffers, auto treasure stops all automation and waits while you play the fever dream by hand. It resumes by itself after 30 minutes if you have not taken over. Auto work is not affected.");

		public static readonly LocString StatusFeverPause = new LocString("dungeon.fever.statusPause", "Fever dream forecast: hands off, play it yourself");
	}

	internal static class Gather
	{
		public static readonly LocString Group = new LocString("gather.group", "Daily map");

		public static readonly LocString Enabled = new LocString("gather.enabled", "Gather the daily map");

		public static readonly LocString EnabledHelp = new LocString("gather.enabledHelp", "Once a day the game lets each character gather one timeworn map as a Miner or Botanist. When the run has no map left, it switches to the gatherer's gearset, gathers the map, switches back to your gearset and deciphers it.");

		public static readonly LocString Gatherer = new LocString("gather.gatherer", "Gatherer");

		public static readonly LocString GathererHelp = new LocString("gather.gathererHelp", "Which class gathers the map. Its gearset is found by class, wherever it sits in your gearset list.");

		public static readonly LocString GathererAutomaticName = new LocString("gather.gatherer.automatic.name", "Automatic");

		public static readonly LocString GathererAutomaticDetail = new LocString("gather.gatherer.automatic.detail", "Whichever of your Miner and Botanist gearsets has the higher level, the Botanist on a tie.");

		public static readonly LocString GathererMinerName = new LocString("gather.gatherer.miner.name", "Miner");

		public static readonly LocString GathererMinerDetail = new LocString("gather.gatherer.miner.detail", "Always gather as a Miner.");

		public static readonly LocString GathererBotanistName = new LocString("gather.gatherer.botanist.name", "Botanist");

		public static readonly LocString GathererBotanistDetail = new LocString("gather.gatherer.botanist.detail", "Always gather as a Botanist.");

		public static readonly LocString Visits = new LocString("gather.visits", "Nodes per attempt");

		public static readonly LocString VisitsHelp = new LocString("gather.visitsHelp", "How many nodes one attempt opens before it gives up until the next run. A node shows the map only by chance, so a node without it is gathered out to bring up the next one.");

		public static readonly LocString VisitsFormat = new LocString("gather.visitsFormat", "%d nodes");

		public static readonly LocString TierNote = new LocString("gather.tierNote", "The map gathered is the highest enabled tier the gatherer's level allows, skipping tiers already in your bags. A Miner skips one level 100 tier, as its only Miner nodes hold nothing but collectables. Map tiers below chooses which tiers are enabled.");

		public static readonly LocString LineAvailable = new LocString("gather.line.available", "Daily map: available now");

		public static readonly LocString LineWaiting = new LocString("gather.line.waiting", "Daily map: in {0}");

		public static readonly LocString LineOff = new LocString("gather.line.off", "Daily map: off");

		public static readonly LocString LineChecking = new LocString("gather.line.checking", "Daily map: checking…");

		public static readonly LocString HoursMinutes = new LocString("gather.hoursMinutes", "{0} h {1} min");

		public static readonly LocString Minutes = new LocString("gather.minutes", "{0} min");

		public static readonly LocString ReasonOff = new LocString("gather.reason.off", "Gathering the daily map is switched off.");

		public static readonly LocString ReasonUnknown = new LocString("gather.reason.unknown", "The daily map allowance has not been read from the server yet.");

		public static readonly LocString ReasonNotYet = new LocString("gather.reason.notYet", "The next daily map can be gathered in {0}.");

		public static readonly LocString ReasonNoGearset = new LocString("gather.reason.noGearset", "No Miner or Botanist gearset was found. Save one in the gearset list first.");

		public static readonly LocString ReasonNoMinerGearset = new LocString("gather.reason.noMinerGearset", "No Miner gearset was found. Save one in the gearset list first.");

		public static readonly LocString ReasonNoBotanistGearset = new LocString("gather.reason.noBotanistGearset", "No Botanist gearset was found. Save one in the gearset list first.");

		public static readonly LocString ReasonLevelTooLow = new LocString("gather.reason.levelTooLow", "The gatherer's level is below every enabled map tier it could gather.");

		public static readonly LocString ReasonNoEnabledTier = new LocString("gather.reason.noEnabledTier", "None of the map tiers a gatherer can find is enabled in Settings, Maps.");

		public static readonly LocString ReasonAlreadyHeld = new LocString("gather.reason.alreadyHeld", "Your bags already hold every map tier the gatherer could gather, and only one of each fits.");

		public static readonly LocString ReasonBagsFull = new LocString("gather.reason.bagsFull", "Your bags are full.");

		public static readonly LocString ReasonInCombat = new LocString("gather.reason.inCombat", "The character stayed in combat, so the gearset could not be changed.");

		public static readonly LocString ReasonSwitchFailed = new LocString("gather.reason.switchFailed", "The game did not switch to the gatherer's gearset.");

		public static readonly LocString ReasonTravelFailed = new LocString("gather.reason.travelFailed", "Could not reach the gathering area.");

		public static readonly LocString ReasonNoNode = new LocString("gather.reason.noNode", "No gathering node of the area could be found.");

		public static readonly LocString ReasonNoMap = new LocString("gather.reason.noMap", "None of the nodes opened showed the map. The next run tries again.");

		public static readonly LocString ReasonLimitReached = new LocString("gather.reason.limitReached", "The game says today's map has already been gathered.");

		public static readonly LocString ReasonAlreadyCarrying = new LocString("gather.reason.alreadyCarrying", "You already carry that map, and only one fits.");

		public static readonly LocString ReasonRateZero = new LocString("gather.reason.rateZero", "The map's gathering rate is 0%. The gatherer's Gathering stat is too low.");

		public static readonly LocString ReasonNotConfirmed = new LocString("gather.reason.notConfirmed", "The game never confirmed the map was gathered.");

		public static readonly LocString ReasonAttacked = new LocString("gather.reason.attacked", "The gatherer was attacked, so it left the area instead of fighting.");

		public static readonly LocString ReasonSwitchBackFailed = new LocString("gather.reason.switchBackFailed", "Could not switch back to your gearset. Switch back by hand before going on.");

		public static readonly LocString ChatStarted = new LocString("gather.chat.started", "Gathering the daily map as a {0} in {1}.");

		public static readonly LocString ChatGathered = new LocString("gather.chat.gathered", "Gathered {0}.");

		public static readonly LocString ChatNoMap = new LocString("gather.chat.noMap", "No daily map this time. {0}");

		public static readonly LocString ChatFailed = new LocString("gather.chat.failed", "Could not gather the daily map. {0}");

		public static readonly LocString ChatRefused = new LocString("gather.chat.refused", "Cannot gather the daily map right now. {0}");

		public static readonly LocString ChatNotRunning = new LocString("gather.chat.notRunning", "No gather is under way.");

		public static readonly LocString ChatStopped = new LocString("gather.chat.stopped", "Gather stopped.");

		public static readonly LocString CommandHelp = new LocString("gather.commandHelp", "/atm gather - gather today's timeworn map once as a Miner or Botanist\n/atm gather stop - stop the gathering");

		public static readonly LocString PhaseGathering = new LocString("gather.phase", "Gathering");

		public static readonly LocString MapsGathered = new LocString("gather.mapsGathered", "Maps gathered");

		public static readonly LocString ReasonNoReturnGearset = new LocString("gather.reason.noReturnGearset", "No gearset holds the class you are on, so the gather could not switch you back. Save one in the gearset list first.");
	}

	internal static class Goto
	{
		public static readonly LocString Busy = new LocString("goto.busy", "Travel is already under way. /atm goto stop cancels it.");

		public static readonly LocString StopRunFirst = new LocString("goto.stopRunFirst", "Stop the run before travelling.");

		public static readonly LocString NeedsPlugins = new LocString("goto.needsPlugins", "Travel needs the required plugins. The Plugins page installs them.");

		public static readonly LocString HeadingToSpot = new LocString("goto.headingToSpot", "Heading to the dig spot in {0}, X {1} Y {2}.");

		public static readonly LocString Arrived = new LocString("goto.arrived", "Arrived in {0}.");

		public static readonly LocString LandFailed = new LocString("goto.landFailed", "Arrived above the dig spot in {0}, but could not land. Land by hand before digging.");

		public static readonly LocString Failed = new LocString("goto.failed", "Could not reach the destination in {0}. The console has the details.");
	}

	internal static class Humanizer
	{
		public static readonly LocString Group = new LocString("humanizer.group", "Reaction delays");

		public static readonly LocString Enabled = new LocString("humanizer.enabled", "Humanize reactions");

		public static readonly LocString EnabledHelp = new LocString("humanizer.enabledHelp", "Wait a random moment before each action below, drawn anew each time between the shortest and the longest value. A shortest value above the longest is used as a fixed wait. Off acts at once.");

		public static readonly LocString RangeTo = new LocString("humanizer.rangeTo", "to");

		public static readonly LocString SecondsFormat = new LocString("humanizer.secondsFormat", "%.1f s");

		public static readonly LocString MoveOff = new LocString("humanizer.moveOff", "Setting out for a map");

		public static readonly LocString MoveOffHelp = new LocString("humanizer.moveOffHelp", "Once a map is in hand, before the run sets out for its dig spot.");

		public static readonly LocString Teleport = new LocString("humanizer.teleport", "Casting a teleport");

		public static readonly LocString TeleportHelp = new LocString("humanizer.teleportHelp", "Before each teleport the run casts: on the way to a dig spot, to a repair or to a city break.");

		public static readonly LocString Dig = new LocString("humanizer.dig", "Digging");

		public static readonly LocString DigHelp = new LocString("humanizer.digHelp", "Once at the dig spot, before each use of Dig.");

		public static readonly LocString OpenCoffer = new LocString("humanizer.openCoffer", "Opening the coffer");

		public static readonly LocString OpenCofferHelp = new LocString("humanizer.openCofferHelp", "Once beside the coffer the dig turned up, before opening it.");

		public static readonly LocString Engage = new LocString("humanizer.engage", "Engaging the guards");

		public static readonly LocString EngageHelp = new LocString("humanizer.engageHelp", "Once the coffer has opened and its guards appear, before joining the fight. Cut short when the character is under attack at half health or less.");
	}

	internal static class MapRun
	{
		public static readonly LocString Run = new LocString("mapRun.run", "Run this map");

		public static readonly LocString RunHint = new LocString("mapRun.runHint", "Travel to the dig spot, dig up the coffer, defeat its guards and loot it.");

		public static readonly LocString PhaseDigging = new LocString("mapRun.phase.digging", "Digging");

		public static readonly LocString PhaseOpening = new LocString("mapRun.phase.opening", "Opening the coffer");

		public static readonly LocString PhaseLooting = new LocString("mapRun.phase.looting", "Looting");

		public static readonly LocString FactStep = new LocString("mapRun.fact.step", "Step");

		public static readonly LocString FactHuntTime = new LocString("mapRun.fact.huntTime", "Hunt time");

		public static readonly LocString HuntTimeLeft = new LocString("mapRun.huntTimeLeft", "{0} left");

		public static readonly LocString HuntTimeUnknown = new LocString("mapRun.huntTimeUnknown", "Not read yet");

		public static readonly LocString Wave = new LocString("mapRun.wave", "Wave {0}");

		public static readonly LocPlural GuardsLeft = new LocPlural("mapRun.guardsLeft", "{0} guard left", "{0} guards left");

		public static readonly LocString LastMap = new LocString("mapRun.lastMap", "Last map");

		public static readonly LocString LastMapNone = new LocString("mapRun.lastMapNone", "None yet");

		public static readonly LocString Gil = new LocString("mapRun.gil", "{0} gil");

		public static readonly LocPlural Items = new LocPlural("mapRun.items", "{0} item", "{0} items");

		public static readonly LocPlural Tomestones = new LocPlural("mapRun.tomestones", "{0} tomestone", "{0} tomestones");

		public static readonly LocString PortalSeen = new LocString("mapRun.portalSeen", "Portal seen");

		public static readonly LocString OutcomeLooted = new LocString("mapRun.outcome.looted", "Looted");

		public static readonly LocString OutcomeTimedOut = new LocString("mapRun.outcome.timedOut", "Timed out");

		public static readonly LocString OutcomeDied = new LocString("mapRun.outcome.died", "Knocked out");

		public static readonly LocString OutcomeDigFailed = new LocString("mapRun.outcome.digFailed", "Nothing dug up");

		public static readonly LocString OutcomeUnreachable = new LocString("mapRun.outcome.unreachable", "Could not reach it");

		public static readonly LocString OutcomeRefused = new LocString("mapRun.outcome.refused", "Refused");

		public static readonly LocString OutcomeCancelled = new LocString("mapRun.outcome.cancelled", "Stopped");

		public static readonly LocString OutcomeFaulted = new LocString("mapRun.outcome.faulted", "Stopped on an error");

		public static readonly LocString RefusedUnresolved = new LocString("mapRun.refused.unresolved", "The held map's dig spot could not be read. /atm spot writes the details to the console.");

		public static readonly LocString RefusedPortalMap = new LocString("mapRun.refused.portalMap", "The held map is a thief's map that leads to a portal. Portals are not handled yet, so dig it up by hand.");

		public static readonly LocString RefusedUndersea = new LocString("mapRun.refused.undersea", "This map's dig spot lies under water, and the plugin cannot dive yet.");

		public static readonly LocString RefusedNotUnlocked = new LocString("mapRun.refused.notUnlocked", "Dig is not unlocked on this character yet.");

		public static readonly LocString RefusedInDuty = new LocString("mapRun.refused.inDuty", "Maps cannot be dug up while you are bound by a duty.");

		public static readonly LocString RefusedPartyNotInArea = new LocString("mapRun.refused.partyNotInArea", "Every party member must be in the area before the game allows a dig.");

		public static readonly LocString RefusedBoundByDuty = new LocString("mapRun.refused.boundByDuty", "The game refused the dig because you are bound by another duty.");

		public static readonly LocString RefusedPartyBoundByDuty = new LocString("mapRun.refused.partyBoundByDuty", "The game refused the dig because a party member is bound by another duty.");

		public static readonly LocString RefusedPortalDug = new LocString("mapRun.refused.portalDug", "The dig turned up a teleportation portal. Turn on Dungeons > Enter the portal to have the run take it solo, or enter it by hand.");

		public static readonly LocString RefusedCofferPrompt = new LocString("mapRun.refused.cofferPrompt", "The coffer's confirmation did not read as expected, so it was declined.");

		public static readonly LocString RefusedNotCombatClass = new LocString("mapRun.refused.notCombatClass", "Switch to a combat job first: a crafter or gatherer cannot fight off the coffer's guards.");

		public static readonly LocString ChatStarted = new LocString("mapRun.chat.started", "Running {0} in {1}.");

		public static readonly LocString ChatRefused = new LocString("mapRun.chat.refused", "Cannot run the map. {0}");

		public static readonly LocPlural ChatLooted = new LocPlural("mapRun.chat.looted", "{1}: coffer looted for {2} gil and {0} item.", "{1}: coffer looted for {2} gil and {0} items.");

		public static readonly LocString ChatEnded = new LocString("mapRun.chat.ended", "{0}: {1}.");

		public static readonly LocString ChatEndedReason = new LocString("mapRun.chat.endedReason", "{0}: {1}. {2}");

		public static readonly LocString ChatPortal = new LocString("mapRun.chat.portal", "A portal appeared. It is left alone, so enter it by hand if you want the dungeon.");

		public static readonly LocString Loot = new LocString("mapRun.loot", "Loot");

		public static readonly LocString Roll = new LocString("mapRun.roll", "Need or Greed");

		public static readonly LocString RollHelp = new LocString("mapRun.rollHelp", "How the run answers the game's Need or Greed window for the coffer's items that are rolled for.");

		public static readonly LocString RollNeedName = new LocString("mapRun.roll.need.name", "Need");

		public static readonly LocString RollNeedDetail = new LocString("mapRun.roll.need.detail", "Roll Need on every item that allows it, and Greed where Need is not allowed.");

		public static readonly LocString RollGreedName = new LocString("mapRun.roll.greed.name", "Greed");

		public static readonly LocString RollGreedDetail = new LocString("mapRun.roll.greed.detail", "Roll Greed on every item.");

		public static readonly LocString RollPassName = new LocString("mapRun.roll.pass.name", "Pass");

		public static readonly LocString RollPassDetail = new LocString("mapRun.roll.pass.detail", "Pass on every item, so the rest of the party can have it.");

		public static readonly LocString RollManualName = new LocString("mapRun.roll.manual.name", "Leave it to me");

		public static readonly LocString RollManualDetail = new LocString("mapRun.roll.manual.detail", "Do not roll. The window stays open for you to answer.");
	}

	internal static class Maps
	{
		public static readonly LocString Cat = new LocString("maps.cat", "Maps");

		public static readonly LocString Order = new LocString("maps.order", "Order");

		public static readonly LocString OrderLabel = new LocString("maps.orderLabel", "Decipher order");

		public static readonly LocString OrderHelp = new LocString("maps.orderHelp", "Which enabled map is deciphered next when your bags hold more than one tier.");

		public static readonly LocString OrderHighestName = new LocString("maps.order.highest.name", "Highest tier first");

		public static readonly LocString OrderHighestDetail = new LocString("maps.order.highest.detail", "Start with the newest expansion's maps and work down.");

		public static readonly LocString OrderLowestName = new LocString("maps.order.lowest.name", "Lowest tier first");

		public static readonly LocString OrderLowestDetail = new LocString("maps.order.lowest.detail", "Start with the oldest maps and clear them out of your bags first.");

		public static readonly LocString Tiers = new LocString("maps.tiers", "Map tiers");

		public static readonly LocString TiersNote = new LocString("maps.tiersNote", "Switch off any tier the run should leave in your bags. /atm decipher with a map's name still deciphers any tier by hand.");

		public static readonly LocString FullPartyNote = new LocString("maps.fullPartyNote", "Maps tagged Full party are tuned for eight players. They can be done alone, but the guards may be too much for your job and gear.");

		public static readonly LocString UnderseaNote = new LocString("maps.underseaNote", "Undersea maps are dug on the sea floor. They stay off until the plugin can dive.");

		public static readonly LocString FullPartyBadge = new LocString("maps.fullPartyBadge", "Full party");

		public static readonly LocString UnderseaBadge = new LocString("maps.underseaBadge", "Undersea");

		public static readonly LocString PatchBadge = new LocString("maps.patchBadge", "Patch {0}");

		public static readonly LocString SoloHelp = new LocString("maps.soloHelp", "A solo map: its guards are tuned for one player.");

		public static readonly LocString FullPartyHelp = new LocString("maps.fullPartyHelp", "Tuned for a full party of eight. Alone, the guards may be too much for your job and gear.");

		public static readonly LocString UnderseaHelp = new LocString("maps.underseaHelp", "Every dig spot of this map lies under water, so it stays off until the plugin can dive.");

		public static readonly LocString BagTitle = new LocString("maps.bagTitle", "Maps in your bags");

		public static readonly LocString StateEnabled = new LocString("maps.state.enabled", "Enabled");

		public static readonly LocString StateDisabled = new LocString("maps.state.disabled", "Disabled");

		public static readonly LocString StateLocked = new LocString("maps.state.locked", "Locked");

		public static readonly LocString Next = new LocString("maps.next", "Next");

		public static readonly LocString DecipherNext = new LocString("maps.decipherNext", "Decipher next");

		public static readonly LocString DecipherNextHint = new LocString("maps.decipherNextHint", "Decipher {0} now.");

		public static readonly LocString SaddlebagGroup = new LocString("maps.saddlebag.group", "Chocobo saddlebag");

		public static readonly LocString SaddlebagLabel = new LocString("maps.saddlebag.label", "Use maps in the saddlebag");

		public static readonly LocString SaddlebagHelp = new LocString("maps.saddlebag.help", "When your bags hold no enabled map, the run opens the chocobo saddlebag, takes out the next enabled map in the decipher order and deciphers it. Most timeworn maps are unique, so only one of each fits in your bags and the rest wait in the saddlebag for their turn; thief's and special maps stack, so they come out a whole stack at a time. The game shows what the saddlebag holds only once it has been opened since you logged in, so until then its maps are not counted. While an enabled map may still be waiting in the saddlebag, Buy a spare before the first dig buys none. Off by default.");

		public static readonly LocString SaddlebagReasonOff = new LocString("maps.saddlebag.reason.off", "Maps in the saddlebag are not used. Settings, Maps turns them on.");

		public static readonly LocString SaddlebagReasonNone = new LocString("maps.saddlebag.reason.none", "The saddlebag holds no enabled timeworn map.");

		public static readonly LocString SaddlebagReasonBagsFull = new LocString("maps.saddlebag.reason.bagsFull", "Your bags are full, so no map can come out of the saddlebag.");

		public static readonly LocString SaddlebagReasonGaveUp = new LocString("maps.saddlebag.reason.gaveUp", "A map could not be taken out of the saddlebag earlier in this run.");

		public static readonly LocString SaddlebagReasonNotOpened = new LocString("maps.saddlebag.reason.notOpened", "The saddlebag did not open.");

		public static readonly LocString SaddlebagReasonNoEntry = new LocString("maps.saddlebag.reason.noEntry", "The saddlebag's item menu had no entry to take the map out.");

		public static readonly LocString SaddlebagReasonNotMoved = new LocString("maps.saddlebag.reason.notMoved", "The map did not reach your bags.");

		public static readonly LocString SaddlebagChatTaking = new LocString("maps.saddlebag.chat.taking", "Taking {0} out of the saddlebag.");

		public static readonly LocString SaddlebagChatFailed = new LocString("maps.saddlebag.chat.failed", "Could not take {0} out of the saddlebag. {1}");

		public static readonly LocString MysteriousGroup = new LocString("maps.mysterious.group", "Mysterious Map");

		public static readonly LocString MysteriousLabel = new LocString("maps.mysterious.label", "Buy Mysterious Maps with tomestones");

		public static readonly LocString MysteriousHelp = new LocString("maps.mysterious.help", "When neither your bags nor the saddlebag hold a map and no daily map can be gathered, the run teleports to Revenant's Toll, trades 75 Allagan Tomestones of Poetics with Auriana for a Mysterious Map, deciphers it and digs it up for alexandrite, all before it turns to the market board. Auriana trades only once you have reached the alexandrite step of the Zodiac weapon quests, and only one Mysterious Map fits in your bags at a time. The run keeps buying until the tomestones run out or a stop condition is met. Off by default.");

		public static readonly LocString MysteriousReasonOff = new LocString("maps.mysterious.reason.off", "Buying Mysterious Maps is off. Settings, Maps turns it on.");

		public static readonly LocString MysteriousReasonTierOff = new LocString("maps.mysterious.reason.tierOff", "The Mysterious Map tier is switched off in Settings, Maps.");

		public static readonly LocString MysteriousReasonHeld = new LocString("maps.mysterious.reason.held", "Your bags already hold a Mysterious Map, and only one fits.");

		public static readonly LocString MysteriousReasonQuest = new LocString("maps.mysterious.reason.quest", "Auriana trades Mysterious Maps only once you have reached the alexandrite step of the Zodiac weapon quests.");

		public static readonly LocString MysteriousReasonTomestones = new LocString("maps.mysterious.reason.tomestones", "Not enough Allagan Tomestones of Poetics for a Mysterious Map.");

		public static readonly LocString MysteriousReasonAetheryte = new LocString("maps.mysterious.reason.aetheryte", "The Revenant's Toll aetheryte is not attuned.");

		public static readonly LocString MysteriousReasonGaveUp = new LocString("maps.mysterious.reason.gaveUp", "A Mysterious Map could not be bought earlier in this run.");

		public static readonly LocString MysteriousReasonTravel = new LocString("maps.mysterious.reason.travel", "Could not reach Auriana in Revenant's Toll.");

		public static readonly LocString MysteriousReasonNoMenu = new LocString("maps.mysterious.reason.noMenu", "Auriana's menu did not offer the Mysterious Map exchange.");

		public static readonly LocString MysteriousReasonNoOffer = new LocString("maps.mysterious.reason.noOffer", "Auriana did not offer a Mysterious Map.");

		public static readonly LocString MysteriousReasonNotReceived = new LocString("maps.mysterious.reason.notReceived", "The Mysterious Map did not reach your bags.");

		public static readonly LocString MysteriousChatBuying = new LocString("maps.mysterious.chat.buying", "Buying a Mysterious Map from Auriana for {0} {1}.");

		public static readonly LocString MysteriousChatFailed = new LocString("maps.mysterious.chat.failed", "Could not buy a Mysterious Map. {0}");

		public static readonly LocString PartyGroup = new LocString("maps.party.group", "Party");

		public static readonly LocString ShareSpotLabel = new LocString("maps.party.shareSpot.label", "Send dig spots to party chat");

		public static readonly LocString ShareSpotHelp = new LocString("maps.party.shareSpot.help", "When a run starts a map, its dig spot goes to party chat as a map link, so the party can flag it and come along. /atm share sends the held map's spot by hand. Off by default.");
	}

	internal static class Market
	{
		public static readonly LocString Group = new LocString("market.group", "Market board");

		public static readonly LocString Enabled = new LocString("market.enabled", "Buy maps on the market board");

		public static readonly LocString EnabledHelp = new LocString("market.enabledHelp", "When your bags hold no enabled map and no daily map can be gathered, the run travels to a market board, buys the cheapest map under its tier's price cap, then deciphers and runs it.");

		public static readonly LocString Off = new LocString("market.off", "Off. Runs use only the maps already in your bags.");

		public static readonly LocString Budget = new LocString("market.budget", "Budget per run");

		public static readonly LocString BudgetHelp = new LocString("market.budgetHelp", "The most gil one run spends on maps, market tax included. Once it is spent, the run stops buying.");

		public static readonly LocString KeepGil = new LocString("market.keepGil", "Gil to keep");

		public static readonly LocString KeepGilHelp = new LocString("market.keepGilHelp", "A map is never bought if it would leave you with less gil than this.");

		public static readonly LocString Board = new LocString("market.board", "Board");

		public static readonly LocString BoardHelp = new LocString("market.boardHelp", "The market board the run travels to. A board a few steps away is used wherever you stand.");

		public static readonly LocString BoardAutoName = new LocString("market.board.auto.name", "Automatic");

		public static readonly LocString BoardAutoDetail = new LocString("market.board.auto.detail", "Limsa Lominsa Lower Decks, or Old Sharlayan while you are there: both boards are a short walk from the city aetheryte.");

		public static readonly LocString BoardAetheryteDetail = new LocString("market.board.aetheryte.detail", "The board is a short walk from the city aetheryte.");

		public static readonly LocString BoardAethernetDetail = new LocString("market.board.aethernet.detail", "The board is reached with an aethernet ride inside the city.");

		public static readonly LocString BoardDistrictDetail = new LocString("market.board.district.detail", "The board stands in another district of the city, reached through the aethernet.");

		public static readonly LocString CrossWorld = new LocString("market.crossWorld", "Buy on the cheapest world");

		public static readonly LocString CrossWorldHelp = new LocString("market.crossWorldHelp", "Before each purchase in a run, look up the map's price across your data centre on Universalis (the plugin sends it the data centre's name and the map's item id) and travel with Lifestream to the world that sells it cheapest. The board there is read again, and the map is dug on that world. When the run ends, the character travels back to the world it started on, unless it logs out or closes the game. Never while you are in a party, and never for a purchase outside a run. Without Lifestream, maps are bought where you stand. Off by default.");

		public static readonly LocString CrossWorldSavings = new LocString("market.crossWorldSavings", "Least saving for a trip");

		public static readonly LocString CrossWorldSavingsHelp = new LocString("market.crossWorldSavingsHelp", "Travel only when the other world sells the map at least this much cheaper than your current world.");

		public static readonly LocString CrossWorldNoLifestream = new LocString("market.crossWorldNoLifestream", "Lifestream is not loaded, so maps are bought on the world you stand on.");

		public static readonly LocString BuyAhead = new LocString("market.buyAhead", "Buy a map ahead");

		public static readonly LocString BuyAheadHelp = new LocString("market.buyAheadHelp", "After buying a map, decipher it at the board and buy a second one into your bags, so the next map needs no trip to the board. The second map counts against the budget like any other. Off by default.");

		public static readonly LocString SpareFirst = new LocString("market.spareFirst", "Buy a spare before the first dig");

		public static readonly LocString SpareFirstHelp = new LocString("market.spareFirstHelp", "When a run starts with a deciphered map but no spare in your bags, buy the spare at the board before digging, so the map after it needs no trip of its own. It spends gil like any purchase. Off by default.");

		public static readonly LocString SaddlebagStore = new LocString("market.saddlebagStore", "Buy maps into the saddlebag");

		public static readonly LocString SaddlebagStoreHelp = new LocString("market.saddlebagStoreHelp", "After a market purchase, move the spare timeworn maps into the chocobo saddlebag and keep buying, so one visit can stock up to three maps; the spare bought before the first dig is stocked the same way. A tier already waiting in the saddlebag is not bought again. Pairs with Use maps in the saddlebag so the stored maps are dug later. Off by default.");

		public static readonly LocString Caps = new LocString("market.caps", "Price caps");

		public static readonly LocString CapsNote = new LocString("market.capsNote", "The most a run pays for one map of each tier, before the market tax. A tier without a cap is never bought, and neither is a tier switched off below. Only tradable tiers are listed.");

		public static readonly LocString CapHelp = new LocString("market.capHelp", "The highest price per map accepted for this tier, before the market tax. 0 leaves the tier unbought.");

		public static readonly LocString NotSet = new LocString("market.notSet", "Not set");

		public static readonly LocString GilFormat = new LocString("market.gilFormat", "%d gil");

		public static readonly LocString ReasonOff = new LocString("market.reason.off", "Market buying is off. Settings, Maps turns it on.");

		public static readonly LocString ReasonUnsupported = new LocString("market.reason.unsupported", "The market board's functions were not found in this game version.");

		public static readonly LocString ReasonFreeTrial = new LocString("market.reason.freeTrial", "Free trial accounts cannot use the market board.");

		public static readonly LocString ReasonInDuty = new LocString("market.reason.inDuty", "The market board cannot be used while you are bound by a duty.");

		public static readonly LocString ReasonStopped = new LocString("market.reason.stopped", "Buying stopped for this run: the game said there was not enough gil.");

		public static readonly LocString ReasonNoCaps = new LocString("market.reason.noCaps", "No enabled, tradable map tier has a price cap. Settings, Maps sets them.");

		public static readonly LocString ReasonAllHeld = new LocString("market.reason.allHeld", "Your bags already hold a map of every tier with a price cap, and only one of each fits.");

		public static readonly LocString ReasonBudgetSpent = new LocString("market.reason.budgetSpent", "The run's market budget is spent.");

		public static readonly LocString ReasonNotEnoughGil = new LocString("market.reason.notEnoughGil", "Not enough gil: a map at its price cap would leave less than the gil to keep.");

		public static readonly LocString ReasonBagFull = new LocString("market.reason.bagFull", "Your bags are full.");

		public static readonly LocString ReasonBoardLocked = new LocString("market.reason.boardLocked", "The chosen market board is out of reach: its city aetheryte is not attuned, or the board is not unlocked yet.");

		public static readonly LocString FailBoard = new LocString("market.fail.board", "The market board could not be reached or opened.");

		public static readonly LocString FailThrottled = new LocString("market.fail.throttled", "The market board kept asking to wait. Try again in a little while.");

		public static readonly LocString FailInterfered = new LocString("market.fail.interfered", "Another search took over the market board.");

		public static readonly LocString FailListingsChanged = new LocString("market.fail.listingsChanged", "The listings kept changing before a purchase went through.");

		public static readonly LocString FailNotLanded = new LocString("market.fail.notLanded", "The game accepted the purchase, but the map never reached your bags.");

		public static readonly LocString FailNoAnswer = new LocString("market.fail.noAnswer", "The market board stopped answering.");

		public static readonly LocString FailNotEnoughGil = new LocString("market.fail.notEnoughGil", "The game says you do not have enough gil for the map.");

		public static readonly LocString FailTimedOut = new LocString("market.fail.timedOut", "It took too long and was stopped.");

		public static readonly LocString FailUnexpected = new LocString("market.fail.unexpected", "An unexpected error stopped it. The Console has the details.");

		public static readonly LocString EmptyNothingUnderCap = new LocString("market.empty.nothingUnderCap", "No map was listed at or under its price cap within the budget.");

		public static readonly LocString ChatStarted = new LocString("market.chat.started", "Heading to the market board.");

		public static readonly LocString ChatBought = new LocString("market.chat.bought", "Bought {0} for {1} gil.");

		public static readonly LocString ChatNoneUnderCap = new LocString("market.chat.noneUnderCap", "No {0} is listed at or under {1} gil.");

		public static readonly LocString ChatCheapestWorld = new LocString("market.chat.cheapestWorld", "{0} is cheapest on {1} at {2} gil; travelling there to buy it.");

		public static readonly LocString ChatThrottledWorld = new LocString("market.chat.throttledWorld", "The market board on {0} kept asking to wait; buying on another world.");

		public static readonly LocString ChatBoughtAhead = new LocString("market.chat.boughtAhead", "Bought a second map ahead; the next map needs no trip to the board.");

		public static readonly LocString ChatOverBudget = new LocString("market.chat.overBudget", "{0} is listed under its cap, but not within the budget and the gil to keep.");

		public static readonly LocString ChatUniqueHeld = new LocString("market.chat.uniqueHeld", "The game says you already have {0}, so this run skips that tier.");

		public static readonly LocString ChatStoppedGil = new LocString("market.chat.stoppedGil", "Not enough gil for the map, so buying stops for this run.");

		public static readonly LocString ChatFailed = new LocString("market.chat.failed", "Could not buy a map. {0}");

		public static readonly LocString ChatNothingBought = new LocString("market.chat.nothingBought", "No map bought. {0}");

		public static readonly LocString ChatRefused = new LocString("market.chat.refused", "Cannot buy a map right now. {0}");

		public static readonly LocString ChatNotTradable = new LocString("market.chat.notTradable", "{0} cannot be bought: it is untradable or an undersea map.");

		public static readonly LocString ChatNoCap = new LocString("market.chat.noCap", "{0} has no price cap. Settings, Maps sets one.");

		public static readonly LocString ChatInBags = new LocString("market.chat.inBags", "{0} is already in your bags, and only one fits.");

		public static readonly LocString BuyMap = new LocString("market.buyMap", "Buy a map");

		public static readonly LocString BuyMapHint = new LocString("market.buyMapHint", "Buy the next map under its price cap on the market board.");

		public static readonly LocString TooltipLooted = new LocString("market.tooltip.looted", "Gil looted");

		public static readonly LocString TooltipSpent = new LocString("market.tooltip.spent", "Gil spent on maps");

		public static readonly LocString TooltipBought = new LocString("market.tooltip.bought", "Maps bought");
	}

	internal static class Progress
	{
		public static readonly LocString PhaseUpkeep = new LocString("progress.phase.upkeep", "Upkeep");
	}

	internal static class Safety
	{
		public static readonly LocString Add = new LocString("safety.add", "Add");

		public static readonly LocString Remove = new LocString("safety.remove", "Remove");

		public static readonly LocString Test = new LocString("safety.test", "Test");

		public static readonly LocString Preview = new LocString("safety.preview", "Preview");

		public static readonly LocString CatRepair = new LocString("safety.cat.repair", "Repair");

		public static readonly LocString CatConsumables = new LocString("safety.cat.consumables", "Consumables");

		public static readonly LocString CatHumanizer = new LocString("safety.cat.humanizer", "Humanizer");

		public static readonly LocString CatPartyInvites = new LocString("safety.cat.partyInvites", "Party invites");

		public static readonly LocString CatGmAlert = new LocString("safety.cat.gmAlert", "GM alert");

		public static readonly LocString RepairTrigger = new LocString("safety.repair.trigger", "Repair trigger");

		public static readonly LocString AutoRepair = new LocString("safety.repair.autoRepair", "Auto-repair gear");

		public static readonly LocString AutoRepairHelp = new LocString("safety.repair.autoRepairHelp", "Between maps, when the lowest equipped item drops to or below the threshold, the plugin runs a repair. At 0% the gear stops working, so keep some margin.");

		public static readonly LocString AutoRepairOff = new LocString("safety.repair.autoRepairOff", "Auto-repair is off. Enable it to configure repair.");

		public static readonly LocString RepairThreshold = new LocString("safety.repair.threshold", "Repair threshold");

		public static readonly LocString RepairThresholdHelp = new LocString("safety.repair.thresholdHelp", "Trips when the worst equipped slot reaches this condition percentage. 20% leaves comfortable margin before the 0% breakdown.");

		public static readonly LocString RepairSource = new LocString("safety.repair.source", "Repair source");

		public static readonly LocString RepairSourceHelp = new LocString("safety.repair.sourceHelp", "How the repair is performed. Self-repair uses Dark Matter from your bag (no travel). NPC repair travels to your Grand Company mender.");

		public static readonly LocString RepairSelfThenNpcName = new LocString("safety.repair.selfThenNpc.name", "Self, then NPC");

		public static readonly LocString RepairSelfThenNpcDetail = new LocString("safety.repair.selfThenNpc.detail", "Use Dark Matter from your bag first; fall back to the Grand Company mender when you run out.");

		public static readonly LocString RepairSelfOnlyName = new LocString("safety.repair.selfOnly.name", "Self only");

		public static readonly LocString RepairSelfOnlyDetail = new LocString("safety.repair.selfOnly.detail", "Repair with Dark Matter from your bag. No travel.");

		public static readonly LocString RepairNpcOnlyName = new LocString("safety.repair.npcOnly.name", "NPC only");

		public static readonly LocString RepairNpcOnlyDetail = new LocString("safety.repair.npcOnly.detail", "Travel to your Grand Company mender (or a custom NPC) and repair there.");

		public static readonly LocString CustomNpc = new LocString("safety.repair.customNpc", "Custom repair NPC");

		public static readonly LocString CustomNpcHelp = new LocString("safety.repair.customNpcHelp", "Optional. Travel to any repair NPC instead of the Grand Company mender. Target the NPC in-game, then click \"Set from target\". Clear to fall back to the GC mender.");

		public static readonly LocString NpcNote = new LocString("safety.repair.npcNote", "NPC repair uses your custom repair NPC if set, otherwise your Grand Company mender, teleporting there when needed. A custom NPC removes the Grand Company requirement.");

		public static readonly LocString NpcSet = new LocString("safety.repair.npcSet", "{0}  ({1})");

		public static readonly LocString NpcNone = new LocString("safety.repair.npcNone", "None: the Grand Company mender is used.");

		public static readonly LocString SetFromTarget = new LocString("safety.repair.setFromTarget", "Set from target");

		public static readonly LocString NoTargetChat = new LocString("safety.repair.noTargetChat", "No target. Target a repair NPC first, then click again.");

		public static readonly LocString NpcSetChat = new LocString("safety.repair.npcSetChat", "Custom repair NPC set: {0} ({1}).");

		public static readonly LocString ConsumablesGroup = new LocString("safety.consumables.group", "Consumables");

		public static readonly LocString AutoConsume = new LocString("safety.consumables.autoConsume", "Auto-consume food & medicine");

		public static readonly LocString AutoConsumeHelp = new LocString("safety.consumables.autoConsumeHelp", "Use food and medicine between maps, at the start of each map and between treasure dungeon rounds to keep their buffs up; Well Fed alone is a free +3% EXP. Items are consumed only when out of combat, and refreshed before the buff runs out.");

		public static readonly LocString AutoConsumeOff = new LocString("safety.consumables.autoConsumeOff", "Auto-consume is off. Enable it to pick items.");

		public static readonly LocString RefreshUnder = new LocString("safety.consumables.refreshUnder", "Refresh when under");

		public static readonly LocString RefreshUnderHelp = new LocString("safety.consumables.refreshUnderHelp", "Re-consume once the buff has fewer than this many minutes left. 0 only re-applies after it fully wears off. A meal lasts 30 minutes.");

		public static readonly LocString RefreshWornOff = new LocString("safety.consumables.refreshWornOff", "only when worn off");

		public static readonly LocString RefreshFormat = new LocString("safety.consumables.refreshFormat", "%d min left");

		public static readonly LocString ConsumablesItems = new LocString("safety.consumables.items", "Items");

		public static readonly LocString AddItem = new LocString("safety.consumables.addItem", "Add an item");

		public static readonly LocString AddItemHelp = new LocString("safety.consumables.addItemHelp", "Pick from the food and medicine in your bag. HQ is used automatically when you have it.");

		public static readonly LocString ActiveItems = new LocString("safety.consumables.activeItems", "Active items");

		public static readonly LocString ActiveItemsHelp = new LocString("safety.consumables.activeItemsHelp", "Each is kept active in order; the next available one is consumed if the first runs out.");

		public static readonly LocString NoneInBag = new LocString("safety.consumables.noneInBag", "No food or medicine in your bag. Stock some, then add it here.");

		public static readonly LocString KindFood = new LocString("safety.consumables.kindFood", "Food");

		public static readonly LocString KindMedicine = new LocString("safety.consumables.kindMedicine", "Medicine");

		public static readonly LocString Added = new LocString("safety.consumables.added", "(added)");

		public static readonly LocString ItemLabel = new LocString("safety.consumables.itemLabel", "{0}  [{1}]{2}");

		public static readonly LocString AlreadyAdded = new LocString("safety.consumables.alreadyAdded", "Already added.");

		public static readonly LocString NoItemsAdded = new LocString("safety.consumables.noItemsAdded", "No items added, so nothing will be consumed.");

		public static readonly LocString WellFed = new LocString("safety.consumables.wellFed", "Well Fed");

		public static readonly LocString Medicated = new LocString("safety.consumables.medicated", "Medicated");

		public static readonly LocString NoneInBagShort = new LocString("safety.consumables.noneInBagShort", "{0}, none in bag");

		public static readonly LocString HumanizerBreaks = new LocString("safety.humanizer.breaks", "Breaks");

		public static readonly LocString HumanizerEnable = new LocString("safety.humanizer.enable", "Take periodic city breaks");

		public static readonly LocString HumanizerEnableHelp = new LocString("safety.humanizer.enableHelp", "Every N maps, teleport to a random selected city and wander around for a few minutes before resuming. Helps you avoid player reports by acting a little more human, useful when you leave the PC running for long sessions and don't want others noticing you digging non-stop.");

		public static readonly LocString HumanizerOff = new LocString("safety.humanizer.off", "City breaks are off. Turn them on to set them up.");

		public static readonly LocString MapsBetween = new LocString("safety.humanizer.mapsBetween", "Maps between breaks");

		public static readonly LocString MapsBetweenHelp = new LocString("safety.humanizer.mapsBetweenHelp", "Take a break after this many finished maps. The count starts over after each break, and whenever a run starts or resumes.");

		public static readonly LocString MapsFormat = new LocString("safety.humanizer.mapsFormat", "%d maps");

		public static readonly LocString BreakLength = new LocString("safety.humanizer.breakLength", "Break length");

		public static readonly LocString BreakLengthHelp = new LocString("safety.humanizer.breakLengthHelp", "A random duration between these two values is rolled for each break.");

		public static readonly LocString MinutesFormat = new LocString("safety.humanizer.minutesFormat", "%d min");

		public static readonly LocString HumanizerWandering = new LocString("safety.humanizer.wandering", "Wandering");

		public static readonly LocString PauseBetween = new LocString("safety.humanizer.pauseBetween", "Pause between walks");

		public static readonly LocString PauseBetweenHelp = new LocString("safety.humanizer.pauseBetweenHelp", "After arriving at each random point, stand still for a random duration in this range before walking somewhere else.");

		public static readonly LocString SecondsFormat = new LocString("safety.humanizer.secondsFormat", "%d s");

		public static readonly LocString WalkDistance = new LocString("safety.humanizer.walkDistance", "Walk distance");

		public static readonly LocString WalkDistanceHelp = new LocString("safety.humanizer.walkDistanceHelp", "Each random destination is rolled this many meters away from your current position. Larger ranges cover more of the city; smaller ranges keep you near the aetheryte.");

		public static readonly LocString MetersFormat = new LocString("safety.humanizer.metersFormat", "%d m");

		public static readonly LocString HumanizerCities = new LocString("safety.humanizer.cities", "Cities");

		public static readonly LocString AllowedCities = new LocString("safety.humanizer.allowedCities", "Allowed cities");

		public static readonly LocString AllowedCitiesHelp = new LocString("safety.humanizer.allowedCitiesHelp", "Tick the cities the plugin is allowed to teleport to. One is picked at random each break. Untick cities you haven't unlocked or don't want visited.");

		public static readonly LocString NoCities = new LocString("safety.humanizer.noCities", "No cities selected, so the Humanizer skips the break and keeps going.");

		public static readonly LocString InvitesDecline = new LocString("safety.invites.decline", "Decline");

		public static readonly LocString AutoDecline = new LocString("safety.invites.autoDecline", "Auto-decline party invites");

		public static readonly LocString AutoDeclineHelp = new LocString("safety.invites.autoDeclineHelp", "While a run is going, automatically decline incoming party invites after a short random delay. Invites that arrive while idle or playing manually are left alone for you to handle.");

		public static readonly LocString AutoDeclineOff = new LocString("safety.invites.autoDeclineOff", "Auto-decline is off. Enable it to configure it.");

		public static readonly LocString DeclineDelay = new LocString("safety.invites.delay", "Decline delay");

		public static readonly LocString DeclineDelayHelp = new LocString("safety.invites.delayHelp", "Wait a random time in this range before declining, so it looks like you noticed the popup and dismissed it yourself.");

		public static readonly LocString InvitesReply = new LocString("safety.invites.reply", "Reply");

		public static readonly LocString SendReply = new LocString("safety.invites.sendReply", "Send a reply");

		public static readonly LocString SendReplyHelp = new LocString("safety.invites.sendReplyHelp", "After declining, send a chat message so it reads like a polite human brush-off rather than an instant silent decline.");

		public static readonly LocString ReplyChannel = new LocString("safety.invites.channel", "Reply channel");

		public static readonly LocString ReplyChannelHelp = new LocString("safety.invites.channelHelp", "Where the message goes. \"Tell inviter\" whispers the person who invited you. Ignored when your message starts with a slash command.");

		public static readonly LocString ChannelTellName = new LocString("safety.invites.channelTell.name", "Tell inviter");

		public static readonly LocString ChannelTellDetail = new LocString("safety.invites.channelTell.detail", "Whisper the person who invited you.");

		public static readonly LocString ChannelSayName = new LocString("safety.invites.channelSay.name", "Say");

		public static readonly LocString ChannelSayDetail = new LocString("safety.invites.channelSay.detail", "Local /say, heard by players near you.");

		public static readonly LocString ChannelYellName = new LocString("safety.invites.channelYell.name", "Yell");

		public static readonly LocString ChannelYellDetail = new LocString("safety.invites.channelYell.detail", "Zone-wide /yell.");

		public static readonly LocString ReplyMessage = new LocString("safety.invites.message", "Reply message");

		public static readonly LocString ReplyMessageHelp = new LocString("safety.invites.messageHelp", "Use {name} for the inviter's character name and {world} for their home world. If the message begins with \"/\", it's sent verbatim as a command (e.g. /tell {name}@{world} busy right now!).");

		public static readonly LocString ReplyMessageHint = new LocString("safety.invites.messageHint", "Sorry {name}, I'm busy right now!");

		public static readonly LocString GmAlerts = new LocString("safety.gm.alerts", "Alerts");

		public static readonly LocString GmStopRun = new LocString("safety.gm.stopRun", "Stop the run");

		public static readonly LocString GmStopRunHelp = new LocString("safety.gm.stopRunHelp", "Halt automation immediately when a GM appears nearby. Strongly recommended; the rest of the alerts are useless if the bot keeps going.");

		public static readonly LocString GmToast = new LocString("safety.gm.toast", "Toast notification");

		public static readonly LocString GmToastHelp = new LocString("safety.gm.toastHelp", "Pop a Dalamud toast: \"GM <name> is nearby!\"");

		public static readonly LocString GmChat = new LocString("safety.gm.chat", "Chat alert");

		public static readonly LocString GmChatHelp = new LocString("safety.gm.chatHelp", "Print a red chat warning into your local log.");

		public static readonly LocString GmSound = new LocString("safety.gm.sound", "Sound beeps");

		public static readonly LocString GmSoundHelp = new LocString("safety.gm.soundHelp", "Plays a series of system beeps through your speakers. Loud enough to grab your attention if you're tabbed away.");

		public static readonly LocString BeepCount = new LocString("safety.gm.beepCount", "Beep count");

		public static readonly LocString BeepCountHelp = new LocString("safety.gm.beepCountHelp", "How many beeps to play in the burst.");

		public static readonly LocString BeepCountFormat = new LocString("safety.gm.beepCountFormat", "%d beeps");

		public static readonly LocString BeepLength = new LocString("safety.gm.beepLength", "Beep length");

		public static readonly LocString BeepLengthHelp = new LocString("safety.gm.beepLengthHelp", "How long each beep lasts.");

		public static readonly LocString BeepLengthFormat = new LocString("safety.gm.beepLengthFormat", "%d ms each");

		public static readonly LocString BeepPitch = new LocString("safety.gm.beepPitch", "Beep pitch");

		public static readonly LocString BeepPitchHelp = new LocString("safety.gm.beepPitchHelp", "Tone frequency of each beep.");

		public static readonly LocString BeepPitchFormat = new LocString("safety.gm.beepPitchFormat", "%d Hz");

		public static readonly LocString GmActions = new LocString("safety.gm.actions", "Actions");

		public static readonly LocString GmCommands = new LocString("safety.gm.commands", "Custom commands");

		public static readonly LocString GmCommandsHelp = new LocString("safety.gm.commandsHelp", "Chat commands to run when a GM is spotted. Useful for things like /logout, /sh stay calm, or a macro.");

		public static readonly LocString GmKill = new LocString("safety.gm.kill", "Kill the game");

		public static readonly LocString GmKillHelp = new LocString("safety.gm.killHelp", "Hard-terminate the game process via /xlkill. The last-resort option; no goodbyes, no cutscene, no logout. You'll get a disconnect.");

		public static readonly LocString NoCommands = new LocString("safety.gm.noCommands", "No commands queued.");
	}

	internal static class Session
	{
		public static readonly LocString AutoResume = new LocString("session.autoResume", "Auto-resume on fault");

		public static readonly LocString AutoResumeHelp = new LocString("session.autoResumeHelp", "If the treasure run hits an unexpected error and stops, restart it automatically (up to 3 times in 5 minutes) instead of ending it. Turn it off if you would rather have faults end the run.");
	}

	internal static class Spot
	{
		public static readonly LocString Unresolved = new LocString("spot.unresolved", "A deciphered map is held, but its dig spot could not be read. /atm spot writes the details to the console.");

		public static readonly LocString Coordinates = new LocString("spot.coordinates", "X {0}  Y {1}");

		public static readonly LocString Party = new LocString("spot.party", "Party");

		public static readonly LocString PartySolo = new LocString("spot.partySolo", "Solo map, 1 player");

		public static readonly LocString PartyGroup = new LocString("spot.partyGroup", "Up to {0} players");

		public static readonly LocString FullPartyHint = new LocString("spot.fullPartyHint", "Tuned for a full party");

		public static readonly LocString Portal = new LocString("spot.portal", "Portal");

		public static readonly LocString PortalAvailable = new LocString("spot.portalAvailable", "Can open a portal");

		public static readonly LocString Flying = new LocString("spot.flying", "Flying");

		public static readonly LocString FlyingUnlocked = new LocString("spot.flyingUnlocked", "Unlocked in this zone");

		public static readonly LocString FlyingLocked = new LocString("spot.flyingLocked", "Not unlocked in this zone yet");

		public static readonly LocString Flag = new LocString("spot.flag", "Flag on map");

		public static readonly LocString FlagHint = new LocString("spot.flagHint", "Place the map flag on the dig spot and open the map.");

		public static readonly LocString GoTo = new LocString("spot.goto", "Go to spot");

		public static readonly LocString GoToHint = new LocString("spot.gotoHint", "Travel to the dig spot and land on it.");

		public static readonly LocString ChatNone = new LocString("spot.chat.none", "No deciphered map is held. Decipher a timeworn map first.");

		public static readonly LocString ChatHeld = new LocString("spot.chat.held", "{0}: the dig spot is in {1}, X {2} Y {3}.");

		public static readonly LocString ChatUnresolved = new LocString("spot.chat.unresolved", "The held map (rank {0}, spot {1}) has no readable dig spot. The console has the details.");

		public static readonly LocString ChatFlagged = new LocString("spot.chat.flagged", "Map flag placed on the dig spot in {0}, X {1} Y {2}.");

		public static readonly LocString ChatFlagFailed = new LocString("spot.chat.flagFailed", "Could not place the map flag right now.");

		public static readonly LocString ChatTiers = new LocString("spot.chat.tiers", "Listed {0} map tiers in the console. /atm log opens it.");

		public static readonly LocString ChatShared = new LocString("spot.chat.shared", "Dig spot sent to party chat: {0} in {1}.");

		public static readonly LocString ChatShareFailed = new LocString("spot.chat.shareFailed", "Could not send the dig spot to party chat.");

		public static readonly LocString ChatShareNotInParty = new LocString("spot.chat.shareNotInParty", "You are not in a party, so there is nowhere to send the dig spot.");
	}

	internal static class Work
	{
		public static readonly LocString StartTreasure = new LocString("work.startTreasure", "Start treasure hunt");

		public static readonly LocString StartWork = new LocString("work.startWork", "Start work");

		public static readonly LocString StartWorkHint = new LocString("work.startWorkHint", "What era is it to still do this by hand?");

		public static readonly LocString ChatStarted = new LocString("work.chat.started", "Work mode on: following dig spots shared in party chat.");

		public static readonly LocString ChatNoMatch = new LocString("work.chat.noMatch", "Could not match {0}'s shared spot to a known dig location; ignoring it.");

		public static readonly LocString Waiting = new LocString("work.waiting", "Waiting for a shared dig spot");

		public static readonly LocString StatusWaitCoord = new LocString("work.status.waitCoord", "Waiting for a shared dig spot");

		public static readonly LocString StatusToSpot = new LocString("work.status.toSpot", "Heading to the shared dig spot");

		public static readonly LocString StatusSpotWait = new LocString("work.status.spotWait", "Waiting for the treasure hunt at the dig spot");

		public static readonly LocString StatusSpotFight = new LocString("work.status.spotFight", "Fighting at the dig spot");

		public static readonly LocString StatusHuntFight = new LocString("work.status.huntFight", "Fighting the treasure hunt");

		public static readonly LocString StatusHuntWait = new LocString("work.status.huntWait", "Treasure hunt: waiting for the next fight");

		public static readonly LocString StatusDungeonFight = new LocString("work.status.dungeonFight", "Fighting inside the vault");

		public static readonly LocString StatusDungeonWait = new LocString("work.status.dungeonWait", "Vault: waiting for the next wave");

		public static readonly LocString StatusVaultDone = new LocString("work.status.vaultDone", "Vault cleared: waiting for the coffer");

		public static readonly LocString StatusFeverSacks = new LocString("work.status.feverSacks", "Fever dream: picking up sacks");

		public static readonly LocString SpotsLabel = new LocString("work.spots", "Spots worked");

		public static readonly LocString Roll = new LocString("work.roll", "Work loot roll");

		public static readonly LocString RollHelp = new LocString("work.rollHelp", "Need/Greed choice used for loot rolled during work mode. The treasure-hunt roll setting is ignored while working.");

		public static readonly LocString LogTitle = new LocString("work.log.title", "Work log");

		public static readonly LocString LogEmpty = new LocString("work.log.empty", "No work spots answered yet.");

		public static readonly LocString LogColTime = new LocString("work.log.colTime", "Time");

		public static readonly LocString LogColSender = new LocString("work.log.colSender", "From");

		public static readonly LocString LogColZone = new LocString("work.log.colZone", "Zone");

		public static readonly LocString LogColGil = new LocString("work.log.colGil", "Gil");
	}

	internal static class Stats
	{
		public static readonly LocString Title = new LocString("stats.title", "By map");

		public static readonly LocString Prices = new LocString("stats.prices", "Lowest listings on {0}, from Universalis");

		public static readonly LocString PricesOff = new LocString("stats.pricesOff", "Turn on General > Behavior > Estimate loot prices to see what the loot is worth.");

		public static readonly LocString PricesLoading = new LocString("stats.pricesLoading", "Fetching prices from Universalis…");

		public static readonly LocPlural Maps = new LocPlural("stats.maps", "{0} map", "{0} maps");

		public static readonly LocPlural Dungeons = new LocPlural("stats.dungeons", "{0} dungeon", "{0} dungeons");

		public static readonly LocString Floor = new LocString("stats.floor", "Floor {0} ×{1}");

		public static readonly LocString Worth = new LocString("stats.worth", "Worth {0}");

		public static readonly LocString LootValue = new LocString("stats.lootValue", "Rare loot, estimated at today's prices");
	}
}
