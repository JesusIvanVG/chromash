using Godot;
using System;

/// <summary>
/// Menú de Opciones para configurar audio, pantalla, VSync, latencia rítmica y modo de movimiento (Sprint 3).
/// Guarda las preferencias automáticamente en user://settings.cfg.
/// </summary>
public partial class OptionsMenu : Control
{
	private HSlider _musicSlider;
	private Label _musicValueLabel;
	private HSlider _sfxSlider;
	private Label _sfxValueLabel;
	private HSlider _latencySlider;
	private Label _latencyValueLabel;
	private CheckButton _fullscreenCheck;
	private CheckButton _vsyncCheck;
	private OptionButton _movementOption;

	public override void _Ready()
	{
		Modulate = new Color(1, 1, 1, 0);
		CreateTween().TweenProperty(this, "modulate:a", 1.0f, 0.3f).SetTrans(Tween.TransitionType.Sine);

		BuildUI();
	}

	private void BuildUI()
	{
		var panel = new PanelContainer();
		panel.LayoutMode = 1;
		panel.AnchorsPreset = (int)LayoutPreset.Center;
		panel.AnchorLeft = 0.5f;
		panel.AnchorTop = 0.5f;
		panel.AnchorRight = 0.5f;
		panel.AnchorBottom = 0.5f;
		panel.OffsetLeft = -340;
		panel.OffsetTop = -265;
		panel.OffsetRight = 340;
		panel.OffsetBottom = 275;

		var panelStyle = new StyleBoxFlat();
		panelStyle.BgColor = new Color(0.05f, 0.05f, 0.14f, 0.92f);
		panelStyle.SetBorderWidthAll(3);
		panelStyle.BorderColor = new Color(0.18f, 0.8f, 1.0f, 0.9f);
		panelStyle.SetCornerRadiusAll(20);
		panel.AddThemeStyleboxOverride("panel", panelStyle);
		AddChild(panel);

		var margin = new MarginContainer();
		margin.AddThemeConstantOverride("margin_left", 32);
		margin.AddThemeConstantOverride("margin_right", 32);
		margin.AddThemeConstantOverride("margin_top", 24);
		margin.AddThemeConstantOverride("margin_bottom", 24);
		panel.AddChild(margin);

		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 18);
		margin.AddChild(vbox);

		float musicVal = AudioManager.Instance != null ? AudioManager.Instance.MusicVolumeLinear * 100.0f : 80.0f;
		(_musicSlider, _musicValueLabel) = CreateSliderRow(vbox, "🎵 Volumen de Música", 0, 100, 1, musicVal, "%", val =>
		{
			AudioManager.Instance?.SetMusicVolume((float)val / 100.0f);
		});

		float sfxVal = AudioManager.Instance != null ? AudioManager.Instance.SfxVolumeLinear * 100.0f : 80.0f;
		(_sfxSlider, _sfxValueLabel) = CreateSliderRow(vbox, "🔊 Volumen de Efectos (SFX)", 0, 100, 1, sfxVal, "%", val =>
		{
			AudioManager.Instance?.SetSfxVolume((float)val / 100.0f);
			AudioManager.Instance?.PlaySFX("Shift");
		});

		float latencyMs = AudioManager.Instance != null ? Mathf.Round(AudioManager.Instance.RhythmLatencyOffset * 1000.0f) : 0.0f;
		(_latencySlider, _latencyValueLabel) = CreateSliderRow(vbox, "⚡ Offset de Latencia Rítmica", -200, 200, 5, latencyMs, " ms", val =>
		{
			AudioManager.Instance?.SetLatencyOffset((float)val / 1000.0f);
		});

		// Pantalla completa
		var fsRow = new HBoxContainer();
		var fsLabel = new Label { Text = "🖥 Pantalla Completa", SizeFlagsHorizontal = SizeFlags.ExpandFill };
		fsLabel.AddThemeFontSizeOverride("font_size", 20);
		_fullscreenCheck = new CheckButton
		{
			ButtonPressed = AudioManager.Instance != null && AudioManager.Instance.IsFullscreen
		};
		_fullscreenCheck.Toggled += pressed => AudioManager.Instance?.SetFullscreen(pressed);
		fsRow.AddChild(fsLabel);
		fsRow.AddChild(_fullscreenCheck);
		vbox.AddChild(fsRow);

		// VSync
		var vsyncRow = new HBoxContainer();
		var vsyncLabel = new Label { Text = "🔄 Sincronización Vertical (VSync)", SizeFlagsHorizontal = SizeFlags.ExpandFill };
		vsyncLabel.AddThemeFontSizeOverride("font_size", 20);
		_vsyncCheck = new CheckButton
		{
			ButtonPressed = AudioManager.Instance == null || AudioManager.Instance.IsVsyncEnabled
		};
		_vsyncCheck.Toggled += pressed => AudioManager.Instance?.SetVsync(pressed);
		vsyncRow.AddChild(vsyncLabel);
		vsyncRow.AddChild(_vsyncCheck);
		vbox.AddChild(vsyncRow);

		// Modo de Movimiento
		var moveRow = new HBoxContainer();
		var moveLabel = new Label { Text = "🎮 Tipo de Movimiento", SizeFlagsHorizontal = SizeFlags.ExpandFill };
		moveLabel.AddThemeFontSizeOverride("font_size", 20);
		_movementOption = new OptionButton();
		_movementOption.AddItem("Automático (Geometry Dash)", 0);
		_movementOption.AddItem("Manual (Plataformas A/D)", 1);
		_movementOption.Selected = GameManager.CurrentMovementType == GameManager.MovementType.Manual ? 1 : 0;
		_movementOption.ItemSelected += idx =>
		{
			GameManager.CurrentMovementType = idx == 1 ? GameManager.MovementType.Manual : GameManager.MovementType.Continuous;
		};
		moveRow.AddChild(moveLabel);
		moveRow.AddChild(_movementOption);
		vbox.AddChild(moveRow);

		// Controles Táctiles (Móvil / Web / Pruebas) - Sprint 6
		var touchRow = new HBoxContainer();
		var touchLabel = new Label { Text = "📱 Controles Táctiles en Pantalla", SizeFlagsHorizontal = SizeFlags.ExpandFill };
		touchLabel.AddThemeFontSizeOverride("font_size", 20);
		var touchCheck = new CheckButton
		{
			ButtonPressed = GameManager.ForceTouchControls || Chromash.Utils.PlatformManager.DetectMobile()
		};
		touchCheck.Toggled += pressed => GameManager.ForceTouchControls = pressed;
		touchRow.AddChild(touchLabel);
		touchRow.AddChild(touchCheck);
		vbox.AddChild(touchRow);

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

	private (HSlider, Label) CreateSliderRow(VBoxContainer parent, string title, double min, double max, double step, double initial, string suffix, Action<double> onChanged)
	{
		var row = new VBoxContainer();
		row.AddThemeConstantOverride("separation", 6);

		var header = new HBoxContainer();
		var lbl = new Label { Text = title, SizeFlagsHorizontal = SizeFlags.ExpandFill };
		lbl.AddThemeFontSizeOverride("font_size", 20);

		var valLbl = new Label { Text = $"{initial:0}{suffix}" };
		valLbl.AddThemeFontSizeOverride("font_size", 20);
		valLbl.AddThemeColorOverride("font_color", new Color(0.18f, 0.8f, 1.0f));

		header.AddChild(lbl);
		header.AddChild(valLbl);
		row.AddChild(header);

		var slider = new HSlider
		{
			MinValue = min,
			MaxValue = max,
			Step = step,
			Value = initial,
			CustomMinimumSize = new Vector2(0, 24)
		};
		slider.ValueChanged += val =>
		{
			valLbl.Text = $"{val:0}{suffix}";
			onChanged?.Invoke(val);
		};
		row.AddChild(slider);
		parent.AddChild(row);

		return (slider, valLbl);
	}
}
