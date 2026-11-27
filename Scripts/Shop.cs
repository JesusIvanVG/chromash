using Godot;
using System;
using System.Collections.Generic;

public partial class Shop : Control
{
	private Label _coinCounter;
	private GridContainer _skinsGrid;
	private GridContainer _trailsGrid;

	public class ShopItem
	{
		public string Name { get; set; }
		public string Description { get; set; }
		public int Cost { get; set; }
		public Color PreviewColor1 { get; set; }
		public Color PreviewColor2 { get; set; }
	}

	// Sprint 2: Las 12 skins disponibles en la tienda
	private List<ShopItem> _skins = new List<ShopItem>
	{
		new ShopItem { Name = "Smile", Description = "Sonrisita Neón", Cost = 0, PreviewColor1 = Color.Color8(52, 152, 219), PreviewColor2 = Color.Color8(230, 126, 34) },
		new ShopItem { Name = "Spiral", Description = "Ojos Locos Neón", Cost = 100, PreviewColor1 = Color.Color8(52, 152, 219), PreviewColor2 = Colors.White },
		new ShopItem { Name = "Sleepy", Description = "Dormilón Neón", Cost = 150, PreviewColor1 = Color.Color8(128, 128, 128), PreviewColor2 = Colors.Cyan },
		new ShopItem { Name = "Gamer", Description = "Gafitas Neón", Cost = 200, PreviewColor1 = Color.Color8(139, 69, 19), PreviewColor2 = Colors.Cyan },
		new ShopItem { Name = "Cyberpunk", Description = "Visor Futurista", Cost = 250, PreviewColor1 = Color.Color8(255, 0, 127), PreviewColor2 = Color.Color8(255, 240, 0) },
		new ShopItem { Name = "Acid", Description = "Tóxico Radioactivo", Cost = 300, PreviewColor1 = Color.Color8(57, 255, 20), PreviewColor2 = Color.Color8(138, 43, 226) },
		new ShopItem { Name = "Inferno", Description = "Fuego Demoníaco", Cost = 350, PreviewColor1 = Color.Color8(255, 7, 58), PreviewColor2 = Color.Color8(255, 215, 0) },
		new ShopItem { Name = "Glitch", Description = "Error de Sistema", Cost = 400, PreviewColor1 = Color.Color8(0, 240, 255), PreviewColor2 = Color.Color8(255, 0, 127) },
		new ShopItem { Name = "Ghost", Description = "Espectro Nocturno", Cost = 450, PreviewColor1 = Color.Color8(100, 149, 237), PreviewColor2 = Color.Color8(240, 240, 240) },
		new ShopItem { Name = "Samurai", Description = "Guerrero Neón", Cost = 500, PreviewColor1 = Color.Color8(255, 0, 127), PreviewColor2 = Color.Color8(255, 215, 0) },
		new ShopItem { Name = "Arcade", Description = "Invasor Retro 8-Bit", Cost = 600, PreviewColor1 = Color.Color8(57, 255, 20), PreviewColor2 = Color.Color8(0, 240, 255) },
		new ShopItem { Name = "Crown", Description = "Realeza Suprema", Cost = 800, PreviewColor1 = Color.Color8(255, 215, 0), PreviewColor2 = Color.Color8(138, 43, 226) }
	};

	// Sprint 2: Sistema de Estelas reactivado
	private List<ShopItem> _trails = new List<ShopItem>
	{
		new ShopItem { Name = "NeonLine", Description = "Cinta de Luz Pura", Cost = 100, PreviewColor1 = Color.Color8(52, 152, 219), PreviewColor2 = Color.Color8(230, 126, 34) },
		new ShopItem { Name = "PlasmaWave", Description = "Estela Energética Ancha", Cost = 200, PreviewColor1 = Color.Color8(255, 0, 127), PreviewColor2 = Color.Color8(0, 240, 255) },
		new ShopItem { Name = "AcidBeam", Description = "Rayo Láser Ácido", Cost = 300, PreviewColor1 = Color.Color8(57, 255, 20), PreviewColor2 = Color.Color8(138, 43, 226) },
		new ShopItem { Name = "RoyalGold", Description = "Cometa Imperial Dorado", Cost = 500, PreviewColor1 = Color.Color8(255, 215, 0), PreviewColor2 = Color.Color8(255, 7, 58) }
	};

	public override void _Ready()
	{
		_coinCounter = GetNode<Label>("CoinCounter");
		_skinsGrid = GetNode<GridContainer>("TabContainer/SKINS (Colores)/SkinsGrid");
		_trailsGrid = GetNode<GridContainer>("TabContainer/ESTELAS (Efectos)/TrailsGrid");

		// Sprint 2: Habilitar la pestaña de estelas
		var tabContainer = GetNodeOrNull<TabContainer>("TabContainer");
		if (tabContainer != null)
		{
			tabContainer.SetTabHidden(1, false);
		}

		GetNode<Button>("BackButton").Pressed += () => {
			GetTree().ChangeSceneToFile("res://UI/MainMenu.tscn");
		};

		UpdateCoinsDisplay();
		PopulateSkins();
		PopulateTrails();
	}

	private void UpdateCoinsDisplay()
	{
		_coinCounter.Text = $"Monedas: {GameManager.TotalCoins}";
	}

	private void PopulateSkins()
	{
		foreach (Node child in _skinsGrid.GetChildren())
		{
			child.QueueFree();
		}

		foreach (var skin in _skins)
		{
			var card = CreateItemCard(skin, true);
			_skinsGrid.AddChild(card);
		}
	}

	private void PopulateTrails()
	{
		foreach (Node child in _trailsGrid.GetChildren())
		{
			child.QueueFree();
		}

		foreach (var trail in _trails)
		{
			var card = CreateItemCard(trail, false);
			_trailsGrid.AddChild(card);
		}
	}

	private VBoxContainer CreateItemCard(ShopItem item, bool isSkin)
	{
		var card = new VBoxContainer();
		card.CustomMinimumSize = new Vector2(210, 240);
		
		var panel = new PanelContainer();
		panel.SizeFlagsVertical = SizeFlags.ExpandFill;
		
		var panelStyle = new StyleBoxFlat();
		panelStyle.BgColor = Color.Color8(15, 15, 30);
		panelStyle.BorderWidthLeft = panelStyle.BorderWidthTop = panelStyle.BorderWidthRight = panelStyle.BorderWidthBottom = 2;
		
		bool isActive = isSkin ? (GameManager.ActiveSkin == item.Name) : (GameManager.ActiveTrail == item.Name);
		panelStyle.BorderColor = isActive ? Color.Color8(46, 204, 113) : Color.Color8(60, 60, 90);
		panelStyle.CornerRadiusTopLeft = panelStyle.CornerRadiusTopRight = panelStyle.CornerRadiusBottomRight = panelStyle.CornerRadiusBottomLeft = 10;
		panel.AddThemeStyleboxOverride("panel", panelStyle);

		var content = new VBoxContainer();
		content.AddThemeConstantOverride("separation", 10);
		content.Alignment = BoxContainer.AlignmentMode.Center;

		var margin = new MarginContainer();
		margin.AddThemeConstantOverride("margin_left", 10);
		margin.AddThemeConstantOverride("margin_right", 10);
		margin.AddThemeConstantOverride("margin_top", 10);
		margin.AddThemeConstantOverride("margin_bottom", 10);
		panel.AddChild(margin);
		margin.AddChild(content);

		var labelName = new Label();
		labelName.Text = item.Name.ToUpper();
		labelName.HorizontalAlignment = HorizontalAlignment.Center;
		labelName.AddThemeFontSizeOverride("font_size", 18);
		labelName.AddThemeColorOverride("font_color", isActive ? Color.Color8(46, 204, 113) : Colors.White);
		content.AddChild(labelName);

		var preview = new HBoxContainer();
		preview.Alignment = BoxContainer.AlignmentMode.Center;
		
		if (isSkin)
		{
			var texture = SkinManager.CreateProceduralSkin(item.Name);
			
			var textureRect = new TextureRect();
			textureRect.CustomMinimumSize = new Vector2(56, 56);
			textureRect.Texture = texture;
			textureRect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
			textureRect.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
			textureRect.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
			textureRect.TextureFilter = TextureFilterEnum.Nearest;
			
			preview.AddChild(textureRect);
		}
		else
		{
			preview.AddThemeConstantOverride("separation", 0);
			
			var colorBox1 = new ColorRect();
			colorBox1.CustomMinimumSize = new Vector2(45, 18);
			colorBox1.Color = item.PreviewColor1;
			
			var colorBox2 = new ColorRect();
			colorBox2.CustomMinimumSize = new Vector2(45, 18);
			colorBox2.Color = item.PreviewColor2;
			
			preview.AddChild(colorBox1);
			preview.AddChild(colorBox2);
		}
		content.AddChild(preview);

		var labelDesc = new Label();
		labelDesc.Text = item.Description;
		labelDesc.HorizontalAlignment = HorizontalAlignment.Center;
		labelDesc.AddThemeFontSizeOverride("font_size", 12);
		labelDesc.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		content.AddChild(labelDesc);

		var btn = new Button();
		btn.CustomMinimumSize = new Vector2(160, 40);
		btn.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;

		bool isUnlocked = isSkin ? GameManager.IsSkinUnlocked(item.Name) : GameManager.IsTrailUnlocked(item.Name);

		if (isActive)
		{
			if (isSkin)
			{
				btn.Text = "EQUIPADO";
				btn.Disabled = true;
				btn.Modulate = Color.Color8(46, 204, 113);
			}
			else
			{
				btn.Text = "QUITAR ESTELA";
				btn.Modulate = Color.Color8(46, 204, 113);
				btn.Pressed += () => {
					GameManager.ActiveTrail = "";
					GameManager.SaveCompletedLevels();
					PopulateTrails();
					AudioManager.Instance?.PlaySFX("Shift");
				};
			}
		}
		else if (isUnlocked)
		{
			btn.Text = "EQUIPAR";
			btn.Pressed += () => {
				if (isSkin) GameManager.ActiveSkin = item.Name;
				else GameManager.ActiveTrail = item.Name;
				
				GameManager.SaveCompletedLevels();
				
				UpdateCoinsDisplay();
				if (isSkin) PopulateSkins();
				else PopulateTrails();
				
				AudioManager.Instance?.PlaySFX("Shift");
			};
			btn.Modulate = Color.Color8(52, 152, 219);
		}
		else
		{
			btn.Text = $"COMPRAR ({item.Cost})";
			if (GameManager.TotalCoins >= item.Cost)
			{
				btn.Pressed += () => {
					if (GameManager.SpendCoins(item.Cost))
					{
						if (isSkin) GameManager.UnlockSkin(item.Name);
						else GameManager.UnlockTrail(item.Name);
						
						UpdateCoinsDisplay();
						if (isSkin) PopulateSkins();
						else PopulateTrails();
						
						AudioManager.Instance?.PlaySFX("PowerUp");
					}
				};
				btn.Modulate = Color.Color8(230, 126, 34);
			}
			else
			{
				btn.Disabled = true;
				btn.Text = $"BLOQUEADO ({item.Cost})";
				btn.Modulate = Color.Color8(120, 120, 120);
			}
		}

		card.AddChild(panel);
		content.AddChild(btn);
		return card;
	}
}
