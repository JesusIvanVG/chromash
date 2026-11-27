using Godot;
using System;

/// <summary>
/// Representa un segmento o "chunk" del nivel.
/// Debe tener un Marker2D llamado 'ExitMarker' para indicar dónde se conecta el siguiente.
/// </summary>
public partial class LevelSegment : Node2D
{
	private Marker2D _exitMarker;

	public override void _Ready()
	{
		_exitMarker = GetNodeOrNull<Marker2D>("ExitMarker");
		
		if (_exitMarker == null)
		{
			GD.PushWarning($"Chromash: El segmento {Name} no tiene un ExitMarker. La generación podría fallar.");
		}
	}

	/// <summary>
	/// Retorna la posición global donde debe comenzar el siguiente segmento.
	/// </summary>
	public Vector2 GetExitGlobalPosition()
	{
		_exitMarker ??= GetNodeOrNull<Marker2D>("ExitMarker");
		return _exitMarker?.GlobalPosition ?? GlobalPosition + new Vector2(768, 0);
	}
}
