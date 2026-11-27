using Godot;
using System;

public partial class LevelCompleteMenu : Control
{
	public override void _Ready()
	{
		// Animación simple de entrada
		Modulate = new Color(1, 1, 1, 0);
		var tween = CreateTween();
		tween.TweenProperty(this, "modulate", new Color(1, 1, 1, 1), 0.5f);

		// Si es el nivel final, tal vez ocultar el botón continuar, pero por ahora asumimos que hay más niveles
	}

	private void _on_continue_pressed()
	{
		GameManager.Instance.TogglePause(); // Asegurarnos de despausar el árbol
		
		// Avanzar al siguiente nivel si no es el último
		// Asumiremos que el LevelMapper carga el GameManager.CurrentLevel de forma cíclica si se acaba
		GameManager.CurrentLevel++;
		
		GetTree().ReloadCurrentScene();
	}

	private void _on_restart_pressed()
	{
		GameManager.Instance.RestartGame();
	}

	private void _on_menu_pressed()
	{
		GameManager.Instance.GoToMainMenu();
	}
}
