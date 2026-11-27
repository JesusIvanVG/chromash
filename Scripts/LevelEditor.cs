using Godot;
using System;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// Editor de Niveles Visual 2D e intercambio de Niveles Comunitarios por código Base64 (Sprint 5).
/// Traduce la cuadrícula interactiva al formato string que consume LevelMapper.GenerateLevel.
/// </summary>
public partial class LevelEditor : Control
{
	private const int Rows = 10;
	private const int DefaultCols = 60;
	private const string CustomLevelsSavePath = "user://custom_levels.cfg";

	private char[,] _grid = new char[Rows, DefaultCols];
	private Button[,] _cellButtons = new Button[Rows, DefaultCols];
	private char _selectedBrush = 'B';

	private LineEdit _levelNameEdit;
	private LineEdit _codeLineEdit;
	private Label _statusLabel;
	private OptionButton _savedLevelsDropdown;
	private GridContainer _gridContainer;
	private readonly Dictionary<char, Button> _paletteButtons = new Dictionary<char, Button>();
	private readonly Dictionary<string, string> _savedLevels = new Dictionary<string, string>();

	private struct BrushInfo
	{
		public char Code;
		public string Label;
		public Color Color;
	}

	private static readonly BrushInfo[] Palette = new BrushInfo[]
	{
		new BrushInfo { Code = '.', Label = ". Vacío", Color = new Color(0.18f, 0.20f, 0.28f) },
		new BrushInfo { Code = 'B', Label = "B Bloque", Color = new Color(0.55f, 0.40f, 0.95f) },
		new BrushInfo { Code = 'S', Label = "S Pincho", Color = new Color(1.0f, 0.25f, 0.35f) },
		new BrushInfo { Code = 's', Label = "s Pincho Ch.", Color = new Color(0.95f, 0.45f, 0.50f) },
		new BrushInfo { Code = 'V', Label = "V Pincho Inv.", Color = new Color(0.90f, 0.20f, 0.60f) },
		new BrushInfo { Code = 'A', Label = "A Muro Azul", Color = new Color(0.15f, 0.75f, 1.0f) },
		new BrushInfo { Code = 'N', Label = "N Muro Naranja", Color = new Color(1.0f, 0.55f, 0.10f) },
		new BrushInfo { Code = 'T', Label = "T Trampolín", Color = new Color(0.20f, 1.0f, 0.45f) },
		new BrushInfo { Code = 'G', Label = "G Gravedad", Color = new Color(0.75f, 0.25f, 1.0f) },
		new BrushInfo { Code = 'M', Label = "M Moneda", Color = new Color(1.0f, 0.85f, 0.15f) },
		new BrushInfo { Code = 'P', Label = "P SuperMoneda", Color = new Color(1.0f, 0.95f, 0.45f) },
		new BrushInfo { Code = 'J', Label = "J Doble Salto", Color = new Color(0.30f, 0.95f, 0.85f) },
		new BrushInfo { Code = 'D', Label = "D Dash", Color = new Color(1.0f, 0.40f, 0.85f) },
		new BrushInfo { Code = 'W', Label = "W Meta", Color = new Color(0.35f, 1.0f, 0.35f) }
	};

	public override void _Ready()
	{
		GameManager.EnsureLoaded();
		DiscordManager.UpdatePresence("En el Editor de Niveles", "Creando nivel personalizado");

		BuildUI();
		LoadSavedLevelsFromDisk();

		if (!string.IsNullOrWhiteSpace(GameManager.CustomLevelData))
		{
			ImportMapStringToGrid(GameManager.CustomLevelData);
			_levelNameEdit.Text = GameManager.CustomLevelName;
		}
		else
		{
			ResetGridToDefault();
		}

		RefreshGridVisuals();
	}

	private void BuildUI()
	{
		var mainVBox = GetNode<VBoxContainer>("MainPanel/MarginContainer/MainVBox");

		// 1. Barra Superior: Nombre, Selector de Niveles Comunitarios, Guardar, Probar, Volver
		var topBar = new HBoxContainer();
		topBar.AddThemeConstantOverride("separation", 10);
		mainVBox.AddChild(topBar);

		var nameLbl = new Label { Text = "Nombre:" };
		nameLbl.AddThemeFontSizeOverride("font_size", 16);
		topBar.AddChild(nameLbl);

		_levelNameEdit = new LineEdit
		{
			Text = GameManager.CustomLevelName,
			CustomMinimumSize = new Vector2(170, 36),
			MaxLength = 28
		};
		topBar.AddChild(_levelNameEdit);

		_savedLevelsDropdown = new OptionButton
		{
			CustomMinimumSize = new Vector2(210, 36)
		};
		_savedLevelsDropdown.ItemSelected += OnSavedLevelSelected;
		topBar.AddChild(_savedLevelsDropdown);

		var saveBtn = CreateStyledButton("💾 Guardar", new Color(0.18f, 0.80f, 1.0f));
		saveBtn.Pressed += OnSaveLevelPressed;
		topBar.AddChild(saveBtn);

		var clearBtn = CreateStyledButton("🧹 Limpiar", new Color(0.75f, 0.35f, 0.45f));
		clearBtn.Pressed += () =>
		{
			ResetGridToDefault();
			RefreshGridVisuals();
			SetStatus("Cuadrícula reiniciada con suelo base.");
		};
		topBar.AddChild(clearBtn);

		var testBtn = CreateStyledButton("▶ PROBAR NIVEL", new Color(0.22f, 1.0f, 0.45f));
		testBtn.Pressed += OnTestLevelPressed;
		topBar.AddChild(testBtn);

		var backBtn = CreateStyledButton("⬢ VOLVER", new Color(0.65f, 0.65f, 0.80f));
		backBtn.Pressed += () =>
		{
			GameManager.IsTestingCustomLevel = false;
			GetTree().ChangeSceneToFile("res://UI/MainMenu.tscn");
		};
		topBar.AddChild(backBtn);

		// 2. Paleta de Herramientas (Brushes)
		var paletteFlow = new HFlowContainer();
		paletteFlow.AddThemeConstantOverride("h_separation", 8);
		paletteFlow.AddThemeConstantOverride("v_separation", 6);
		mainVBox.AddChild(paletteFlow);

		foreach (var b in Palette)
		{
			char brushCode = b.Code;
			var btn = CreateStyledButton(b.Label, b.Color);
			btn.CustomMinimumSize = new Vector2(112, 32);
			btn.AddThemeFontSizeOverride("font_size", 13);
			btn.Pressed += () => SelectBrush(brushCode);
			paletteFlow.AddChild(btn);
			_paletteButtons[brushCode] = btn;
		}

		// 3. Cuadrícula 2D Interactiva dentro de ScrollContainer
		var scroll = new ScrollContainer
		{
			SizeFlagsVertical = SizeFlags.ExpandFill,
			SizeFlagsHorizontal = SizeFlags.ExpandFill,
			HorizontalScrollMode = ScrollContainer.ScrollMode.Auto,
			VerticalScrollMode = ScrollContainer.ScrollMode.Auto
		};
		mainVBox.AddChild(scroll);

		_gridContainer = new GridContainer
		{
			Columns = DefaultCols
		};
		_gridContainer.AddThemeConstantOverride("h_separation", 2);
		_gridContainer.AddThemeConstantOverride("v_separation", 2);
		scroll.AddChild(_gridContainer);

		for (int r = 0; r < Rows; r++)
		{
			for (int c = 0; c < DefaultCols; c++)
			{
				int row = r;
				int col = c;
				var cellBtn = new Button
				{
					CustomMinimumSize = new Vector2(30, 30),
					FocusMode = FocusModeEnum.None,
					Text = "."
				};
				cellBtn.AddThemeFontSizeOverride("font_size", 13);
				cellBtn.GuiInput += (InputEvent @event) => OnCellGuiInput(@event, row, col);
				_gridContainer.AddChild(cellBtn);
				_cellButtons[r, c] = cellBtn;
			}
		}

		// 4. Barra Inferior: Exportar / Importar Código Base64 (Niveles Comunitarios)
		var bottomBar = new HBoxContainer();
		bottomBar.AddThemeConstantOverride("separation", 10);
		mainVBox.AddChild(bottomBar);

		var codeLbl = new Label { Text = "Código Comunitario:" };
		codeLbl.AddThemeFontSizeOverride("font_size", 15);
		bottomBar.AddChild(codeLbl);

		_codeLineEdit = new LineEdit
		{
			PlaceholderText = "Pega aquí un código CHROMASH_LVL:... o pulsa Exportar",
			SizeFlagsHorizontal = SizeFlags.ExpandFill,
			CustomMinimumSize = new Vector2(260, 34)
		};
		bottomBar.AddChild(_codeLineEdit);

		var exportBtn = CreateStyledButton("📤 Exportar al Portapapeles", new Color(0.18f, 0.80f, 1.0f));
		exportBtn.Pressed += OnExportCodePressed;
		bottomBar.AddChild(exportBtn);

		var importBtn = CreateStyledButton("📥 Importar Código", new Color(1.0f, 0.65f, 0.15f));
		importBtn.Pressed += OnImportCodePressed;
		bottomBar.AddChild(importBtn);

		_statusLabel = new Label
		{
			Text = "Clic izquierdo: colocar bloque | Clic derecho: borrar (.) | Las 3 filas inferiores son el suelo base.",
			HorizontalAlignment = HorizontalAlignment.Center
		};
		_statusLabel.AddThemeFontSizeOverride("font_size", 14);
		_statusLabel.AddThemeColorOverride("font_color", new Color(0.70f, 0.88f, 1.0f));
		mainVBox.AddChild(_statusLabel);

		SelectBrush('B');
	}

	private void OnCellGuiInput(InputEvent @event, int row, int col)
	{
		if (@event is InputEventMouseButton mb && mb.Pressed)
		{
			if (mb.ButtonIndex == MouseButton.Left)
			{
				SetCell(row, col, _selectedBrush);
			}
			else if (mb.ButtonIndex == MouseButton.Right)
			{
				SetCell(row, col, '.');
			}
		}
		else if (@event is InputEventMouseMotion mm)
		{
			if ((mm.ButtonMask & MouseButtonMask.Left) != 0)
			{
				SetCell(row, col, _selectedBrush);
			}
			else if ((mm.ButtonMask & MouseButtonMask.Right) != 0)
			{
				SetCell(row, col, '.');
			}
		}
	}

	private void SetCell(int row, int col, char value)
	{
		if (row < 0 || row >= Rows || col < 0 || col >= DefaultCols) return;
		if (_grid[row, col] == value) return;
		_grid[row, col] = value;
		UpdateSingleCellVisual(row, col);
	}

	private void SelectBrush(char code)
	{
		_selectedBrush = code;
		foreach (var kv in _paletteButtons)
		{
			kv.Value.Modulate = kv.Key == code ? new Color(1.25f, 1.25f, 1.25f) : new Color(0.75f, 0.75f, 0.75f);
		}
	}

	private void ResetGridToDefault()
	{
		for (int r = 0; r < Rows; r++)
		{
			for (int c = 0; c < DefaultCols; c++)
			{
				_grid[r, c] = (r >= Rows - 3) ? 'B' : '.';
			}
		}
		// Colocar meta por defecto al final de la superficie
		_grid[Rows - 4, DefaultCols - 3] = 'W';
		// Algunos bloques de ejemplo iniciales
		_grid[Rows - 4, 10] = 'A';
		_grid[Rows - 4, 16] = 'S';
		_grid[Rows - 4, 22] = 'T';
		_grid[Rows - 5, 25] = 'J';
		_grid[Rows - 4, 32] = 'N';
	}

	private void RefreshGridVisuals()
	{
		for (int r = 0; r < Rows; r++)
		{
			for (int c = 0; c < DefaultCols; c++)
			{
				UpdateSingleCellVisual(r, c);
			}
		}
	}

	private void UpdateSingleCellVisual(int r, int c)
	{
		var btn = _cellButtons[r, c];
		if (btn == null) return;

		char code = _grid[r, c];
		btn.Text = code.ToString();

		Color cellColor = new Color(0.08f, 0.09f, 0.15f, 0.85f);
		foreach (var item in Palette)
		{
			if (item.Code == code)
			{
				cellColor = code == '.'
					? (r >= Rows - 3 ? new Color(0.14f, 0.12f, 0.22f, 0.9f) : new Color(0.06f, 0.08f, 0.13f, 0.85f))
					: new Color(item.Color.R * 0.45f, item.Color.G * 0.45f, item.Color.B * 0.45f, 0.95f);
				break;
			}
		}

		var style = new StyleBoxFlat
		{
			BgColor = cellColor
		};
		style.SetBorderWidthAll(1);
		style.BorderColor = r >= Rows - 3
			? new Color(0.45f, 0.30f, 0.75f, 0.6f)
			: new Color(0.20f, 0.30f, 0.45f, 0.4f);
		style.SetCornerRadiusAll(4);

		btn.AddThemeStyleboxOverride("normal", style);
		btn.AddThemeStyleboxOverride("hover", style);
		btn.AddThemeStyleboxOverride("pressed", style);
	}

	public string ExportGridToMapString()
	{
		var sb = new StringBuilder();
		for (int r = 0; r < Rows; r++)
		{
			for (int c = 0; c < DefaultCols; c++)
			{
				sb.Append(_grid[r, c]);
			}
			if (r < Rows - 1) sb.Append('\n');
		}
		return sb.ToString();
	}

	public void ImportMapStringToGrid(string mapData)
	{
		if (string.IsNullOrWhiteSpace(mapData)) return;
		string[] lines = mapData.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries);

		for (int r = 0; r < Rows; r++)
		{
			for (int c = 0; c < DefaultCols; c++)
			{
				if (r < lines.Length && c < lines[r].Length)
				{
					_grid[r, c] = lines[r][c];
				}
				else
				{
					_grid[r, c] = (r >= Rows - 3) ? 'B' : '.';
				}
			}
		}
	}

	private void OnExportCodePressed()
	{
		string name = string.IsNullOrWhiteSpace(_levelNameEdit.Text) ? "NivelComunitario" : _levelNameEdit.Text.Trim();
		string mapData = ExportGridToMapString();
		string payload = $"{name}||{mapData}";
		string b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(payload));
		string fullCode = $"CHROMASH_LVL:{b64}";

		_codeLineEdit.Text = fullCode;
		DisplayServer.ClipboardSet(fullCode);
		SetStatus($"¡Código de '{name}' exportado y copiado al portapapeles!");
	}

	private void OnImportCodePressed()
	{
		string raw = _codeLineEdit.Text.Trim();
		if (string.IsNullOrWhiteSpace(raw))
		{
			raw = DisplayServer.ClipboardGet()?.Trim() ?? "";
		}

		if (string.IsNullOrWhiteSpace(raw))
		{
			SetStatus("No hay código en el cuadro de texto ni en el portapapeles.");
			return;
		}

		try
		{
			if (raw.StartsWith("CHROMASH_LVL:", StringComparison.OrdinalIgnoreCase))
			{
				string b64 = raw.Substring("CHROMASH_LVL:".Length).Trim();
				string decoded = Encoding.UTF8.GetString(Convert.FromBase64String(b64));
				int sep = decoded.IndexOf("||", StringComparison.Ordinal);
				if (sep > 0)
				{
					_levelNameEdit.Text = decoded.Substring(0, sep);
					ImportMapStringToGrid(decoded.Substring(sep + 2));
				}
				else
				{
					ImportMapStringToGrid(decoded);
				}
			}
			else
			{
				string decoded = Encoding.UTF8.GetString(Convert.FromBase64String(raw));
				ImportMapStringToGrid(decoded);
			}

			RefreshGridVisuals();
			SetStatus($"¡Nivel '{_levelNameEdit.Text}' importado correctamente!");
		}
		catch
		{
			SetStatus("Error: El código proporcionado no tiene un formato CHROMASH_LVL válido.");
		}
	}

	private void OnSaveLevelPressed()
	{
		string name = string.IsNullOrWhiteSpace(_levelNameEdit.Text) ? "MiNivel" : _levelNameEdit.Text.Trim();
		string mapData = ExportGridToMapString();
		_savedLevels[name] = mapData;

		var cfg = new ConfigFile();
		foreach (var kv in _savedLevels)
		{
			cfg.SetValue("levels", kv.Key, kv.Value);
		}
		cfg.Save(CustomLevelsSavePath);

		RefreshSavedLevelsDropdown(name);
		SetStatus($"Nivel '{name}' guardado en tu biblioteca local.");
	}

	private void LoadSavedLevelsFromDisk()
	{
		_savedLevels.Clear();

		// Plantillas comunitarias preinstaladas
		ResetGridToDefault();
		_grid[Rows - 4, 8] = 'A';
		_grid[Rows - 4, 14] = 'N';
		_grid[Rows - 4, 20] = 'T';
		_grid[Rows - 5, 24] = 'D';
		_grid[Rows - 4, 30] = 'S';
		_grid[Rows - 4, 36] = 'A';
		_savedLevels["Comunidad: Cyber Dash"] = ExportGridToMapString();

		ResetGridToDefault();
		_grid[Rows - 4, 10] = 'G';
		_grid[2, 18] = 'M';
		_grid[Rows - 4, 24] = 'G';
		_grid[Rows - 5, 30] = 'J';
		_grid[Rows - 4, 35] = 'S';
		_savedLevels["Comunidad: Gravity Flip"] = ExportGridToMapString();

		var cfg = new ConfigFile();
		if (cfg.Load(CustomLevelsSavePath) == Error.Ok && cfg.HasSection("levels"))
		{
			foreach (string key in cfg.GetSectionKeys("levels"))
			{
				_savedLevels[key] = (string)cfg.GetValue("levels", key, "");
			}
		}

		RefreshSavedLevelsDropdown("");
	}

	private void RefreshSavedLevelsDropdown(string selectName)
	{
		_savedLevelsDropdown.Clear();
		_savedLevelsDropdown.AddItem("-- Cargar Nivel Comunitario --");
		int idx = 1;
		int selectedIdx = 0;
		foreach (var key in _savedLevels.Keys)
		{
			_savedLevelsDropdown.AddItem(key);
			if (key == selectName) selectedIdx = idx;
			idx++;
		}
		_savedLevelsDropdown.Selected = selectedIdx;
	}

	private void OnSavedLevelSelected(long index)
	{
		if (index <= 0) return;
		string key = _savedLevelsDropdown.GetItemText((int)index);
		if (_savedLevels.TryGetValue(key, out string mapData))
		{
			_levelNameEdit.Text = key;
			ImportMapStringToGrid(mapData);
			RefreshGridVisuals();
			SetStatus($"Nivel '{key}' cargado en el editor.");
		}
	}

	private void OnTestLevelPressed()
	{
		string mapData = ExportGridToMapString();
		if (!mapData.Contains('W'))
		{
			_grid[Rows - 4, DefaultCols - 3] = 'W';
			mapData = ExportGridToMapString();
		}

		GameManager.CustomLevelName = string.IsNullOrWhiteSpace(_levelNameEdit.Text) ? "Nivel Comunitario" : _levelNameEdit.Text.Trim();
		GameManager.CustomLevelData = mapData;
		GameManager.IsTestingCustomLevel = true;
		GameManager.IsEndlessMode = false;

		GetTree().ChangeSceneToFile("res://Prefabs/Main.tscn");
	}

	private void SetStatus(string msg)
	{
		if (_statusLabel != null) _statusLabel.Text = msg;
	}

	private static Button CreateStyledButton(string text, Color borderColor)
	{
		var btn = new Button
		{
			Text = text,
			CustomMinimumSize = new Vector2(125, 36)
		};
		btn.AddThemeFontSizeOverride("font_size", 14);

		var style = new StyleBoxFlat
		{
			BgColor = new Color(0.05f, 0.07f, 0.14f, 0.92f)
		};
		style.SetBorderWidthAll(2);
		style.BorderColor = borderColor;
		style.SetCornerRadiusAll(10);
		style.ContentMarginLeft = 10;
		style.ContentMarginRight = 10;

		btn.AddThemeStyleboxOverride("normal", style);
		btn.AddThemeStyleboxOverride("hover", style);
		btn.AddThemeStyleboxOverride("pressed", style);
		return btn;
	}
}
