using Godot;
using System;

/// <summary>
/// Controlador principal del jugador para Chromash.
/// Maneja movimiento automático, saltos, estados, dash, estelas Line2D, pulso rítmico y cambio de color.
/// Ajustado milimétricamente al game feel de Geometry Dash.
/// </summary>
public partial class Player : CharacterBody2D
{
	// --- Enums ---
	public enum PlayerState { Running, Jumping, Falling, Dead }
	public enum ColorMode { Blue, Orange }

	// --- Configuración Exportada ---
	[ExportGroup("Physics Settings")]
	[Export] public float TileSize { get; set; } = 64.0f;
	[Export] public float BlocksPerSecond { get; set; } = 10.4f;
	[Export] public float NormalJumpHeightBlocks { get; set; } = 2.5f;
	[Export] public float PadJumpHeightBlocks { get; set; } = 5.5f;
	[Export] public float TimeToPeak { get; set; } = 0.21f;

	public float Speed { get; private set; }
	public float MaxSpeed { get; private set; }
	[Export] public float Acceleration { get; set; } = 0.0f;
	[Export] public float JumpVelocity { get; set; } = -1005.7f;
	[Export] public float GravityMultiplier { get; set; } = 1.0f;

	[ExportGroup("GD Physics Tuning")]
	[Export] public float FallGravityMultiplier { get; set; } = 1.0f;
	[Export] public float HitboxShrinkMargin { get; set; } = 16.0f;

	[ExportGroup("Visuals")]
	[Export] public Color BlueColor { get; set; } = Color.Color8(52, 152, 219);
	[Export] public Color OrangeColor { get; set; } = Color.Color8(230, 126, 34);
	[Export] public int MaxTrailPoints { get; set; } = 35;
	[Export] public float TrailWidth { get; set; } = 28.0f;

	// --- Estado Interno ---
	public PlayerState CurrentState { get; private set; } = PlayerState.Running;
	public ColorMode CurrentColor { get; private set; } = ColorMode.Blue;
	public bool IsLevelComplete { get; set; } = false;
	public float? MaxCameraX { get; set; } = null;

	// --- Nuevas Mecánicas (Sprint 1) ---
	public bool IsGravityInverted { get; private set; } = false;
	public bool HasDoubleJump { get; set; } = false;
	private bool _canDoubleJump = false;
	private float _dashTimer = 0.0f;

	// --- Referencias y Caché ---
	private Sprite2D _sprite;
	private float _calculatedGravity;
	private float _padVelocity;
	private Tween _rotationTween;
	private GpuParticles2D _trailParticles;
	private Line2D _trailLine;
	private CpuParticles2D _deathParticles;
	private CpuParticles2D _jumpParticles;
	private CpuParticles2D _landParticles;
	private GpuParticles2D _burstParticles;
	private bool _wasOnFloorLastFrame = true;

	private Camera2D _camera;
	private float _targetCameraY;
	private Vector2 _baseCameraZoom = new Vector2(1.6f, 1.6f);

	// --- Jump Buffering & Coyote Time ---
	private float _jumpBufferCounter = 0.0f;
	[Export] public float JumpBufferTime { get; set; } = 0.15f;

	private float _coyoteTimeCounter = 0.0f;
	[Export] public float CoyoteTime { get; set; } = 0.0f;

	public override void _Ready()
	{
		_sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
		
		Rotation = 0.0f;
		if (_sprite != null)
		{
			_sprite.Rotation = 0.0f;
			_sprite.TextureFilter = TextureFilterEnum.Nearest;
		}

		_camera = GetNodeOrNull<Camera2D>("Camera2D");
		if (_camera != null)
		{
			_baseCameraZoom = _camera.Zoom;
			_camera.TopLevel = true;
			_camera.PositionSmoothingEnabled = true;
			_camera.PositionSmoothingSpeed = 15.0f;
			
			SetupCameraLimits();
		}

		Scale = new Vector2(0.5f, 0.5f);

		if (_sprite != null)
		{
			_sprite.Scale = Vector2.Zero;
			var scaleTween = CreateTween();
			scaleTween.TweenProperty(_sprite, "scale", Vector2.One, 0.4f)
				.SetTrans(Tween.TransitionType.Bounce)
				.SetEase(Tween.EaseType.Out);
		}

		var skinManager = new SkinManager();
		skinManager.Name = "SkinManager";
		AddChild(skinManager);

		float normalJumpHeightPixels = NormalJumpHeightBlocks * TileSize;
		float padJumpHeightPixels = PadJumpHeightBlocks * TileSize;

		_calculatedGravity = (2.0f * normalJumpHeightPixels) / Mathf.Pow(TimeToPeak, 2);
		JumpVelocity = -_calculatedGravity * TimeToPeak;
		_padVelocity = -Mathf.Sqrt(2.0f * _calculatedGravity * padJumpHeightPixels);

		Speed = BlocksPerSecond * TileSize;
		MaxSpeed = Speed;

		var collisionShape = GetNodeOrNull<CollisionShape2D>("CollisionShape2D");
		if (collisionShape != null && collisionShape.Shape is RectangleShape2D rectShape)
		{
			rectShape.Size = new Vector2(128.0f - HitboxShrinkMargin, 128.0f - HitboxShrinkMargin);
		}

		SetupDeathParticles();
		SetupJuiceParticles();
		SetupTrail();
		SetupBurstParticles();

		UpdateVisuals(false);
		ApplyActiveSkin();
		ApplyActiveTrail();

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
		if (_camera == null || CurrentState == PlayerState.Dead || IsLevelComplete) return;
		if (beatCount % 4 == 0)
		{
			var zoomTween = CreateTween();
			zoomTween.TweenProperty(_camera, "zoom", _baseCameraZoom * 1.02f, 0.06f);
			zoomTween.TweenProperty(_camera, "zoom", _baseCameraZoom, 0.14f);
		}
	}

	public void SetupCameraLimits()
	{
		if (_camera == null) _camera = GetNodeOrNull<Camera2D>("Camera2D");
		if (_camera == null) return;

		_camera.LimitBottom = (int)(GlobalPosition.Y + (TileSize * 3.5f)); 
		_camera.LimitTop = -1500; 
		
		_camera.DragHorizontalEnabled = false;
		_camera.DragVerticalEnabled = false;

		_targetCameraY = GlobalPosition.Y;
		_camera.GlobalPosition = GlobalPosition; 
		_camera.ResetSmoothing(); 
	}

	private void SetupDeathParticles()
	{
		_deathParticles = new CpuParticles2D();
		_deathParticles.Name = "DeathParticles";
		_deathParticles.Emitting = false;
		_deathParticles.OneShot = true;
		_deathParticles.Amount = 45;
		_deathParticles.Lifetime = 0.5f;
		_deathParticles.Explosiveness = 1.0f;
		_deathParticles.Spread = 180.0f;
		_deathParticles.Gravity = Vector2.Zero;
		_deathParticles.InitialVelocityMin = 250.0f;
		_deathParticles.InitialVelocityMax = 450.0f;
		_deathParticles.ScaleAmountMin = 6.0f;
		_deathParticles.ScaleAmountMax = 12.0f;
		AddChild(_deathParticles);
	}

	private void SetupJuiceParticles()
	{
		_jumpParticles = new CpuParticles2D();
		_jumpParticles.Name = "JumpParticles";
		_jumpParticles.Emitting = false;
		_jumpParticles.OneShot = true;
		_jumpParticles.Amount = 8;
		_jumpParticles.Lifetime = 0.3f;
		_jumpParticles.Explosiveness = 1.0f;
		_jumpParticles.Direction = new Vector2(0, 1);
		_jumpParticles.Spread = 30.0f;
		_jumpParticles.Gravity = Vector2.Zero;
		_jumpParticles.InitialVelocityMin = 100.0f;
		_jumpParticles.InitialVelocityMax = 150.0f;
		_jumpParticles.ScaleAmountMin = 4.0f;
		_jumpParticles.ScaleAmountMax = 8.0f;
		AddChild(_jumpParticles);

		_landParticles = new CpuParticles2D();
		_landParticles.Name = "LandParticles";
		_landParticles.Emitting = false;
		_landParticles.OneShot = true;
		_landParticles.Amount = 12;
		_landParticles.Lifetime = 0.3f;
		_landParticles.Explosiveness = 1.0f;
		_landParticles.Direction = new Vector2(0, -1);
		_landParticles.Spread = 90.0f;
		_landParticles.Gravity = Vector2.Zero;
		_landParticles.InitialVelocityMin = 80.0f;
		_landParticles.InitialVelocityMax = 160.0f;
		_landParticles.ScaleAmountMin = 4.0f;
		_landParticles.ScaleAmountMax = 8.0f;
		AddChild(_landParticles);
	}

	private void SetupTrail()
	{
		_trailParticles = null;
		_trailLine = new Line2D();
		_trailLine.Name = "PlayerTrailLine";
		_trailLine.TopLevel = true;
		_trailLine.ZIndex = -1;
		_trailLine.Width = TrailWidth;
		_trailLine.JointMode = Line2D.LineJointMode.Round;
		_trailLine.BeginCapMode = Line2D.LineCapMode.Round;
		_trailLine.EndCapMode = Line2D.LineCapMode.Round;

		var widthCurve = new Curve();
		widthCurve.AddPoint(new Vector2(0.0f, 0.0f));
		widthCurve.AddPoint(new Vector2(1.0f, 1.0f));
		_trailLine.WidthCurve = widthCurve;

		AddChild(_trailLine);
	}

	private void SetupBurstParticles()
	{
		_burstParticles = new GpuParticles2D();
		_burstParticles.Name = "BurstParticles";
		_burstParticles.Amount = 40;
		_burstParticles.Lifetime = 0.5f;
		_burstParticles.OneShot = true;
		_burstParticles.Explosiveness = 1.0f;
		_burstParticles.LocalCoords = false;
		_burstParticles.ZIndex = 1;
		
		var whiteTex = new PlaceholderTexture2D();
		whiteTex.Size = new Vector2(8, 8);
		_burstParticles.Texture = whiteTex;

		var material = new ParticleProcessMaterial();
		material.ParticleFlagDisableZ = true;
		material.Gravity = Vector3.Zero;
		material.Direction = new Vector3(0, 0, 0);
		material.Spread = 180.0f;
		material.InitialVelocityMin = 150.0f;
		material.InitialVelocityMax = 350.0f;
		
		var scaleCurve = new Curve();
		scaleCurve.AddPoint(new Vector2(0.0f, 1.0f));
		scaleCurve.AddPoint(new Vector2(1.0f, 0.0f));
		var scaleTexture = new CurveTexture();
		scaleTexture.Curve = scaleCurve;
		material.ScaleCurve = scaleTexture;

		var gradient = new Gradient();
		gradient.SetColor(0, new Color(1, 1, 1, 1.0f));
		gradient.SetColor(1, new Color(1, 1, 1, 0.0f));
		var colorTexture = new GradientTexture1D();
		colorTexture.Gradient = gradient;
		material.ColorRamp = colorTexture;

		_burstParticles.ProcessMaterial = material;
		AddChild(_burstParticles);
	}

	public void ColorChangeBurst(Color newColor)
	{
		if (_burstParticles != null)
		{
			_burstParticles.GlobalPosition = GlobalPosition;
			_burstParticles.Modulate = newColor;
			_burstParticles.Restart();
		}
	}

	public void GrantDoubleJumpImmediate()
	{
		HasDoubleJump = true;
		_canDoubleJump = true;
	}

	public void ActivateDash()
	{
		_dashTimer = 0.26f;
		Color targetColor = (CurrentColor == ColorMode.Blue) ? BlueColor : OrangeColor;
		ColorChangeBurst(targetColor);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (CurrentState == PlayerState.Dead) return;

		if (GameManager.CurrentMovementType == GameManager.MovementType.Free)
		{
			float fDeltaLocal = (float)GetPhysicsProcessDeltaTime();
			Vector2 inputDir = Vector2.Zero;
			
			if (Input.IsActionPressed("ui_left") || Input.IsKeyPressed(Key.A)) inputDir.X -= 1.0f;
			if (Input.IsActionPressed("ui_right") || Input.IsKeyPressed(Key.D)) inputDir.X += 1.0f;
			if (Input.IsActionPressed("ui_up") || Input.IsKeyPressed(Key.W)) inputDir.Y -= 1.0f;
			if (Input.IsActionPressed("ui_down") || Input.IsKeyPressed(Key.S)) inputDir.Y += 1.0f;
			if (Input.IsActionPressed("Jump")) inputDir.Y -= 1.0f;

			Velocity = inputDir.Normalized() * Speed * 1.5f;
			MoveAndSlide();

			GameManager.Instance?.UpdateScore(GlobalPosition.X / 100.0f);

			if (Input.IsActionJustPressed("color_shift"))
			{
				ToggleColor();
			}

			UpdateCamera(fDeltaLocal);
			_wasOnFloorLastFrame = IsOnFloor() || IsOnCeiling();
			return;
		}

		Vector2 velocity = Velocity;
		float fDelta = (float)GetPhysicsProcessDeltaTime();

		if (_dashTimer > 0.0f)
		{
			_dashTimer -= fDelta;
		}

		// 1. Aplicar Gravedad y Timers
		float gravityDirection = IsGravityInverted ? -1.0f : 1.0f;
		bool isOnFloorOrCeiling = IsGravityInverted ? IsOnCeiling() : IsOnFloor();

		if (isOnFloorOrCeiling)
		{
			_coyoteTimeCounter = CoyoteTime;
			if (CurrentState != PlayerState.Jumping) CurrentState = PlayerState.Running;
			_canDoubleJump = HasDoubleJump;

			if (!_wasOnFloorLastFrame && _sprite != null)
			{
				SnapRotationToNearest90();
				
				if (_landParticles != null)
				{
					_landParticles.GlobalPosition = GlobalPosition + new Vector2(0, IsGravityInverted ? -16 : 16);
					_landParticles.Direction = new Vector2(0, IsGravityInverted ? 1 : -1);
					_landParticles.Color = (CurrentColor == ColorMode.Blue) ? BlueColor : OrangeColor;
					_landParticles.Restart();
				}
			}
		}
		else 
		{
			_coyoteTimeCounter -= fDelta;
			
			if (_wasOnFloorLastFrame && CurrentState != PlayerState.Jumping && _sprite != null)
			{
				CurrentState = PlayerState.Falling;
				if (_rotationTween != null && _rotationTween.IsValid()) _rotationTween.Kill();
				_rotationTween = CreateTween();
				float direction = IsGravityInverted ? -1.0f : 1.0f;
				_rotationTween.TweenProperty(_sprite, "rotation", _sprite.Rotation + (Mathf.Pi / 2.0f) * direction, TimeToPeak);
			}

			if (_dashTimer > 0.0f)
			{
				velocity.Y = 0.0f;
			}
			else
			{
				float currentGravity = _calculatedGravity;
				velocity.Y += currentGravity * gravityDirection * fDelta;
				if (Mathf.Sign(velocity.Y) == gravityDirection && CurrentState != PlayerState.Falling) 
				{
					CurrentState = PlayerState.Falling;
				}
			}
		}

		// 2. Manejo de Salto Buffering
		if (Input.IsActionJustPressed("Jump"))
		{
			_jumpBufferCounter = JumpBufferTime;
		}
		else
		{
			_jumpBufferCounter -= fDelta;
		}

		bool jumpRequested = _jumpBufferCounter > 0 || Input.IsActionPressed("Jump");

		if (jumpRequested)
		{
			if (_coyoteTimeCounter > 0 || isOnFloorOrCeiling)
			{
				if (_rotationTween != null && _rotationTween.IsValid())
				{
					_rotationTween.Kill();
				}

				if (_sprite != null)
				{
					_rotationTween = CreateTween();
					float direction = IsGravityInverted ? -1.0f : 1.0f;
					_rotationTween.TweenProperty(_sprite, "rotation", _sprite.Rotation + Mathf.Pi * direction, TimeToPeak * 2.0f);
				}

				velocity.Y = JumpVelocity * gravityDirection;
				CurrentState = PlayerState.Jumping;
				_coyoteTimeCounter = 0;
				_jumpBufferCounter = 0;
				AudioManager.Instance?.PlaySFX("Jump");
				
				if (_jumpParticles != null)
				{
					_jumpParticles.GlobalPosition = GlobalPosition + new Vector2(0, IsGravityInverted ? -16 : 16);
					_jumpParticles.Direction = new Vector2(0, IsGravityInverted ? -1 : 1);
					_jumpParticles.Color = (CurrentColor == ColorMode.Blue) ? BlueColor : OrangeColor;
					_jumpParticles.Restart();
				}
			}
			else if (Input.IsActionJustPressed("Jump") && _canDoubleJump)
			{
				if (_rotationTween != null && _rotationTween.IsValid())
				{
					_rotationTween.Kill();
				}

				if (_sprite != null)
				{
					_rotationTween = CreateTween();
					float direction = IsGravityInverted ? -1.0f : 1.0f;
					_rotationTween.TweenProperty(_sprite, "rotation", _sprite.Rotation + Mathf.Pi * direction, TimeToPeak * 2.0f);
				}

				velocity.Y = JumpVelocity * gravityDirection;
				CurrentState = PlayerState.Jumping;
				_canDoubleJump = false;
				_jumpBufferCounter = 0;
				AudioManager.Instance?.PlaySFX("Jump");
				
				if (_jumpParticles != null)
				{
					_jumpParticles.GlobalPosition = GlobalPosition + new Vector2(0, IsGravityInverted ? -16 : 16);
					_jumpParticles.Direction = new Vector2(0, IsGravityInverted ? -1 : 1);
					_jumpParticles.Color = (CurrentColor == ColorMode.Blue) ? BlueColor : OrangeColor;
					_jumpParticles.Restart();
				}
				
				if (_sprite != null)
				{
					var tween = CreateTween();
					tween.TweenProperty(_sprite, "scale", new Vector2(1.2f, 0.8f), 0.1f);
					tween.TweenProperty(_sprite, "scale", Vector2.One, 0.1f);
				}
			}
		}

		// 3. Movimiento Horizontal (Continuo o Manual + impulso de Dash)
		float dashMult = _dashTimer > 0.0f ? 1.55f : 1.0f;
		if (GameManager.CurrentMovementType == GameManager.MovementType.Manual)
		{
			float moveX = 0f;
			if (Input.IsActionPressed("ui_left") || Input.IsKeyPressed(Key.A)) moveX -= 1.0f;
			if (Input.IsActionPressed("ui_right") || Input.IsKeyPressed(Key.D)) moveX += 1.0f;
			velocity.X = moveX * Speed * dashMult;
		}
		else
		{
			velocity.X = Speed * dashMult;
		}

		// 3.5 Actualizar Score en el GameManager
		GameManager.Instance?.UpdateScore(GlobalPosition.X / 100.0f);

		// 4. Mecánica Color-Shift (Cambio de color)
		if (Input.IsActionJustPressed("color_shift"))
		{
			ToggleColor();
			AudioManager.Instance?.PlaySFX("Shift");
		}

		Velocity = velocity;
		MoveAndSlide();

		// Actualizar rastro de estela Line2D (Sprint 2)
		if (_trailLine != null && _trailLine.Visible)
		{
			_trailLine.AddPoint(GlobalPosition);
			while (_trailLine.GetPointCount() > MaxTrailPoints)
			{
				_trailLine.RemovePoint(0);
			}
		}

		// 5. Detectar colisiones contra paredes laterales (ignorando uniones de bloques de suelo/techo)
		float playerHalfHeight = ((128.0f - HitboxShrinkMargin) * Scale.Y) * 0.5f;
		float playerBottom = GlobalPosition.Y + playerHalfHeight;
		float playerTop = GlobalPosition.Y - playerHalfHeight;

		for (int i = 0; i < GetSlideCollisionCount(); i++)
		{
			var collision = GetSlideCollision(i);
			Vector2 normal = collision.GetNormal();
			
			if (!IsGravityInverted && normal.Y < -0.5f) continue;
			if (IsGravityInverted && normal.Y > 0.5f) continue;

			Vector2 contactPos = collision.GetPosition();
			if (!IsGravityInverted && contactPos.Y >= playerBottom - 8.0f) continue;
			if (IsGravityInverted && contactPos.Y <= playerTop + 8.0f) continue;

			if (collision.GetCollider() is Node2D colliderNode)
			{
				float colliderTop = colliderNode.GlobalPosition.Y - (TileSize * 0.5f);
				float colliderBottom = colliderNode.GlobalPosition.Y + (TileSize * 0.5f);
				if (!IsGravityInverted && colliderTop >= playerBottom - 10.0f) continue;
				if (IsGravityInverted && colliderBottom <= playerTop + 10.0f) continue;
			}

			if (normal.X < -0.7f)
			{
				GD.Print($"Chromash: Choque frontal letal contra pared detectado. Normal: {normal}");
				Kill("WallCollision");
				break;
			}
		}

		// 6. Detectar caída al vacío
		if ((GlobalPosition.Y > 1200.0f || GlobalPosition.Y < -1800.0f) && !IsLevelComplete)
		{
			GD.Print("Chromash: Caída al vacío");
			Kill("OutOfBounds");
		}

		_wasOnFloorLastFrame = isOnFloorOrCeiling;

		// 7. Seguimiento de cámara GD-Style
		UpdateCamera(fDelta);
	}

	public void ApplyTrampolineJump()
	{
		Vector2 velocity = Velocity;
		float gravityDirection = IsGravityInverted ? -1.0f : 1.0f;
		velocity.Y = _padVelocity * gravityDirection;
		Velocity = velocity;

		CurrentState = PlayerState.Jumping;
		_coyoteTimeCounter = 0;
		_jumpBufferCounter = 0;

		if (_rotationTween != null && _rotationTween.IsValid())
		{
			_rotationTween.Kill();
		}

		if (_sprite != null)
		{
			_rotationTween = CreateTween();
			float direction = IsGravityInverted ? -1.0f : 1.0f;
			_rotationTween.TweenProperty(_sprite, "rotation", _sprite.Rotation + (Mathf.Pi * 2.0f) * direction, TimeToPeak * 3.0f);
		}
	}

	private void SnapRotationToNearest90()
	{
		if (_sprite == null) return;
		float currentRot = _sprite.Rotation;
		float nearest90 = Mathf.Round(currentRot / (Mathf.Pi / 2.0f)) * (Mathf.Pi / 2.0f);
		
		if (_rotationTween != null && _rotationTween.IsValid())
		{
			_rotationTween.Kill();
		}
		
		_sprite.Rotation = nearest90;
	}

	private void UpdateCamera(float fDelta)
	{
		if (_camera == null || IsLevelComplete) return;

		float targetX = GlobalPosition.X;
		if (MaxCameraX.HasValue && targetX > MaxCameraX.Value)
		{
			targetX = MaxCameraX.Value;
		}

		float screenHeight = GetViewportRect().Size.Y / _camera.Zoom.Y;
		float playerY = GlobalPosition.Y;
		float currentCameraY = _camera.GlobalPosition.Y;

		float topLimit = currentCameraY - screenHeight / 6.0f;
		float bottomLimit = currentCameraY + screenHeight / 6.0f;

		if (playerY < topLimit)
		{
			_targetCameraY = playerY + screenHeight / 6.0f;
		}
		else if (playerY > bottomLimit)
		{
			_targetCameraY = playerY - screenHeight / 6.0f;
		}

		float maxCameraCenterY = _camera.LimitBottom - (screenHeight / 2.0f);
		if (_targetCameraY > maxCameraCenterY)
		{
			_targetCameraY = maxCameraCenterY;
		}

		float currentY = _camera.GlobalPosition.Y;
		float newY = Mathf.Lerp(currentY, _targetCameraY, 15.0f * fDelta);

		_camera.GlobalPosition = new Vector2(Mathf.Round(targetX), Mathf.Round(newY));
	}

	public void ToggleColor()
	{
		CurrentColor = (CurrentColor == ColorMode.Blue) ? ColorMode.Orange : ColorMode.Blue;
		GameManager.TotalColorShifts++;
		Chromash.Utils.PlatformManager.CheckAndNotifyAchievements(GetTree());
		UpdateVisuals(true);
		ApplyActiveTrail();
		
		Color targetColor = (CurrentColor == ColorMode.Blue) ? BlueColor : OrangeColor;
		ColorChangeBurst(targetColor);
	}

	public void SetGravityInverted(bool inverted)
	{
		if (IsGravityInverted == inverted) return;
		
		IsGravityInverted = inverted;
		if (_sprite != null)
		{
			_sprite.FlipV = inverted;
			
			var tween = CreateTween();
			tween.TweenProperty(_sprite, "scale", new Vector2(0.8f, 1.2f), 0.1f);
			tween.TweenProperty(_sprite, "scale", Vector2.One, 0.1f);
		}
	}

	private void UpdateVisuals(bool animate)
	{
		if (_sprite == null) return;

		Color targetColor = (CurrentColor == ColorMode.Blue) ? BlueColor : OrangeColor;

		string skin = GameManager.ActiveSkin;
		if (skin == "Spiral" || skin == "Gamer" || skin == "Smile" || skin == "Sleepy")
		{
			var tex = SkinManager.LoadColorVariantTexture(skin, CurrentColor == ColorMode.Blue);
			if (tex != null)
			{
				_sprite.Texture = tex;
			}
			targetColor = Colors.White;
		}

		var particles = GetNodeOrNull<CpuParticles2D>("CPUParticles2D");
		if (particles != null) 
		{ 
			particles.Color = targetColor;
			particles.Emitting = false;
			particles.Visible = false;
		}

		if (animate)
		{
			var tween = CreateTween().SetParallel(true).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
			
			_sprite.Scale = new Vector2(1.3f, 1.3f);
			tween.TweenProperty(_sprite, "scale", Vector2.One, 0.15f);
			tween.TweenProperty(_sprite, "modulate", targetColor, 0.1f);
		}
		else
		{
			_sprite.Modulate = targetColor;
		}
	}

	public void Kill(string causeOfDeath = "SpikeOrObstacle")
	{
		if (GameManager.IsFreeMovement) return;
		if (CurrentState == PlayerState.Dead) return;

		GD.Print("Chromash: Player Dead");
		CurrentState = PlayerState.Dead;
		GameManager.TotalDeaths++;
		AudioManager.Instance?.PlaySFX("Death");
		
		Velocity = Vector2.Zero;
		
		if (_sprite != null)
		{
			_sprite.Visible = false;
		}

		if (_deathParticles != null)
		{
			_deathParticles.GlobalPosition = GlobalPosition;
			_deathParticles.Color = (CurrentColor == ColorMode.Blue) ? BlueColor : OrangeColor;
			_deathParticles.Restart();
		}

		if (_trailLine != null)
		{
			_trailLine.Visible = false;
		}

		var hud = GetTree().CurrentScene?.FindChild("HUD", true, false) as HUD;
		int progress = hud != null ? hud.CurrentProgressPercent : 0;
		int colX = Mathf.Max(0, (int)(GlobalPosition.X / TileSize));
		int rowY = Mathf.Max(0, (int)(GlobalPosition.Y / TileSize));

		// Registrar telemetría de dificultad y mapa de calor por columna (Sprint 6)
		TelemetryManager.RecordDeath(
			GameManager.CurrentLevel,
			colX,
			rowY,
			causeOfDeath,
			CurrentColor.ToString(),
			progress
		);

		// Registrar progreso récord o récord de modo infinito (Sprints 3 y 4)
		int currentScore = GameManager.Instance != null ? GameManager.Instance.Score : 0;
		if (GameManager.IsEndlessMode)
		{
			GameManager.UpdateEndlessScore(currentScore);
		}
		else if (!GameManager.IsTestingCustomLevel)
		{
			GameManager.UpdateLevelProgress(GameManager.CurrentLevel, progress, currentScore);
		}
		
		RestartLevelWithDelay();
	}

	private async void RestartLevelWithDelay()
	{
		await ToSignal(GetTree().CreateTimer(0.5f), SceneTreeTimer.SignalName.Timeout);
		
		if (_trailLine != null && IsInstanceValid(_trailLine))
		{
			_trailLine.QueueFree();
			_trailLine = null;
		}

		// En Modo Infinito, mostrar pantalla GameOver con distancia y récord (Sprint 3)
		if (GameManager.IsEndlessMode)
		{
			var gameOver = GetTree().CurrentScene?.FindChild("GameOver", true, false) as GameOver;
			if (gameOver != null)
			{
				gameOver.ShowGameOver(GameManager.Instance != null ? GameManager.Instance.Score : 0);
				return;
			}
		}

		if (GameManager.Instance != null)
		{
			GameManager.Instance.RestartGame();
		}
		else
		{
			GetTree().ReloadCurrentScene();
		}
	}

	public void ApplyActiveSkin()
	{
		string skin = GameManager.ActiveSkin;
		switch (skin)
		{
			case "Classic":
			case "Smile":
			case "Spiral":
			case "Gamer":
			case "Sleepy":
				BlueColor = Color.Color8(52, 152, 219);
				OrangeColor = Color.Color8(230, 126, 34);
				break;
			case "Cyberpunk":
				BlueColor = Color.Color8(255, 0, 127);
				OrangeColor = Color.Color8(255, 240, 0);
				break;
			case "Acid":
				BlueColor = Color.Color8(57, 255, 20);
				OrangeColor = Color.Color8(138, 43, 226);
				break;
			case "Inferno":
				BlueColor = Color.Color8(255, 7, 58);
				OrangeColor = Color.Color8(255, 215, 0);
				break;
			case "Glitch":
				BlueColor = Color.Color8(0, 240, 255);
				OrangeColor = Color.Color8(255, 0, 127);
				break;
			case "Ghost":
				BlueColor = Color.Color8(100, 149, 237);
				OrangeColor = Color.Color8(240, 240, 240);
				break;
			case "Samurai":
				BlueColor = Color.Color8(255, 0, 127);
				OrangeColor = Color.Color8(255, 215, 0);
				break;
			case "Arcade":
				BlueColor = Color.Color8(57, 255, 20);
				OrangeColor = Color.Color8(0, 240, 255);
				break;
			case "Crown":
				BlueColor = Color.Color8(255, 215, 0);
				OrangeColor = Color.Color8(138, 43, 226);
				break;
		}

		var skinManager = GetNodeOrNull<SkinManager>("SkinManager");
		if (skinManager != null)
		{
			skinManager.ApplySkin(skin);
		}

		UpdateVisuals(false);
	}

	public void ApplyActiveTrail()
	{
		var particles = GetNodeOrNull<CpuParticles2D>("CPUParticles2D");
		if (particles != null)
		{
			particles.Emitting = false;
			particles.Visible = false;
		}

		if (_trailLine == null) return;

		string trail = GameManager.ActiveTrail;
		if (string.IsNullOrEmpty(trail))
		{
			_trailLine.Visible = false;
			return;
		}

		_trailLine.Visible = true;
		Color c1 = (CurrentColor == ColorMode.Blue) ? BlueColor : OrangeColor;
		Color c2 = c1;

		switch (trail)
		{
			case "NeonLine":
				_trailLine.Width = TrailWidth * 0.7f;
				break;
			case "PlasmaWave":
				_trailLine.Width = TrailWidth * 1.15f;
				c1 = (CurrentColor == ColorMode.Blue) ? Color.Color8(0, 240, 255) : Color.Color8(255, 0, 127);
				break;
			case "AcidBeam":
				_trailLine.Width = TrailWidth * 0.9f;
				c1 = (CurrentColor == ColorMode.Blue) ? Color.Color8(57, 255, 20) : Color.Color8(138, 43, 226);
				break;
			case "RoyalGold":
				_trailLine.Width = TrailWidth * 1.1f;
				c1 = Color.Color8(255, 215, 0);
				c2 = Color.Color8(255, 7, 58);
				break;
		}

		var grad = new Gradient();
		grad.SetColor(0, new Color(c2.R, c2.G, c2.B, 0.0f));
		grad.SetColor(1, new Color(c1.R, c1.G, c1.B, 0.85f));
		_trailLine.Gradient = grad;
	}
}
