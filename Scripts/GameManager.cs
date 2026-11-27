using Godot;
using System;
using System.Collections.Generic;

/// <summary>
/// Controlador global del flujo del juego, persistencia de progreso, skins, estelas y estadísticas (Sprints 1–4).
/// </summary>
public partial class GameManager : Node
{
	private static GameManager _instance;
	public static GameManager Instance 
	{ 
		get 
		{
			if (GodotObject.IsInstanceValid(_instance)) return _instance;
			return null;
		}
	}

	public static int CurrentLevel { get; set; } = 0;
	public static bool IsEndlessMode { get; set; } = false;
	public static bool IsTestingCustomLevel { get; set; } = false;
	public static string CustomLevelData { get; set; } = "";
	public static string CustomLevelName { get; set; } = "Nivel Comunitario";
	public static bool ForceTouchControls { get; set; } = false;

	public enum MovementType { Continuous, Manual, Free }
	public static MovementType CurrentMovementType { get; set; } = MovementType.Continuous;
	public static bool IsFreeMovement 
	{ 
		get => CurrentMovementType == MovementType.Free;
		set { if (value) CurrentMovementType = MovementType.Free; else CurrentMovementType = MovementType.Continuous; }
	}
	public int Score { get; private set; }
	public bool IsPaused { get; private set; }

	private int _bonusScore = 0;

	// --- Persistencia de Niveles Completados, Récords y Cosméticos ---
	private const string SavePath = "user://completed_levels.cfg";
	private static readonly HashSet<int> _completedLevels = new HashSet<int>();
	private static readonly Dictionary<int, int> _bestProgress = new Dictionary<int, int>();
	private static readonly HashSet<string> _unlockedSkins = new HashSet<string> { "Smile", "Spiral", "Gamer" };
	private static readonly HashSet<string> _unlockedTrails = new HashSet<string>();
	private static readonly HashSet<string> _unlockedAchievements = new HashSet<string>();

	public static int TotalCoins { get; set; } = 0;
	public static int BestEndlessScore { get; set; } = 0;
	public static int TotalColorShifts { get; set; } = 0;
	public static int TotalDeaths { get; set; } = 0;
	public static string ActiveSkin { get; set; } = "Smile";
	public static string ActiveTrail { get; set; } = "";
	public static string PlayerId { get; set; } = "";
	public static string PlayerName { get; set; } = "Jugador";
	private static bool _isLoaded = false;

	public static void EnsureLoaded()
	{
		if (!_isLoaded) LoadCompletedLevels();
	}

	public static void SaveCompletedLevels()
	{
		var config = new ConfigFile();
		
		var array = new Godot.Collections.Array<int>();
		foreach (int lvl in _completedLevels) array.Add(lvl);
		config.SetValue("progress", "completed", array);

		var bestDict = new Godot.Collections.Dictionary<int, int>();
		foreach (var kv in _bestProgress) bestDict[kv.Key] = kv.Value;
		config.SetValue("progress", "best_progress", bestDict);

		config.SetValue("progress", "coins", TotalCoins);
		config.SetValue("progress", "best_endless", BestEndlessScore);
		config.SetValue("progress", "total_shifts", TotalColorShifts);
		config.SetValue("progress", "total_deaths", TotalDeaths);
		config.SetValue("profile", "player_id", PlayerId);
		config.SetValue("profile", "player_name", PlayerName);

		config.SetValue("progress", "active_skin", ActiveSkin);
		var skinsArray = new Godot.Collections.Array<string>();
		foreach (string s in _unlockedSkins) skinsArray.Add(s);
		config.SetValue("progress", "unlocked_skins", skinsArray);

		config.SetValue("progress", "active_trail", ActiveTrail);
		var trailsArray = new Godot.Collections.Array<string>();
		foreach (string t in _unlockedTrails) trailsArray.Add(t);
		config.SetValue("progress", "unlocked_trails", trailsArray);

		var achArray = new Godot.Collections.Array<string>();
		foreach (string a in _unlockedAchievements) achArray.Add(a);
		config.SetValue("progress", "unlocked_achievements", achArray);

		config.Save(SavePath);
	}

	public static void LoadCompletedLevels()
	{
		_completedLevels.Clear();
		_bestProgress.Clear();
		_unlockedSkins.Clear();
		_unlockedSkins.Add("Smile");
		_unlockedSkins.Add("Spiral");
		_unlockedSkins.Add("Gamer");
		_unlockedTrails.Clear();
		_unlockedAchievements.Clear();

		var config = new ConfigFile();
		if (config.Load(SavePath) == Error.Ok)
		{
			var array = config.GetValue("progress", "completed", new Godot.Collections.Array<int>()).AsGodotArray<int>();
			foreach (int lvl in array)
			{
				_completedLevels.Add(lvl);
				_bestProgress[lvl] = 100;
			}

			var bestDict = config.GetValue("progress", "best_progress", new Godot.Collections.Dictionary<int, int>()).AsGodotDictionary<int, int>();
			foreach (var kv in bestDict)
			{
				if (!_bestProgress.ContainsKey(kv.Key) || kv.Value > _bestProgress[kv.Key])
				{
					_bestProgress[kv.Key] = kv.Value;
				}
			}

			TotalCoins = (int)config.GetValue("progress", "coins", 0);
			BestEndlessScore = (int)config.GetValue("progress", "best_endless", 0);
			TotalColorShifts = (int)config.GetValue("progress", "total_shifts", 0);
			TotalDeaths = (int)config.GetValue("progress", "total_deaths", 0);
			PlayerId = (string)config.GetValue("profile", "player_id", "");
			PlayerName = (string)config.GetValue("profile", "player_name", "Jugador");

			ActiveSkin = (string)config.GetValue("progress", "active_skin", "Smile");
			if (ActiveSkin == "Classic") ActiveSkin = "Smile";
			
			var skinsArray = config.GetValue("progress", "unlocked_skins", new Godot.Collections.Array<string>()).AsGodotArray<string>();
			foreach (string s in skinsArray) 
			{
				if (s == "Classic") _unlockedSkins.Add("Smile");
				else _unlockedSkins.Add(s);
			}

			ActiveTrail = (string)config.GetValue("progress", "active_trail", "");
			var trailsArray = config.GetValue("progress", "unlocked_trails", new Godot.Collections.Array<string>()).AsGodotArray<string>();
			foreach (string t in trailsArray) _unlockedTrails.Add(t);

			var achArray = config.GetValue("progress", "unlocked_achievements", new Godot.Collections.Array<string>()).AsGodotArray<string>();
			foreach (string a in achArray) _unlockedAchievements.Add(a);
		}

		if (string.IsNullOrWhiteSpace(PlayerId))
		{
			PlayerId = $"plr_{Guid.NewGuid().ToString("N").Substring(0, 10)}";
			_isLoaded = true;
			SaveCompletedLevels();
		}
		else
		{
			_isLoaded = true;
		}
	}

	public static int GetBestProgress(int index)
	{
		EnsureLoaded();
		if (_completedLevels.Contains(index)) return 100;
		return _bestProgress.TryGetValue(index, out int val) ? Mathf.Clamp(val, 0, 100) : 0;
	}

	public static void UpdateLevelProgress(int index, int percent, int score = 0)
	{
		EnsureLoaded();
		int clamped = Mathf.Clamp(percent, 0, 100);
		int prev = GetBestProgress(index);
		bool changed = false;

		if (clamped > prev)
		{
			_bestProgress[index] = clamped;
			changed = true;
		}
		if (clamped >= 100 && !_completedLevels.Contains(index))
		{
			_completedLevels.Add(index);
			_bestProgress[index] = 100;
			changed = true;
		}

		if (changed)
		{
			SaveCompletedLevels();
		}

		int bestNow = GetBestProgress(index);
		SupabaseManager.SubmitScoreFireAndForget(index, bestNow, Math.Max(score, bestNow * 10));
		Chromash.Utils.PlatformManager.CheckAndNotifyAchievements(Instance?.GetTree());
	}

	public static void UpdateEndlessScore(int score)
	{
		EnsureLoaded();
		if (score > BestEndlessScore)
		{
			BestEndlessScore = score;
			SaveCompletedLevels();
		}
		SupabaseManager.SubmitScoreFireAndForget(99, 100, BestEndlessScore);
		Chromash.Utils.PlatformManager.CheckAndNotifyAchievements(Instance?.GetTree());
	}

	public static bool IsLevelCompleted(int index)
	{
		EnsureLoaded();
		return _completedLevels.Contains(index);
	}

	public static void MarkLevelCompleted(int index)
	{
		EnsureLoaded();
		_completedLevels.Add(index);
		_bestProgress[index] = 100;
		SaveCompletedLevels();
		int currentScore = Instance != null ? Instance.Score : 1000;
		SupabaseManager.SubmitScoreFireAndForget(index, 100, currentScore);
		Chromash.Utils.PlatformManager.CheckAndNotifyAchievements(Instance?.GetTree());
	}

	public static int GetCompletedLevelsCount()
	{
		EnsureLoaded();
		return _completedLevels.Count;
	}

	public static int GetUnlockedSkinsCount()
	{
		EnsureLoaded();
		return _unlockedSkins.Count;
	}

	public static int GetUnlockedTrailsCount()
	{
		EnsureLoaded();
		return _unlockedTrails.Count;
	}

	public static void AddCoins(int amount)
	{
		EnsureLoaded();
		TotalCoins += amount;
		SaveCompletedLevels();
	}

	public static bool SpendCoins(int amount)
	{
		EnsureLoaded();
		if (TotalCoins >= amount)
		{
			TotalCoins -= amount;
			SaveCompletedLevels();
			return true;
		}
		return false;
	}

	public static bool IsSkinUnlocked(string name)
	{
		EnsureLoaded();
		return _unlockedSkins.Contains(name);
	}

	public static bool IsTrailUnlocked(string name)
	{
		EnsureLoaded();
		return _unlockedTrails.Contains(name);
	}

	public static void UnlockSkin(string name)
	{
		EnsureLoaded();
		_unlockedSkins.Add(name);
		SaveCompletedLevels();
		Chromash.Utils.PlatformManager.CheckAndNotifyAchievements(Engine.GetMainLoop() as SceneTree);
	}

	public static void UnlockTrail(string name)
	{
		EnsureLoaded();
		_unlockedTrails.Add(name);
		SaveCompletedLevels();
	}

	public static bool IsAchievementUnlocked(string id)
	{
		EnsureLoaded();
		return _unlockedAchievements.Contains(id);
	}

	public static void UnlockAchievement(string id)
	{
		EnsureLoaded();
		if (_unlockedAchievements.Add(id))
		{
			SaveCompletedLevels();
		}
	}

	public override void _Ready()
	{
		_instance = this;
		ProcessMode = ProcessModeEnum.Always;
		EnsureLoaded();

		if (IsTestingCustomLevel)
		{
			DiscordManager.UpdatePresence("Probando Nivel en Editor", $"Nivel: {CustomLevelName}");
		}
		else if (IsEndlessMode)
		{
			DiscordManager.UpdatePresence("En Modo Infinito (Arcade)", $"Récord: {BestEndlessScore}m");
		}
		else
		{
			int worldNum = (CurrentLevel / 3) + 1;
			int lvlNum = (CurrentLevel % 3) + 1;
			DiscordManager.UpdatePresence($"Jugando Mundo {worldNum} - Nivel {lvlNum}", $"Mejor: {GetBestProgress(CurrentLevel)}% | Skin: {ActiveSkin}");
		}
	}

	public override void _ExitTree()
	{
		if (_instance == this) _instance = null;
	}

	public override void _Process(double delta)
	{
		var root = GetTree().Root;
		if (root != null)
		{
			root.TransparentBg = false;
		}
		RenderingServer.SetDefaultClearColor(Colors.Black);
	}

	public void UpdateScore(float distance)
	{
		Score = (int)distance + _bonusScore;
	}

	public void AddBonusScore(int amount)
	{
		_bonusScore += amount;
		Score += amount;
	}

	public void TogglePause()
	{
		IsPaused = !IsPaused;
		GetTree().Paused = IsPaused;
	}

	public void RestartGame()
	{
		GetTree().Paused = false;
		IsPaused = false;
		GetTree().ReloadCurrentScene();
	}

	public void GoToMainMenu()
	{
		GetTree().Paused = false;
		IsPaused = false;
		IsEndlessMode = false;
		if (IsTestingCustomLevel)
		{
			IsTestingCustomLevel = false;
			GetTree().ChangeSceneToFile("res://UI/LevelEditor.tscn");
			return;
		}
		GetTree().ChangeSceneToFile("res://UI/MainMenu.tscn");
	}

	public void StartGame()
	{
		GetTree().Paused = false;
		IsPaused = false;
		GetTree().ChangeSceneToFile("res://Prefabs/Main.tscn");
	}
}
