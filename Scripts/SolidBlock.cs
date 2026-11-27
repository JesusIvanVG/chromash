using Godot;
using System;

/// <summary>
/// Un bloque sólido (suelo/pared) en el que el jugador puede pararse.
/// Implementa animación de ola (emerge al acercarse y se hunde al pasar).
/// </summary>
public partial class SolidBlock : StaticBody2D
{
	private Player _player;
	private Sprite2D _sprite;
	private Vector2 _initialSpriteScale;

	public override void _Ready()
	{
		_sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
		if (_sprite != null) 
		{
			_initialSpriteScale = _sprite.Scale;
			_sprite.Scale = Vector2.Zero;
		}
		
		// Configuración inicial de visibilidad
		Modulate = new Color(Modulate.R, Modulate.G, Modulate.B, 0.0f);
	}

	public override void _PhysicsProcess(double delta)
	{
		Camera2D camera = GetViewport().GetCamera2D();
		if (camera == null) return;

		float distToCamera = GlobalPosition.X - camera.GetScreenCenterPosition().X;
		
		// Obtener dinámicamente el ancho real de la pantalla (Viewport)
		float halfScreenWidth = (GetViewportRect().Size.X / 2.0f) / (camera.Zoom.X > 0 ? camera.Zoom.X : 1.0f);
		float threshold = 2.5f * 64.0f;
		
		float appearOuter = halfScreenWidth;
		float appearInner = halfScreenWidth - threshold;
		
		float disappearInner = -halfScreenWidth + threshold;
		float disappearOuter = -halfScreenWidth;
		
		float targetScale = 1.0f;

		if (distToCamera > appearInner)
		{
			targetScale = Mathf.Clamp(Mathf.InverseLerp(appearOuter, appearInner, distToCamera), 0.0f, 1.0f);
		}
		else if (distToCamera < disappearInner)
		{
			targetScale = Mathf.Clamp(Mathf.InverseLerp(disappearOuter, disappearInner, distToCamera), 0.0f, 1.0f);
		}

		if (_sprite != null)
		{
			_sprite.Scale = _initialSpriteScale * targetScale;
		}
		Modulate = new Color(Modulate.R, Modulate.G, Modulate.B, targetScale);
	}
}
