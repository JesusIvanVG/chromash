using Godot;
using System;
using System.Collections.Generic;
using Chromash.World;

/// <summary>
/// Generador procedural para el Modo Infinito / Arcade (Sprint 3).
/// Instancia segmentos RandomizedSegment a medida que el jugador avanza y recicla los pasados.
/// </summary>
public partial class LevelGenerator : Node2D
{
	[ExportGroup("References")]
	[Export] public Node2D PlayerNode { get; set; }

	private readonly Queue<RandomizedSegment> _activeSegments = new Queue<RandomizedSegment>();
	private Vector2 _nextSpawnPos = new Vector2(0.0f, 448.0f);
	private int _segmentCount = 0;

	public override void _Ready()
	{
		if (PlayerNode == null)
		{
			PlayerNode = GetTree().CurrentScene?.FindChild("Player", true, false) as Node2D;
		}

		if (PlayerNode is Player p)
		{
			p.Velocity = Vector2.Zero;
			p.GlobalPosition = new Vector2(64.0f, 448.0f - 60.0f);
			p.ResetPhysicsInterpolation();
			p.SetupCameraLimits();
		}

		// Generar los primeros 4 segmentos iniciales antes del primer tick de física
		for (int i = 0; i < 4; i++)
		{
			SpawnNextSegment(i == 0);
		}
	}

	public override void _Process(double delta)
	{
		if (PlayerNode == null || !IsInstanceValid(PlayerNode)) return;

		float playerX = PlayerNode.GlobalPosition.X;

		while (_nextSpawnPos.X < playerX + 1800.0f)
		{
			SpawnNextSegment(false);
		}

		while (_activeSegments.Count > 0)
		{
			var oldest = _activeSegments.Peek();
			if (oldest != null && IsInstanceValid(oldest))
			{
				if (oldest.GetExitGlobalPosition().X < playerX - 900.0f)
				{
					_activeSegments.Dequeue();
					oldest.QueueFree();
				}
				else
				{
					break;
				}
			}
			else
			{
				_activeSegments.Dequeue();
			}
		}
	}

	private void SpawnNextSegment(bool forceSafeRunway)
	{
		var seg = new RandomizedSegment();
		seg.Name = $"Segment_{_segmentCount++}";
		seg.ForceSafeRunway = forceSafeRunway;
		AddChild(seg);
		seg.GlobalPosition = _nextSpawnPos;
		seg.BuildSegment();

		_nextSpawnPos = new Vector2(seg.GetExitGlobalPosition().X, 448.0f);
		_activeSegments.Enqueue(seg);
	}
}
