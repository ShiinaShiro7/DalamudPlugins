using System;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Dalamud.Game.Chat;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Work;

/// <summary>
/// 从小队聊天中解析出的挖掘地点链接（移植自 SATMworker）。
/// </summary>
internal readonly record struct DigSpotLink(
	uint TerritoryId,
	Vector3 WorldPos,
	bool HasWorldPos,
	uint MapId,
	int RawX,
	int RawY,
	string Sender);

/// <summary>
/// 监听小队/跨世界小队频道里的挖掘点分享（/p &lt;flag&gt; 地图链接，或旧版 W:x,y,z 文本），
/// 只保留最新一条供打工任务消费。
/// </summary>
internal sealed class PartySpotWatcher : IDisposable
{
	private static readonly Regex WorldCoordPattern = new(
		@"W:(-?\d+(?:\.\d+)?),(-?\d+(?:\.\d+)?),(-?\d+(?:\.\d+)?)",
		RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly Regex TerritoryPattern = new(
		@"T:(\d+)",
		RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private readonly object gate = new object();
	private DigSpotLink? latest;
	private long latestAtMs;
	private bool subscribed;

	public void Start()
	{
		if (subscribed)
		{
			return;
		}
		Svc.Chat.ChatMessage += OnChatMessage;
		subscribed = true;
	}

	public void Dispose()
	{
		if (subscribed)
		{
			Svc.Chat.ChatMessage -= OnChatMessage;
			subscribed = false;
		}
	}

	/// <summary>
	/// 取走最新一条挖掘点（取走后清空）。打工模式只跟最新坐标。
	/// </summary>
	public bool TryTakeLatest(out DigSpotLink link)
	{
		lock (gate)
		{
			if (latest.HasValue)
			{
				link = latest.GetValueOrDefault();
				latest = null;
				return true;
			}
		}
		link = default;
		return false;
	}

	/// <summary>
	/// 是否已有待处理坐标（不取走）。
	/// </summary>
	public bool HasPending
	{
		get { lock (gate) { return latest.HasValue; } }
	}

	private void OnChatMessage(IHandleableChatMessage message)
	{
		try
		{
			string? selfName = Svc.Objects.LocalPlayer?.Name.TextValue;
			if (TryParse(message, selfName, out DigSpotLink link))
			{
				lock (gate)
				{
					latest = link;
					latestAtMs = Environment.TickCount64;
				}
			}
		}
		catch
		{
		}
	}

	private static bool TryParse(IHandleableChatMessage message, string? selfName, out DigSpotLink link)
	{
		link = default;
		if (message.LogKind != XivChatType.Party && message.LogKind != XivChatType.CrossParty)
		{
			return false;
		}
		string sender = message.OriginalSender.ExtractText();
		if (!string.IsNullOrEmpty(selfName) && string.Equals(sender, selfName, StringComparison.Ordinal))
		{
			return false;
		}
		MapLinkPayload? mapLink = null;
		var text = new StringBuilder();
		foreach (var payload in message.Message.Payloads)
		{
			switch (payload)
			{
				case MapLinkPayload mlp:
					mapLink = mlp;
					break;
				case TextPayload tp when !string.IsNullOrEmpty(tp.Text):
					text.Append(tp.Text);
					break;
			}
		}
		string allText = text.ToString();
		uint territoryId = 0;
		Match territoryMatch = TerritoryPattern.Match(allText);
		if (territoryMatch.Success && uint.TryParse(territoryMatch.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint parsedTerritory))
		{
			territoryId = parsedTerritory;
		}
		Vector3 worldPos = default;
		bool hasWorldPos = false;
		Match coordMatch = WorldCoordPattern.Match(allText);
		if (coordMatch.Success
			&& float.TryParse(coordMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float wx)
			&& float.TryParse(coordMatch.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float wy)
			&& float.TryParse(coordMatch.Groups[3].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float wz))
		{
			worldPos = new Vector3(wx, wy, wz);
			hasWorldPos = true;
		}
		uint mapId = 0;
		int rawX = 0;
		int rawY = 0;
		if (mapLink != null)
		{
			if (territoryId == 0)
			{
				territoryId = mapLink.TerritoryType.RowId;
			}
			mapId = mapLink.Map.RowId;
			rawX = mapLink.RawX;
			rawY = mapLink.RawY;
		}
		if ((!hasWorldPos && mapLink == null) || territoryId == 0)
		{
			return false;
		}
		link = new DigSpotLink(territoryId, worldPos, hasWorldPos, mapId, rawX, rawY, sender);
		return true;
	}
}
