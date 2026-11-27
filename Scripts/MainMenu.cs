using Godot;
using System;

public partial class MainMenu : Control
{
	public override void _Ready()
	{
		GameManager.EnsureLoaded();
		GameManager.IsTestingCustomLevel = false;
		AudioManager.Instance?.PlayMusic("res://Assets/Sounds/852291__loudkevin__pls_20-140bpmloop.mp3");
		DiscordManager.UpdatePresence("En el Menú Principal", $"Monedas: {GameManager.TotalCoins} | Skin: {GameManager.ActiveSkin}");
		Chromash.Utils.PlatformManager.CheckAndNotifyAchievements(GetTree());

		BuildLevelEditorButton();

		// Actualizar UI del Perfil
		var playerNameLabel = GetNodeOrNull<Label>("ProfilePanel/VBoxContainer/PlayerName");
		if (playerNameLabel != null)
		{
			playerNameLabel.Text = $" {GameManager.PlayerName}";
		}

		var coinsLabel = GetNodeOrNull<Label>("ProfilePanel/VBoxContainer/CoinsLabel");
		if (coinsLabel != null)
		{
			coinsLabel.Text = $" 🪙 {GameManager.TotalCoins}";
		}

		// Transición de entrada suave
		Modulate = new Color(1, 1, 1, 0);
		CreateTween().TweenProperty(this, "modulate:a", 1.0f, 0.4f).SetTrans(Tween.TransitionType.Sine);

		SetupButtonHoverEffects(this);
	}

	private void SetupButtonHoverEffects(Node node)
	{
		foreach (Node child in node.GetChildren())
		{
			if (child is Button btn)
			{
				btn.MouseEntered += () => {
					btn.PivotOffset = btn.Size / 2.0f;
					CreateTween().TweenProperty(btn, "scale", new Vector2(1.05f, 1.05f), 0.1f);
				};
				btn.MouseExited += () => {
					CreateTween().TweenProperty(btn, "scale", Vector2.One, 0.1f);
				};
			}
			SetupButtonHoverEffects(child);
		}
	}

	public void _on_play_button_pressed()
	{
		GetTree().Paused = false;
		var tween = CreateTween();
		tween.TweenProperty(this, "modulate:a", 0.0f, 0.2f);
		tween.Chain().TweenCallback(Callable.From(() => GetTree().ChangeSceneToFile("res://UI/LevelSelection.tscn")));
	}

	public void _on_options_button_pressed()
	{
		var tween = CreateTween();
		tween.TweenProperty(this, "modulate:a", 0.0f, 0.2f);
		tween.Chain().TweenCallback(Callable.From(() => GetTree().ChangeSceneToFile("res://UI/OptionsMenu.tscn")));
	}

	public void _on_shop_button_pressed()
	{
		var tween = CreateTween();
		tween.TweenProperty(this, "modulate:a", 0.0f, 0.2f);
		tween.Chain().TweenCallback(Callable.From(() => GetTree().ChangeSceneToFile("res://UI/Shop.tscn")));
	}

	public void _on_leaderboards_button_pressed()
	{
		var tween = CreateTween();
		tween.TweenProperty(this, "modulate:a", 0.0f, 0.2f);
		tween.Chain().TweenCallback(Callable.From(() => GetTree().ChangeSceneToFile("res://UI/Leaderboards.tscn")));
	}

	public void _on_quit_button_pressed()
	{
		GetTree().Quit();
	}

	private void BuildLevelEditorButton()
	{
		if (GetNodeOrNull<Button>("EditorButton") != null) return;

		var editorBtn = new Button();
		editorBtn.Name = "EditorButton";
		editorBtn.Text = "⬢ 🛠  EDITOR DE NIVELES";
		editorBtn.LayoutMode = 1;
		editorBtn.SetAnchorsPreset(LayoutPreset.BottomRight);
		editorBtn.OffsetLeft = -330;
		editorBtn.OffsetTop = -95;
		editorBtn.OffsetRight = -40;
		editorBtn.OffsetBottom = -35;
		editorBtn.AddThemeFontSizeOverride("font_size", 22);

		var style = new StyleBoxFlat();
		style.BgColor = new Color(0.05f, 0.05f, 0.15f, 0.85f);
		style.SetBorderWidthAll(3);
		style.BorderColor = new Color(0.18f, 0.80f, 1.0f);
		style.SetCornerRadiusAll(24);
		editorBtn.AddThemeStyleboxOverride("normal", style);
		editorBtn.AddThemeStyleboxOverride("hover", style);
		editorBtn.AddThemeStyleboxOverride("pressed", style);

		editorBtn.Pressed += () =>
		{
			var tween = CreateTween();
			tween.TweenProperty(this, "modulate:a", 0.0f, 0.2f);
			tween.Chain().TweenCallback(Callable.From(() => GetTree().ChangeSceneToFile("res://UI/LevelEditor.tscn")));
		};

		AddChild(editorBtn);
	}
}
