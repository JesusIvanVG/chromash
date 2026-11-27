using Godot;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

/// <summary>
/// Cliente de Marcadores Online (Supabase PostgREST API v1) con soporte offline y caché local automática (Sprint 4).
/// </summary>
public static class SupabaseManager
{
	private const string DefaultSupabaseUrl = "https://izswzanoypsvccrakxpi.supabase.co";
	private const string DefaultAnonKey = "sb_publishable_chromash_public_anon_key";
	private const string ConfigPath = "user://supabase.cfg";
	private const string CachePath = "user://leaderboards_cache.cfg";

	private static readonly System.Net.Http.HttpClient _httpClient = new System.Net.Http.HttpClient
	{
		Timeout = TimeSpan.FromSeconds(4)
	};

	public static bool LastSyncOnline { get; private set; } = false;

	public class LeaderboardEntry
	{
		[JsonPropertyName("player_id")]
		public string PlayerId { get; set; } = "";

		[JsonPropertyName("level_index")]
		public int LevelIndex { get; set; } = 0;

		[JsonPropertyName("player_name")]
		public string PlayerName { get; set; } = "Jugador";

		[JsonPropertyName("best_progress")]
		public int BestProgress { get; set; } = 0;

		[JsonPropertyName("score")]
		public int Score { get; set; } = 0;

		[JsonPropertyName("active_skin")]
		public string ActiveSkin { get; set; } = "Smile";

		[JsonPropertyName("updated_at")]
		public string UpdatedAt { get; set; } = "";
	}

	private static (string url, string key) GetCredentials()
	{
		string url = DefaultSupabaseUrl;
		string key = DefaultAnonKey;

		var cfg = new ConfigFile();
		if (cfg.Load(ConfigPath) == Error.Ok)
		{
			url = (string)cfg.GetValue("supabase", "url", DefaultSupabaseUrl);
			key = (string)cfg.GetValue("supabase", "anon_key", DefaultAnonKey);
		}
		return (url.TrimEnd('/'), key.Trim());
	}

	public static void SubmitScoreFireAndForget(int levelIndex, int bestProgress, int score)
	{
		SaveLocalCacheEntry(new LeaderboardEntry
		{
			PlayerId = GameManager.PlayerId,
			LevelIndex = levelIndex,
			PlayerName = string.IsNullOrWhiteSpace(GameManager.PlayerName) ? "Jugador" : GameManager.PlayerName,
			BestProgress = bestProgress,
			Score = score,
			ActiveSkin = GameManager.ActiveSkin,
			UpdatedAt = DateTime.UtcNow.ToString("o")
		});

		_ = Task.Run(async () =>
		{
			await SubmitScoreAsync(levelIndex, bestProgress, score);
		});
	}

	public static async Task<bool> SubmitScoreAsync(int levelIndex, int bestProgress, int score)
	{
		GameManager.EnsureLoaded();
		var entry = new LeaderboardEntry
		{
			PlayerId = GameManager.PlayerId,
			LevelIndex = levelIndex,
			PlayerName = string.IsNullOrWhiteSpace(GameManager.PlayerName) ? "Jugador" : GameManager.PlayerName,
			BestProgress = Mathf.Clamp(bestProgress, 0, 100),
			Score = Math.Max(0, score),
			ActiveSkin = GameManager.ActiveSkin,
			UpdatedAt = DateTime.UtcNow.ToString("o")
		};

		SaveLocalCacheEntry(entry);

		try
		{
			var (url, key) = GetCredentials();
			string endpoint = $"{url}/rest/v1/leaderboards?on_conflict=player_id,level_index";

			var payload = new Dictionary<string, object>
			{
				["player_id"] = entry.PlayerId,
				["level_index"] = entry.LevelIndex,
				["player_name"] = entry.PlayerName.Length > 24 ? entry.PlayerName.Substring(0, 24) : entry.PlayerName,
				["best_progress"] = entry.BestProgress,
				["score"] = entry.Score,
				["active_skin"] = entry.ActiveSkin,
				["updated_at"] = entry.UpdatedAt
			};

			string json = JsonSerializer.Serialize(payload);
			using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
			req.Headers.Add("apikey", key);
			req.Headers.Add("Authorization", $"Bearer {key}");
			req.Headers.Add("Prefer", "resolution=merge-duplicates,return=minimal");
			req.Content = new StringContent(json, Encoding.UTF8, "application/json");

			using var resp = await _httpClient.SendAsync(req);
			LastSyncOnline = resp.IsSuccessStatusCode;
			return resp.IsSuccessStatusCode;
		}
		catch
		{
			LastSyncOnline = false;
			return false;
		}
	}

	public static async Task<List<LeaderboardEntry>> FetchLeaderboardAsync(int levelIndex)
	{
		GameManager.EnsureLoaded();

		try
		{
			var (url, key) = GetCredentials();
			string endpoint = $"{url}/rest/v1/leaderboards?level_index=eq.{levelIndex}&order=best_progress.desc,score.desc&limit=20";

			using var req = new HttpRequestMessage(HttpMethod.Get, endpoint);
			req.Headers.Add("apikey", key);
			req.Headers.Add("Authorization", $"Bearer {key}");

			using var resp = await _httpClient.SendAsync(req);
			if (resp.IsSuccessStatusCode)
			{
				string body = await resp.Content.ReadAsStringAsync();
				var remoteList = JsonSerializer.Deserialize<List<LeaderboardEntry>>(body);
				if (remoteList != null && remoteList.Count > 0)
				{
					LastSyncOnline = true;
					foreach (var item in remoteList)
					{
						SaveLocalCacheEntry(item);
					}
					return MergeWithLocalAndSeeds(levelIndex, remoteList);
				}
			}
		}
		catch
		{
			// Modo offline transparente
		}

		LastSyncOnline = false;
		return MergeWithLocalAndSeeds(levelIndex, new List<LeaderboardEntry>());
	}

	private static void SaveLocalCacheEntry(LeaderboardEntry entry)
	{
		try
		{
			var cfg = new ConfigFile();
			cfg.Load(CachePath);
			string section = $"lvl_{entry.LevelIndex}";
			string json = JsonSerializer.Serialize(entry);
			cfg.SetValue(section, entry.PlayerId, json);
			cfg.Save(CachePath);
		}
		catch
		{
			// Ignorar errores de E/S concurrentes
		}
	}

	private static List<LeaderboardEntry> MergeWithLocalAndSeeds(int levelIndex, List<LeaderboardEntry> baseList)
	{
		var byPlayer = new Dictionary<string, LeaderboardEntry>();
		foreach (var item in baseList)
		{
			if (!string.IsNullOrEmpty(item.PlayerId))
			{
				byPlayer[item.PlayerId] = item;
			}
		}

		// Cargar entradas locales guardadas
		var cfg = new ConfigFile();
		if (cfg.Load(CachePath) == Error.Ok)
		{
			string section = $"lvl_{levelIndex}";
			if (cfg.HasSection(section))
			{
				foreach (string key in cfg.GetSectionKeys(section))
				{
					string raw = (string)cfg.GetValue(section, key, "");
					if (!string.IsNullOrEmpty(raw))
					{
						try
						{
							var entry = JsonSerializer.Deserialize<LeaderboardEntry>(raw);
							if (entry != null && !byPlayer.ContainsKey(entry.PlayerId))
							{
								byPlayer[entry.PlayerId] = entry;
							}
						}
						catch { }
					}
				}
			}
		}

		// Asegurar que el jugador actual aparezca siempre con su progreso real
		int myProgress = levelIndex == 99 ? (GameManager.BestEndlessScore > 0 ? 100 : 0) : GameManager.GetBestProgress(levelIndex);
		int myScore = levelIndex == 99 ? GameManager.BestEndlessScore : myProgress * 12;
		byPlayer[GameManager.PlayerId] = new LeaderboardEntry
		{
			PlayerId = GameManager.PlayerId,
			LevelIndex = levelIndex,
			PlayerName = $"{GameManager.PlayerName} (Tú)",
			BestProgress = myProgress,
			Score = myScore,
			ActiveSkin = GameManager.ActiveSkin
		};

		// Rivales de referencia para que la tabla nunca luzca vacía en modo offline
		var seeds = new[]
		{
			new LeaderboardEntry { PlayerId = "bot_nova", LevelIndex = levelIndex, PlayerName = "NovaDash", BestProgress = 100, Score = 1420 - levelIndex * 35, ActiveSkin = "Crown" },
			new LeaderboardEntry { PlayerId = "bot_cyber", LevelIndex = levelIndex, PlayerName = "CyberVortex", BestProgress = 92, Score = 1150 - levelIndex * 25, ActiveSkin = "Cyberpunk" },
			new LeaderboardEntry { PlayerId = "bot_glitch", LevelIndex = levelIndex, PlayerName = "GlitchRunner", BestProgress = 78, Score = 940 - levelIndex * 20, ActiveSkin = "Glitch" },
			new LeaderboardEntry { PlayerId = "bot_pixel", LevelIndex = levelIndex, PlayerName = "NeonSamurai", BestProgress = 64, Score = 760 - levelIndex * 15, ActiveSkin = "Samurai" },
			new LeaderboardEntry { PlayerId = "bot_acid", LevelIndex = levelIndex, PlayerName = "AcidPulse", BestProgress = 45, Score = 510 - levelIndex * 10, ActiveSkin = "Acid" }
		};

		foreach (var s in seeds)
		{
			if (!byPlayer.ContainsKey(s.PlayerId))
			{
				byPlayer[s.PlayerId] = s;
			}
		}

		var result = new List<LeaderboardEntry>(byPlayer.Values);
		result.Sort((a, b) =>
		{
			int cmp = b.BestProgress.CompareTo(a.BestProgress);
			return cmp != 0 ? cmp : b.Score.CompareTo(a.Score);
		});
		return result;
	}
}
