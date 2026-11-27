using Godot;
using System;

/// <summary>
/// Representa un obstáculo en el mundo. 
/// Si el jugador tiene un color diferente al chocar, muere.
/// Soporta animación de ola y pulso rítmico OnBeat (Sprint 2).
/// </summary>
public partial class Obstacle : Area2D
{
	public Player.ColorMode _obstacleColor = Player.ColorMode.Blue;
	[Export] public Player.ColorMode ObstacleColor 
	{ 
		get => _obstacleColor; 
		set { _obstacleColor = value; UpdateVisuals(); } 
	}

	private Sprite2D _sprite;
	private Vector2 _initialSpriteScale;
	private Player _player;
	private float _beatImpulse = 0.0f;

	public override void _Ready()
	{
		_sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
		
		if (_sprite != null)
		{
			_sprite.TextureFilter = TextureFilterEnum.Nearest;
			
			if (_sprite.Material != null)
			{
				_sprite.Material = (Material)_sprite.Material.Duplicate();
			}
			
			_initialSpriteScale = _sprite.Scale;
			_sprite.Scale = Vector2.Zero;
		}

		UpdateVisuals();
		BodyEntered += OnBodyEntered;
		Modulate = new Color(Modulate.R, Modulate.G, Modulate.B, 0.0f);

		if (AudioManager.Instance != null)
		{
			AudioManager.Instance.OnBeat += OnAudioBeat;
		}
	}

	public override void _ExitTree()
	{
		if (AudioManager.Instance != null)
		{
			AudioManager.Instance.OnBeat -= OnAudioBeat;
		}
	}

	private void OnAudioBeat(int beatCount)
	{
		_beatImpulse = 1.0f;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_player == null)
		{
			_player = GetTree().CurrentScene?.FindChild("Player", true, false) as Player;
			if (_player != null) UpdateVisuals();
		}

		if (_beatImpulse > 0.0f)
		{
			_beatImpulse = Mathf.MoveToward(_beatImpulse, 0.0f, (float)delta * 4.5f);
			if (_sprite != null && _sprite.Material is ShaderMaterial sm)
			{
				sm.SetShaderParameter("beat_impulse", _beatImpulse);
			}
		}

		Camera2D camera = GetViewport().GetCamera2D();
		if (camera == null) return;

		float distToCamera = GlobalPosition.X - camera.GetScreenCenterPosition().X;
		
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

	public void UpdateVisuals()
	{
		if (_sprite == null) _sprite = GetNodeOrNull<Sprite2D>("Sprite2D");

		Color visualColor;
		var playerNode = _player;
		if (playerNode == null && IsInsideTree())
		{
			playerNode = GetTree().CurrentScene?.FindChild("Player", true, false) as Player;
		}

		if (playerNode != null)
		{
			visualColor = (ObstacleColor == Player.ColorMode.Blue) ? playerNode.BlueColor : playerNode.OrangeColor;
		}
		else
		{
			visualColor = (ObstacleColor == Player.ColorMode.Blue)
				? Color.Color8(52, 152, 219)
				: Color.Color8(230, 126, 34);
		}

		if (_sprite != null)
		{
			if (_sprite.Material is ShaderMaterial shaderMat)
			{
				shaderMat.SetShaderParameter("glow_color", visualColor);
			}
			else
			{
				_sprite.Modulate = visualColor;
			}
		}
		else
		{
			Modulate = visualColor;
		}
	}

	private void OnBodyEntered(Node2D body)
	{
		if (body is Player player)
		{
			if (player.CurrentColor != ObstacleColor)
			{
				player.Kill("ColorMismatch");
			}
			else
			{
				GD.Print("Chromash: Color Match - Passing through");
			}
		}
	}
}
