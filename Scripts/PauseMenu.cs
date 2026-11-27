using Godot;
using System;

public partial class PauseMenu : Control
{
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        SetupButtonHoverEffects(this);
        Hide();
    }

    public override void _Process(double delta)
    {
        if (Input.IsActionJustPressed("ui_cancel"))
        {
            TogglePause();
        }
    }

    public void TogglePause()
    {
        GameManager.Instance?.TogglePause();
        bool isPaused = GameManager.Instance?.IsPaused ?? false;
        
        if (isPaused)
        {
            UpdateFreeMoveButtonText();
            AudioManager.Instance?.SetMusicPaused(true);
            Visible = true;
            Modulate = new Color(1, 1, 1, 0);
            CreateTween().TweenProperty(this, "modulate:a", 1.0f, 0.2f).SetTrans(Tween.TransitionType.Sine);
        }
        else
        {
            AudioManager.Instance?.SetMusicPaused(false);
            var tween = CreateTween();
            tween.TweenProperty(this, "modulate:a", 0.0f, 0.2f).SetTrans(Tween.TransitionType.Sine);
            tween.Chain().TweenCallback(Callable.From(Hide));
        }
    }

    private void SetupButtonHoverEffects(Node node)
    {
        foreach (Node child in node.GetChildren())
        {
            if (child is Button btn)
            {
                btn.MouseEntered += () => {
                    btn.PivotOffset = btn.Size / 2.0f;
                    CreateTween().TweenProperty(btn, "scale", new Vector2(1.1f, 1.1f), 0.1f);
                };
                btn.MouseExited += () => {
                    CreateTween().TweenProperty(btn, "scale", Vector2.One, 0.1f);
                };
            }
            SetupButtonHoverEffects(child);
        }
    }

    public void _on_resume_pressed()
    {
        TogglePause();
    }

    public void _on_restart_pressed()
    {
        TogglePause();
        GameManager.Instance?.RestartGame();
    }

    public void _on_free_move_pressed()
    {
        if (GameManager.CurrentMovementType == GameManager.MovementType.Continuous)
        {
            GameManager.CurrentMovementType = GameManager.MovementType.Manual;
        }
        else if (GameManager.CurrentMovementType == GameManager.MovementType.Manual)
        {
            GameManager.CurrentMovementType = GameManager.MovementType.Free;
        }
        else
        {
            GameManager.CurrentMovementType = GameManager.MovementType.Continuous;
        }
        UpdateFreeMoveButtonText();
    }

    private void UpdateFreeMoveButtonText()
    {
        var freeMoveBtn = GetNodeOrNull<Button>("VBoxContainer/FreeMoveButton");
        if (freeMoveBtn != null)
        {
            string modeName = "CONTINUO";
            if (GameManager.CurrentMovementType == GameManager.MovementType.Manual)
            {
                modeName = "MANUAL";
            }
            else if (GameManager.CurrentMovementType == GameManager.MovementType.Free)
            {
                modeName = "VOLAR (LIBRE)";
            }
            freeMoveBtn.Text = $"⬢ MOV.: {modeName}";
        }
    }

    public void _on_menu_pressed()
    {
        // Asegurarse de quitar la pausa antes de cambiar de escena
        if (GameManager.Instance != null && GameManager.Instance.IsPaused)
        {
            GameManager.Instance.TogglePause();
        }
        
        AudioManager.Instance?.SetMusicPaused(false);
        
        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.LoadLevel("res://UI/MainMenu.tscn");
        }
        else
        {
            GameManager.Instance?.GoToMainMenu(); // Fallback
        }
    }
}
