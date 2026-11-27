using Godot;
using System;
using Chromash.World;

public partial class LevelSelection : Control
{
	private PackedScene _levelHexButtonScene;
	private VBoxContainer _worldsContainer;

	public override void _Ready()
	{
		GameManager.IsEndlessMode = false;

		Modulate = new Color(1, 1, 1, 0);
		CreateTween().TweenProperty(this, "modulate:a", 1.0f, 0.4f).SetTrans(Tween.TransitionType.Sine);

		var backBtn = GetNode<Button>("BackButton");
		backBtn.Pressed += () => {
			var tween = CreateTween();
			tween.TweenProperty(this, "modulate:a", 0.0f, 0.2f);
			tween.Chain().TweenCallback(Callable.From(() => GetTree().ChangeSceneToFile("res://UI/MainMenu.tscn")));
		};

		_worldsContainer = GetNode<VBoxContainer>("ScrollContainer/WorldsContainer");
		_levelHexButtonScene = GD.Load<PackedScene>("res://UI/LevelHexButton.tscn");

		var tempMapper = new LevelMapper();
		int world1Count = tempMapper.World1Levels?.Length ?? 3;
		int world2Count = tempMapper.World2Levels?.Length ?? 3;
		tempMapper.Free();
		
		BuildWorld("MUNDO 1", new Color(0.18f, 0.80f, 1.0f), 0, world1Count);
		BuildWorld("MUNDO 2", new Color(0.85f, 0.20f, 0.85f), world1Count, world1Count + world2Count);
		BuildEndlessSection(new Color(0.22f, 1.0f, 0.45f));
		BuildBottomEndlessButton(new Color(0.22f, 1.0f, 0.45f));
	}

	private void BuildWorld(string worldName, Color themeColor, int startLevel, int endLevel)
	{
		var worldVBox = new VBoxContainer();
		worldVBox.AddThemeConstantOverride("separation", 20);
		_worldsContainer.AddChild(worldVBox);

		var headerHBox = new HBoxContainer();
		headerHBox.AddThemeConstantOverride("separation", 20);
		worldVBox.AddChild(headerHBox);

		var titleLabel = new Label();
		titleLabel.Text = worldName;
		titleLabel.AddThemeFontSizeOverride("font_size", 32);
		titleLabel.AddThemeColorOverride("font_color", themeColor);
		headerHBox.AddChild(titleLabel);

		var lineRect = new ColorRect();
		lineRect.Color = themeColor;
		lineRect.CustomMinimumSize = new Vector2(0, 6);
		lineRect.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		lineRect.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		headerHBox.AddChild(lineRect);

		var levelsHBox = new HBoxContainer();
		levelsHBox.AddThemeConstantOverride("separation", 40);
		worldVBox.AddChild(levelsHBox);

		for (int i = startLevel; i < endLevel; i++)
		{
			int levelIndex = i;
			bool isUnlocked = true;

			LevelHexButton hexBtn = _levelHexButtonScene.Instantiate<LevelHexButton>();
			hexBtn.LevelIndex = levelIndex;
			hexBtn.BaseColor = themeColor;
			hexBtn.IsLocked = !isUnlocked;
			
			if (isUnlocked)
			{
				hexBtn.Pressed += () => {
					GameManager.IsEndlessMode = false;
					GameManager.CurrentLevel = levelIndex;
					var tween = CreateTween();
					tween.TweenProperty(this, "modulate:a", 0.0f, 0.2f);
					tween.Chain().TweenCallback(Callable.From(() => GetTree().ChangeSceneToFile("res://Prefabs/Main.tscn")));
				};
			}

			levelsHBox.AddChild(hexBtn);
		}
	}

	private void BuildEndlessSection(Color themeColor)
	{
		var endlessVBox = new VBoxContainer();
		endlessVBox.AddThemeConstantOverride("separation", 20);
		_worldsContainer.AddChild(endlessVBox);

		var headerHBox = new HBoxContainer();
		headerHBox.AddThemeConstantOverride("separation", 20);
		endlessVBox.AddChild(headerHBox);

		var titleLabel = new Label();
		titleLabel.Text = "MODO INFINITO (ARCADE)";
		titleLabel.AddThemeFontSizeOverride("font_size", 32);
		titleLabel.AddThemeColorOverride("font_color", themeColor);
		headerHBox.AddChild(titleLabel);

		var lineRect = new ColorRect();
		lineRect.Color = themeColor;
		lineRect.CustomMinimumSize = new Vector2(0, 6);
		lineRect.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		lineRect.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		headerHBox.AddChild(lineRect);

		var endlessBtn = new Button();
		endlessBtn.CustomMinimumSize = new Vector2(360, 74);
		endlessBtn.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
		endlessBtn.Text = $"♾  JUGAR MODO INFINITO  (Récord: {GameManager.BestEndlessScore}m)";
		endlessBtn.AddThemeFontSizeOverride("font_size", 22);

		var btnStyle = new StyleBoxFlat();
		btnStyle.BgColor = new Color(0.05f, 0.12f, 0.08f, 0.9f);
		btnStyle.SetBorderWidthAll(3);
		btnStyle.BorderColor = themeColor;
		btnStyle.SetCornerRadiusAll(16);
		endlessBtn.AddThemeStyleboxOverride("normal", btnStyle);
		endlessBtn.AddThemeStyleboxOverride("hover", btnStyle);
		endlessBtn.AddThemeStyleboxOverride("pressed", btnStyle);

		endlessBtn.Pressed += () => {
			GameManager.IsEndlessMode = true;
			var tween = CreateTween();
			tween.TweenProperty(this, "modulate:a", 0.0f, 0.2f);
			tween.Chain().TweenCallback(Callable.From(() => GetTree().ChangeSceneToFile("res://Prefabs/Main.tscn")));
		};

		endlessVBox.AddChild(endlessBtn);
	}

	private void BuildBottomEndlessButton(Color themeColor)
	{
		var quickBtn = new Button();
		quickBtn.Name = "EndlessQuickButton";
		quickBtn.CustomMinimumSize = new Vector2(340, 60);
		quickBtn.LayoutMode = 1;
		quickBtn.SetAnchorsPreset(LayoutPreset.BottomRight);
		quickBtn.OffsetLeft = -380.0f;
		quickBtn.OffsetTop = -100.0f;
		quickBtn.OffsetRight = -40.0f;
		quickBtn.OffsetBottom = -40.0f;
		quickBtn.Text = $"♾ MODO INFINITO (Récord: {GameManager.BestEndlessScore}m)";
		quickBtn.AddThemeFontSizeOverride("font_size", 20);

		var btnStyle = new StyleBoxFlat();
		btnStyle.BgColor = new Color(0.05f, 0.12f, 0.08f, 0.9f);
		btnStyle.SetBorderWidthAll(3);
		btnStyle.BorderColor = themeColor;
		btnStyle.SetCornerRadiusAll(20);
		quickBtn.AddThemeStyleboxOverride("normal", btnStyle);
		quickBtn.AddThemeStyleboxOverride("hover", btnStyle);
		quickBtn.AddThemeStyleboxOverride("pressed", btnStyle);

		quickBtn.Pressed += () => {
			GameManager.IsEndlessMode = true;
			var tween = CreateTween();
			tween.TweenProperty(this, "modulate:a", 0.0f, 0.2f);
			tween.Chain().TweenCallback(Callable.From(() => GetTree().ChangeSceneToFile("res://Prefabs/Main.tscn")));
		};

		AddChild(quickBtn);
	}
}
