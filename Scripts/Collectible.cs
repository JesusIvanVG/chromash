using Godot;
using System;

/// <summary>
/// Componente para ítems recolectables que otorgan habilidades o monedas al jugador.
/// </summary>
public partial class Collectible : Area2D
{
	public enum PowerUpType { DoubleJump, Dash, Coin, SuperCoin }
	
	private PowerUpType _type = PowerUpType.DoubleJump;
	
	[Export] 
	public PowerUpType Type 
	{ 
		get => _type; 
		set 
		{ 
			_type = value; 
			UpdateColor(); 
		} 
	}

	public override void _Ready()
	{
		BodyEntered += OnBodyEntered;

		var sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
		if (sprite != null) sprite.Visible = false;

		UpdateColor();
		CallDeferred(MethodName.StartFloatingAnimation);
	}

	private void StartFloatingAnimation()
	{
		var tween = CreateTween().SetLoops().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
		float startY = Position.Y;
		tween.TweenProperty(this, "position:y", startY - 15, 1.5f);
		tween.TweenProperty(this, "position:y", startY, 1.5f);
	}

	private void UpdateColor()
	{
		switch (_type)
		{
			case PowerUpType.Coin:
				Modulate = new Color(0.82f, 0.48f, 0.18f); // Cobre doradito
				break;
			case PowerUpType.SuperCoin:
				Modulate = Colors.Magenta;
				break;
			case PowerUpType.DoubleJump:
				Modulate = Color.Color8(0, 240, 255); // Cyan Neón
				break;
			case PowerUpType.Dash:
				Modulate = Color.Color8(57, 255, 20); // Verde Ácido Neón
				break;
			default:
				Modulate = Colors.White;
				break;
		}
		QueueRedraw();
	}

	public override void _Draw()
	{
		DrawCircle(Vector2.Zero, 28, new Color(1, 1, 1, 0.15f));
		DrawCircle(Vector2.Zero, 20, new Color(1, 1, 1, 0.35f));
		DrawCircle(Vector2.Zero, 12, new Color(1, 1, 1, 0.8f));
		DrawCircle(Vector2.Zero, 6, new Color(1, 1, 1, 1.0f));
	}

	private void OnBodyEntered(Node2D body)
	{
		if (body is Player player)
		{
			string sfxToPlay = "PowerUp";

			switch (Type)
			{
				case PowerUpType.DoubleJump:
					player.HasDoubleJump = true;
					player.GrantDoubleJumpImmediate();
					GD.Print("¡Evolución: Doble Salto!");
					break;
				case PowerUpType.Dash:
					player.ActivateDash();
					GD.Print("¡Evolución: Dash Neón!");
					break;
				case PowerUpType.Coin:
					GameManager.Instance?.AddBonusScore(10);
					GameManager.AddCoins(1);
					sfxToPlay = "Collect";
					break;
				case PowerUpType.SuperCoin:
					GameManager.Instance?.AddBonusScore(50);
					GameManager.AddCoins(5);
					sfxToPlay = "Collect";
					break;
			}
			
			AudioManager.Instance?.PlaySFX(sfxToPlay);
			QueueFree();
		}
	}
}
