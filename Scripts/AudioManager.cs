using Godot;
using System;
using System.Collections.Generic;

public partial class AudioManager : Node
{
	public static AudioManager Instance { get; private set; }

	[ExportGroup("Rhythm Settings")]
	[Export] public float BPM { get; set; } = 140.0f; // Ajustado automáticamente al BPM del loop
	[Export] public bool EnableRhythm { get; set; } = true;
	[Export] public float RhythmLatencyOffset { get; set; } = 0.0f;

	[Signal]
	public delegate void OnBeatEventHandler(int beatCount);

	private const string SettingsPath = "user://settings.cfg";
	public float MusicVolumeLinear { get; private set; } = 0.8f;
	public float SfxVolumeLinear { get; private set; } = 0.8f;
	public bool IsFullscreen { get; private set; } = false;
	public bool IsVsyncEnabled { get; private set; } = true;

	private float _secPerBeat;
	private float _songPosition;
	private float _songPositionInBeats;
	private int _lastReportedBeat = 0;

	private AudioStreamPlayer _musicPlayer;
	private Dictionary<string, AudioStreamPlayer> _sfxPlayers = new Dictionary<string, AudioStreamPlayer>();

	private string _level1MusicPath = "res://Assets/Sounds/cinematic-soul-next-level-energy-electronic-upbeat-music-511437.mp3";

	public override void _Ready()
	{
		if (Instance != null)
		{
			QueueFree();
			return;
		}

		Instance = this;
		ProcessMode = ProcessModeEnum.Always;

		_secPerBeat = 60f / BPM;

		// Iniciar carga asíncrona de la música pesada del Nivel 1 en segundo plano
		ResourceLoader.LoadThreadedRequest(_level1MusicPath);

		// Crear nodo para música
		_musicPlayer = new AudioStreamPlayer();
		_musicPlayer.Name = "MusicPlayer";
		AddChild(_musicPlayer);

		// Nodos de SFX predeterminados (Sprint 1: incluye PowerUp)
		CreateSFXPlayer("Jump");
		CreateSFXPlayer("Shift");
		CreateSFXPlayer("Death");
		CreateSFXPlayer("Collect");
		CreateSFXPlayer("PowerUp", "res://Assets/Sounds/Collect.wav", 1.3f);

		LoadSettings();
	}

	private void CreateSFXPlayer(string sfxName, string fallbackPath = null, float pitchScale = 1.0f)
	{
		var player = new AudioStreamPlayer();
		player.Name = "SFX_" + sfxName;
		string path = $"res://Assets/Sounds/{sfxName}.wav";
		if (ResourceLoader.Exists(path))
		{
			player.Stream = GD.Load<AudioStream>(path);
		}
		else if (!string.IsNullOrEmpty(fallbackPath) && ResourceLoader.Exists(fallbackPath))
		{
			player.Stream = GD.Load<AudioStream>(fallbackPath);
		}

		player.PitchScale = pitchScale;
		player.VolumeDb = -6.0f;

		AddChild(player);
		_sfxPlayers[sfxName] = player;
	}

	public void LoadSettings()
	{
		var config = new ConfigFile();
		if (config.Load(SettingsPath) == Error.Ok)
		{
			MusicVolumeLinear = (float)config.GetValue("audio", "music_volume", 0.8f);
			SfxVolumeLinear = (float)config.GetValue("audio", "sfx_volume", 0.8f);
			RhythmLatencyOffset = (float)config.GetValue("audio", "latency_offset", 0.0f);
			IsFullscreen = (bool)config.GetValue("video", "fullscreen", false);
			IsVsyncEnabled = (bool)config.GetValue("video", "vsync", true);
		}
		ApplySettings();
	}

	public void SaveSettings()
	{
		var config = new ConfigFile();
		config.SetValue("audio", "music_volume", MusicVolumeLinear);
		config.SetValue("audio", "sfx_volume", SfxVolumeLinear);
		config.SetValue("audio", "latency_offset", RhythmLatencyOffset);
		config.SetValue("video", "fullscreen", IsFullscreen);
		config.SetValue("video", "vsync", IsVsyncEnabled);
		config.Save(SettingsPath);
	}

	public void ApplySettings()
	{
		SetMusicVolume(MusicVolumeLinear, false);
		SetSfxVolume(SfxVolumeLinear, false);
		SetFullscreen(IsFullscreen, false);
		SetVsync(IsVsyncEnabled, false);
	}

	public void SetMusicVolume(float linear, bool save = true)
	{
		MusicVolumeLinear = Mathf.Clamp(linear, 0.0f, 1.0f);
		if (_musicPlayer != null)
		{
			_musicPlayer.VolumeDb = MusicVolumeLinear <= 0.001f ? -80.0f : Mathf.LinearToDb(MusicVolumeLinear);
		}
		if (save) SaveSettings();
	}

	public void SetSfxVolume(float linear, bool save = true)
	{
		SfxVolumeLinear = Mathf.Clamp(linear, 0.0f, 1.0f);
		float db = SfxVolumeLinear <= 0.001f ? -80.0f : Mathf.LinearToDb(SfxVolumeLinear) - 6.0f;
		foreach (var kv in _sfxPlayers)
		{
			if (kv.Value != null)
			{
				kv.Value.VolumeDb = db;
			}
		}
		if (save) SaveSettings();
	}

	public void SetFullscreen(bool fullscreen, bool save = true)
	{
		IsFullscreen = fullscreen;
		DisplayServer.WindowSetMode(fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
		if (save) SaveSettings();
	}

	public void SetVsync(bool vsync, bool save = true)
	{
		IsVsyncEnabled = vsync;
		DisplayServer.WindowSetVsyncMode(vsync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
		if (save) SaveSettings();
	}

	public void SetLatencyOffset(float offsetSec, bool save = true)
	{
		RhythmLatencyOffset = Mathf.Clamp(offsetSec, -0.2f, 0.2f);
		if (save) SaveSettings();
	}

	public override void _Process(double delta)
	{
		if (!EnableRhythm || _musicPlayer == null || !_musicPlayer.Playing) return;

		_songPosition = _musicPlayer.GetPlaybackPosition()
			+ (float)AudioServer.GetTimeSinceLastMix()
			- (float)AudioServer.GetOutputLatency()
			- RhythmLatencyOffset;
		_songPositionInBeats = _songPosition / _secPerBeat;

		int currentBeat = Mathf.FloorToInt(_songPositionInBeats);
		if (currentBeat > _lastReportedBeat)
		{
			_lastReportedBeat = currentBeat;
			EmitSignal(SignalName.OnBeat, currentBeat);
		}
	}

	public void PlayMusic(string path = null)
	{
		if (path != null)
		{
			if (path == _level1MusicPath && ResourceLoader.LoadThreadedGetStatus(_level1MusicPath) == ResourceLoader.ThreadLoadStatus.Loaded)
			{
				_musicPlayer.Stream = (AudioStream)ResourceLoader.LoadThreadedGet(_level1MusicPath);
			}
			else if (ResourceLoader.Exists(path))
			{
				_musicPlayer.Stream = GD.Load<AudioStream>(path);
			}
		}

		if (_musicPlayer.Stream != null)
		{
			_musicPlayer.Play();
			_lastReportedBeat = 0;
		}
		else
		{
			GD.PushWarning("AudioManager: Intento de reproducir música sin un AudioStream asignado.");
		}
	}

	public void StopMusic()
	{
		_musicPlayer?.Stop();
	}

	public void PlaySFX(string name)
	{
		if (_sfxPlayers.ContainsKey(name))
		{
			_sfxPlayers[name].Play();
		}
		else
		{
			GD.PushWarning($"AudioManager: SFX '{name}' no encontrado.");
		}
	}

	public void SetMusicPaused(bool paused)
	{
		if (_musicPlayer != null)
		{
			_musicPlayer.StreamPaused = paused;
		}
	}
}
