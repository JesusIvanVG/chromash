using Godot;
using System;

public partial class GameOver : Control
{
	private Label _finalScoreLabel;

	public override void _Ready()
	{
		_finalScoreLabel = GetNode<Label>("VBoxContainer/ScoreValue");
		ProcessMode = ProcessModeEnum.Always;
		Hide();
	}

	public void ShowGameOver(int score)
	{
		GameManager.UpdateEndlessScore(score);
		_finalScoreLabel.Text = $"{score}m  (Récord: {GameManager.BestEndlessScore}m)";
		Show();
		GetTree().Paused = true;
	}

	public void _on_retry_pressed()
	{
		GetTree().Paused = false;
		GameManager.Instance?.RestartGame();
	}

	public void _on_menu_pressed()
	{
		GetTree().Paused = false;
		GameManager.Instance?.GoToMainMenu();
	}
}
