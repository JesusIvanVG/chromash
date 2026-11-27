using Godot;
using System;
using System.Collections.Generic;

/// <summary>
/// Interfaz de Marcadores Online (Supabase) y Sistema de Logros (Sprint 4).
/// </summary>
public partial class Leaderboards : Control
{
	private VBoxContainer _scoresListContainer;
	private Label _statusLabel;
	private OptionButton _levelFilter;
	private LineEdit _nameEdit;
	private GridContainer _achievementsGrid;
	private VBoxContainer _telemetryContainer;
	private int _selectedLevelIndex = 0;

	private class AchievementDef
	{
		public string Title { get; set; }
		public string Description { get; set; }
		public bool Unlocked { get; set; }
		public string ProgressText { get; set; }
	}

	public override void _Ready()
	{
		GameManager.EnsureLoaded();
		Modulate = new Color(1, 1, 1, 0);
		CreateTween().TweenProperty(this, "modulate:a", 1.0f, 0.3f).SetTrans(Tween.TransitionType.Sine);

		BuildUI();
		PopulateAchievements();
		PopulateTelemetry();
		LoadLeaderboardForLevel(_selectedLevelIndex);
	}

	private void BuildUI()
	{
		var tabContainer = new TabContainer();
		tabContainer.LayoutMode = 1;
		tabContainer.AnchorsPreset = (int)LayoutPreset.FullRect;
		tabContainer.OffsetLeft = 80;
		tabContainer.OffsetTop = 100;
		tabContainer.OffsetRight = -80;
		tabContainer.OffsetBottom = -110;
		AddChild(tabContainer);

		// --- PESTAÑA 1: MARCADORES (Supabase) ---
		var lbTab = new MarginContainer();
		lbTab.Name = "MARCADORES (Supabase)";
		lbTab.AddThemeConstantOverride("margin_left", 20);
		lbTab.AddThemeConstantOverride("margin_right", 20);
		lbTab.AddThemeConstantOverride("margin_top", 16);
		lbTab.AddThemeConstantOverride("margin_bottom", 16);
		tabContainer.AddChild(lbTab);

		var lbVBox = new VBoxContainer();
		lbVBox.AddThemeConstantOverride("separation", 14);
		lbTab.AddChild(lbVBox);

		var topBar = new HBoxContainer();
		topBar.AddThemeConstantOverride("separation", 14);
		lbVBox.AddChild(topBar);

		var filterLbl = new Label { Text = "Nivel:" };
		filterLbl.AddThemeFontSizeOverride("font_size", 18);
		topBar.AddChild(filterLbl);

		_levelFilter = new OptionButton();
		for (int i = 0; i < 7; i++)
		{
			_levelFilter.AddItem($"Nivel {i + 1}", i);
		}
		_levelFilter.AddItem("Modo Infinito (Arcade)", 99);
		_levelFilter.ItemSelected += idx =>
		{
			_selectedLevelIndex = _levelFilter.GetItemId((int)idx);
			LoadLeaderboardForLevel(_selectedLevelIndex);
		};
		topBar.AddChild(_levelFilter);

		var nameLbl = new Label { Text = "  Jugador:" };
		nameLbl.AddThemeFontSizeOverride("font_size", 18);
		topBar.AddChild(nameLbl);

		_nameEdit = new LineEdit
		{
			Text = GameManager.PlayerName,
			MaxLength = 24,
			CustomMinimumSize = new Vector2(160, 0)
		};
		topBar.AddChild(_nameEdit);

		var saveNameBtn = new Button { Text = "Guardar Nombre" };
		saveNameBtn.Pressed += async () =>
		{
			if (!string.IsNullOrWhiteSpace(_nameEdit.Text))
			{
				GameManager.PlayerName = _nameEdit.Text.Trim();
				GameManager.SaveCompletedLevels();
				int prog = _selectedLevelIndex == 99 ? 100 : GameManager.GetBestProgress(_selectedLevelIndex);
				int sc = _selectedLevelIndex == 99 ? GameManager.BestEndlessScore : prog * 12;
				await SupabaseManager.SubmitScoreAsync(_selectedLevelIndex, prog, sc);
				LoadLeaderboardForLevel(_selectedLevelIndex);
			}
		};
		topBar.AddChild(saveNameBtn);

		var syncBtn = new Button { Text = "🔄 Sincronizar" };
		syncBtn.Pressed += () => LoadLeaderboardForLevel(_selectedLevelIndex);
		topBar.AddChild(syncBtn);

		_statusLabel = new Label
		{
			Text = "Conectando a Supabase...",
			SizeFlagsHorizontal = SizeFlags.ExpandFill,
			HorizontalAlignment = HorizontalAlignment.Right
		};
		_statusLabel.AddThemeFontSizeOverride("font_size", 15);
		topBar.AddChild(_statusLabel);

		var scroll = new ScrollContainer
		{
			SizeFlagsVertical = SizeFlags.ExpandFill
		};
		lbVBox.AddChild(scroll);

		_scoresListContainer = new VBoxContainer
		{
			SizeFlagsHorizontal = SizeFlags.ExpandFill
		};
		_scoresListContainer.AddThemeConstantOverride("separation", 8);
		scroll.AddChild(_scoresListContainer);

		// --- PESTAÑA 2: LOGROS (Achievements) ---
		var achTab = new MarginContainer();
		achTab.Name = "LOGROS (Achievements)";
		achTab.AddThemeConstantOverride("margin_left", 24);
		achTab.AddThemeConstantOverride("margin_right", 24);
		achTab.AddThemeConstantOverride("margin_top", 20);
		achTab.AddThemeConstantOverride("margin_bottom", 20);
		tabContainer.AddChild(achTab);

		var achScroll = new ScrollContainer();
		achTab.AddChild(achScroll);

		_achievementsGrid = new GridContainer
		{
			Columns = 2,
			SizeFlagsHorizontal = SizeFlags.ExpandFill
		};
		_achievementsGrid.AddThemeConstantOverride("h_separation", 20);
		_achievementsGrid.AddThemeConstantOverride("v_separation", 16);
		achScroll.AddChild(_achievementsGrid);

		// --- PESTAÑA 3: TELEMETRÍA (Heatmaps) - Sprint 6 ---
		var telTab = new MarginContainer();
		telTab.Name = "TELEMETRÍA (Heatmaps)";
		telTab.AddThemeConstantOverride("margin_left", 24);
		telTab.AddThemeConstantOverride("margin_right", 24);
		telTab.AddThemeConstantOverride("margin_top", 20);
		telTab.AddThemeConstantOverride("margin_bottom", 20);
		tabContainer.AddChild(telTab);

		var telScroll = new ScrollContainer();
		telTab.AddChild(telScroll);

		_telemetryContainer = new VBoxContainer
		{
			SizeFlagsHorizontal = SizeFlags.ExpandFill
		};
		_telemetryContainer.AddThemeConstantOverride("separation", 12);
		telScroll.AddChild(_telemetryContainer);

		var backBtn = GetNodeOrNull<Button>("BackButton");
		if (backBtn != null)
		{
			backBtn.Pressed += () =>
			{
				var tween = CreateTween();
				tween.TweenProperty(this, "modulate:a", 0.0f, 0.2f);
				tween.Chain().TweenCallback(Callable.From(() => GetTree().ChangeSceneToFile("res://UI/MainMenu.tscn")));
			};
		}
	}

	private async void LoadLeaderboardForLevel(int levelIndex)
	{
		if (_statusLabel != null)
		{
			_statusLabel.Text = "Sincronizando...";
			_statusLabel.AddThemeColorOverride("font_color", Colors.Cyan);
		}

		var entries = await SupabaseManager.FetchLeaderboardAsync(levelIndex);
		if (!IsInsideTree() || _scoresListContainer == null) return;

		if (_statusLabel != null)
		{
			_statusLabel.Text = SupabaseManager.LastSyncOnline
				? "🟢 Online (Supabase PostgREST)"
				: "🟡 Modo Offline (Caché Local)";
			_statusLabel.AddThemeColorOverride("font_color", SupabaseManager.LastSyncOnline
				? Color.Color8(46, 204, 113)
				: Color.Color8(255, 215, 0));
		}

		foreach (Node child in _scoresListContainer.GetChildren())
		{
			child.QueueFree();
		}

		int rank = 1;
		foreach (var e in entries)
		{
			var rowPanel = new PanelContainer();
			var style = new StyleBoxFlat();
			bool isMe = e.PlayerId == GameManager.PlayerId;
			style.BgColor = isMe ? new Color(0.1f, 0.25f, 0.38f, 0.9f) : new Color(0.06f, 0.06f, 0.14f, 0.85f);
			style.SetBorderWidthAll(2);
			style.BorderColor = isMe ? Color.Color8(0, 240, 255) : Color.Color8(60, 60, 100);
			style.SetCornerRadiusAll(8);
			rowPanel.AddThemeStyleboxOverride("panel", style);

			var hbox = new HBoxContainer();
			hbox.AddThemeConstantOverride("separation", 18);

			var margin = new MarginContainer();
			margin.AddThemeConstantOverride("margin_left", 16);
			margin.AddThemeConstantOverride("margin_right", 16);
			margin.AddThemeConstantOverride("margin_top", 8);
			margin.AddThemeConstantOverride("margin_bottom", 8);
			rowPanel.AddChild(margin);
			margin.AddChild(hbox);

			var rankLbl = new Label { Text = $"#{rank}", CustomMinimumSize = new Vector2(48, 0) };
			rankLbl.AddThemeFontSizeOverride("font_size", 20);
			rankLbl.AddThemeColorOverride("font_color", rank == 1 ? Color.Color8(255, 215, 0) : Colors.White);

			var nameLbl = new Label { Text = e.PlayerName, SizeFlagsHorizontal = SizeFlags.ExpandFill };
			nameLbl.AddThemeFontSizeOverride("font_size", 20);

			var skinLbl = new Label { Text = $"Skin: {e.ActiveSkin}", CustomMinimumSize = new Vector2(150, 0) };
			skinLbl.AddThemeColorOverride("font_color", Color.Color8(180, 200, 240));

			string progressStr = levelIndex == 99 ? $"{e.Score}m" : $"{e.BestProgress}%";
			var progLbl = new Label { Text = progressStr, CustomMinimumSize = new Vector2(90, 0), HorizontalAlignment = HorizontalAlignment.Right };
			progLbl.AddThemeFontSizeOverride("font_size", 20);
			progLbl.AddThemeColorOverride("font_color", Color.Color8(46, 204, 113));

			var scoreLbl = new Label { Text = $"{e.Score} pts", CustomMinimumSize = new Vector2(110, 0), HorizontalAlignment = HorizontalAlignment.Right };
			scoreLbl.AddThemeFontSizeOverride("font_size", 18);
			scoreLbl.AddThemeColorOverride("font_color", Color.Color8(255, 215, 0));

			hbox.AddChild(rankLbl);
			hbox.AddChild(nameLbl);
			hbox.AddChild(skinLbl);
			hbox.AddChild(progLbl);
			hbox.AddChild(scoreLbl);

			_scoresListContainer.AddChild(rowPanel);
			rank++;
		}
	}

	private void PopulateAchievements()
	{
		if (_achievementsGrid == null) return;
		foreach (Node child in _achievementsGrid.GetChildren())
		{
			child.QueueFree();
		}

		int maxSingleProgress = 0;
		for (int i = 0; i < 7; i++)
		{
			maxSingleProgress = Math.Max(maxSingleProgress, GameManager.GetBestProgress(i));
		}
		int completedCount = GameManager.GetCompletedLevelsCount();
		int totalCosmetics = GameManager.GetUnlockedSkinsCount() + GameManager.GetUnlockedTrailsCount();

		var list = new List<AchievementDef>
		{
			new AchievementDef
			{
				Title = "🚀 Primer Impulso",
				Description = "Alcanza al menos el 50% de progreso en cualquier nivel.",
				Unlocked = maxSingleProgress >= 50,
				ProgressText = $"{Math.Min(maxSingleProgress, 50)} / 50%"
			},
			new AchievementDef
			{
				Title = "🏆 Conquistador Neón",
				Description = "Completa tu primer nivel al 100%.",
				Unlocked = completedCount >= 1,
				ProgressText = $"{Math.Min(completedCount, 1)} / 1 nivel"
			},
			new AchievementDef
			{
				Title = "🎨 Maestro del Color",
				Description = "Realiza 25 cambios de polaridad de color.",
				Unlocked = GameManager.TotalColorShifts >= 25,
				ProgressText = $"{Math.Min(GameManager.TotalColorShifts, 25)} / 25 cambios"
			},
			new AchievementDef
			{
				Title = "🪙 Magnate Cromo",
				Description = "Acumula 50 monedas neón en tu perfil.",
				Unlocked = GameManager.TotalCoins >= 50,
				ProgressText = $"{Math.Min(GameManager.TotalCoins, 50)} / 50 monedas"
			},
			new AchievementDef
			{
				Title = "✨ Coleccionista de Estilo",
				Description = "Posee al menos 4 skins o estelas desbloqueadas.",
				Unlocked = totalCosmetics >= 4,
				ProgressText = $"{Math.Min(totalCosmetics, 4)} / 4 cosméticos"
			},
			new AchievementDef
			{
				Title = "♾ Superviviente Infinito",
				Description = "Supera los 100m en el Modo Infinito (Arcade).",
				Unlocked = GameManager.BestEndlessScore >= 100,
				ProgressText = $"{Math.Min(GameManager.BestEndlessScore, 100)} / 100m"
			}
		};

		foreach (var ach in list)
		{
			var panel = new PanelContainer
			{
				CustomMinimumSize = new Vector2(440, 100),
				SizeFlagsHorizontal = SizeFlags.ExpandFill
			};

			var style = new StyleBoxFlat();
			style.BgColor = ach.Unlocked ? new Color(0.06f, 0.2f, 0.12f, 0.9f) : new Color(0.06f, 0.06f, 0.12f, 0.85f);
			style.SetBorderWidthAll(2);
			style.BorderColor = ach.Unlocked ? Color.Color8(46, 204, 113) : Color.Color8(70, 70, 95);
			style.SetCornerRadiusAll(10);
			panel.AddThemeStyleboxOverride("panel", style);

			var margin = new MarginContainer();
			margin.AddThemeConstantOverride("margin_left", 16);
			margin.AddThemeConstantOverride("margin_right", 16);
			margin.AddThemeConstantOverride("margin_top", 12);
			margin.AddThemeConstantOverride("margin_bottom", 12);
			panel.AddChild(margin);

			var vbox = new VBoxContainer();
			vbox.AddThemeConstantOverride("separation", 6);
			margin.AddChild(vbox);

			var header = new HBoxContainer();
			var titleLbl = new Label { Text = ach.Title, SizeFlagsHorizontal = SizeFlags.ExpandFill };
			titleLbl.AddThemeFontSizeOverride("font_size", 20);
			titleLbl.AddThemeColorOverride("font_color", ach.Unlocked ? Color.Color8(46, 204, 113) : Colors.White);

			var statusLbl = new Label { Text = ach.Unlocked ? "DESBLOQUEADO ✓" : ach.ProgressText };
			statusLbl.AddThemeColorOverride("font_color", ach.Unlocked ? Color.Color8(46, 204, 113) : Color.Color8(180, 180, 210));
			header.AddChild(titleLbl);
			header.AddChild(statusLbl);

			var descLbl = new Label { Text = ach.Description };
			descLbl.AddThemeFontSizeOverride("font_size", 14);
			descLbl.AddThemeColorOverride("font_color", Color.Color8(200, 210, 230));

			vbox.AddChild(header);
			vbox.AddChild(descLbl);

			_achievementsGrid.AddChild(panel);
		}
	}

	private void PopulateTelemetry()
	{
		if (_telemetryContainer == null) return;
		foreach (Node child in _telemetryContainer.GetChildren())
		{
			child.QueueFree();
		}

		var summaryHeader = new Label
		{
			Text = $"🔥 Mapa de Calor de Dificultad y Causas de Muerte (Total Muertes: {GameManager.TotalDeaths})"
		};
		summaryHeader.AddThemeFontSizeOverride("font_size", 20);
		summaryHeader.AddThemeColorOverride("font_color", new Color(0.18f, 0.85f, 1.0f));
		_telemetryContainer.AddChild(summaryHeader);

		var causes = TelemetryManager.GetCauseBreakdown();
		var causesHBox = new HBoxContainer();
		causesHBox.AddThemeConstantOverride("separation", 16);
		_telemetryContainer.AddChild(causesHBox);

		foreach (var kv in causes)
		{
			var badge = new Label
			{
				Text = $"• {kv.Key}: {kv.Value}"
			};
			badge.AddThemeFontSizeOverride("font_size", 16);
			badge.AddThemeColorOverride("font_color", new Color(1.0f, 0.78f, 0.25f));
			causesHBox.AddChild(badge);
		}

		for (int lvl = 0; lvl < 7; lvl++)
		{
			var hotspots = TelemetryManager.GetTopHotspots(lvl, 5);
			var row = new Label();
			row.AddThemeFontSizeOverride("font_size", 16);
			if (hotspots.Count == 0)
			{
				row.Text = $"Nivel {lvl + 1}: Sin muertes registradas aún.";
				row.AddThemeColorOverride("font_color", new Color(0.65f, 0.72f, 0.85f));
			}
			else
			{
				var parts = new List<string>();
				foreach (var h in hotspots)
				{
					parts.Add($"Columna {h.ColumnX} ({h.Deaths} muertes)");
				}
				row.Text = $"Nivel {lvl + 1} — Puntos críticos: {string.Join("  |  ", parts)}";
				row.AddThemeColorOverride("font_color", new Color(1.0f, 0.55f, 0.55f));
			}
			_telemetryContainer.AddChild(row);
		}
	}
}
