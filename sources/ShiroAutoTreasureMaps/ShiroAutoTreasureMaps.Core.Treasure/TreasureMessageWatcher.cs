using System;
using System.Globalization;
using ShiroAutoTreasureMaps.Core.Dungeon;
using Dalamud.Game.Chat;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal sealed class TreasureMessageWatcher : IDisposable
{
	private const int Capacity = 128;

	private const string NotAnInteger = "-";

	private readonly object gate = new object();

	private readonly TreasureMessage[] ring = new TreasureMessage[128];

	private readonly TreasureCatalog catalog;

	private int next;

	private int count;

	public static long Now => Environment.TickCount64;

	public TreasureMessageWatcher(TreasureCatalog catalog)
	{
		this.catalog = catalog;
		Svc.Chat.LogMessage += OnLogMessage;
	}

	public void Dispose()
	{
		Svc.Chat.LogMessage -= OnLogMessage;
	}

	public bool ArrivedSince(uint logMessageId, long sinceMs)
	{
		TreasureMessage message;
		return TryGetLatest(new ReadOnlySpan<uint>((uint)logMessageId), sinceMs, out message);
	}

	public bool TryGetLatest(uint logMessageId, long sinceMs, out TreasureMessage message)
	{
		return TryGetLatest(new ReadOnlySpan<uint>((uint)logMessageId), sinceMs, out message);
	}

	public int CountSince(uint logMessageId, long sinceMs)
	{
		return CountSince(new ReadOnlySpan<uint>((uint)logMessageId), sinceMs);
	}

	public int CountSince(ReadOnlySpan<uint> logMessageIds, long sinceMs)
	{
		int num = 0;
		lock (gate)
		{
			for (int i = 1; i <= count; i++)
			{
				TreasureMessage treasureMessage = ring[(next - i + 128) % 128];
				if (treasureMessage.AtMs < sinceMs)
				{
					break;
				}
				if (logMessageIds.Contains(treasureMessage.Id))
				{
					num++;
				}
			}
		}
		return num;
	}

	public int MaxParameterSince(ReadOnlySpan<uint> logMessageIds, long sinceMs, int parameterIndex)
	{
		int num = 0;
		lock (gate)
		{
			for (int i = 1; i <= count; i++)
			{
				TreasureMessage treasureMessage = ring[(next - i + 128) % 128];
				if (treasureMessage.AtMs < sinceMs)
				{
					break;
				}
				if (logMessageIds.Contains(treasureMessage.Id) && treasureMessage.TryGetParameter(parameterIndex, out var value) && value > num)
				{
					num = value;
				}
			}
		}
		return num;
	}

	public bool TryGetLatest(ReadOnlySpan<uint> logMessageIds, long sinceMs, out TreasureMessage message)
	{
		lock (gate)
		{
			for (int i = 1; i <= count; i++)
			{
				TreasureMessage treasureMessage = ring[(next - i + 128) % 128];
				if (treasureMessage.AtMs < sinceMs)
				{
					break;
				}
				if (logMessageIds.Contains(treasureMessage.Id))
				{
					message = treasureMessage;
					return true;
				}
			}
		}
		message = default;
		return false;
	}

	private void OnLogMessage(ILogMessage logMessage)
	{
		uint logMessageId = logMessage.LogMessageId;
		string text = TreasureLogMessages.NameOf(logMessageId) ?? DungeonLogMessages.NameOf(logMessageId);
		if (text == null)
		{
			return;
		}
		TreasureMessage message = Capture(logMessage, logMessageId);
		if (!TreasureLogMessages.NamesAnItem(logMessageId) || NamesTimewornMap(in message))
		{
			lock (gate)
			{
				ring[next] = message;
				next = (next + 1) % 128;
				count = Math.Min(count + 1, 128);
			}
			RunLog.Debug($"Game message {logMessageId} {text}: parameters {Describe(in message, 0)}, {Describe(in message, 1)}, {Describe(in message, 2)}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Treasure\\TreasureMessageWatcher.cs");
		}
	}

	private bool NamesTimewornMap(in TreasureMessage message)
	{
		TreasureTier tier;
		if (message.TryGetParameter(0, out var value))
		{
			return catalog.TryGetByTimewornItem((uint)value, out tier);
		}
		return false;
	}

	private static TreasureMessage Capture(ILogMessage logMessage, uint logMessageId)
	{
		Span<int> span = stackalloc int[3];
		int num = 0;
		int num2 = Math.Min(logMessage.ParameterCount, 3);
		for (int i = 0; i < num2; i++)
		{
			if (logMessage.TryGetIntParameter(i, out var value))
			{
				span[i] = value;
				num |= 1 << i;
			}
		}
		return new TreasureMessage(logMessageId, Now, span[0], span[1], span[2], (byte)num);
	}

	private static string Describe(in TreasureMessage message, int index)
	{
		if (!message.TryGetParameter(index, out var value))
		{
			return "-";
		}
		return value.ToString(CultureInfo.InvariantCulture);
	}
}
