using Godot;
using System;

public partial class LevelButton : Button
{
	[Export]
	public string LevelScenePath { get; set; }

	public override void _Ready()
	{
		// Conectamos el evento Pressed
		Pressed += OnButtonPressed;
	}

	private void OnButtonPressed()
	{
		if (string.IsNullOrEmpty(LevelScenePath))
		{
			GD.PushWarning($"LevelButton '{Name}' no tiene asignado un LevelScenePath.");
			return;
		}

		if (LevelManager.Instance != null)
		{
			// Verificamos si el nivel está desbloqueado antes de cargarlo
			if (LevelManager.Instance.IsLevelUnlocked(LevelScenePath))
			{
				LevelManager.Instance.LoadLevel(LevelScenePath);
			}
			else
			{
				GD.Print($"El nivel {LevelScenePath} aún está bloqueado.");
				// Opcional: Mostrar un mensaje visual, sonido de error, o animación de negación
			}
		}
		else
		{
			GD.PushError("LevelManager no está inicializado. Asegúrate de que esté configurado como Autoload.");
		}
	}
}
