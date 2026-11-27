using Godot;
using System;

public partial class Goal : Area2D
{
    public override void _Ready()
    {
        BodyEntered += OnBodyEntered;
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body is Player player && !player.IsLevelComplete)
        {
            GD.Print("Chromash: LEVEL COMPLETE!");
            
            // Indicar al jugador que el nivel terminó para detener la cámara (en caso de que no esté pausado el _PhysicsProcess)
            player.IsLevelComplete = true;
            
            // Mostrar menú de Nivel Completado
            var menuScene = GD.Load<PackedScene>("res://UI/LevelCompleteMenu.tscn");
            if (menuScene != null)
            {
                var canvasLayer = new CanvasLayer();
                canvasLayer.Layer = 100; // Por encima de todo
                
                var menu = menuScene.Instantiate<Control>();
                canvasLayer.AddChild(menu);
                GetTree().CurrentScene.AddChild(canvasLayer);
                
                // Pausar el juego tal como se hace en el menú de pausa
                if (GameManager.Instance != null && !GameManager.Instance.IsPaused)
                {
                    GameManager.Instance.TogglePause();
                }
            }
            
            // Marcar nivel actual como completado
            GameManager.MarkLevelCompleted(GameManager.CurrentLevel);
        }
    }
}
