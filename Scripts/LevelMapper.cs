using Godot;
using System;
using System.Collections.Generic;

public partial class LevelMapper : Node2D
{
	[Export] public PackedScene SolidBlockScene { get; set; }
	[Export] public PackedScene SpikeScene { get; set; }
	[Export] public PackedScene ObstacleScene { get; set; }
	[Export] public PackedScene CollectibleScene { get; set; }
	[Export] public PackedScene GoalScene { get; set; }
	[Export] public PackedScene TrampolineScene { get; set; }
	
	// Nuevos bloques solicitados
	[Export] public PackedScene HalfBlockBottomScene { get; set; }
	[Export] public PackedScene HalfBlockTopScene { get; set; }
	[Export] public PackedScene SmallSpikeScene { get; set; }
	[Export] public PackedScene GravityZoneScene { get; set; }

	public float GoalWorldX { get; private set; } = -1.0f;
	public float StartWorldX { get; private set; } = 64.0f;
	private float _beatImpulse = 0.0f;
	
	[Export(PropertyHint.MultilineText)] 
	public string[] World1Levels { get; set; } = new string[] 
	{
		// Nivel (Nivel 1)
		"BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBWWWWWWBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB......................................................................................BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB................................................................BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB.W\n" +
		"..................................................BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBWWWWWWBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB..................W...................BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB......................................................................................BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB................................................................BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB.W\n" +
		"............................................P.........BB..BB.....................BB..BB..............BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBWWWWWWBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB.......................W........................BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB......................................................................................BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB................................................................BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB.W\n" +
		".......................................................B..V......M................B..V....................BBBBBBBBBBBBBBBBBBBBBB.V.V.BBBBBBBBBBBB.V.V.........BBBB.V.V.BWWWWWWBBBBB.VVv......................................p................W............................BBBBBBBBBBBBBBB.VvV.BBBBBBBBBBBBBBBBBBBBBBBBBBBBB.V.V.BBBBBBBBBBBBBBBBB.VVV.BBBBBBBBBBBBBBBBB.V.V.BBBBBBBBBBBBBBBBB.V.V.BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB......................................................................................BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB................................................................BBBBBBBBBBBB.V.V.BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB..\n" +
		"............M.....................M....................V..........................V........................V..................Vv........V...................N...........WWWWWW..........N.....................................................W..............................................................................................................................................................................................................................................................................................P..................................P...........................................BBBBBBBBBBBBBBBB.VvV.BBBBBBBBBB.V.V.BBBBBBBBBB.VVV.BBBBBBBBBB.V.V.BBBBBBBBBB.VvV.BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB.V.V.V.V.BBBBBBBBBBBB.V.V.V.V.BBBBBBBBBBBB.V.V.V.V.BBBBBBBBBBBB.V.V.V.V.BBBBBBBBBBBBBBBBS.V.V.V.BBBBBBBB.............P......................P.............................................................................................................................M..M..M..M..M..M......\n" +
		"...........M.M..........A..........................................A.......................N.....M.......M............................M.............................A...WWWWWW...A.............A.......N..A..N........M..P....................W..................A......................................N...........A........M........N........M........A........M........N........M........A........M........N..........A.N........N.A........A.N........N.A........M...P...M...A.N.......M...A.N.......M...P...M...............A..................N..................A..................N..................A.....................................................................................................................A..N...........N..A...........A..N...........N..A...........A..N...........N..A...........A..N.................A..N..M.........N..A..M................A........N........A.............M....................A..........N..........A..........N..........A..........N..................................\n" +
		".................S...........N.........S.T.......BBB........BBBBB.........sSs........S.............A.......N.........S........A............S...........BBBBSS.......BBBBBWWWWW....BBBBBSs.......BBBBB...........M.........T........SS.................N.................S.......N.............S..........................BBBBBBBB.........BBBBBBBB.........BBBBBBBB.........BBBBBBBB.........BBBBBBBB.........BBBBBBBBBBBB.....BBBBB.....BBBBB.....BBBBB.....BBBBB.....BBBBBBBBBBBBBBBBB.....BBBBBBBBB.....BBBBBBBBBBBBB.......................................................................................................A..N..A..N...........M................A................N................A................N....................S..............S..............S..............S..............S..............S.......................S..................S..................S.....................................................................................................................................................\n" +
		"BBBBBBBBBBB...BBBBBBBBBBB...BBBBBBBBBBBBBB....BB.BBBBBBBBB..BBBBBBBBB...BBBBBBB...BBBBBBBB...BBBBBBBBBBBBBBBBBBB...BBBBBB..BBBBBBBBBB...BBBBBBBB...BBB.BBBBBBBBBB...BBBBBBBBBBB...BBBBBBBBBBB...BBBBBBBBBBB...BBBBBBBBBBBBB.....BBBBBBBB...BBBBBBBB...BBBBBBBBBBBB...BBBBBBBB...BBBBBBBB...BBBBBBBB...BBBBBBBB...BBBBBBBB.........BBBBBBBB.........BBBBBBBB.........BBBBBBBB.........BBBBBBBB.........BBBBBBBB......BBBBBB..S..BBBBB..S..BBBBB..S..BBBBB..S..BBBBB..S..BBBBBBBBBBBBBBBBB..S..BBBBBBBBB..S..BBBBBBBBBBBBBBBBBBBBBBBT.....BBBBBBBBBBBBBT.....BBBBBBBBBBBBBT.....BBBBBBBBBBBBBT.....BBBBBBBBBBBBBT.....BBBBBBBBBBBBBBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBBBBBBBBBBBBBBBBT.....BBBBBBBBBBBBT.....BBBBBBBBBBBBT.....BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBBBBBBBBBBBB\n" +
		"BBBBBBBBBBB...BBBBBBBBBBB...BBBBBBBBBBBBBB....BB.BBBBBBBBB..BBBBBBBBB...BBBBBBB...BBBBBBBB...BBBBBBBBBBBBBBBBBBB...BBBBBB..BBBBBBBBBB...BBBBBBBB...BBB.BBBBBBBBBB...BBBBBBBBBBB...BBBBBBBBBBB...BBBBBBBBBBB...BBBBBBBBBBBBB.....BBBBBBBB...BBBBBBBB...BBBBBBBBBBBB...BBBBBBBB...BBBBBBBB...BBBBBBBB...BBBBBBBB...BBBBBBBB.........BBBBBBBB.........BBBBBBBB.........BBBBBBBB.........BBBBBBBB.........BBBBBBBB......BBBBBB..S..BBBBB..S..BBBBB..S..BBBBB..S..BBBBB..S..BBBBBBBBBBBBBBBBB..S..BBBBBBBBB..S..BBBBBBBBBBBBBBBBBBBBBBBT.....BBBBBBBBBBBBBT.....BBBBBBBBBBBBBT.....BBBBBBBBBBBBBT.....BBBBBBBBBBBBBT.....BBBBBBBBBBBBBBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBBBBBBBBBBBBBBBBT.....BBBBBBBBBBBBT.....BBBBBBBBBBBBT.....BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBBBBBBBBBBBB\n" +
		"BBBBBBBBBBB...BBBBBBBBBBB...BBBBBBBBBBBBBB....BB.BBBBBBBBB..BBBBBBBBB...BBBBBBB...BBBBBBBB...BBBBBBBBBBBBBBBBBBB...BBBBBB..BBBBBBBBBB...BBBBBBBB...BBB.BBBBBBBBBB...BBBBBBBBBBB...BBBBBBBBBBB...BBBBBBBBBBB...BBBBBBBBBBBBB.....BBBBBBBB...BBBBBBBB...BBBBBBBBBBBB...BBBBBBBB...BBBBBBBB...BBBBBBBB...BBBBBBBB...BBBBBBBB.........BBBBBBBB.........BBBBBBBB.........BBBBBBBB.........BBBBBBBB.........BBBBBBBB......BBBBBB..S..BBBBB..S..BBBBB..S..BBBBB..S..BBBBB..S..BBBBBBBBBBBBBBBBB..S..BBBBBBBBB..S..BBBBBBBBBBBBBBBBBBBBBBBT.....BBBBBBBBBBBBBT.....BBBBBBBBBBBBBT.....BBBBBBBBBBBBBT.....BBBBBBBBBBBBBT.....BBBBBBBBBBBBBBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBBBBBBBBBBBBBBBBT.....BBBBBBBBBBBBT.....BBBBBBBBBBBBT.....BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBB...BBBBBBBBBBBBBBBBBBBBBB",
		
		
		// Nivel 2 (Nivel 2)
		"...................................................P...........W\n" +
		"...............................................................\n" +
		"......................................CCCCCCC..................\n" +
		"......................M..................M.....................\n" +
		"............A..N....M...M.....A..N..............T.....A........\n" +
		"BBBBBBBBBBBBBBBBBBBBB...BBBBBBBBBBBBBBBBB.BBBBBBB.....BBBBBBBBB\n" +
		"BBBBBBBBBBBBBBBBBBBBB...BBBBBBBBBBBBBBBBB.BBBBBBB.....BBBBBBBBB\n" +
		"BBBBBBBBBBBBBBBBBBBBB...BBBBBBBBBBBBBBBBB.BBBBBBB.....BBBBBBBBB",
		
		
		// Nivel 3 (Nivel 3)
		"...................P.........P..................................................................P....W\n" +
		".....................................................................................................\n" +
		".................M...M.....M...M..............................................................M...M..\n" +
		"............................................M.M...........................P........M.................\n" +
		"...........A....T.....N...T.....A...N...A.........N..A...T.......A...N.........A..SSS..N..A..T.....N.\n" +
		"BBBBBBBBBBBBBBBBB.....BBBBB.....BBBBBBBBBBBB...BBBBBBBBBBB.....BBBBBBBBBB...BBBBBBBBBBBBBBBBBB.....BB\n" +
		"BBBBBBBBBBBBBBBBB.....BBBBB.....BBBBBBBBBBBB...BBBBBBBBBBB.....BBBBBBBBBB...BBBBBBBBBBBBBBBBBB.....BB\n" +
		"BBBBBBBBBBBBBBBBB.....BBBBB.....BBBBBBBBBBBB...BBBBBBBBBBB.....BBBBBBBBBB...BBBBBBBBBBBBBBBBBB.....BB",
	};

	[Export(PropertyHint.MultilineText)] 
	public string[] World2Levels { get; set; } = new string[] 
	{
		// Nivel 4 (Nivel 4)
		"..............................P.....................................P...............................W\n" +
		"....................................................................................................\n" +
		"............................M...M.................................M...M.............................\n" +
		"..................M.........................M..........................................M............\n" +
		".........A.N.A.N....M..A.N.T.....A.N.A.N.......A.N.T.....A.N.A.N.T.....A.N.M.M.A.N.A.N.M.M.A.N.T....\n" +
		"BBBBBBBBBBBBBBBBB...BBBBBBBB.....BBBBBBBBBB...BBBBBB.....BBBBBBBBB.....BBBBB...BBBBBBBBB...BBBBB....\n" +
		"BBBBBBBBBBBBBBBBB...BBBBBBBB.....BBBBBBBBBB...BBBBBB.....BBBBBBBBB.....BBBBB...BBBBBBBBB...BBBBB....\n" +
		"BBBBBBBBBBBBBBBBB...BBBBBBBB.....BBBBBBBBBB...BBBBBB.....BBBBBBBBB.....BBBBB...BBBBBBBBB...BBBBB....",

		// Nivel 5 (Nivel 5)
		"..........................................................................................................................W\n" +
		"..................................................................P...............................P........................\n" +
		"................................................................M...M.........................M.......M....................\n" +
		"....................M.M........M..M.........M.M................M.....M.............M.M.......M....S....M...................\n" +
		"..................TSSSS........SSS...........S........A.....N...BBBBB.....A.....N...S.....BBBBBBBBBBBBBBB.....A.....N......\n" +
		"BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB...BBBBBBBBBBBBBBBBBBBBBBBBBBBB...BBBBBBBBBBBBBB...BBBBBBBBBBBBBBBB\n" +
		"BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB...BBBBBBBBBBBBBBBBBBBBBBBBBBBB...BBBBBBBBBBBBBB...BBBBBBBBBBBBBBBB\n" +
		"BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB...BBBBBBBBBBBBBBBBBBBBBBBBBBBB...BBBBBBBBBBBBBB...BBBBBBBBBBBBBBBB",
		
		// Nivel 6 (Nivel 6)
		".......................................................................................................................................BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB................................................................................................................................................................................................................................................W\n" +
		"..................................................................................................................................BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB................................................................................................................................................................................................................................................W\n" +
		".......................................................................................P.................BBBBBBBBBBBBBBBBBB.S.S.S.BBBBBBBBBBBBBBBBBBBBBB.S.S.S.BBBBBBBBBBBBBBBBBBBBBBBB................................................................................................................................................P........................P.......................................................................W\n" +
		"..................................................................P................BBBBBBBB................................................................................................................................P.........................................................P................BBBBB....................BBBBB........................P......................................................P...........W\n" +
		"...............................................................BBBBBB................................................................................................................................................BBBBB.....................................................BBBBB................................................................BBBBB................BBBBBBBBBB......................................W\n" +
		".........................................M.............................................................M..................................M................................P...........................................P..........................................................................................M............................................................B........B........................BBBBB.........W\n" +
		"..........................M..........BBBBBBB..................................................B.....BBBBBBB........B..S..B.......B.....BBBBBBB.......B..S...B...........BBBBBBB......................................BBBBB...............................M......................................BBBBB......................M....................................S......B...M....B.......................BBBBBBB........W\n" +
		"......................BBBBBBB.............................................M.................BBBBB..................BBBBBBB.......B...................BBBBBBBB......................................M...................................M...............BBBBB...................M.........................................BBBBB...........S......S.....BBBBB....B........B..........S...........BBBBBBBBB.......W\n" +
		"............M.......................................M...................BBBBB............BBBBBBBBBB..............................................................................................BBBBB...............................BBBBB...................................BBBBB...........................S.........................BBBBB..BBBBB............B...T....B........BBBBB........BBBBBBBBBBB......W\n" +
		"...........BBB.....................................BBB................................BBBBBBBBBBBBBBB..................................................................................S......................S.........................................................S.........................S............BBBBB..................S............................BBBBBBBBBB....................BBBBBBBBBBBBB.....W\n" +
		"....................S..........S.............S...............S................S....BBBBBBBBBBBBBBBBBBBB.......S................S................S...............S...S...S...S........BBBBB..................BBBBB.............................T.......T..........T.BBB.....T...........T....BBBBB........T..........T...........BBBBB.......................................................BBBBBBBBBBBBBBB....W\n" +
		"BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB...............................................BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBW\n" +
		"BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB...............................................BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB\n" +
		"BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB...............................................BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB",
		
		// Nivel 1 (Nivel 1)
		"..................................................................M................................W\n" +
		".................................................................M.M................................\n" +
		"....................................................................................................\n" +
		"...........M...........M...........M................................................................\n" +
		".....................M...M........................A......P.....T.....M........N.........A....N......\n" +
		"BBBBBBBBBBB.BBBBBBBBBB...BBBBBBBBBB.BBBBBBBBBBBBBBBBBBBBBBBBBBBB.....BBBBBBBBBBBBBBBBBBBBBBBBBBBBB\n" +
		"BBBBBBBBBBB.BBBBBBBBBB...BBBBBBBBBB.BBBBBBBBBBBBBBBBBBBBBBBBBBBB.....BBBBBBBBBBBBBBBBBBBBBBBBBBBBB\n" +
		"BBBBBBBBBBB.BBBBBBBBBB...BBBBBBBBBB.BBBBBBBBBBBBBBBBBBBBBBBBBBBB.....BBBBBBBBBBBBBBBBBBBBBBBBBBBBB",
		
	};

	public override void _Ready()
	{
		if (AudioManager.Instance != null)
		{
			AudioManager.Instance.OnBeat += OnAudioBeat;
		}

		if (GameManager.IsEndlessMode)
		{
			AudioManager.Instance?.PlayMusic("res://Assets/Sounds/852291__loudkevin__pls_20-140bpmloop.mp3");
			var endlessGen = new LevelGenerator();
			endlessGen.Name = "LevelGenerator";
			endlessGen.PlayerNode = GetParent()?.GetNodeOrNull<Node2D>("Player")
				?? GetTree().CurrentScene?.FindChild("Player", true, false) as Node2D;
			AddChild(endlessGen);
			return;
		}

		int index = GameManager.CurrentLevel;

		// --- Configuración de Música por Nivel ---
		if (index == 0) // Nivel 1
		{
			AudioManager.Instance?.PlayMusic("res://Assets/Sounds/cinematic-soul-next-level-energy-electronic-upbeat-music-511437.mp3");
		}
		else
		{
			// Resto de los niveles usan la pista predeterminada
			AudioManager.Instance?.PlayMusic("res://Assets/Sounds/852291__loudkevin__pls_20-140bpmloop.mp3");
		}

		if (SolidBlockScene == null) SolidBlockScene = GD.Load<PackedScene>("res://Prefabs/SolidBlock.tscn");
		if (SpikeScene == null) SpikeScene = GD.Load<PackedScene>("res://Prefabs/Spike.tscn");
		if (ObstacleScene == null) ObstacleScene = GD.Load<PackedScene>("res://Prefabs/Obstacle.tscn");
		if (CollectibleScene == null) CollectibleScene = GD.Load<PackedScene>("res://Prefabs/Collectible.tscn");
		if (GoalScene == null) GoalScene = GD.Load<PackedScene>("res://Prefabs/Goal.tscn");
		if (TrampolineScene == null) TrampolineScene = GD.Load<PackedScene>("res://Prefabs/Trampoline.tscn");
		
		if (HalfBlockBottomScene == null) HalfBlockBottomScene = GD.Load<PackedScene>("res://Prefabs/HalfBlockBottom.tscn");
		if (HalfBlockTopScene == null) HalfBlockTopScene = GD.Load<PackedScene>("res://Prefabs/HalfBlockTop.tscn");
		if (SmallSpikeScene == null) SmallSpikeScene = GD.Load<PackedScene>("res://Prefabs/SmallSpike.tscn");
		if (GravityZoneScene == null) GravityZoneScene = GD.Load<PackedScene>("res://Prefabs/GravityZone.tscn");

		string mapData = "";
		
		if (GameManager.IsTestingCustomLevel && !string.IsNullOrWhiteSpace(GameManager.CustomLevelData))
		{
			mapData = GameManager.CustomLevelData;
		}
		else if (index < World1Levels.Length) {
			mapData = World1Levels[index];
		} else {
			int indexWorld2 = index - World1Levels.Length;
			if (indexWorld2 < World2Levels.Length) {
				mapData = World2Levels[indexWorld2];
			}
		}
		
		GenerateLevel(mapData);

		// Configurar el fondo de nivel 1 después de generar el nivel para saber la altura del suelo
		if (index == 0)
		{
			var parallaxBg = GetParent().GetNodeOrNull<ParallaxBackground>("ParallaxBackground");
			if (parallaxBg != null)
			{
				var parallaxLayer = parallaxBg.GetNodeOrNull<ParallaxLayer>("ParallaxLayer");
				if (parallaxLayer != null)
				{
					var sprite = parallaxLayer.GetNodeOrNull<Sprite2D>("Sprite2D");
					if (sprite != null)
					{
						var tex = GD.Load<Texture2D>("res://Assets/Sprites/BackgroundLevel1.png");
						sprite.Texture = tex;
						
						// Escalar el fondo para que quepa en el viewport (la cámara tiene zoom de 1.6)
						float bgScale = 0.5f;
						sprite.Scale = new Vector2(bgScale, bgScale);
						float scaledHeight = tex.GetHeight() * bgScale;
						float scaledWidth = tex.GetWidth() * bgScale;
						
						// Calcular la altura del suelo
						float groundTop = _startY + (_lines.Length - 3) * _gridSize - (_gridSize / 2f);
						
						// Offset para ocultar el "suelo" que ya viene dibujado en la imagen de fondo
						// (Aproximadamente el 12% inferior de la imagen)
						float hideFloorOffset = scaledHeight * 0.12f;
						
						// Alinear el fondo: el borde inferior quedaría en groundTop, pero 
						// lo bajamos (sumando offset) para esconder el suelo de la imagen detrás de nuestro suelo
						sprite.Centered = false;
						sprite.Position = new Vector2(0, groundTop - scaledHeight + hideFloorOffset);
						
						parallaxLayer.MotionMirroring = new Vector2(scaledWidth, 0);
						// Movimiento lento horizontal, anclado al suelo verticalmente
						parallaxLayer.MotionScale = new Vector2(0.05f, 1.0f);
						sprite.Modulate = Colors.White;
					}
				}
			}
		}


	}

	private string[] _lines;
	private float _startY;
	private int _highestSpawnedCol = -1;
	private int _lowestSpawnedCol = 0;
	private Dictionary<int, List<Node>> _activeColumns = new Dictionary<int, List<Node>>();
	private Player _player;
	private float _gridSize = 64.0f;

	private void GenerateLevel(string mapData)
	{
		if (string.IsNullOrWhiteSpace(mapData)) return;

		_lines = mapData.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries);
		_startY = 0.0f; // El mapa se dibuja desde Y=0 hacia abajo, para que las capas extras crezcan hacia abajo.

		// Garantizar que todos los niveles tengan las 3 filas de suelo base al final
		// (necesarias para el renderizado de GroundSkin.png en fila -3 y fosos de pinchos en filas -3..-1)
		if (_lines.Length >= 1)
		{
			string bottomFloor = _lines[_lines.Length - 1];
			string subFloor = bottomFloor.Replace('W', 'B');
			int groundLayers = 1;
			if (_lines.Length >= 2 && _lines[_lines.Length - 2].Replace('W', 'B') == subFloor)
			{
				groundLayers = 2;
				if (_lines.Length >= 3 && _lines[_lines.Length - 3].Replace('W', 'B') == subFloor)
				{
					groundLayers = 3;
				}
			}

			if (groundLayers < 3)
			{
				var expanded = new List<string>(_lines);
				for (int i = groundLayers; i < 3; i++)
				{
					expanded.Add(subFloor);
				}
				_lines = expanded.ToArray();
			}
		}
		
		_highestSpawnedCol = -1;
		_lowestSpawnedCol = 0;
		_activeColumns.Clear();
		GoalWorldX = -1.0f;

		// Detectar anticipadamente la posición X de la meta ('W') para la barra de progreso del HUD (Sprint 1)
		for (int y = 0; y < _lines.Length; y++)
		{
			int wCol = _lines[y].IndexOf('W');
			if (wCol >= 0)
			{
				GoalWorldX = wCol * _gridSize;
				break;
			}
		}

		// Pre-procesar el mapa para rellenar los huecos del fondo (últimas 3 filas) con pinchos y bloques
		if (_lines.Length >= 3)
		{
			for (int x = 0; x < _lines[_lines.Length - 1].Length; x++)
			{
				bool isHole = true;
				for (int y = _lines.Length - 3; y < _lines.Length; y++)
				{
					if (x < _lines[y].Length && _lines[y][x] != '.') {
						isHole = false; break;
					}
				}
				
				if (isHole)
				{
					// Fila superior del hueco -> Pincho ('S') en la superficie
					if (x < _lines[_lines.Length - 3].Length) {
						var chars3 = _lines[_lines.Length - 3].ToCharArray();
						chars3[x] = 'S';
						_lines[_lines.Length - 3] = new string(chars3);
					}
					// Fila del medio del hueco -> Bloque oculto de foso ('H')
					if (x < _lines[_lines.Length - 2].Length) {
						var chars2 = _lines[_lines.Length - 2].ToCharArray();
						chars2[x] = 'H';
						_lines[_lines.Length - 2] = new string(chars2);
					}
					// Fila inferior del hueco -> Bloque oculto de foso ('H')
					if (x < _lines[_lines.Length - 1].Length) {
						var chars1 = _lines[_lines.Length - 1].ToCharArray();
						chars1[x] = 'H';
						_lines[_lines.Length - 1] = new string(chars1);
					}
				}
			}
		}

		// Posicionar al jugador dinámicamente sobre el primer suelo de la columna 1
		_player = GetParent()?.GetNodeOrNull<Player>("Player")
			?? GetTree().CurrentScene?.FindChild("Player", true, false) as Player
			?? GetTree().Root.FindChild("Player", true, false) as Player;
		if (_player != null && _lines.Length > 0)
		{
			int spawnCol = 1;
			for (int y = _lines.Length - 1; y >= 0; y--)
			{
				if (spawnCol < _lines[y].Length)
				{
					char c = _lines[y][spawnCol];
					if (c == 'B' || c == 'C' || c == '_' || c == '^' || c == 'A' || c == 'N')
					{
						// Encontrar la superficie (el bloque más alto de esta pila de suelo)
						int surfaceY = y;
						while (surfaceY > 0)
						{
							char above = _lines[surfaceY - 1][spawnCol];
							if (above == 'B' || above == 'C' || above == '_' || above == '^' || above == 'A' || above == 'N')
							{
								surfaceY--;
							}
							else
							{
								break;
							}
						}

						float blockY = _startY + (surfaceY * _gridSize);
						StartWorldX = spawnCol * _gridSize;
						_player.Velocity = Vector2.Zero;
						_player.GlobalPosition = new Vector2(StartWorldX, blockY - 60.0f);
						_player.ResetPhysicsInterpolation();
						_player.SetupCameraLimits(); // Actualizar límites de cámara ya que movimos al jugador
						break;
					}
				}
			}
		}

		// Instanciar las columnas iniciales inmediatamente antes del primer tick de física
		// para evitar que el jugador caiga a través del suelo mientras se carga la escena.
		int initialCameraCol = _player != null ? (int)(_player.GlobalPosition.X / _gridSize) : 0;
		int spawnAhead = 45;
		while (_highestSpawnedCol <= initialCameraCol + spawnAhead)
		{
			_highestSpawnedCol++;
			SpawnColumn(_highestSpawnedCol);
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

	public override void _Process(double delta)
	{
		if (_beatImpulse > 0.0f)
		{
			_beatImpulse = Mathf.MoveToward(_beatImpulse, 0.0f, (float)delta * 4.5f);
			foreach (var mat in _materialCache.Values)
			{
				mat?.SetShaderParameter("beat_impulse", _beatImpulse);
			}
		}

		if (GameManager.IsEndlessMode) return;
		if (_lines == null || _lines.Length == 0) return;

		if (_player == null)
		{
			_player = GetTree().Root.FindChild("Player", true, false) as Player;
		}

		float playerX = _player != null ? _player.GlobalPosition.X : 0f;
		int cameraCol = (int)(playerX / _gridSize);

		int spawnAhead = 45; // 45 bloques hacia la derecha
		int destroyBehind = 20; // 20 bloques hacia la izquierda

		// Instanciar bloques nuevos a medida que el jugador avanza
		while (_highestSpawnedCol <= cameraCol + spawnAhead)
		{
			_highestSpawnedCol++;
			SpawnColumn(_highestSpawnedCol);
		}

		// Limpiar bloques antiguos que quedaron muy atrás
		while (_lowestSpawnedCol < cameraCol - destroyBehind)
		{
			if (_activeColumns.ContainsKey(_lowestSpawnedCol))
			{
				foreach (var node in _activeColumns[_lowestSpawnedCol])
				{
					if (node != null && IsInstanceValid(node))
					{
						node.QueueFree();
					}
				}
				_activeColumns.Remove(_lowestSpawnedCol);
			}
			_lowestSpawnedCol++;
		}
	}

	private void SpawnColumn(int x)
	{
		if (_lines == null || _lines.Length == 0) return;
		
		List<Node> spawnedInCol = new List<Node>();

		for (int y = 0; y < _lines.Length; y++)
		{
			string line = _lines[y];
			if (x < 0 || x >= line.Length) continue;

			char c = line[x];
			if (c == '.') continue; // Vacío

			Vector2 pos = new Vector2(x * _gridSize, _startY + (y * _gridSize));
			Node inst = null;

			// Dibujar la skin del suelo:
			// Si es la superficie normal (B en la fila -3)
			bool isNormalGround = (y == _lines.Length - 3 && c == 'B');
			// O si es un foso de pinchos (H en la fila -2)
			bool isSpikePit = (y == _lines.Length - 2 && c == 'H');

			if (isNormalGround || isSpikePit)
			{
				var skinSprite = new Sprite2D();
				var skinTex = GD.Load<Texture2D>("res://Assets/Skins/GroundSkin.png");
				skinSprite.Texture = skinTex;
				skinSprite.RegionEnabled = true;
				int texX = (int)((x * _gridSize) % skinTex.GetWidth());
				skinSprite.RegionRect = new Rect2(texX, 0, _gridSize, skinTex.GetHeight());
				skinSprite.Centered = false;
				skinSprite.GlobalPosition = new Vector2(pos.X - (_gridSize / 2f), pos.Y - (_gridSize / 2f));
				skinSprite.ZIndex = -1; // Por detrás del jugador y de los pinchos
				
				AddChild(skinSprite);
				spawnedInCol.Add(skinSprite);
			}

			switch (c)
			{
				case 'B': // Suelo Gris (Base)
				case 'H': // Foso (Invisible)
					inst = Spawn(SolidBlockScene, pos);
					
					// Ocultar los sprites originales en las 3 capas del fondo para que luzca la skin
					if (y >= _lines.Length - 3)
					{
						if (inst is Node2D n)
						{
							var spriteB = n.GetNodeOrNull<Sprite2D>("Sprite2D");
							if (spriteB != null) spriteB.Visible = false;
						}
					}
					else
					{
						UpdateBlockBorders(inst, _lines, x, y, c);
					}
					break;
				case '_': // Suelo Mitad Abajo
					inst = Spawn(HalfBlockBottomScene, pos);
					UpdateBlockBorders(inst, _lines, x, y, c);
					break;
				case '^': // Suelo Mitad Arriba
					inst = Spawn(HalfBlockTopScene, pos);
					UpdateBlockBorders(inst, _lines, x, y, c);
					break;
				case 'S': // Pincho Mortal Normal
					inst = Spawn(SpikeScene, pos);
					break;
				case 's': // Pincho Mortal Pequeño
					inst = Spawn(SmallSpikeScene, pos);
					break;
				case 'V': // Pincho Invertido
					inst = Spawn(SpikeScene, pos);
					if (inst is Node2D vNode) vNode.Scale = new Vector2(1, -1);
					break;
				case 'v': // Pincho Pequeño Invertido
					inst = Spawn(SmallSpikeScene, pos);
					if (inst is Node2D vSmallNode) vSmallNode.Scale = new Vector2(1, -1);
					break;
				case 'C': // Bloque Oscuro (Nuevo)
					inst = Spawn(SolidBlockScene, pos);
					if (inst is CanvasItem darkBlock) darkBlock.Modulate = Color.Color8(80, 80, 80); // Tinte oscuro
					UpdateBlockBorders(inst, _lines, x, y, c);
					break;
				case 'A': // Muro Azul
					inst = Spawn(ObstacleScene, pos);
					if (inst is Obstacle blue) blue.ObstacleColor = Player.ColorMode.Blue;
					UpdateBlockBorders(inst, _lines, x, y, c);
					break;
				case 'N': // Muro Naranja
					inst = Spawn(ObstacleScene, pos);
					if (inst is Obstacle orange) orange.ObstacleColor = Player.ColorMode.Orange;
					UpdateBlockBorders(inst, _lines, x, y, c);
					break;
				case 'M': // Moneda Normal
					inst = Spawn(CollectibleScene, pos);
					if (inst is Collectible coin) coin.Type = Collectible.PowerUpType.Coin;
					break;
				case 'P': // Súper Moneda (Premium)
					inst = Spawn(CollectibleScene, pos);
					if (inst is Collectible super) super.Type = Collectible.PowerUpType.SuperCoin;
					break;
				case 'J': // Power-Up Doble Salto (Sprint 1)
					inst = Spawn(CollectibleScene, pos);
					if (inst is Collectible dj) dj.Type = Collectible.PowerUpType.DoubleJump;
					break;
				case 'D': // Power-Up Dash (Sprint 1)
					inst = Spawn(CollectibleScene, pos);
					if (inst is Collectible dash) dash.Type = Collectible.PowerUpType.Dash;
					break;
				case 'G': // Zona/Portal de Gravedad Invertida (Sprint 1)
					inst = Spawn(GravityZoneScene, pos);
					break;
				case 'W': // Meta (Win)
					inst = Spawn(GoalScene, pos);
					if (_player != null)
					{
						float halfScreen = GetViewportRect().Size.X / 2.0f;
						// Dejar que la meta esté a 300 píxeles del borde derecho para que sea claramente visible
						_player.MaxCameraX = pos.X + 300.0f - halfScreen;
						
						// Crear una gran pared negra falsa justo después de la meta para tapar el "vacío"
						var endWall = new ColorRect();
						endWall.Color = Colors.Black;
						endWall.Size = new Vector2(2000, 2000);
						endWall.Position = new Vector2(pos.X + 128.0f, -1000.0f);
						AddChild(endWall);
					}
					break;
				case 'T': // Trampolín
					inst = Spawn(TrampolineScene, pos);
					break;
			}

			if (inst != null)
			{
				spawnedInCol.Add(inst);
			}
		}

		if (spawnedInCol.Count > 0)
		{
			_activeColumns[x] = spawnedInCol;
		}
	}
	
	private Dictionary<int, ShaderMaterial> _materialCache = new Dictionary<int, ShaderMaterial>();

	private void UpdateBlockBorders(Node inst, string[] lines, int x, int y, char c)
	{
		if (inst == null) return;

		// Verificar si tiene vecinos exactos del mismo carácter en las coordenadas globales del string
		bool hasTop = (y > 0 && x < lines[y-1].Length && lines[y-1][x] == c);
		bool hasBottom = (y < lines.Length - 1 && x < lines[y+1].Length && lines[y+1][x] == c);
		bool hasLeft = (x > 0 && lines[y][x-1] == c);
		bool hasRight = (x < lines[y].Length - 1 && lines[y][x+1] == c);

		if (!hasTop && !hasBottom && !hasLeft && !hasRight) return; // Si está solo, dejamos el material original

		// Buscar el Sprite2D
		Sprite2D sprite = inst.GetNodeOrNull<Sprite2D>("Sprite2D");
		if (sprite == null && inst is Sprite2D s) sprite = s;
		
		if (sprite != null && sprite.Material is ShaderMaterial origMat)
		{
			// Calcular un ID único para esta combinación (0 a 15)
			int comboId = (hasTop ? 1 : 0) | ((hasBottom ? 1 : 0) << 1) | ((hasLeft ? 1 : 0) << 2) | ((hasRight ? 1 : 0) << 3);

			if (!_materialCache.ContainsKey(comboId))
			{
				var newMat = origMat.Duplicate() as ShaderMaterial;
				newMat.SetShaderParameter("has_top", hasTop);
				newMat.SetShaderParameter("has_bottom", hasBottom);
				newMat.SetShaderParameter("has_left", hasLeft);
				newMat.SetShaderParameter("has_right", hasRight);
				_materialCache[comboId] = newMat;
			}

			sprite.Material = _materialCache[comboId];
		}
	}

	private Node Spawn(PackedScene scene, Vector2 pos)
	{
		if (scene == null) return null;
		Node2D inst = scene.Instantiate<Node2D>();
		AddChild(inst);
		inst.GlobalPosition = pos;
		return inst;
	}
}
