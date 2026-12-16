using System;
using System.Net.Http;

namespace ShiroAutoTreasureMaps.Core.Market;

internal static class Universalis
{
	private const int RequestTimeoutSeconds = 10;

	private static readonly HttpClient client = CreateClient();

	internal static HttpClient Client => client;

	private static HttpClient CreateClient()
	{
		HttpClient httpClient = new HttpClient();
		httpClient.Timeout = TimeSpan.FromSeconds(10L);
		httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("ShiroAutoTreasureMaps (Dalamud plugin)");
		return httpClient;
	}
}
