using Godot;
using System;
using System.Collections.Generic;

/// <summary>
/// Gestor de Skins para el jugador en Chromash.
/// Permite registrar una lista de texturas y aplicarlas al Sprite2D del jugador en tiempo de ejecución.
/// Soporta la generación dinámica y procedural de las 11+ skins de neón en memoria con caché estática.
/// </summary>
public partial class SkinManager : Node
{
	[ExportGroup("Skins Configuration")]
	[Export] public Godot.Collections.Array<Texture2D> SkinTextures { get; set; } = new();
	[Export] public Godot.Collections.Array<string> SkinNames { get; set; } = new();

	private static readonly Dictionary<string, Texture2D> _cachedSkins = new();
	private Sprite2D _playerSprite;

	public static readonly string[] AllSkinNames = new[]
	{
		"Smile", "Spiral", "Gamer", "Sleepy",
		"Cyberpunk", "Acid", "Inferno", "Glitch", "Ghost", "Samurai", "Arcade", "Crown"
	};

	public override void _Ready()
	{
		var player = GetParent() as Player;
		if (player != null)
		{
			_playerSprite = player.GetNodeOrNull<Sprite2D>("Sprite2D");
		}
		else
		{
			var playerNode = GetTree().CurrentScene?.FindChild("Player", true, false) as Player;
			if (playerNode != null)
			{
				_playerSprite = playerNode.GetNodeOrNull<Sprite2D>("Sprite2D");
			}
		}

		if (SkinTextures.Count == 0)
		{
			GenerateProceduralSkins();
		}

		if (_playerSprite == null)
		{
			GD.PrintErr("SkinManager Error: No se pudo encontrar el nodo 'Sprite2D' del jugador.");
		}
	}

	private void GenerateProceduralSkins()
	{
		foreach (var name in AllSkinNames)
		{
			var tex = CreateProceduralSkin(name);
			if (tex != null)
			{
				SkinTextures.Add(tex);
				SkinNames.Add(name);
			}
		}
	}

	private static Texture2D LoadImageTextureSafe(string resPath)
	{
		if (ResourceLoader.Exists(resPath))
		{
			var loaded = GD.Load<Texture2D>(resPath);
			if (loaded != null) return loaded;
		}
		string globalPath = ProjectSettings.GlobalizePath(resPath);
		if (System.IO.File.Exists(globalPath))
		{
			var img = Image.LoadFromFile(globalPath);
			if (img != null && !img.IsEmpty())
			{
				return ImageTexture.CreateFromImage(img);
			}
		}
		return null;
	}

	public static Texture2D LoadColorVariantTexture(string skinName, bool isBlue)
	{
		string suffix = isBlue ? "Blue" : "Orange";
		string cacheKey = $"{skinName}_{suffix}";
		if (_cachedSkins.TryGetValue(cacheKey, out var cached) && cached != null)
		{
			return cached;
		}

		string path = $"res://Assets/Skins/{skinName}{suffix}.png";
		var tex = LoadImageTextureSafe(path);
		if (tex != null)
		{
			_cachedSkins[cacheKey] = tex;
		}
		return tex;
	}

	public static Texture2D CreateProceduralSkin(string name)
	{
		if (_cachedSkins.TryGetValue(name, out var cached) && cached != null)
		{
			return cached;
		}

		int size = 128;
		var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
		image.Fill(new Color(0, 0, 0, 0));

		Color mainColor = Colors.White;
		Color eyeColor = Colors.White;

		if (name == "Smile" || name == "Spiral" || name == "Sleepy" || name == "Gamer")
		{
			var texture = LoadColorVariantTexture(name, true);
			if (texture != null)
			{
				_cachedSkins[name] = texture;
				return texture;
			}
			mainColor = Color.Color8(128, 128, 128);
			eyeColor = Colors.White;
			DrawRectBorder(image, 8, 8, 112, 112, 8, mainColor);
		}
		else if (name == "Cyberpunk")
		{
			mainColor = Color.Color8(255, 0, 127);
			eyeColor = Color.Color8(255, 240, 0);

			DrawRectBorder(image, 8, 8, 112, 112, 8, mainColor);
			DrawRect(image, 24, 48, 80, 20, eyeColor);
			DrawRect(image, 36, 52, 12, 12, mainColor);
			DrawRect(image, 80, 52, 12, 12, mainColor);
			DrawRect(image, 20, 20, 12, 4, mainColor);
			DrawRect(image, 96, 20, 12, 4, mainColor);
			DrawRect(image, 20, 104, 12, 4, mainColor);
			DrawRect(image, 96, 104, 12, 4, mainColor);
		}
		else if (name == "Acid")
		{
			mainColor = Color.Color8(57, 255, 20);
			eyeColor = Color.Color8(138, 43, 226);

			DrawRectBorder(image, 8, 8, 112, 112, 8, mainColor);

			for (int y = 0; y < 16; y++)
			{
				for (int x = 0; x < 24 - y; x++)
				{
					if (x + 28 < size && y + 42 < size) image.SetPixel(x + 28, y + 42, eyeColor);
				}
				for (int x = 0; x < 24 - y; x++)
				{
					if (100 - x >= 0 && y + 42 < size) image.SetPixel(100 - x, y + 42, eyeColor);
				}
			}

			DrawRect(image, 44, 76, 40, 8, mainColor);
			DrawRect(image, 52, 70, 4, 20, eyeColor);
			DrawRect(image, 62, 70, 4, 20, eyeColor);
			DrawRect(image, 72, 70, 4, 20, eyeColor);
		}
		else if (name == "Inferno")
		{
			mainColor = Color.Color8(255, 7, 58);
			eyeColor = Color.Color8(255, 215, 0);

			DrawRectBorder(image, 8, 8, 112, 112, 8, mainColor);
			// Cuernos de fuego superiores
			DrawRect(image, 20, 16, 16, 12, eyeColor);
			DrawRect(image, 92, 16, 16, 12, eyeColor);
			// Ojos ardientes
			DrawRect(image, 28, 46, 22, 14, eyeColor);
			DrawRect(image, 78, 46, 22, 14, eyeColor);
			// Sonrisa dentada de fuego
			DrawRect(image, 32, 82, 64, 10, eyeColor);
			DrawRect(image, 44, 78, 8, 18, mainColor);
			DrawRect(image, 60, 78, 8, 18, mainColor);
			DrawRect(image, 76, 78, 8, 18, mainColor);
		}
		else if (name == "Glitch")
		{
			mainColor = Color.Color8(0, 240, 255);
			eyeColor = Color.Color8(255, 255, 255);

			DrawRectBorder(image, 8, 8, 112, 112, 8, mainColor);
			DrawRect(image, 24, 28, 48, 6, Color.Color8(255, 0, 127));
			DrawRect(image, 64, 90, 40, 6, Color.Color8(57, 255, 20));
			DrawRect(image, 28, 44, 20, 20, eyeColor);
			DrawRect(image, 76, 52, 20, 20, eyeColor);
		}
		else if (name == "Ghost")
		{
			mainColor = Color.Color8(180, 200, 255);
			eyeColor = Color.Color8(240, 240, 240);

			DrawRectBorder(image, 8, 8, 112, 112, 8, mainColor);
			DrawRect(image, 32, 40, 20, 20, eyeColor);
			DrawRect(image, 76, 40, 20, 20, eyeColor);
			DrawRect(image, 38, 60, 8, 16, Color.Color8(100, 149, 237));
			DrawRect(image, 82, 60, 8, 16, Color.Color8(100, 149, 237));
		}
		else if (name == "Samurai")
		{
			mainColor = Color.Color8(255, 0, 127);
			eyeColor = Color.Color8(255, 215, 0);

			DrawRectBorder(image, 8, 8, 112, 112, 8, mainColor);
			DrawRect(image, 56, 12, 16, 20, eyeColor);
			DrawRect(image, 60, 4, 8, 12, mainColor);
			DrawRect(image, 28, 48, 72, 16, mainColor);
			DrawRect(image, 36, 52, 56, 8, eyeColor);
			DrawRect(image, 16, 88, 12, 16, mainColor);
			DrawRect(image, 100, 88, 12, 16, mainColor);
		}
		else if (name == "Arcade")
		{
			mainColor = Color.Color8(57, 255, 20);
			eyeColor = Color.Color8(0, 240, 255);

			DrawRectBorder(image, 8, 8, 112, 112, 8, mainColor);
			DrawRect(image, 24, 16, 12, 16, mainColor);
			DrawRect(image, 92, 16, 12, 16, mainColor);
			DrawRect(image, 32, 48, 16, 16, eyeColor);
			DrawRect(image, 80, 48, 16, 16, eyeColor);
			DrawRect(image, 24, 104, 16, 8, mainColor);
			DrawRect(image, 88, 104, 16, 8, mainColor);
		}
		else if (name == "Crown")
		{
			mainColor = Color.Color8(255, 215, 0);
			eyeColor = Color.Color8(138, 43, 226);

			DrawRectBorder(image, 8, 8, 112, 112, 8, mainColor);
			DrawRect(image, 24, 16, 16, 16, mainColor);
			DrawRect(image, 56, 8, 16, 24, mainColor);
			DrawRect(image, 88, 16, 16, 16, mainColor);
			DrawRect(image, 28, 20, 8, 8, eyeColor);
			DrawRect(image, 60, 12, 8, 8, eyeColor);
			DrawRect(image, 92, 20, 8, 8, eyeColor);
			DrawRect(image, 32, 52, 20, 16, eyeColor);
			DrawRect(image, 76, 52, 20, 16, eyeColor);
			DrawRect(image, 38, 56, 8, 8, Colors.White);
			DrawRect(image, 82, 56, 8, 8, Colors.White);
		}

		var tex = ImageTexture.CreateFromImage(image);
		_cachedSkins[name] = tex;
		return tex;
	}

	public static void DrawRectBorder(Image img, int x, int y, int w, int h, int thickness, Color color)
	{
		DrawRect(img, x, y, w, thickness, color);
		DrawRect(img, x, y + h - thickness, w, thickness, color);
		DrawRect(img, x, y, thickness, h, color);
		DrawRect(img, x + w - thickness, y, thickness, h, color);
	}

	public static void DrawRect(Image img, int startX, int startY, int w, int h, Color color)
	{
		for (int y = startY; y < startY + h; y++)
		{
			for (int x = startX; x < startX + w; x++)
			{
				if (x >= 0 && x < img.GetWidth() && y >= 0 && y < img.GetHeight())
				{
					img.SetPixel(x, y, color);
				}
			}
		}
	}

	public void ApplySkin(string skinName)
	{
		if (_playerSprite == null)
		{
			return;
		}

		int index = SkinNames.IndexOf(skinName);
		if (index >= 0 && index < SkinTextures.Count)
		{
			var texture = SkinTextures[index];
			if (texture != null)
			{
				_playerSprite.Texture = texture;
			}
		}
		else
		{
			var tex = CreateProceduralSkin(skinName);
			if (tex != null)
			{
				_playerSprite.Texture = tex;
			}
		}
	}
}
