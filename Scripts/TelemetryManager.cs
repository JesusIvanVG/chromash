using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Sistema de Telemetría de Dificultad y Mapas de Calor (Heatmaps) por columna y causa de muerte (Sprint 6).
/// Persiste los eventos en user://telemetry_heatmap.cfg para ajuste de balance de niveles y visualización en UI.
/// </summary>
public static class TelemetryManager
{
	private const string TelemetryPath = "user://telemetry_heatmap.cfg";
	private static bool _loaded = false;

	// levelIndex -> (colX -> count)
	private static readonly Dictionary<int, Dictionary<int, int>> _columnDeaths = new Dictionary<int, Dictionary<int, int>>();
	// causeOfDeath -> count
	private static readonly Dictionary<string, int> _causeCounts = new Dictionary<string, int>();

	public struct DeathHotspot
	{
		public int ColumnX;
		public int Deaths;
		public int ApproxMeters;
	}

	public static void EnsureLoaded()
	{
		if (_loaded) return;
		_loaded = true;
		_columnDeaths.Clear();
		_causeCounts.Clear();

		var config = new ConfigFile();
		if (config.Load(TelemetryPath) != Error.Ok) return;

		for (int lvl = 0; lvl <= 10; lvl++)
		{
			string sec = $"level_{lvl}";
			if (!config.HasSection(sec)) continue;
			var dict = config.GetValue(sec, "columns", new Godot.Collections.Dictionary<int, int>()).AsGodotDictionary<int, int>();
			var map = new Dictionary<int, int>();
			foreach (var kv in dict)
			{
				map[kv.Key] = kv.Value;
			}
			_columnDeaths[lvl] = map;
		}

		if (config.HasSection("causes"))
		{
			foreach (string key in config.GetSectionKeys("causes"))
			{
				_causeCounts[key] = (int)config.GetValue("causes", key, 0);
			}
		}
	}

	public static void RecordDeath(int levelIndex, int colX, int rowY, string causeOfDeath, string playerColor, int progressPercent)
	{
		EnsureLoaded();

		int safeLevel = GameManager.IsEndlessMode ? 99 : Math.Clamp(levelIndex, 0, 10);
		int safeCol = Math.Max(0, colX);

		if (!_columnDeaths.TryGetValue(safeLevel, out var map))
		{
			map = new Dictionary<int, int>();
			_columnDeaths[safeLevel] = map;
		}
		map[safeCol] = map.TryGetValue(safeCol, out int prev) ? prev + 1 : 1;

		string causeKey = string.IsNullOrWhiteSpace(causeOfDeath) ? "Obstacle" : causeOfDeath;
		_causeCounts[causeKey] = _causeCounts.TryGetValue(causeKey, out int prevCause) ? prevCause + 1 : 1;

		SaveTelemetry();
	}

	private static void SaveTelemetry()
	{
		var config = new ConfigFile();
		foreach (var lvlKv in _columnDeaths)
		{
			string sec = $"level_{lvlKv.Key}";
			var gDict = new Godot.Collections.Dictionary<int, int>();
			foreach (var colKv in lvlKv.Value)
			{
				gDict[colKv.Key] = colKv.Value;
			}
			config.SetValue(sec, "columns", gDict);
		}

		foreach (var causeKv in _causeCounts)
		{
			config.SetValue("causes", causeKv.Key, causeKv.Value);
		}

		config.Save(TelemetryPath);
	}

	public static int GetColumnDeathCount(int levelIndex, int colX)
	{
		EnsureLoaded();
		if (_columnDeaths.TryGetValue(levelIndex, out var map) && map.TryGetValue(colX, out int count))
		{
			return count;
		}
		return 0;
	}

	public static List<DeathHotspot> GetTopHotspots(int levelIndex, int maxCount = 6)
	{
		EnsureLoaded();
		var list = new List<DeathHotspot>();
		if (_columnDeaths.TryGetValue(levelIndex, out var map))
		{
			foreach (var kv in map.OrderByDescending(k => k.Value).Take(maxCount))
			{
				list.Add(new DeathHotspot
				{
					ColumnX = kv.Key,
					Deaths = kv.Value,
					ApproxMeters = kv.Key
				});
			}
		}
		return list;
	}

	public static Dictionary<string, int> GetCauseBreakdown()
	{
		EnsureLoaded();
		return new Dictionary<string, int>(_causeCounts);
	}
}
