using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ECommons.Automation;

namespace ShiroAutoTreasureMaps.Core.Tasks;

public sealed class AutoAfterRun(AfterRunAction action, string postRunCommands) : AutoCommon
{
	private const int ConfirmationWaitMs = 6000;

	private const int PreCommandSettleMs = 800;

	private const int LogoutAttempts = 2;

	private const string LogoutCommand = "/logout";

	private const string CloseGameCommand = "/xlkill";

	private readonly AfterRunAction action = action;

	private readonly string postRunCommands = postRunCommands;

	protected override async Task Execute()
	{
		try
		{
			await FinishRun();
		}
		finally
		{
			ReleaseCombatMovement("after-run");
		}
	}

	private async Task FinishRun()
	{
		if (!(await WaitUntilSafeToFinish("after-run")))
		{
			if (!CancelToken.IsCancellationRequested)
			{
				Warn($"After-run chat commands and {action} skipped: no safe moment (combat, casting, or a zone change) within {20}s.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoAfterRun.cs");
			}
		}
		else
		{
			await SendPostRunCommands(postRunCommands);
			switch (action)
			{
			case AfterRunAction.Logout:
				await LogOut();
				break;
			case AfterRunAction.CloseGame:
				await CloseGame();
				break;
			}
		}
	}

	private async Task LogOut()
	{
		Status = "Logging out";
		for (int attempt = 1; attempt <= 2; attempt++)
		{
			await DelayMs(800);
			if (CancelToken.IsCancellationRequested)
			{
				return;
			}
			Diag($"After-run: sending {"/logout"} (attempt {attempt}/{2}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoAfterRun.cs");
			Chat.ExecuteCommand("/logout");
			if (await WaitUntilTimed(DialogDriver.ConfirmationOpen, 6000, $"logout-confirmation#{attempt}") && DialogDriver.Confirm())
			{
				Diag("After-run: logout confirmation accepted.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoAfterRun.cs");
				return;
			}
		}
		if (!CancelToken.IsCancellationRequested)
		{
			Warn($"After-run: the logout confirmation was not accepted after {2} tries; the character may still be logged in.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoAfterRun.cs");
		}
	}

	private async Task CloseGame()
	{
		Status = "Closing the game";
		await DelayMs(800);
		if (!CancelToken.IsCancellationRequested)
		{
			Diag("After-run: closing the game with /xlkill.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoAfterRun.cs");
			Chat.ExecuteCommand("/xlkill");
		}
	}
}
