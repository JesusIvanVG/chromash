# Plan de Sprints y Documentación de Integraciones — Chromash

Este documento estructura y documenta la hoja de ruta técnica para completar las **integraciones internas** (módulos ya presentes en el código que requieren conexión) y las **integraciones externas** (servicios online, SDKs, analíticas y multiplataforma) de **Chromash** (`project.godot`).

---

## Mapa de Ruta (Roadmap de Sprints)

```mermaid
flowchart LR
    S1["Sprint 1: Core & Nivel"] --> S2["Sprint 2: Ritmo & Tienda"]
    S2 --> S3["Sprint 3: Opciones, Progreso & Endless"]
    S3 --> S4["Sprint 4: Leaderboards & Cloud Save"]
    S4 --> S5["Sprint 5: Editor, Comunidad & Discord"]
    S5 --> S6["Sprint 6: Steam, Móvil & Telemetría"]
```

| Sprint | Enfoque Principal | Tipo de Integración | Duración Estimada | Prioridad |
| :--- | :--- | :--- | :--- | :--- |
| **Sprint 1** | Sincronización de Nivel, HUD y Mecánicas Faltantes | Interna (Core) | 1 semana | Alta (Crítica) |
| **Sprint 2** | Mundo Reactivo al Ritmo (`OnBeat`), Skins y Estelas | Interna (Visual / Audio) | 1–2 semanas | Alta |
| **Sprint 3** | Progresión Unificada, Menú de Opciones y Modo Endless | Interna (UI / Sistemas) | 1–2 semanas | Media-Alta |
| **Sprint 4** | Marcadores Online (Leaderboards) y Guardado en la Nube | Externa (Backend / API) | 2 semanas | Media |
| **Sprint 5** | Niveles Comunitarios, Editor y Discord Rich Presence | Externa (Social / UGC) | 2 semanas | Media |
| **Sprint 6** | Controles Móviles, Steamworks SDK y Telemetría | Externa (Plataformas) | 2 semanas | Media-Baja |

---

## Sprint 1: Core Gameplay y Sincronización de Nivel

### Objetivo
Garantizar que todas las mecánicas programadas en el jugador y en los prefabs puedan utilizarse dentro de los niveles de texto y que el HUD refleje el progreso real desde el inicio de la partida.

### Tareas Técnicas
1. **Conexión de Barra de Progreso (`LevelMapper` → `HUD`):**
   * **Problema actual:** `HUD._Ready` busca un nodo `"Goal"` al iniciar, pero `LevelMapper` instancia los nodos dinámicamente (`spawnAhead = 45`), por lo que la meta (`'W'`) no existe al principio.
   * **Solución:** Al preprocesar `_lines` en `LevelMapper.GenerateLevel`, detectar la columna `x` del carácter `'W'`, calcular `GoalWorldX = x * _gridSize` y exponerlo públicamente para que `HUD` actualice `_goalX` sin depender de que el nodo `Goal` haya sido instanciado.
2. **Integración de Zonas de Gravedad en `LevelMapper`:**
   * Crear el prefab `Prefabs/GravityZone.tscn` vinculado a `Scripts/GravityZone.cs`.
   * Añadir soporte para el carácter `'G'` en `LevelMapper.SpawnColumn` para activar `Player.SetGravityInverted`.
3. **Integración de Power-Ups (`DoubleJump` y `Dash`) en `LevelMapper`:**
   * En `Scripts/Collectible.cs` ya existen `PowerUpType.DoubleJump` y `PowerUpType.Dash`.
   * Asignar los caracteres `'J'` (Doble Salto) y `'D'` (Dash) en `LevelMapper.SpawnColumn`.
4. **Registro de Efectos de Sonido Faltantes en `AudioManager`:**
   * `Shop.cs` y `Collectible.cs` invocan `AudioManager.Instance?.PlaySFX("PowerUp")`, pero `AudioManager._Ready` solo registra `Jump`, `Shift`, `Death` y `Collect`. Registrar `"PowerUp"` y habilitar el SFX de salto en `Player.cs`.

### Entregables y Criterios de Aceptación (DoD)
* [x] La barra de progreso superior en `HUD` avanza de `0%` a `100%` en todos los niveles desde el primer segundo.
* [x] Los caracteres `'G'`, `'J'` y `'D'` funcionan en las matrices de texto de `LevelMapper`.
* [x] Ninguna llamada a `PlaySFX` arroja advertencias en consola.

---

## Sprint 2: Audio Reactivo, Shaders y Tienda Completa

### Objetivo
Aprovechar el motor rítmico de `AudioManager` para que el apartado visual reaccione a la música y desbloquear todo el contenido cosmético ya programado en `SkinManager`.

### Tareas Técnicas
1. **Sincronización de `AudioManager.OnBeat` con Shaders y Cámara:**
   * Conectar la señal `OnBeat(int beatCount)` de `AudioManager` con los materiales en caché `_materialCache` de `LevelMapper` y `Obstacle`.
   * Añadir un uniform `beat_impulse` en `Assets/Shaders/neon_glow.gdshader` que reciba un pulso en cada beat en lugar de depender únicamente de `sin(TIME * pulse_speed)`.
   * Añadir un ligero pulso de zoom (`1.6` → `1.63` → `1.6`) en la `Camera2D` de `Player` en los beats fuertes (cada 4 beats).
2. **Habilitación de las 7 Skins Procedurales en la Tienda (`Shop` ↔ `SkinManager`):**
   * Registrar en `Shop._skins` y `SkinManager.GenerateProceduralSkins` las skins ya programadas en `SkinManager.CreateProceduralSkin`: `Cyberpunk`, `Acid`, `Glitch`, `Ghost`, `Samurai`, `Arcade` y `Crown`, además de `Sleepy`.
   * Verificar que `Obstacle.UpdateVisuals` sincronice dinámicamente `BlueColor` y `OrangeColor` con la paleta de la skin activa definida en `Player.ApplyActiveSkin`.
3. **Reactivación del Sistema de Estelas (`Trails`):**
   * Poblar la lista `_trails` en `Shop.cs`, mostrar la pestaña oculta en `Shop._Ready` e implementar en `Player.SetupTrail` y `Player.ApplyActiveTrail` una estela basada en `Line2D` (usando las propiedades exportadas `MaxTrailPoints` y `TrailWidth` ya declaradas en `Player.cs`).

### Entregables y Criterios de Aceptación (DoD)
* [x] Los bordes neón de los bloques y obstáculos laten sincronizados con el BPM de la pista activa.
* [x] La tienda muestra las 12 skins y la pestaña de estelas con compra, equipamiento y guardado funcional en `user://completed_levels.cfg`.

---

## Sprint 3: Progresión Unificada, Menú de Opciones y Modo Infinito

### Objetivo
Consolidar la gestión de progreso de niveles, habilitar el menú de configuración desde el menú principal e integrar el generador procedural existente como un nuevo modo de juego.

### Tareas Técnicas
1. **Unificación de `LevelManager` y `GameManager` + Porcentaje Récord por Nivel:**
   * Consolidar la lógica de `LevelManager.cs` dentro de `GameManager.cs`.
   * Guardar en `user://completed_levels.cfg` un diccionario `best_progress` con el porcentaje máximo (`0–100%`) alcanzado en cada nivel cuando el jugador muere en `Player.Kill` o gana en `Goal.OnBodyEntered`.
   * Mostrar ese porcentaje real en la barra de cada hexágono en `LevelHexButton._Ready` y bloquear niveles posteriores hasta superar el anterior.
2. **Implementación del Menú de Opciones (`UI/OptionsMenu.tscn`):**
   * Conectar `MainMenu._on_options_button_pressed` a una escena de opciones.
   * Configurar buses `Music` y `SFX` en `AudioServer`, sliders de volumen, selector de pantalla completa/ventana (`DisplayServer.WindowSetMode`), toggle de VSync y ajuste de offset de latencia rítmica para `AudioManager`.
3. **Integración del Modo Infinito / Arcade (`RandomizedSegment`):**
   * Conectar `RandomizedSegment.cs` y `LevelGenerator.cs` para instanciar segmentos procedurales a medida que el jugador avanza y reciclar los segmentos pasados, activando `GameOver.ShowGameOver` al morir para mostrar la distancia récord en metros.

### Entregables y Criterios de Aceptación (DoD)
* [x] `LevelSelection` muestra el porcentaje récord real de cada nivel y persiste entre sesiones.
* [x] El botón de Opciones en `MainMenu` abre el panel de ajustes y guarda las preferencias en `user://settings.cfg`.
* [x] Modo Infinito jugable con pantalla de `GameOver` mostrando la puntuación máxima.

---

## Sprint 4: Servicios Online — Marcadores (Supabase) y Guardado en la Nube

### Objetivo
Conectar el juego a **Supabase (PostgREST API v1)** usando `HttpClient` de .NET 8 en `Scripts/SupabaseManager.cs` con caché local automática (`user://completed_levels.cfg` y `user://supabase.cfg`) para habilitar clasificaciones globales por nivel y sistema de logros en `UI/Leaderboards.tscn`.

### Esquema SQL para Supabase
Ejecuta este script en el **SQL Editor** de tu proyecto de Supabase para crear la tabla de marcadores y habilitar las políticas RLS de lectura/escritura pública con tu `anon_key`:

```sql
create table if not exists public.leaderboards (
    player_id text not null,
    level_index int4 not null,
    player_name text not null default 'Jugador',
    best_progress int4 not null default 0,
    score int4 not null default 0,
    active_skin text not null default 'Smile',
    updated_at timestamptz not null default now(),
    constraint leaderboards_pkey primary key (player_id, level_index)
);

alter table public.leaderboards enable row level security;

-- Exponer la tabla a la Data API (puede no ser automático según la configuración del proyecto)
grant select, insert, update on public.leaderboards to anon;

create policy "leaderboards_select" on public.leaderboards
    for select to anon using (true);

create policy "leaderboards_insert" on public.leaderboards
    for insert to anon
    with check (best_progress between 0 and 100 and score >= 0 and char_length(player_name) <= 24);

create policy "leaderboards_update" on public.leaderboards
    for update to anon
    using (true)
    with check (best_progress between 0 and 100 and score >= 0 and char_length(player_name) <= 24);
```

> [!WARNING]
> Sin autenticación real, cualquiera con la clave pública puede sobrescribir récords ajenos (el `player_id` se genera en el cliente y es visible). Válido para prototipo; para producción, migrar a **Anonymous Sign-ins** de Supabase y usar `auth.uid()` en las políticas.

### Tareas Técnicas Implementadas
1. **Cliente Supabase (`Scripts/SupabaseManager.cs`):**
   * Configurado directamente en código con el proyecto `https://izswzanoypsvccrakxpi.supabase.co` y la clave publicable `sb_publishable_...`, de modo que el jugador final se conecta automáticamente sin configurar nada.
   * Autenticación ligera por `PlayerId` único autogenerado en `GameManager.cs` y envío automático (`SubmitScoreAsync`) con `Prefer: resolution=merge-duplicates` al completar un nivel o mejorar el porcentaje récord.
2. **Interfaz de Marcadores y Logros (`UI/Leaderboards.tscn` y `Scripts/Leaderboards.cs`):**
   * Conectada a `MainMenu._on_leaderboards_button_pressed`.
   * Pestaña **MARCADORES (Supabase)** con filtro por nivel (Nivel 1 a 6), edición de nombre de jugador, botón de sincronización y modo offline automático.
   * Pestaña **LOGROS (Achievements)** con seguimiento de 6 logros desbloqueables.

### Entregables y Criterios de Aceptación (DoD)
* [x] `SupabaseManager` envía y consulta récords online hacia Supabase con respaldo offline en `user://leaderboards_cache.cfg`.
* [x] El botón `LEADERBOARDS` en `MainMenu` abre `UI/Leaderboards.tscn` con pestañas de marcadores por nivel (1–6 + Modo Infinito) y logros desbloqueables.

---

## Sprint 5: Editor de Niveles, Niveles Comunitarios y Discord Rich Presence

### Objetivo
Aprovechar la arquitectura basada en texto de `LevelMapper` para que los jugadores creen, exporten y compartan niveles, e integrar presencia en tiempo real con Discord.

### Tareas Técnicas
1. **Editor de Niveles In-Game (`UI/LevelEditor.tscn`):**
   * Crear una cuadrícula visual 2D que traduzca bloques colocados con el ratón (`B`, `S`, `s`, `V`, `v`, `A`, `N`, `T`, `M`, `P`, `G`, `W`) al formato `string[]` que consume `LevelMapper.GenerateLevel`.
   * Permitir probar el nivel al instante y exportar/importar niveles mediante código en el portapapeles (Base64/JSON) o subirlos al backend comunitario.
2. **Integración con Discord Rich Presence:**
   * Añadir el paquete NuGet `DiscordRichPresence` en `Chromash.csproj`.
   * Crear `Scripts/DiscordManager.cs` para mostrar en tiempo real: estado (*"En el Menú Principal"*, *"Jugando Mundo 1 - Nivel 2 (68%)"*, *"En el Editor de Niveles"*), icono de la skin activa y contador de intentos.

### Entregables y Criterios de Aceptación (DoD)
* [x] Un jugador puede crear un nivel en el editor, probarlo, exportarlo como texto/código y cargarlo en otra instancia del juego.
* [x] Discord muestra automáticamente el nivel y porcentaje actual mientras se juega en PC.

---

## Sprint 6: Multiplataforma (Móvil / Web / Steam) y Telemetría de Dificultad

### Objetivo
Preparar **Chromash** para su distribución comercial o pública en PC (Steam), Web (HTML5) y dispositivos móviles (Android/iOS), incorporando analíticas para ajustar el diseño de niveles.

### Tareas Técnicas
1. **Integración de Controles Táctiles con `PlatformManager`:**
   * Instanciar `PlatformManager` en `Prefabs/Main.tscn` con un `CanvasLayer` que divida la pantalla táctil en dos zonas (mitad derecha = `Jump`, mitad izquierda = `color_shift`) o botones dedicados cuando `DetectMobile()` devuelva `true`.
2. **Integración con Steamworks (PC) / Servicios de Plataforma:**
   * Integrar `Facepunch.Steamworks` o `Steamworks.NET` en `Chromash.csproj` para desbloquear logros de Steam y sincronizar con Steam Cloud.
3. **Telemetría de Dificultad y Mapas de Calor (Heatmaps):**
   * En `Player.Kill`, registrar el evento `{ levelIndex, colX, rowY, causeOfDeath, playerColor }` hacia **GameAnalytics** o el backend propio para identificar qué saltos o cambios de color en `LevelMapper` causan mayor frustración.

### Entregables y Criterios de Aceptación (DoD)
* [x] Controles táctiles completamente funcionales en exportaciones móviles/web gracias al renderizador `gl_compatibility` ya configurado en `project.godot`.
* [x] Logros desbloqueándose al completar niveles y comprar skins.
* [x] Registro de eventos de muerte por columna para ajuste de balance de niveles.

---

## Registro de Implementación y Validación (Sprints 1–6)

Para consultar el detalle archivo por archivo de las correcciones de física/suelo, la implementación completa de los Sprints 1 al 6 y las pruebas ejecutadas con `godot-mcp`, revisa [`DOCUMENTACION_CAMBIOS.md`](DOCUMENTACION_CAMBIOS.md).
