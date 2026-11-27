using Godot;
using System;

/// <summary>
/// Componente para portales/zonas que invierten la gravedad del jugador.
/// </summary>
public partial class GravityZone : Area2D
{
	[Export] public bool ToggleMode { get; set; } = true;
	[Export] public bool RevertOnExit { get; set; } = false;

	public override void _Ready()
	{
		BodyEntered += OnBodyEntered;
		BodyExited += OnBodyExited;

		Modulate = new Color(0.85f, 0.25f, 1.0f, 0.75f);
	}

	public override void _Draw()
	{
		DrawRect(new Rect2(-24, -30, 48, 60), new Color(0.75f, 0.2f, 1.0f, 0.25f), true);
		DrawRect(new Rect2(-24, -30, 48, 60), new Color(0.9f, 0.4f, 1.0f, 0.9f), false, 3.0f);
		DrawCircle(Vector2.Zero, 10.0f, new Color(1.0f, 0.8f, 1.0f, 0.9f));
	}

	private void OnBodyEntered(Node2D body)
	{
		if (body is Player player)
		{
			if (ToggleMode)
			{
				player.SetGravityInverted(!player.IsGravityInverted);
			}
			else
			{
				player.SetGravityInverted(true);
			}
			AudioManager.Instance?.PlaySFX("Shift");
		}
	}

	private void OnBodyExited(Node2D body)
	{
		if (RevertOnExit && body is Player player)
		{
			player.SetGravityInverted(false);
		}
	}
}
