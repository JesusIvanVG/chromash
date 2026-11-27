using Godot;
using System;

namespace Chromash.World;

public partial class RandomizedSegment : LevelSegment
{
	[Export] public bool RandomizePositions { get; set; } = true;
	[Export] public bool GenerateTerrain { get; set; } = true;
	public bool ForceSafeRunway { get; set; } = false;

	private enum PatternType { Runway, BasicJump, SpikeTrap, ColorWall, TrampolineBoost }

	private Vector2 _calculatedExitPosition;
	private bool _built = false;

	public override void _Ready()
	{
		BuildSegment();
		base._Ready();
	}

	public void BuildSegment()
	{
		if (_built || !GenerateTerrain) return;
		_built = true;

		var solidBlockScene = GD.Load<PackedScene>("res://Prefabs/SolidBlock.tscn");
		var obstacleScene = GD.Load<PackedScene>("res://Prefabs/Obstacle.tscn");
		var spikeScene = GD.Load<PackedScene>("res://Prefabs/Spike.tscn");
		var trampolineScene = GD.Load<PackedScene>("res://Prefabs/Trampoline.tscn");

		if (solidBlockScene != null && obstacleScene != null && spikeScene != null)
		{
			float blockWidth = 64.0f;
			float startX = 0.0f;
			float startY = 0.0f;

			PatternType pattern = ForceSafeRunway
				? PatternType.Runway
				: (PatternType)GD.RandRange(0, 4);

			switch (pattern)
			{
				case PatternType.Runway:
					_calculatedExitPosition = GenerateRunway(solidBlockScene, startX, startY, blockWidth);
					break;
				case PatternType.BasicJump:
					_calculatedExitPosition = GenerateBasicJump(solidBlockScene, spikeScene, startX, startY, blockWidth);
					break;
				case PatternType.SpikeTrap:
					_calculatedExitPosition = GenerateSpikeTrap(solidBlockScene, spikeScene, startX, startY, blockWidth);
					break;
				case PatternType.ColorWall:
					_calculatedExitPosition = GenerateColorWall(solidBlockScene, obstacleScene, startX, startY, blockWidth);
					break;
				case PatternType.TrampolineBoost:
					_calculatedExitPosition = GenerateTrampolineBoost(solidBlockScene, spikeScene, trampolineScene, startX, startY, blockWidth);
					break;
			}

			if (RandomizePositions && !ForceSafeRunway)
			{
				int numCollectibles = GD.RandRange(1, 2);
				var collectibleScene = GD.Load<PackedScene>("res://Prefabs/Collectible.tscn");
				if (collectibleScene != null)
				{
					for (int i = 0; i < numCollectibles; i++)
					{
						var orb = collectibleScene.Instantiate<Collectible>();
						orb.Type = GD.Randf() > 0.8f ? Collectible.PowerUpType.SuperCoin : Collectible.PowerUpType.Coin;
						AddChild(orb);
						float randomX = (float)GD.RandRange(128, Math.Max(192, (int)_calculatedExitPosition.X - 64));
						float randomY = startY - (float)GD.RandRange(96, 160);
						orb.Position = new Vector2(randomX, randomY);
					}
				}
			}

			var exitMarker = GetNodeOrNull<Marker2D>("ExitMarker");
			if (exitMarker == null)
			{
				exitMarker = new Marker2D();
				exitMarker.Name = "ExitMarker";
				AddChild(exitMarker);
			}
			exitMarker.Position = _calculatedExitPosition;
		}
	}

	private Vector2 GenerateRunway(PackedScene solid, float startX, float startY, float width)
	{
		for (int i = 0; i < 12; i++) SpawnBlockColumn(solid, startX + (i * width), startY, width);
		return new Vector2(startX + (12 * width), startY);
	}

	private Vector2 GenerateBasicJump(PackedScene solid, PackedScene spike, float startX, float startY, float width)
	{
		for (int i = 0; i < 12; i++)
		{
			SpawnBlockColumn(solid, startX + (i * width), startY, width);
			if (i == 5)
			{
				SpawnItem(spike, startX + (i * width), startY - width);
			}
		}
		return new Vector2(startX + (12 * width), startY);
	}

	private Vector2 GenerateSpikeTrap(PackedScene solid, PackedScene spike, float startX, float startY, float width)
	{
		for (int i = 0; i < 12; i++)
		{
			SpawnBlockColumn(solid, startX + (i * width), startY, width);
			if (i == 5 || i == 6) SpawnItem(spike, startX + (i * width), startY - width);
		}
		return new Vector2(startX + (12 * width), startY);
	}

	private Vector2 GenerateColorWall(PackedScene solid, PackedScene obs, float startX, float startY, float width)
	{
		Player.ColorMode wallColor = GD.Randf() > 0.5f ? Player.ColorMode.Blue : Player.ColorMode.Orange;
		for (int i = 0; i < 12; i++)
		{
			SpawnBlockColumn(solid, startX + (i * width), startY, width);
			if (i == 6)
			{
				for (int h = 1; h <= 3; h++)
				{
					var wall = SpawnItem(obs, startX + (i * width), startY - (h * width)) as Obstacle;
					if (wall != null) wall.ObstacleColor = wallColor;
				}
			}
		}
		return new Vector2(startX + (12 * width), startY);
	}

	private Vector2 GenerateTrampolineBoost(PackedScene solid, PackedScene spike, PackedScene tramp, float startX, float startY, float width)
	{
		for (int i = 0; i < 14; i++)
		{
			SpawnBlockColumn(solid, startX + (i * width), startY, width);
			if (i == 4 && tramp != null)
			{
				SpawnItem(tramp, startX + (i * width), startY - width);
			}
			else if (i >= 5 && i <= 7)
			{
				SpawnItem(spike, startX + (i * width), startY - width);
			}
		}
		return new Vector2(startX + (14 * width), startY);
	}

	private void SpawnBlockColumn(PackedScene prefab, float x, float y, float width)
	{
		SpawnBlock(prefab, x, y);
		SpawnBlock(prefab, x, y + width);
		SpawnBlock(prefab, x, y + (width * 2.0f));
	}

	private Node2D SpawnBlock(PackedScene prefab, float x, float y)
	{
		var node = prefab.Instantiate<Node2D>();
		AddChild(node);
		node.Position = new Vector2(x, y);
		return node;
	}

	private Node2D SpawnItem(PackedScene prefab, float x, float y)
	{
		var node = prefab.Instantiate<Node2D>();
		AddChild(node);
		node.Position = new Vector2(x, y);
		return node;
	}
}
