using Godot;
using System;

/// <summary>
/// Gestiona la visualización de la interfaz en pantalla (HUD).
/// Implementa una barra de progreso minimalista e interpolada sin tirones.
/// </summary>
public partial class HUD : CanvasLayer
{
	private Label _scoreLabel;
	private ProgressBar _progressBar;
	private Label _percentLabel;

	private Player _player;
	private LevelMapper _levelMapper;
	private float _startX = 0.0f;
	private float _goalX = 0.0f;
	private bool _hasGoal = false;

	private float _targetProgress = 0.0f;
	private float _currentProgress = 0.0f;

	public int CurrentProgressPercent => Mathf.Clamp(Mathf.RoundToInt(_targetProgress), 0, 100);

	public override void _Ready()
	{
		_scoreLabel = GetNodeOrNull<Label>("Control/ScoreLabel");

		SetupProgressBar();

		_player = GetTree().CurrentScene?.FindChild("Player", true, false) as Player;
		if (_player != null)
		{
			_startX = _player.GlobalPosition.X;
		}

		TryResolveGoal();
	}

	private void TryResolveGoal()
	{
		if (GameManager.IsEndlessMode)
		{
			if (_progressBar != null) _progressBar.Visible = false;
			if (_percentLabel != null) _percentLabel.Visible = false;
			return;
		}

		_levelMapper = GetTree().CurrentScene?.FindChild("LevelMapper", true, false) as LevelMapper;
		if (_levelMapper != null && _levelMapper.GoalWorldX > 0.0f)
		{
			_startX = _levelMapper.StartWorldX;
			_goalX = _levelMapper.GoalWorldX;
			_hasGoal = true;
			return;
		}

		var goalNode = GetTree().CurrentScene?.FindChild("Goal", true, false) as Node2D;
		if (goalNode != null)
		{
			_goalX = goalNode.GlobalPosition.X;
			_hasGoal = true;
		}
	}

	private void SetupProgressBar()
	{
		var controlNode = GetNodeOrNull<Control>("Control");
		if (controlNode == null) return;

		_progressBar = new ProgressBar();
		_progressBar.Name = "ProgressBarGD";
		_progressBar.ShowPercentage = false;
		_progressBar.Size = new Vector2(400, 10);

		_progressBar.AnchorLeft = 0.5f;
		_progressBar.AnchorRight = 0.5f;
		_progressBar.AnchorTop = 0.0f;
		_progressBar.AnchorBottom = 0.0f;
		_progressBar.GrowHorizontal = Control.GrowDirection.Both;

		float centerX = GetViewport().GetVisibleRect().Size.X / 2.0f;
		_progressBar.Position = new Vector2(centerX - 200, 20);

		var bgStyle = new StyleBoxFlat();
		bgStyle.BgColor = Color.Color8(30, 30, 30, 180);
		bgStyle.SetCornerRadiusAll(4);

		var fgStyle = new StyleBoxFlat();
		fgStyle.BgColor = Color.Color8(230, 230, 230);
		fgStyle.SetCornerRadiusAll(4);

		_progressBar.AddThemeStyleboxOverride("background", bgStyle);
		_progressBar.AddThemeStyleboxOverride("fill", fgStyle);

		controlNode.AddChild(_progressBar);

		_percentLabel = new Label();
		_percentLabel.Name = "PercentLabel";
		_percentLabel.Text = "0%";
		_percentLabel.AddThemeFontSizeOverride("font_size", 14);
		_percentLabel.AddThemeColorOverride("font_color", Color.Color8(220, 235, 255));
		_percentLabel.Position = new Vector2(centerX + 210, 14);
		controlNode.AddChild(_percentLabel);
	}

	public override void _Process(double delta)
	{
		if (GameManager.Instance != null && _scoreLabel != null)
		{
			if (GameManager.IsEndlessMode)
			{
				_scoreLabel.Text = $"{GameManager.Instance.Score}m (Récord: {GameManager.BestEndlessScore}m)";
			}
			else
			{
				_scoreLabel.Text = $"{GameManager.Instance.Score}m";
			}
		}

		if (GameManager.IsEndlessMode) return;

		if (!_hasGoal)
		{
			TryResolveGoal();
		}

		if (_player != null && _hasGoal && _progressBar != null)
		{
			if (!GodotObject.IsInstanceValid(_player))
			{
				_player = GetTree().CurrentScene?.FindChild("Player", true, false) as Player;
				if (_player != null) _startX = _player.GlobalPosition.X;
				return;
			}

			float currentX = _player.GlobalPosition.X;
			float totalDistance = _goalX - _startX;

			if (totalDistance > 0.0f)
			{
				float ratio = Mathf.Clamp((currentX - _startX) / totalDistance, 0.0f, 1.0f);
				_targetProgress = ratio * 100.0f;
			}

			_currentProgress = Mathf.Lerp(_currentProgress, _targetProgress, (float)delta * 12.0f);
			_progressBar.Value = _currentProgress;
			if (_percentLabel != null)
			{
				_percentLabel.Text = $"{CurrentProgressPercent}%";
			}
		}
	}

	private void _on_pause_button_pressed()
	{
		GameManager.Instance?.TogglePause();
	}
}
