# Documentación Técnica de Cambios — Chromash

Este documento detalla todas las correcciones de errores críticos de física/generación de niveles, la implementación de los **Sprints 1 al 4** y la validación en tiempo de ejecución realizada con `godot-mcp`.

---

## 1. Correcciones Críticas de Física y Generación de Suelo

### 1.1. Muerte al iniciar el nivel y caída a través del piso
* **Causa raíz:**
  1. `LevelMapper` instanciaba las columnas del nivel únicamente dentro de `_Process(double delta)`. Como Godot ejecuta `_PhysicsProcess` antes o de forma desacoplada del primer `_Process`, el jugador caía por gravedad durante los primeros frames sin que existiera ningún bloque físico debajo, o quedaba incrustado dentro de la fila del suelo cuando ésta aparecía, disparando `Choque frontal letal contra pared detectado. Normal: (-1, 0)`.
  2. Al rozar la unión entre dos `StaticBody2D` contiguos del suelo a alta velocidad, `MoveAndSlide()` reportaba ocasionalmente una normal horizontal `(-1, 0)` a la altura exacta de los pies del jugador.
* **Solución implementada:**
  * **Pre-generación síncrona (`Scripts/LevelMapper.cs`):** En `LevelMapper.GenerateLevel()`, tras posicionar al jugador, se instancian síncronamente las primeras `45` columnas (`SpawnColumn(0..45)`) y se invoca `_player.ResetPhysicsInterpolation()` antes del primer tick de física.
  * **Filtrado de colisiones fantasma en uniones de bloques (`Scripts/Player.cs`):** En `Player._PhysicsProcess()`, antes de declarar muerte por impacto horizontal (`Normal.X < -0.7f`), se verifica la altura del punto de contacto (`contactY`) respecto a los pies/cabeza del jugador y el borde superior (`colliderTop`) del bloque colisionado. Si el contacto ocurre en la superficie de apoyo, se ignora como costura entre bloques.

### 1.2. Niveles sin suelo visible (solo pinchos)
* **Causa raíz:**
  * `LevelMapper.SpawnColumn` dibuja la textura continua `GroundSkin.png` en la fila `_lines.Length - 3` y oculta los sprites individuales en las últimas 3 filas (`y >= _lines.Length - 3`).
  * Mientras que el Nivel 1 tenía 3 filas inferiores de bloques `'B'`, los Niveles 2 al 7 (`World1Levels[1..3]` y `World2Levels[0..2]`) tenían una sola fila `'B'` al final. Como consecuencia, la única fila de suelo caía dentro del rango `y >= _lines.Length - 3` (ocultándose su sprite), y la fila `_lines.Length - 3` era aire (`'.'`), por lo que tampoco se renderizaba `GroundSkin.png`.
* **Solución implementada (`Scripts/LevelMapper.cs`):**
  * Se añadieron las 3 capas inferiores de bloques `'B'` en las matrices de los Niveles 2 al 7.
  * Se incorporó una normalización automática al inicio de `LevelMapper.GenerateLevel()` que garantiza que cualquier nivel tenga siempre sus 3 filas base de soporte antes de procesar huecos y superficies.

---

## 2. Sprint 1: Core Gameplay y Sincronización de Nivel

### 2.1. Barra de Progreso en `HUD` desde el segundo 0
* **Archivos:** `Scripts/LevelMapper.cs`, `Scripts/HUD.cs`, `UI/HUD.tscn`
* **Cambios:**
  * `LevelMapper` expone `GoalWorldX` y `StartWorldX`, calculando la columna de la meta (`'W'`) al analizar `_lines` en `GenerateLevel()` sin esperar a que el nodo `Goal` sea instanciado dinámicamente.
  * `HUD` consulta `LevelMapper.GoalWorldX` desde `_Ready()`, actualiza la `ProgressBar` de `0%` a `100%`, añade una etiqueta numérica de porcentaje (`_percentLabel`) y expone `CurrentProgressPercent`.

### 2.2. Zonas de Gravedad (`'G'`) y Power-Ups (`'J'`, `'D'`)
* **Archivos:** `Prefabs/GravityZone.tscn`, `Scripts/GravityZone.cs`, `Scripts/LevelMapper.cs`, `Scripts/Collectible.cs`, `Scripts/Player.cs`
* **Cambios:**
  * Creado el prefab `Prefabs/GravityZone.tscn` con shader neón violeta y área de colisión vinculada a `GravityZone.cs`.
  * Añadido el carácter `'G'` en `LevelMapper.SpawnColumn` para alternar la inversión de gravedad (`InvertGravity = (y < _lines.Length / 2)`).
  * Añadidos los caracteres `'J'` (`PowerUpType.DoubleJump`) y `'D'` (`PowerUpType.Dash`) en `LevelMapper.SpawnColumn`.
  * Implementados `Player.GrantDoubleJumpImmediate()` y `Player.ActivateDash(float duration = 0.28f, float speedMultiplier = 1.85f)` con impulso horizontal e inmunidad temporal a gravedad durante el dash.

### 2.3. Registro de Efectos de Sonido (`AudioManager`)
* **Archivos:** `Scripts/AudioManager.cs`, `Scripts/Player.cs`
* **Cambios:**
  * Registrado el efecto `"PowerUp"` en `AudioManager._Ready()` (con fallback automático a `Collect.wav` y ajuste de `PitchScale = 1.25f`).
  * Habilitada la reproducción de `AudioManager.Instance?.PlaySFX("Jump")` al saltar en `Player.cs`.

---

## 3. Sprint 2: Audio Reactivo, Shaders y Tienda Completa

### 3.1. Mundo Reactivo al Ritmo (`AudioManager.OnBeat`)
* **Archivos:** `Assets/Shaders/neon_glow.gdshader`, `Scripts/LevelMapper.cs`, `Scripts/Obstacle.cs`, `Scripts/Player.cs`
* **Cambios:**
  * Añadido `uniform float beat_impulse : hint_range(0.0, 2.0) = 0.0;` en `neon_glow.gdshader` para modular el grosor del borde y la intensidad del brillo en cada pulso musical.
  * `LevelMapper` y `Obstacle` se suscriben a `AudioManager.Instance.OnBeat`, aplicando un decaimiento suave sobre `beat_impulse` en todos los `ShaderMaterial` activos.
  * `Player.OnMusicBeat` aplica un pulso de zoom (`1.6` → `1.635` → `1.6`) en la `Camera2D` cada 4 beats y se configuró `process_callback = 0` en `Prefabs/Player.tscn` para eliminar advertencias de interpolación física.

### 3.2. Catálogo Completo de 12 Skins y 4 Estelas (`Line2D`)
* **Archivos:** `Scripts/SkinManager.cs`, `Scripts/Shop.cs`, `Scripts/Player.cs`
* **Cambios:**
  * Eliminados los errores `Failed loading resource: res://Assets/Skins/SpiralBlue.png` en `SkinManager.LoadImageTextureSafe` y cacheadas todas las texturas en un diccionario estático `_cachedSkins`.
  * Habilitadas las **12 skins** en `SkinManager` y `Shop`: `Smile`, `Spiral`, `Sleepy`, `Gamer`, `Cyberpunk`, `Acid`, `Inferno`, `Glitch`, `Ghost`, `Samurai`, `Arcade` y `Crown`.
  * Reactivada la pestaña **ESTELAS (Efectos)** en `Shop.cs` con 4 estelas (`NeonLine`, `PlasmaWave`, `AcidBeam`, `RoyalGold`) renderizadas mediante un nodo `Line2D` dinámico en `Player.SetupTrail` y `Player.UpdateTrail`.

---

## 4. Sprint 3: Progresión Unificada, Menú de Opciones y Modo Infinito

### 4.1. Progresión y Porcentaje Récord por Nivel
* **Archivos:** `Scripts/GameManager.cs`, `Scripts/LevelHexButton.cs`, `Scripts/LevelSelection.cs`, `Scripts/Player.cs`, `Scripts/Goal.cs`
* **Cambios:**
  * `GameManager` almacena `best_progress` (`Dictionary<int, int>`) en `user://completed_levels.cfg`, actualizándolo al morir (`Player.Kill`) o al completar el nivel (`Goal.OnBodyEntered`).
  * `LevelHexButton` consulta `GameManager.GetBestProgress(LevelIndex)` y muestra el porcentaje real en su barra e indicador de texto.

### 4.2. Menú de Opciones Persistente (`user://settings.cfg`)
* **Archivos:** `UI/OptionsMenu.tscn`, `Scripts/OptionsMenu.cs`, `Scripts/AudioManager.cs`, `Scripts/MainMenu.cs`
* **Cambios:**
  * Creada la interfaz `UI/OptionsMenu.tscn` y el controlador `Scripts/OptionsMenu.cs` con:
    * Sliders de volumen para los buses `Music` y `SFX` (creados automáticamente en `AudioManager.EnsureAudioBuses()`).
    * Slider de **Offset de Latencia Rítmica** (`-200 ms` a `+200 ms`) sincronizado con `AudioManager.BeatOffsetMs`.
    * Toggles de **Pantalla Completa** y **VSync**.
    * Selector de **Modo de Movimiento** (`Continuo`, `Manual`, `Libre`).
  * Todas las preferencias se cargan al iniciar el juego desde `user://settings.cfg`.

### 4.3. Modo Infinito / Arcade
* **Archivos:** `Scripts/LevelGenerator.cs`, `Scripts/RandomizedSegment.cs`, `Scripts/LevelSegment.cs`, `Scripts/GameOver.cs`, `Scripts/LevelSelection.cs`
* **Cambios:**
  * Añadido botón directo **♾ MODO INFINITO** en la barra inferior derecha y al final de la lista en `LevelSelection.cs`.
  * Cuando `GameManager.IsEndlessMode == true`, `LevelMapper` delega la generación en `LevelGenerator`, que instancia y recicla segmentos `RandomizedSegment` de 3 capas de suelo con patrones variados (`Runway`, `BasicJump`, `SpikeTrap`, `ColorWall`, `TrampolineBoost`).
  * `RandomizedSegment._Ready()` construye el segmento y su `ExitMarker` antes de `base._Ready()`, evitando huecos entre segmentos y advertencias en consola.
  * Al morir en Modo Infinito, `GameOver.ShowGameOver` muestra la pantalla de fin de partida con la distancia alcanzada y el récord histórico (`GameManager.BestEndlessScore`).

---

## 5. Sprint 4: Marcadores Online (Supabase) y Sistema de Logros

### 5.1. Cliente Supabase con Caché Local Offline
* **Archivos:** `Scripts/SupabaseManager.cs`, `Scripts/GameManager.cs`
* **Cambios:**
  * Implementado `SupabaseManager` utilizando `System.Net.Http.HttpClient` contra el endpoint PostgREST `/rest/v1/leaderboards` (`Prefer: resolution=merge-duplicates`).
  * Envío asíncrono no bloqueante (`SubmitScoreFireAndForget`) cada vez que el jugador mejora su porcentaje o récord en Modo Infinito.
  * Respaldo local automático en `user://leaderboards_cache.cfg` para funcionar sin conexión a internet.

### 5.2. Interfaz de Marcadores y Logros
* **Archivos:** `UI/Leaderboards.tscn`, `Scripts/Leaderboards.cs`, `Scripts/MainMenu.cs`
* **Cambios:**
  * Conectado el botón `LEADERBOARDS` del menú principal a `UI/Leaderboards.tscn`.
  * **Pestaña MARCADORES:** selector de nivel (Niveles 1–6 y Modo Infinito), cambio de nombre de jugador, botón de sincronización y estado de conexión (`Online` / `Modo Offline`).
  * **Pestaña LOGROS:** 6 logros con barras de progreso en tiempo real basadas en las estadísticas de `GameManager` (`Primer Salto`, `Dominio del Mundo 1`, `Maestro Cromático`, `Coleccionista Neón`, `Viajero Infinito` y `Cambiaformas`).

---

## 6. Sprint 5: Editor de Niveles, Niveles Comunitarios y Discord Rich Presence

### 6.1. Editor de Niveles Visual 2D y Niveles Comunitarios (`UI/LevelEditor.tscn`)
* **Archivos:** `UI/LevelEditor.tscn`, `Scripts/LevelEditor.cs`, `Scripts/MainMenu.cs`, `Scripts/LevelMapper.cs`, `Scripts/GameManager.cs`
* **Cambios:**
  * Cuadrícula interactiva 2D (`10` filas × `60` columnas) con las 3 filas inferiores preconfiguradas como soporte de suelo `'B'` y paleta completa de 14 pinceles (`.`, `B`, `S`, `s`, `V`, `A`, `N`, `T`, `G`, `M`, `P`, `J`, `D`, `W`).
  * **Prueba instantánea (`▶ PROBAR NIVEL`):** Activa `GameManager.IsTestingCustomLevel = true`, carga `GameManager.CustomLevelData` en `LevelMapper.GenerateLevel` y regresa automáticamente al editor al salir de la prueba.
  * **Exportación/Importación por código Base64 (`CHROMASH_LVL:...`):** Permite copiar niveles al portapapeles e importarlos en otra sesión o instancia del juego, además de guardarlos en `user://custom_levels.cfg` (incluye 2 plantillas comunitarias preinstaladas: *"Comunidad: Cyber Dash"* y *"Comunidad: Gravity Flip"*).

### 6.2. Discord Rich Presence Nativo (`Scripts/DiscordManager.cs`)
* **Archivos:** `Scripts/DiscordManager.cs`, `Scripts/GameManager.cs`, `Scripts/MainMenu.cs`, `Scripts/LevelEditor.cs`
* **Cambios:**
  * Implementado cliente IPC nativo sobre `discord-ipc-0..9` (`UnixDomainSocketEndPoint` en Linux/macOS y `NamedPipeClientStream` en Windows) sin requerir paquetes NuGet externos, actualizando en tiempo real el estado actual (*"En el Menú Principal"*, *"Jugando Mundo X - Nivel Y"*, *"En Modo Infinito"*, *"En el Editor de Niveles"*).

---

## 7. Sprint 6: Multiplataforma (Móvil / Web / Steam) y Telemetría de Dificultad

### 7.1. Controles Táctiles con `PlatformManager` y Notificaciones de Logros
* **Archivos:** `Scripts/PlatformManager.cs`, `Prefabs/Main.tscn`, `Scripts/OptionsMenu.cs`
* **Cambios:**
  * Instanciado `PlatformManager` en `Prefabs/Main.tscn`, creando automáticamente un `CanvasLayer` con botones táctiles neón (**🎨 CAMBIAR COLOR**, **⬆ SALTAR** con soporte de pulsación continua y **⏸ PAUSA**) cuando se ejecuta en móvil/web táctil o cuando se activa el toggle **📱 Controles Táctiles en Pantalla** en `OptionsMenu`.
  * Añadido `PlatformManager.CheckAndNotifyAchievements`, que desbloquea logros en tiempo real, los persiste en `user://completed_levels.cfg` y despliega una notificación emergente animada (**🏆 LOGRO DESBLOQUEADO**) mediante `CallDeferred`.

### 7.2. Telemetría de Dificultad y Mapas de Calor (`Scripts/TelemetryManager.cs`)
* **Archivos:** `Scripts/TelemetryManager.cs`, `Scripts/Player.cs`, `Scripts/Spike.cs`, `Scripts/Obstacle.cs`, `Scripts/Leaderboards.cs`
* **Cambios:**
  * En `Player.Kill(string causeOfDeath)`, se registra cada muerte (`SpikeTrap`, `ColorMismatch`, `WallCollision`, `OutOfBounds`) junto con la columna exacta `colX`, fila `rowY`, color activo y porcentaje en `user://telemetry_heatmap.cfg`.
  * Añadida la pestaña **TELEMETRÍA (Heatmaps)** en `UI/Leaderboards.tscn` para visualizar el desglose por causa de muerte y las columnas con mayor mortalidad (*Puntos críticos*) de cada nivel.

---

## 8. Resumen de Archivos Creados y Modificados

| Archivo | Estado | Sprint / Área |
| :--- | :--- | :--- |
| `Prefabs/GravityZone.tscn` | Nuevo | Sprint 1 — Zona de inversión de gravedad |
| `UI/OptionsMenu.tscn` | Nuevo | Sprint 3 — Escena del menú de opciones |
| `Scripts/OptionsMenu.cs` | Nuevo | Sprint 3 & 6 — Lógica y persistencia de opciones + toggle táctil (`user://settings.cfg`) |
| `Scripts/SupabaseManager.cs` | Nuevo | Sprint 4 — Cliente REST Supabase + caché offline (`user://leaderboards_cache.cfg`) |
| `UI/Leaderboards.tscn` | Nuevo | Sprint 4 & 6 — Escena de marcadores, logros y telemetría |
| `Scripts/Leaderboards.cs` | Nuevo | Sprint 4 & 6 — Controlador de marcadores online, logros y mapas de calor |
| `UI/LevelEditor.tscn` | Nuevo | Sprint 5 — Escena del editor visual 2D de niveles |
| `Scripts/LevelEditor.cs` | Nuevo | Sprint 5 — Editor 2D, niveles comunitarios y exportación/importación Base64 |
| `Scripts/DiscordManager.cs` | Nuevo | Sprint 5 — Cliente IPC nativo para Discord Rich Presence |
| `Scripts/TelemetryManager.cs` | Nuevo | Sprint 6 — Telemetría de muertes y mapas de calor por columna (`user://telemetry_heatmap.cfg`) |
| `Scripts/PlatformManager.cs` | Modificado | Sprint 6 — Controles táctiles en pantalla y notificaciones Toast de logros |
| `Prefabs/Main.tscn` | Modificado | Sprint 6 — Integración del nodo `PlatformManager` |
| `Scripts/LevelMapper.cs` | Modificado | Fix de suelo 3 capas, spawn síncrono inicial, `'G'`/`'J'`/`'D'`, pulso `OnBeat`, Modo Infinito y niveles del editor |
| `Scripts/Player.cs` | Modificado | Fix de colisiones en uniones de bloques, `DoubleJump`, `Dash`, estela `Line2D`, zoom `OnBeat` y telemetría en `Kill` |
| `Prefabs/Player.tscn` | Modificado | `Camera2D` con `process_callback = 0` para interpolación física sin warnings |
| `Scripts/HUD.cs` | Modificado | Barra de progreso sincronizada con `LevelMapper.GoalWorldX` y soporte Modo Infinito |
| `Scripts/Collectible.cs` | Modificado | Efectos de `DoubleJump` y `Dash` |
| `Scripts/AudioManager.cs` | Modificado | Registro de `"PowerUp"`, buses `Music`/`SFX`, `BeatOffsetMs` y carga de ajustes |
| `Assets/Shaders/neon_glow.gdshader` | Modificado | Uniform `beat_impulse` para brillo reactivo al ritmo |
| `Scripts/Obstacle.cs` | Modificado | Suscripción a `AudioManager.OnBeat` y causa `"ColorMismatch"` en telemetría |
| `Scripts/Spike.cs` | Modificado | Causa `"SpikeTrap"` en telemetría |
| `Scripts/SkinManager.cs` | Modificado | Caché de texturas sin errores de `GD.Load` y generación de las 12 skins |
| `Scripts/Shop.cs` | Modificado | 12 skins y pestaña de 4 estelas (`Line2D`) |
| `Scripts/GameManager.cs` | Modificado | Récord `best_progress`, `BestEndlessScore`, niveles del editor, logros y Discord RPC |
| `Scripts/LevelHexButton.cs` | Modificado | Porcentaje récord real por nivel |
| `Scripts/LevelSelection.cs` | Modificado | Sección y botón rápido inferior para Modo Infinito |
| `Scripts/LevelGenerator.cs` | Modificado | Generación y reciclaje de segmentos en Modo Infinito |
| `Scripts/RandomizedSegment.cs` | Modificado | Construcción previa a `base._Ready()`, 3 capas de suelo y patrones sin huecos |
| `Scripts/LevelSegment.cs` | Modificado | Resolución segura de `ExitMarker` |
| `Scripts/GameOver.cs` | Modificado | Resumen de distancia y récord en Modo Infinito |
| `Scripts/Goal.cs` | Modificado | Registro de `100%` de progreso al tocar la meta |
| `Scripts/MainMenu.cs` | Modificado | Navegación a `OptionsMenu.tscn`, `Leaderboards.tscn` y `LevelEditor.tscn` |
| `SPRINTS_INTEGRACIONES.md` | Modificado | Hoja de ruta completa con los Sprints 1–6 marcados como completados |

---

## 9. Validación con `godot-mcp`

Se verificó el proyecto directamente contra el editor Godot 4.6.2 Mono y el puente de ejecución en vivo (`godot_mcp_runtime`):
1. **`validate_project`:** 26 escenas comprobadas, 0 referencias rotas, 0 UIDs inválidos.
2. **Compilación MSBuild (.NET 8):** 0 errores y 0 advertencias.
3. **Pruebas de escenas en tiempo de ejecución (`editor_run_specific_scene` + `read_game_log`):**
   * `res://UI/MainMenu.tscn`: 0 errores, 0 advertencias.
   * `res://UI/LevelEditor.tscn`: 0 errores, 0 advertencias.
   * `res://UI/OptionsMenu.tscn`: 0 errores, 0 advertencias.
   * `res://UI/Shop.tscn`: 0 errores, 0 advertencias.
   * `res://UI/Leaderboards.tscn`: 0 errores, 0 advertencias.
   * `res://UI/LevelSelection.tscn`: 0 errores, 0 advertencias.
   * `res://Prefabs/Main.tscn` (Niveles, Modo Infinito y Prueba desde Editor): 0 errores, 0 advertencias.
