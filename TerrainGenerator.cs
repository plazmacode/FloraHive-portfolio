using System;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Tilemaps;
using static UnityEditor.Experimental.AssetDatabaseExperimental.AssetDatabaseCounters;

/// <summary>
/// Handles Generating the terrain
/// </summary>
public class TerrainGenerator : Singleton<TerrainGenerator>
{
    // TODO: Separate tileObject placement to new script

    // TODO: Generating patches and obstacles shares a lot of code, refactoring could unify these methods. Specifically calculation of perlinValue

    // TODO: Refactor this class from time to time when terrain generation specifications change.

    // TODO: Review if some code makes more sense to be placed in the TerrainManager. Such as collections that might be used after generation.

    // TODO: add tile modifiers such as lakes, flowers

    // TODO: implement base spawn in middle and regenerate or modify terrain if illegal placement.


    [SerializeField] private TerrainSpritesScriptableObject terrainSprites;

    /// <summary>
    /// List of GameObjects placed on top of ground terrain. eg. forests, mountains
    /// </summary>
    [SerializeField]
    private List<TileObject> tileObjects = new List<TileObject>();

    [SerializeField]
    private int terrainSeed = 0;

    [SerializeField] private bool fillInaccessibleAreas;

    [SerializeField] private float maxRemovedBeforeRegenerate = 0.5f;

    [Header("Debug UI")]
    [SerializeField] private bool DebugUIEnabled = false;

    [SerializeField] private bool keepRandomOffset = true;

    [SerializeField] private float forestThreshold = 0.57f;

    [SerializeField] private float sandThreshold = 0.42f;

    [SerializeField] private float forestScale = 0.57f;

    [SerializeField] private float sandScale = 0.13f;

    [SerializeField]
    private GameObject terrainUI;

    [SerializeField]
    private GameObject canvasesGameObject;

    public int TotalRegens { get; set; } = 0;

    /// <summary>
    /// walkableTerrain list has become unnecessary, but might be useful again later
    /// </summary>
    private HashSet<Vector2Int> walkableTerrain = new HashSet<Vector2Int>();

    /// <summary>
    /// Used to store all tile object positions in one collection for easy check to prevent double placement
    /// </summary>
    private HashSet<Vector2Int> allTileObjectTerrain = new HashSet<Vector2Int>();

    /// <summary>
    /// Used to store positions of TileObjects grouped by the name of the TileObject.
    /// </summary>
    private Dictionary<string, List<Vector2Int>> tileObjectTerrain = new Dictionary<string, List<Vector2Int>>();

    /// <summary>
    /// System Random to enable changing seed during runtime. Cannot do this with UnityEngine.Random
    /// </summary>
    private System.Random terrainRandom;

    /// <summary>
    /// Used with <see cref="TerrainTypes"/>
    /// </summary>
    public List<string> TerrainNoiseNames { get; set; } = new List<string>();

    public bool ConnectTerrain { get; set; } = true;

    public int TerrainSeed { get => terrainSeed; set => terrainSeed = value; }

    /// <summary>
    /// Stores values used in terrain generation. Used in <see cref="TerrainDebugUI"/>
    /// </summary>
    public Dictionary<string, TerrainType> TerrainTypes { get; set; } = new Dictionary<string, TerrainType>();

    /// <summary>
    /// Used to keep track of open grass tiles. Starts with every positions and positions are removed by <see cref="GenerateGround(string)"/> and <see cref="GenerateTileObjectGround(string, TileValue)"/>
    /// </summary>
    private List<Vector2Int> openGrassTiles = new List<Vector2Int>();

    public bool KeepRandomOffset { get => keepRandomOffset; set => keepRandomOffset = value; }
    public System.Random TerrainRandom { get => terrainRandom; set => terrainRandom = value; }
    public TerrainSpritesScriptableObject TerrainSprites { get => terrainSprites; set => terrainSprites = value; }
    public Dictionary<string, List<Vector2Int>> TileObjectTerrain { get => tileObjectTerrain; set => tileObjectTerrain = value; }
    public List<TileObject> TileObjects { get => tileObjects; set => tileObjects = value; }

    private string terrainType;

    private void Awake()
    {
        InitializeSeed();
        SetupTerrainNoiseSettings();
    }

    /// <summary>
    /// Used to give save different noise settings for different sprites.
    /// </summary>
    public void SetupTerrainNoiseSettings()
    {
        if (TerrainTypes.Count == 0)
        {
            TerrainTypes.Add("Sparse Forest", new TerrainType());

            TerrainTypes["Sparse Forest"].TerrainNoiseSettingsDictionary["ForestObject"] = new TerrainNoiseSettings(forestScale, forestThreshold, terrainSprites.GrassTiles);
            TerrainTypes["Sparse Forest"].TerrainNoiseSettingsDictionary["MountainObject"] = new TerrainNoiseSettings(0.34f, 0.66f, terrainSprites.GrassTiles);
            TerrainTypes["Sparse Forest"].TerrainNoiseSettingsDictionary["sand"] = new TerrainNoiseSettings(sandScale, sandThreshold, terrainSprites.SandTiles);
            TerrainTypes["Sparse Forest"].TerrainNoiseSettingsDictionary["stone"] = new TerrainNoiseSettings(0.2f, 0.3f, terrainSprites.StoneTiles);
        }

        // OLD TERRAIN
        TerrainTypes.Add("Dense Forest", new TerrainType());

        TerrainTypes["Dense Forest"].TerrainNoiseSettingsDictionary["ForestObject"] = new TerrainNoiseSettings(0.57f, 0.6f, terrainSprites.GrassTiles);
        TerrainTypes["Dense Forest"].TerrainNoiseSettingsDictionary["MountainObject"] = new TerrainNoiseSettings(0.57f, 0.8f, terrainSprites.GrassTiles);
        TerrainTypes["Dense Forest"].TerrainNoiseSettingsDictionary["sand"] = new TerrainNoiseSettings(sandScale, 0.2f, terrainSprites.SandTiles);
        TerrainTypes["Dense Forest"].TerrainNoiseSettingsDictionary["stone"] = new TerrainNoiseSettings(0.2f, 0.2f, terrainSprites.StoneTiles);
    }

    void Start()
    {
        GenerateTerrain();
        DebugTerrainGenerator();
    }

    /// <summary>
    /// Generates a random seed if seed is 0 in Inspector. Make sure to check Debug Controller as it overrides this class.
    /// </summary>
    private void InitializeSeed()
    {
        // UnityEngine Random class' seed can only be set at start.
        if (TerrainSeed != 0)
        {
            UnityEngine.Random.InitState(TerrainSeed);
            TerrainRandom = new System.Random(TerrainSeed);
        }
        else
        {
            GenerateRandomSeed();
        }
    }

    public void GenerateRandomSeed()
    {
        int currentSeed = UnityEngine.Random.Range(int.MinValue, int.MaxValue);
        UnityEngine.Random.InitState(currentSeed);
        TerrainRandom = new System.Random(currentSeed);

        TerrainSeed = currentSeed;
        Debug.Log("Seed: " + currentSeed); // The reason it logs a new seed is because it got a blocked terrain, where the base is stuck.
    }

    /// <summary>
    /// Generates the terrain, parameters for different types to be added later.
    /// </summary>
    public void GenerateTerrain()
    {
        terrainType = RunManager.Instance.CurrentBattleData.TerrainType;
        // Whether to keep the random offset or not.
        // Code must be here as we need to set random offset once.
        // But it is currently only useful for testing the terrain generator with the debug UI
        if (!KeepRandomOffset || TerrainTypes[terrainType].TerrainNoiseSettingsDictionary.First().Value.Offset == 0)
        {
            GenerateOffsets();
        }

        // walkableTerrain Dictionary must be cleared to run the terrain generator again during runtime.
        walkableTerrain.Clear();
        TileObjectTerrain.Clear();
        allTileObjectTerrain.Clear();
        openGrassTiles.Clear();

        // No terrain type made yet so we just call the "default" one
        if (terrainType == "Sparse Forest" || terrainType == "Dense Forest")
        {
            GenerateDefaultTerrainType();
        }
    }

    public void GenerateOffsets()
    {
        // Each part of the terrain must have a different offset, otherwise they would overlap eachother
        foreach (TerrainNoiseSettings terrainNoiseSettings in TerrainTypes[terrainType].TerrainNoiseSettingsDictionary.Values)
        {
            terrainNoiseSettings.Offset = TerrainRandom.Next(-10000, 10000);
        }
    }

    public void ConnectInaccessibleAreas()
    {
        // TODO: find better way of connecting areas
        // maybe get closest node to center in both areas to getPath the clearing nodes

        if (ConnectTerrain)
        {
            List<Vector2Int> uncheckedPositions = new List<Vector2Int>(walkableTerrain);
            List<Vector2Int> removedBlockers = new List<Vector2Int>();
            Dictionary<Vector2Int, Node> allowedNodes = new Dictionary<Vector2Int, Node>();

            for (int i = 0; i < uncheckedPositions.Count; i++)
            {
                allowedNodes.Add(uncheckedPositions[i], uncheckedPositions[i].GetNode());
            }

            Dictionary<int,List<Node>> nodeAreas = PathManager.Instance.FindNodesAreas(allowedNodes);

            if (nodeAreas.Count > 0)
            {
                int maxCount = 0;
                int mainAreaIndex = 0;

                // find area (List<Node>) with highest count
                foreach (var kvp in nodeAreas)
                {
                    int currentCount = kvp.Value.Count;

                    if (currentCount > maxCount)
                    {
                        maxCount = currentCount;
                        mainAreaIndex = kvp.Key;
                    }
                }

                foreach (List<Node> area in nodeAreas.Values)
                {
                    if (area.Count < maxCount)
                    {
                        List<Node> newPath = AStar.Instance.GetPath(area.First(), nodeAreas[mainAreaIndex].First(), Pathfinding.Instance.AllNodes, new Dictionary<Vector2Int, Node>());

                        for (int i = 0; i < newPath.Count; i++)
                        {
                            walkableTerrain.Add(newPath[i].GridPosition);

                        }
                    }
                }

            }            
        }
    }


    /// <summary>
    /// Generates the default terrain type.
    /// </summary>
    private void GenerateDefaultTerrainType()
    {
        // Later in the project we might make more terrain types so a function called GenerateTerrain() with a switch case for terrain type would be handy

        // GROUND TILES
        walkableTerrain = new HashSet<Vector2Int>(Pathfinding.Instance.AllNodes.Keys); // positions will be removed from when generating obstacles.
        PlaceDefaultGroundTile("grass");
        GenerateGround("sand");
        //GenerateGround("dirt");
        GenerateGround("stone");

        // OBSTACLES
        TileValue forestObjectTile = new TileValue();
        forestObjectTile.HasObstacle = true;

        TileValue mountainTile = new TileValue();
        mountainTile.HasObstacle = true;

        GenerateTileObjectGround("ForestObject", forestObjectTile);
        GenerateTileObjectGround("MountainObject", mountainTile);

        ConnectInaccessibleAreas();
        // OBJECT TILES
        GenerateObjectTiles();

        // TILE BONUSES
        GenerateTileBonuses();
    }

    /// <summary>
    /// Generates tile bonuses on open grass tiles. See <see cref="openGrassTiles"/>
    /// </summary>
    private void GenerateTileBonuses()
    {
        TileObjectManager.Instance.transform.DestroyChildren();
        TileObjectManager.Instance.TileBonuses.Clear();
        TileObjectManager.Instance.PlaceTileBonus(openGrassTiles, 5);
    }

    /// <summary>
    /// Used to fill entire map with the default terrain type, such as grass
    /// </summary>
    /// <param name="groundTileName"></param>
    private void PlaceDefaultGroundTile(string groundTileName)
    {
        foreach (Vector2Int position in walkableTerrain)
        {
            // Get a random grass tile from list of grass tiles in groundTiles scriptableObject
            Tile grassTile = TerrainSprites.GrassTiles[TerrainRandom.Next(0, TerrainSprites.GrassTiles.Count)];
            TileManager.Instance.Tilemap.SetTile((Vector3Int)position, grassTile);
            openGrassTiles.Add(position);
        }
    }

    /// <summary>
    /// Creates the terrain Generators Debug UI
    /// </summary>
    private void DebugTerrainGenerator()
    {
        if (DebugUIEnabled)
        {
            Instantiate(terrainUI, canvasesGameObject.transform);
        }
    }

    /// <summary>
    /// Takes the name of a terrain patch (dirt, sand) and uses its settings saved in <see cref="TerrainTypes"/> to generate patches of tiles
    /// </summary>
    /// <param name="terrainSettingName">The key used in <see cref="TerrainTypes"/> <br></br> It also has to match the name of the tile asset</param>
    private void GenerateGround(string terrainSettingName)
    {
        // For phase one the only important part is making the terrain a little more visually interesting.
        // But patches could be used to change TerrainValues

        // Get the terrain data from the dictioanry for the given terrainPatchName
        TerrainNoiseSettings terrainNoiseSettings = TerrainTypes[terrainType].TerrainNoiseSettingsDictionary[terrainSettingName];

        //Places patches of specified terrain tiles
        foreach (Vector2Int position in walkableTerrain)
        {
            // Generate Perlin Noise
            float perlinValue = Mathf.PerlinNoise(
                (position.x + terrainNoiseSettings.Offset) * terrainNoiseSettings.NoiseScale,
                (position.y + terrainNoiseSettings.Offset) * terrainNoiseSettings.NoiseScale
            );

            // Use threshold to set terrain tiles
            if (perlinValue < terrainNoiseSettings.Threshold)
            {
                Tile tile = terrainNoiseSettings.GroundTiles[UnityEngine.Random.Range(0, terrainNoiseSettings.GroundTiles.Count )];
                TileManager.Instance.Tilemap.SetTile((Vector3Int)position, tile);
                openGrassTiles.Remove(position);
            }
        }

        if (!TerrainNoiseNames.Contains(terrainSettingName))
        {
            TerrainNoiseNames.Add(terrainSettingName);
        }
    }

    /// <summary>
    /// Removes 1x1 Holes. inaccessible for all 8 sides :(, orthogonal is ofc better but not doable with current AStar code.
    /// NEEDS TO USE TEMPORARY NODES INSTEAD, WILL OVERWRITE ACTUAL TILE MAP AS WRITTEN
    /// </summary>
    private void Remove1x1InaccessibleAreas()
    {

        // TODO: remove this once walkable nodes/ non obstacle nodes have been saved in the Pathfinding class as a dictionary for easier use later.
        List<Node> filter = new List<Node>();
        Node grassFilterNode = new Node(Vector2Int.zero);   // NEEDS TO USE TEMPORARY NODES INSTEAD, WILL OVERWRITE ACTUAL TILE MAP AS WRITTEN
        grassFilterNode.Tile.IsPermanentObstacle = false; // Makes the filter target anything that is not a obstacle tile. Because only obstacle tiles have this property set to true.
        filter.Add(grassFilterNode);
        Dictionary<Vector2Int, Node> walkableNodes = Pathfinding.Instance.FilterNodes(Pathfinding.Instance.AllNodes, filter);

        // TEST REPLACEMENT FIRST:
        //Dictionary<Vector2Int, Node> walkableNodes = WaveManager.Instance.EnemyFilteredNodes;


        // List used to fill inaccessible positions after all walkable terrain has been checked.
        List<Vector2Int> inaccessiblePositions = new List<Vector2Int>();

        foreach (Vector2Int position in walkableTerrain)
        {
            // GetNode() summary was wrong on the version i worked on here, hopefully fixed now future person not reading this.
            Node node = position.GetNode();
            List<Node> neighbors = AStar.Instance.FindNeighbors(node, walkableNodes);
            // If all neighbors are not in the walkableNodes list then we are in a 1x1 inaccessible area
            if (neighbors.TrueForAll(x => !walkableNodes.ContainsKey(x.GridPosition)))
            {
                // Add to list of inaccessible positions, which will be used to fill them in.
                inaccessiblePositions.Add(position);
            }
        }

        //Finally remove the inaccessible 1x1 areas by filling it with forestObject
        for (int i = 0; i < inaccessiblePositions.Count; i++)
        {
            // Rewrite line below
            //TileManager.Instance.Tilemap.SetTile((Vector3Int)inaccessiblePositions[i], terrainTiles.Find(x => x.name == "forestObject"));
            walkableTerrain.Remove(inaccessiblePositions[i]);
        }
    }

    /// <summary>
    /// Removes any completly inaccessible area. Calls terrain regeneration on bad seeds
    /// </summary>
    public bool RemoveInaccessibleAreas(bool OnRegen = false, bool regenerateOnBadSeed = true)
    {
        if (OnRegen)
        {
            TotalRegens++;
            if (TotalRegens > 10)
            {
                // This increment check prevents the editor from crashing :)
                // FIX: maxRemovedBeforeRegenerate should not be too low.
                // regenerated terrain too many times.
                throw new Exception("YOU FUCKING IDIOT");
            }
        }
        // Performance drop noticeable only in the Terrain debug UI while using the sliders.

        // Crazy performance increase idea: instead of pathfinding to the base we just pathfind towards the base,
        // but if we hit a checked position we evaluate current path nodes based on if the hit node is accessible/inaccessible?
        // IN OTHER WORDS: pathfinding multiple times where if we reach an already evaluated node we copy the evaluation to current path nodes.

        // TEST SEEDS, might change over time:
        // -845103708 BLOCKED BASE

        if (fillInaccessibleAreas)
        {
            // Get base node
            Vector2Int checkPosition = LevelManager.Instance.PlayerBaseNode.GridPosition;
            Node baseNode = checkPosition.GetNode();

            // copy of walkableTerrain so we can modify the list during while loop.
            List<Vector2Int> unevaluated = new List<Vector2Int>(walkableTerrain);
            List<Vector2Int> inaccessiblePositions = new List<Vector2Int>();

            int counter = 0;
            int totalCount = unevaluated.Count;
            while (unevaluated.Count > 0 && counter < totalCount)
            {
                Vector2Int current = unevaluated.Last();
                unevaluated.Remove(unevaluated.Last());
                if (current == checkPosition)
                {
                    // If we dont skip the base position then we path from start to goal returning a null path.
                    // Which blocks the base, making the game very easy?
                    continue;
                }
                Node walkableTerrainNode = current.GetNode();
                // We are calling AStar here maybe this is bad?
                // CheckPath cannot be used as it uses GetMultiNodesPath, which requires at least 3 path Nodes
                List<Node> result = AStar.Instance.GetPath(baseNode, walkableTerrainNode, WaveManager.Instance.EnemyFilteredNodes, WaveManager.Instance.EnemyBlockedNodes);

                if (result == null)
                {
                    inaccessiblePositions.Add(current);
                }
                else
                {
                    // Might improve performance
                    // Goes from ~250 calls (max) walkableTerrain Count
                    // To ~130 calls
                    foreach (Node node in result)
                    {
                        unevaluated.Remove(node.GridPosition);
                    }
                }
                counter++;
            }

            // If more than maxRemovedBeforeRegenerate % then regenerate seed
            float blockedAmount = ((float)inaccessiblePositions.Count + allTileObjectTerrain.Count) / Pathfinding.Instance.AllNodes.Count;
            if (regenerateOnBadSeed && (blockedAmount >= maxRemovedBeforeRegenerate))
            {
                Debug.Log("Seed Blocked. Generating new Seed. BLOCKED: " + blockedAmount + ", OBSTACLE THRESHOLD: " + maxRemovedBeforeRegenerate);

                return true;
            }
            else
            {
                for (int i = 0; i < inaccessiblePositions.Count; i++)
                {
                    TileManager.Instance.TileValues[inaccessiblePositions[i]].HasObstacle = true;
                }

                TileValue forestObjectTile = new TileValue();
                forestObjectTile.HasObstacle = true;

                GenerateObjectTiles("ForestObject", inaccessiblePositions);
                return false;
            }
        }
        else
        {
            return false;
        }
    }

    /// <summary>
    /// Changes TileValues to match obstacle settings and adds positions to tileObjectTerrain[obstacleName] and allTileObjectTerrain
    /// </summary>
    /// <param name="obstacleName"></param>
    private void GenerateTileObjectGround(string obstacleName, TileValue obstacleSettings)
    {
        // List to add positions of obstacles to.
        List<Vector2Int> obstacles = new List<Vector2Int>();

        for (int x = TileManager.Instance.TileLimits[0].x; x <= TileManager.Instance.TileLimits[1].x; x++)
        {
            for (int y = TileManager.Instance.TileLimits[0].y; y >= TileManager.Instance.TileLimits[1].y; y--)
            {
                Vector2Int currentGridPosition = new Vector2Int(x, y); // Used for setting tileValues
                Vector3Int tileMapPosition = new Vector3Int(x, y, 0); // Used for setting Tilemap tiles

                if (allTileObjectTerrain.Contains(currentGridPosition))
                {
                    // Refactor: in the future we might want double placements in some cases
                    // Skip this tile because it is already occupied by another Tile Object
                    continue;
                }

                TerrainNoiseSettings TileObjectSetting = TerrainTypes[terrainType].TerrainNoiseSettingsDictionary[obstacleName];


                float perlinValue = Mathf.PerlinNoise(
                    (currentGridPosition.x + TileObjectSetting.Offset) * TileObjectSetting.NoiseScale,
                    (currentGridPosition.y + TileObjectSetting.Offset) * TileObjectSetting.NoiseScale
                );

                // If noise above threshold and ground name matches TileObjects required ground name

                if (perlinValue >= TileObjectSetting.Threshold && TileObjectSetting.GroundTiles.Contains(TileManager.Instance.Tilemap.GetTile(tileMapPosition)))
                {
                    // Update TileValue to match obstacle setting
                    TileManager.Instance.TileValues[currentGridPosition].IsPermanentObstacle = obstacleSettings.IsPermanentObstacle;
                    TileManager.Instance.TileValues[currentGridPosition].HasObstacle = obstacleSettings.HasObstacle;
                    allTileObjectTerrain.Add(currentGridPosition);
                    walkableTerrain.Remove(currentGridPosition);
                    obstacles.Add(currentGridPosition);
                }
            }
        }

        if (!TileObjectTerrain.TryAdd(obstacleName, obstacles))
        {
            TileObjectTerrain[obstacleName].AddRange(obstacles);

        }

        if (!TerrainNoiseNames.Contains(obstacleName))
        {
            TerrainNoiseNames.Add(obstacleName);
        }
    }

    /// <summary>
    /// By default Instantiates obstacles on positions in tileObjectTerrain Dictionary. <br></br>
    /// If sending string and positions the method will place tile objects in only that list of positions without using the dictionary
    /// </summary>
    /// <param name="tileName"></param>
    /// <param name="tileObjectName"></param>
    private void GenerateObjectTiles(string tileObjectName = null, List<Vector2Int> positions = null)
    {
        if (tileObjectName != null)
        {
            for (int i = 0; i < positions.Count; i++)
            {
                if (!walkableTerrain.Contains(positions[i]))
                {
                    TileObject tileObject = Instantiate(TileObjects.Find(x => x.name == tileObjectName), transform);

                    // Set position to obstacleTerrain[key][POSITION] and get the center using GetTileWorldCenter()
                    tileObject.transform.position = TileManager.Instance.GetTileWorldCenter(positions[i]);

                    tileObject.GetComponent<SpriteRenderer>().sortingOrder = -positions[i].y - TileManager.Instance.TileLimits[1].y + 1;

                    openGrassTiles.Remove(positions[i]);
                }
            }
        } else
        {
            foreach (string tileObjectString in TileObjectTerrain.Keys)
            {
                for (int i = 0; i < TileObjectTerrain[tileObjectString].Count; i++)
                {
                    if (!walkableTerrain.Contains(TileObjectTerrain[tileObjectString][i]))
                    {
                        TileObject tileObject = Instantiate(TileObjects.Find(x => x.name == tileObjectString), transform);

                        // Set position to obstacleTerrain[key][POSITION] and get the center using GetTileWorldCenter()
                        tileObject.transform.position = TileManager.Instance.GetTileWorldCenter(TileObjectTerrain[tileObjectString][i]);

                        tileObject.GetComponent<SpriteRenderer>().sortingOrder = -TileObjectTerrain[tileObjectString][i].y - TileManager.Instance.TileLimits[1].y + 1;

                        openGrassTiles.Remove(TileObjectTerrain[tileObjectString][i]);
                    }
                }
            }
        }
        
    }

    public void DestroyTerrain() {

        // Clear tiles, nodes and initialize agian
        TileManager.Instance.ResetTilemap();

        PathVisualizer.Instance.ClearAllVisualizers();

        //TerrainTypes.Clear();
        //SetupTerrainNoiseSettings();

        transform.DestroyChildren();
    }

    /// <summary>
    /// Resets many variables and calls GenerateTerrain(). Usually change the seed before regenerating terrain.
    /// </summary>
    public void RegenerateTerrain()
    {
        DestroyTerrain();

        LevelManager.Instance.transform.DestroyChildren(); // Fixes Terrain regeneration with UI, because entry/base is already instantiated.
        LevelManager.Instance.Spawners.Clear();
        WaveManager.Instance.EnemyPath = null;
        LevelManager.Instance.PlayerBaseNode = null;
        // Generate new terrain
        GenerateTerrain();

        WaveManager.Instance.GenerateFirstPath();
    }
}

public class TerrainType
{
    public Dictionary<string, TerrainNoiseSettings> TerrainNoiseSettingsDictionary { get; set; } = new Dictionary<string, TerrainNoiseSettings>();
}

/// <summary>
/// Simple class for storing scale and threshold of values used in the terrains noise generation.
/// </summary>
public class TerrainNoiseSettings
{
    public float NoiseScale { get; set; } = 1.0f;
    public float Threshold { get; set; } = 1.0f;
    public float Offset { get; set; } = 0;
    public List<Tile> GroundTiles { get; set; } = new List<Tile>();

    public TerrainNoiseSettings(float scale, float threshold, List<Tile> obstacleGroundName = default)
    {
        NoiseScale = scale;
        Threshold = threshold;
        GroundTiles = obstacleGroundName;
    }
}
