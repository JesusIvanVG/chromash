using Godot;
using System;
using System.Collections.Generic;

namespace Chromash.Utils;

/// <summary>
/// Gestiona configuraciones específicas de la plataforma (Móvil / Web / PC / Steamworks):
/// - Controles táctiles divididos en pantalla para móviles y web (Sprint 6).
/// - Puente de logros y notificaciones emergentes estilo Steam (Sprint 6).
/// </summary>
public partial class PlatformManager : Node
{
	public static PlatformManager Instance { get; private set; }

	[Export] public CanvasLayer MobileControlsLayer { get; set; }

	private static readonly HashSet<string> _notifiedAchievementsThisSession = new HashSet<string>();

	public override void _Ready()
	{
		Instance = this;
		ProcessMode = ProcessModeEnum.Always;

		bool showTouch = ShouldShowTouchControls();

		if (MobileControlsLayer == null && showTouch)
		{
			BuildDynamicMobileControls();
		}
		else if (MobileControlsLayer != null)
		{
			MobileControlsLayer.Visible = showTouch;
		}
	}

	public override void _ExitTree()
	{
		if (Instance == this)
		{
			Instance = null;
			Input.ActionRelease("Jump");
		}
	}

	public static bool DetectMobile()
	{
		return OS.HasFeature("mobile") ||
			   OS.HasFeature("web_android") ||
			   OS.HasFeature("web_ios") ||
			   OS.HasFeature("touchscreen");
	}

	public static bool ShouldShowTouchControls()
	{
		return DetectMobile() || GameManager.ForceTouchControls;
	}

	private void BuildDynamicMobileControls()
	{
		MobileControlsLayer = new CanvasLayer();
		MobileControlsLayer.Name = "MobileControlsLayer";
		MobileControlsLayer.Layer = 15;
		AddChild(MobileControlsLayer);

		var rootControl = new Control();
		rootControl.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		rootControl.MouseFilter = Control.MouseFilterEnum.Ignore;
		MobileControlsLayer.AddChild(rootControl);

		// Botón Izquierdo: CAMBIAR COLOR (color_shift)
		var shiftBtn = CreateTouchButton(
			"TouchColorShiftButton",
			"🎨 CAMBIAR COLOR",
			new Color(1.0f, 0.55f, 0.1f, 0.85f),
			Control.LayoutPreset.BottomLeft,
			new Vector2(36, -156),
			new Vector2(256, -36)
		);
		shiftBtn.ButtonDown += () =>
		{
			var player = GetTree().CurrentScene?.FindChild("Player", true, false) as Player;
			player?.ToggleColor();
		};
		rootControl.AddChild(shiftBtn);

		// Botón Derecho: SALTAR (Jump mantenido)
		var jumpBtn = CreateTouchButton(
			"TouchJumpButton",
			"⬆ SALTAR",
			new Color(0.18f, 0.82f, 1.0f, 0.85f),
			Control.LayoutPreset.BottomRight,
			new Vector2(-256, -156),
			new Vector2(-36, -36)
		);
		jumpBtn.ButtonDown += () => Input.ActionPress("Jump");
		jumpBtn.ButtonUp += () => Input.ActionRelease("Jump");
		rootControl.AddChild(jumpBtn);

		// Botón Superior Izquierdo: PAUSA
		var pauseBtn = CreateTouchButton(
			"TouchPauseButton",
			"⏸",
			new Color(0.75f, 0.35f, 1.0f, 0.85f),
			Control.LayoutPreset.TopLeft,
			new Vector2(24, 24),
			new Vector2(88, 84)
		);
		pauseBtn.Pressed += () => GameManager.Instance?.TogglePause();
		rootControl.AddChild(pauseBtn);
	}

	private static Button CreateTouchButton(string name, string text, Color borderColor, Control.LayoutPreset preset, Vector2 offsetMin, Vector2 offsetMax)
	{
		var btn = new Button();
		btn.Name = name;
		btn.Text = text;
		btn.FocusMode = Control.FocusModeEnum.None;
		btn.SetAnchorsPreset(preset);
		btn.OffsetLeft = offsetMin.X;
		btn.OffsetTop = offsetMin.Y;
		btn.OffsetRight = offsetMax.X;
		btn.OffsetBottom = offsetMax.Y;
		btn.AddThemeFontSizeOverride("font_size", 20);
		btn.AddThemeColorOverride("font_color", Colors.White);

		var normalStyle = new StyleBoxFlat();
		normalStyle.BgColor = new Color(0.04f, 0.05f, 0.12f, 0.55f);
		normalStyle.SetBorderWidthAll(3);
		normalStyle.BorderColor = borderColor;
		normalStyle.SetCornerRadiusAll(22);

		var pressedStyle = new StyleBoxFlat();
		pressedStyle.BgColor = new Color(borderColor.R * 0.35f, borderColor.G * 0.35f, borderColor.B * 0.35f, 0.78f);
		pressedStyle.SetBorderWidthAll(4);
		pressedStyle.BorderColor = Colors.White;
		pressedStyle.SetCornerRadiusAll(22);

		btn.AddThemeStyleboxOverride("normal", normalStyle);
		btn.AddThemeStyleboxOverride("hover", normalStyle);
		btn.AddThemeStyleboxOverride("pressed", pressedStyle);
		return btn;
	}

	/// <summary>
	/// Verifica logros desbloqueados y muestra notificación emergente estilo Steam (Sprint 6).
	/// </summary>
	public static void CheckAndNotifyAchievements(SceneTree tree)
	{
		if (tree == null) return;

		var checks = new (string Id, string Title, string Desc, bool Unlocked)[]
		{
			("ACH_FIRST_LEVEL", "Primer Salto", "Completa tu primer nivel.", GameManager.GetCompletedLevelsCount() >= 1),
			("ACH_WORLD_1", "Dominio del Mundo 1", "Completa 3 niveles.", GameManager.GetCompletedLevelsCount() >= 3),
			("ACH_ALL_LEVELS", "Maestro Cromático", "Completa los 6 niveles.", GameManager.GetCompletedLevelsCount() >= 6),
			("ACH_SKIN_COLLECTOR", "Coleccionista Neón", "Desbloquea 5 skins.", GameManager.GetUnlockedSkinsCount() >= 5),
			("ACH_ENDLESS_150", "Viajero Infinito", "Supera los 150m en Modo Infinito.", GameManager.BestEndlessScore >= 150),
			("ACH_COLOR_SHIFTER", "Cambiaformas", "Cambia de color 50 veces.", GameManager.TotalColorShifts >= 50)
		};

		foreach (var item in checks)
		{
			if (item.Unlocked && !GameManager.IsAchievementUnlocked(item.Id))
			{
				GameManager.UnlockAchievement(item.Id);
				if (_notifiedAchievementsThisSession.Add(item.Id))
				{
					ShowAchievementToast(tree, item.Title, item.Desc);
				}
			}
		}
	}

	private static void ShowAchievementToast(SceneTree tree, string title, string description)
	{
		if (tree?.Root == null) return;
		Callable.From(() => ShowAchievementToastDeferred(tree, title, description)).CallDeferred();
	}

	private static void ShowAchievementToastDeferred(SceneTree tree, string title, string description)
	{
		if (tree?.Root == null) return;

		AudioManager.Instance?.PlaySFX("PowerUp");

		var layer = new CanvasLayer();
		layer.Layer = 99;
		tree.Root.AddChild(layer);

		var panel = new PanelContainer();
		panel.SetAnchorsPreset(Control.LayoutPreset.BottomRight);
		panel.OffsetLeft = -390;
		panel.OffsetTop = -115;
		panel.OffsetRight = -24;
		panel.OffsetBottom = -24;

		var style = new StyleBoxFlat();
		style.BgColor = new Color(0.04f, 0.08f, 0.14f, 0.96f);
		style.SetBorderWidthAll(3);
		style.BorderColor = new Color(1.0f, 0.84f, 0.15f);
		style.SetCornerRadiusAll(16);
		style.ContentMarginLeft = 18;
		style.ContentMarginRight = 18;
		style.ContentMarginTop = 12;
		style.ContentMarginBottom = 12;
		panel.AddThemeStyleboxOverride("panel", style);
		layer.AddChild(panel);

		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 4);
		panel.AddChild(vbox);

		var header = new Label();
		header.Text = $"🏆 LOGRO DESBLOQUEADO: {title}";
		header.AddThemeFontSizeOverride("font_size", 17);
		header.AddThemeColorOverride("font_color", new Color(1.0f, 0.86f, 0.2f));
		vbox.AddChild(header);

		var desc = new Label();
		desc.Text = description;
		desc.AddThemeFontSizeOverride("font_size", 14);
		desc.AddThemeColorOverride("font_color", new Color(0.85f, 0.93f, 1.0f));
		vbox.AddChild(desc);

		panel.Modulate = new Color(1, 1, 1, 0);
		var tween = panel.CreateTween();
		tween.TweenProperty(panel, "modulate:a", 1.0f, 0.25f);
		tween.TweenInterval(2.6f);
		tween.TweenProperty(panel, "modulate:a", 0.0f, 0.35f);
		tween.Chain().TweenCallback(Callable.From(() => layer.QueueFree()));
	}
}
