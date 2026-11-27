using Godot;
using System;

public partial class LevelHexButton : Button
{
	[Export] public int LevelIndex { get; set; } = 0;
	[Export] public Color BaseColor { get; set; } = new Color(0, 1, 1, 1);
	[Export] public bool IsLocked { get; set; } = false;

	private TextureRect _hexagonFrame;
	private Label _levelLabel;
	private ProgressBar _progressBar;

	public override void _Ready()
	{
		_hexagonFrame = GetNode<TextureRect>("HexagonFrame");
		_levelLabel = GetNode<Label>("VBoxContainer/LevelLabel");
		_progressBar = GetNode<ProgressBar>("VBoxContainer/ProgressBar");

		if (IsLocked)
		{
			_hexagonFrame.Modulate = new Color(0.3f, 0.3f, 0.3f, 1.0f);
			_levelLabel.Text = "🔒";
			_levelLabel.AddThemeFontSizeOverride("font_size", 48);
			_progressBar.Visible = false;
			Disabled = true;
		}
		else
		{
			_hexagonFrame.Modulate = BaseColor;
			_levelLabel.Text = (LevelIndex + 1).ToString();
			
			// Sprint 3: Mostrar el porcentaje récord real guardado por nivel
			int bestProgress = GameManager.GetBestProgress(LevelIndex);
			_progressBar.Value = bestProgress;
			
			var styleBox = new StyleBoxFlat();
			styleBox.BgColor = BaseColor;
			styleBox.CornerRadiusTopLeft = 4;
			styleBox.CornerRadiusTopRight = 4;
			styleBox.CornerRadiusBottomLeft = 4;
			styleBox.CornerRadiusBottomRight = 4;
			_progressBar.AddThemeStyleboxOverride("fill", styleBox);

			var vbox = GetNodeOrNull<VBoxContainer>("VBoxContainer");
			if (vbox != null)
			{
				var pctLabel = new Label();
				pctLabel.Text = $"{bestProgress}%";
				pctLabel.HorizontalAlignment = HorizontalAlignment.Center;
				pctLabel.AddThemeFontSizeOverride("font_size", 14);
				pctLabel.AddThemeColorOverride("font_color", bestProgress >= 100 ? Color.Color8(46, 204, 113) : Colors.White);
				vbox.AddChild(pctLabel);
			}

			MouseEntered += () => {
				PivotOffset = Size / 2.0f;
				CreateTween().TweenProperty(this, "scale", new Vector2(1.1f, 1.1f), 0.1f);
				_hexagonFrame.Modulate = BaseColor * 1.5f;
			};
			MouseExited += () => {
				CreateTween().TweenProperty(this, "scale", Vector2.One, 0.1f);
				_hexagonFrame.Modulate = BaseColor;
			};
		}
	}
}
