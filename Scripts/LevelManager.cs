using Godot;
using System.Collections.Generic;

public partial class LevelManager : Node
{
	// Singleton instance
	public static LevelManager Instance { get; private set; }

	// Diccionario para guardar progreso (llave: ruta del nivel, valor: ¿está desbloqueado?)
	private Dictionary<string, bool> _unlockedLevels = new Dictionary<string, bool>();

	public override void _Ready()
	{
		// Configuración del Singleton
		if (Instance != null)
		{
			QueueFree();
			return;
		}
		Instance = this;
		
		// Por defecto, desbloqueamos el primer nivel a modo de ejemplo
		UnlockLevel("res://Levels/Level1.tscn");
	}

	/// <summary>
	/// Cambia la escena actual de forma segura
	/// </summary>
	/// <param name="levelPath">Ruta de la escena (ej: "res://Levels/Level1.tscn")</param>
	public void LoadLevel(string levelPath)
	{
		if (!string.IsNullOrEmpty(levelPath))
		{
			CallDeferred(MethodName.DeferredLoadLevel, levelPath);
		}
	}

	private void DeferredLoadLevel(string levelPath)
	{
		GetTree().ChangeSceneToFile(levelPath);
	}

	/// <summary>
	/// Verifica si un nivel está desbloqueado
	/// </summary>
	public bool IsLevelUnlocked(string levelPath)
	{
		if (_unlockedLevels.TryGetValue(levelPath, out bool isUnlocked))
		{
			return isUnlocked;
		}
		// Si no está en el diccionario, asumimos que está bloqueado por defecto
		return false; 
	}

	/// <summary>
	/// Desbloquea un nivel específico
	/// </summary>
	public void UnlockLevel(string levelPath)
	{
		_unlockedLevels[levelPath] = true;
	}
}
