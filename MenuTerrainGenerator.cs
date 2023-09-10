using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;
using System.Threading;
using System.Collections;
using UnityEngine.SceneManagement;

/// <summary>
/// Handles Generating the terrain
/// </summary>
public class MenuTerrainGenerator : Singleton<MenuTerrainGenerator>
{
    // ONLY USE FOR MAIN MENU

    // POSSIBLY BREAKS EVERYTHING
    // Uses async methods which run on separate threads. These have to be dispossed of correctly or the game will break.

    [SerializeField] private int delay = 100;
    [SerializeField] private int delayFactor = 10;
    [SerializeField] private bool repeat = false;

    private CancellationTokenSource cancellationTokenSource;

    private int id;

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

    [SerializeField] private bool keepRandomOffset = true;

    [SerializeField] private float forestThreshold = 0.57f;

    [SerializeField] private float sandThreshold = 0.42f;

    [SerializeField] private float forestScale = 0.57f;

    [SerializeField] private float sandScale = 0.13f;

    [SerializeField] private GameObject tileBonusPrefab;
    [SerializeField] private BasePickup basePickupPrefab;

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
            TerrainTypes.Add("defaultTerrain", new TerrainType());

            TerrainTypes["defaultTerrain"].TerrainNoiseSettingsDictionary["ForestObject"] = new TerrainNoiseSettings(forestScale, forestThreshold, terrainSprites.GrassTiles);
            TerrainTypes["defaultTerrain"].TerrainNoiseSettingsDictionary["MountainObject"] = new TerrainNoiseSettings(0.34f, 0.66f, terrainSprites.GrassTiles);
            TerrainTypes["defaultTerrain"].TerrainNoiseSettingsDictionary["sand"] = new TerrainNoiseSettings(sandScale, sandThreshold, terrainSprites.SandTiles);
            TerrainTypes["defaultTerrain"].TerrainNoiseSettingsDictionary["dirt"] = new TerrainNoiseSettings(0.15f, 0.31f);
            TerrainTypes["defaultTerrain"].TerrainNoiseSettingsDictionary["stone"] = new TerrainNoiseSettings(0.2f, 0.3f, terrainSprites.StoneTiles);
        }

        // OLD TERRAIN
        TerrainTypes.Add("closedTerrain", new TerrainType());

        TerrainTypes["closedTerrain"].TerrainNoiseSettingsDictionary["ForestObject"] = new TerrainNoiseSettings(0.57f, 0.6f, terrainSprites.GrassTiles);
        TerrainTypes["closedTerrain"].TerrainNoiseSettingsDictionary["MountainObject"] = new TerrainNoiseSettings(0.57f, 0.57f, terrainSprites.GrassTiles);
        TerrainTypes["closedTerrain"].TerrainNoiseSettingsDictionary["sand"] = new TerrainNoiseSettings(sandScale, sandThreshold, terrainSprites.SandTiles);
        TerrainTypes["closedTerrain"].TerrainNoiseSettingsDictionary["dirt"] = new TerrainNoiseSettings(0.15f, 0.31f);
        TerrainTypes["closedTerrain"].TerrainNoiseSettingsDictionary["stone"] = new TerrainNoiseSettings(0.2f, 0.3f, terrainSprites.StoneTiles);
    }

    async void Start()
    {
        cancellationTokenSource = new CancellationTokenSource();

        // If we exit the scene the async threads will stop, this will make a lot of errors, which we can ignore as this class is only used visually.
        try
        {
            id = gameObject.GetInstanceID();
            await GenerateTerrain();
        } catch
        {

        }

        Node allowedPickupNode = new Node(true);
        allowedPickupNode.Tile.HasObstacle = false; // eg. Forest tiles
        allowedPickupNode.Tile.IsPermanentObstacle = false; // eg. Hole tiles
        allowedPickupNode.Tile.HasTower = false;

        allowedNodesFilterPickup.Add(allowedPickupNode);
    }

    private void OnDisable()
    {
        if (cancellationTokenSource != null)
        {
            cancellationTokenSource.Cancel();
        }
    }

    private void OnApplicationQuit()
    {
        // Cancel the asynchronous task when the application quits
        if (cancellationTokenSource != null)
        {
            cancellationTokenSource.Cancel();
        }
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

    private void ResetTileMap()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName == "MainMenuExperimental" && id == gameObject.GetInstanceID())
        {
            TileManager.Instance.ResetTilemap();
            transform.DestroyChildren();
        }
    }

    /// <summary>
    /// Generates the terrain, parameters for different types to be added later.
    /// </summary>
    public async Task GenerateTerrain()
    {
        while (repeat)
        {
            // Whether to keep the random offset or not.
            // Code must be here as we need to set random offset once.
            // But it is currently only useful for testing the terrain generator with the debug UI
            if (!KeepRandomOffset || TerrainTypes["defaultTerrain"].TerrainNoiseSettingsDictionary.First().Value.Offset == 0)
            {
                GenerateOffsets();
            }

            // walkableTerrain Dictionary must be cleared to run the terrain generator again during runtime.
            walkableTerrain.Clear();
            TileObjectTerrain.Clear();
            allTileObjectTerrain.Clear();
            openGrassTiles.Clear();

            // No terrain type made yet so we just call the "default" one
            await GenerateDefaultTerrainType();
            await Task.Delay(5000);
            ResetTileMap();
            if (SceneManager.GetActiveScene().name != "MainMenuExperimental")
            {
                repeat = false;
                return;
            }

            // NEW SEED
            int currentSeed = UnityEngine.Random.Range(int.MinValue, int.MaxValue);
            TerrainRandom = new System.Random(currentSeed);
            Debug.Log(currentSeed);
            GenerateOffsets();

        }
        if (!repeat)
        {
            // Whether to keep the random offset or not.
            // Code must be here as we need to set random offset once.
            // But it is currently only useful for testing the terrain generator with the debug UI
            if (!KeepRandomOffset || TerrainTypes["defaultTerrain"].TerrainNoiseSettingsDictionary.First().Value.Offset == 0)
            {
                GenerateOffsets();
            }

            // walkableTerrain Dictionary must be cleared to run the terrain generator again during runtime.
            walkableTerrain.Clear();
            TileObjectTerrain.Clear();
            allTileObjectTerrain.Clear();
            openGrassTiles.Clear();
            TileManager.Instance.ResetTilemap();

            // No terrain type made yet so we just call the "default" one
            await GenerateDefaultTerrainType();
        }
    }

    public void GenerateOffsets()
    {
        // Each part of the terrain must have a different offset, otherwise they would overlap eachother
        foreach (TerrainNoiseSettings terrainNoiseSettings in TerrainTypes["defaultTerrain"].TerrainNoiseSettingsDictionary.Values)
        {
            terrainNoiseSettings.Offset = TerrainRandom.Next(-10000, 10000);
        }
    }

    /// <summary>
    /// Generates the default terrain type.
    /// </summary>
    private async Task GenerateDefaultTerrainType()
    {
        // Later in the project we might make more terrain types so a function called GenerateTerrain() with a switch case for terrain type would be handy

        // GROUND TILES
        walkableTerrain = new HashSet<Vector2Int>(Pathfinding.Instance.AllNodes.Keys); // positions will be removed from when generating obstacles.
        await PlaceDefaultGroundTile(cancellationTokenSource.Token);

        await GenerateGround("sand", cancellationTokenSource.Token);
        await GenerateGround("stone", cancellationTokenSource.Token);

        // OBSTACLES
        TileValue forestObjectTile = new TileValue();
        forestObjectTile.HasObstacle = true;

        TileValue mountainTile = new TileValue();
        mountainTile.HasObstacle = true;

        await GenerateTileObjectGround("ForestObject", forestObjectTile, Color.grey, cancellationTokenSource.Token);
        await GenerateTileObjectGround("MountainObject", mountainTile, Color.red, cancellationTokenSource.Token);

        // OBJECT TILES
        await GenerateObjectTiles(cancellationTokenSource.Token);
        TileManager.Instance?.ColorTiles(Pathfinding.Instance.AllNodes.Values.ToList(), Color.white);
        if (cancellationTokenSource.IsCancellationRequested)
        {
            // Cleanup or handle cancellation as needed
            ResetTileMap();
            return;
        }
        // TILE BONUSES
        GenerateTileBonuses();
        
    }

    /// <summary>
    /// Generates tile bonuses on open grass tiles. See <see cref="openGrassTiles"/>
    /// </summary>
    private void GenerateTileBonuses()
    {
        TileBonuses.Clear();
        PlaceTileBonus(openGrassTiles, 5);
    }

    private async Task ShorterDelay(int counter, int factor)
    {
        if (cancellationTokenSource.IsCancellationRequested)
        {
            // Cleanup or handle cancellation as needed
            return;
        }
        if (counter % (factor * delayFactor) == 0)
        {
            await Task.Delay(delay);
        }
    }

    /// <summary>
    /// Used to fill entire map with the default terrain type, such as grass
    /// </summary>
    private async Task PlaceDefaultGroundTile(CancellationToken cancellationToken)
    {
        if (cancellationTokenSource.IsCancellationRequested)
        {
            // Cleanup or handle cancellation as needed
            ResetTileMap();
            return;
        }
        int counter = 0;
        foreach (Vector2Int position in walkableTerrain)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                // Cleanup or handle cancellation as needed
                return;
            }
            // Get a random grass tile from list of grass tiles in groundTiles scriptableObject
            Tile grassTile = TerrainSprites.GrassTiles[TerrainRandom.Next(0, TerrainSprites.GrassTiles.Count)];
            TileManager.Instance.Tilemap.SetTile((Vector3Int)position, grassTile);
            openGrassTiles.Add(position);
            counter++;

            await ShorterDelay(counter, 2);
        }
    }

    /// <summary>
    /// Takes the name of a terrain patch (dirt, sand) and uses its settings saved in <see cref="TerrainTypes"/> to generate patches of tiles
    /// </summary>
    /// <param name="terrainSettingName">The key used in <see cref="TerrainTypes"/> <br></br> It also has to match the name of the tile asset</param>
    private async Task GenerateGround(string terrainSettingName, CancellationToken cancellationToken)
    {
        if (cancellationTokenSource.IsCancellationRequested)
        {
            // Cleanup or handle cancellation as needed
            ResetTileMap();
            return;
        }
        // For phase one the only important part is making the terrain a little more visually interesting.
        // But patches could be used to change TerrainValues

        // Get the terrain data from the dictioanry for the given terrainPatchName
        TerrainNoiseSettings terrainNoiseSettings = TerrainTypes["defaultTerrain"].TerrainNoiseSettingsDictionary[terrainSettingName];
        int counter = 0;
        //Places patches of specified terrain tiles
        foreach (Vector2Int position in walkableTerrain)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                // Cleanup or handle cancellation as needed
                return;
            }
            // Generate Perlin Noise
            float perlinValue = Mathf.PerlinNoise(
                (position.x + terrainNoiseSettings.Offset) * terrainNoiseSettings.NoiseScale,
                (position.y + terrainNoiseSettings.Offset) * terrainNoiseSettings.NoiseScale
            );

            // Use threshold to set terrain tiles
            if (perlinValue < terrainNoiseSettings.Threshold)
            {
                Tile tile = terrainNoiseSettings.groundTiles[UnityEngine.Random.Range(0, terrainNoiseSettings.groundTiles.Count )];
                TileManager.Instance.Tilemap.SetTile((Vector3Int)position, tile);
                openGrassTiles.Remove(position);
            }
            counter++;
            await ShorterDelay(counter, 1);
        }

        if (!TerrainNoiseNames.Contains(terrainSettingName))
        {
            TerrainNoiseNames.Add(terrainSettingName);
        }
    }

    /// <summary>
    /// Changes TileValues to match obstacle settings and adds positions to tileObjectTerrain[obstacleName] and allTileObjectTerrain
    /// </summary>
    /// <param name="obstacleName"></param>
    private async Task GenerateTileObjectGround(string obstacleName, TileValue obstacleSettings, Color color, CancellationToken cancellationToken)
    {
        if (cancellationTokenSource.IsCancellationRequested)
        {
            // Cleanup or handle cancellation as needed
            ResetTileMap();
            return;
        }
        // List to add positions of obstacles to.
        List<Vector2Int> obstacles = new List<Vector2Int>();
        int counter = 0;
        try {
            for (int x = TileManager.Instance.TileLimits[0].x; x <= TileManager.Instance.TileLimits[1].x; x++)
            {
                for (int y = TileManager.Instance.TileLimits[0].y; y >= TileManager.Instance.TileLimits[1].y; y--)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        // Cleanup or handle cancellation as needed
                        return;
                    }
                    counter++;
                    await ShorterDelay(counter, 1);

                    Vector2Int currentGridPosition = new Vector2Int(x, y); // Used for setting tileValues
                    Vector3Int tileMapPosition = new Vector3Int(x, y, 0); // Used for setting Tilemap tiles

                    if (allTileObjectTerrain.Contains(currentGridPosition))
                    {
                        // Refactor: in the future we might want double placements in some cases
                        // Skip this tile because it is already occupied by another Tile Object
                        continue;
                    }

                    TerrainNoiseSettings TileObjectSetting = TerrainTypes["defaultTerrain"].TerrainNoiseSettingsDictionary[obstacleName];


                    float perlinValue = Mathf.PerlinNoise(
                        (currentGridPosition.x + TileObjectSetting.Offset) * TileObjectSetting.NoiseScale,
                        (currentGridPosition.y + TileObjectSetting.Offset) * TileObjectSetting.NoiseScale
                    );

                    // If noise above threshold and ground name matches TileObjects required ground name

                    if (perlinValue >= TileObjectSetting.Threshold && TileObjectSetting.groundTiles.Contains(TileManager.Instance.Tilemap.GetTile(tileMapPosition)))
                    {
                        // Update TileValue to match obstacle setting
                        TileManager.Instance.TileValues[currentGridPosition].IsPermanentObstacle = obstacleSettings.IsPermanentObstacle;
                        TileManager.Instance.TileValues[currentGridPosition].HasObstacle = obstacleSettings.HasObstacle;
                        TileManager.Instance.ColorTile(currentGridPosition, color);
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
        } catch
        {

        }
    }

    /// <summary>
    /// By default Instantiates obstacles on positions in tileObjectTerrain Dictionary. <br></br>
    /// If sending string and positions the method will place tile objects in only that list of positions without using the dictionary
    /// </summary>
    /// <param name="tileName"></param>
    /// <param name="tileObjectName"></param>
    private async Task GenerateObjectTiles(CancellationToken cancellationToken, string tileObjectName = null, List<Vector2Int> positions = null)
    {
        if (cancellationTokenSource.IsCancellationRequested)
        {
            // Cleanup or handle cancellation as needed
            ResetTileMap();
            return;
        }
        int counter = 0;
        if (tileObjectName != null)
        {
            for (int i = 0; i < positions.Count; i++)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    // Cleanup or handle cancellation as needed
                    return;
                }
                counter++;
                TileObject tileObject = Instantiate(TileObjects.Find(x => x.name == tileObjectName), transform);
                tileObject.GetComponent<SpriteRenderer>().sprite = TerrainSprites.ForestSprites[UnityEngine.Random.Range(0, TerrainSprites.ForestSprites.Count)];

                // Set position to obstacleTerrain[key][POSITION] and get the center using GetTileWorldCenter()
                tileObject.transform.position = TileManager.Instance.GetTileWorldCenter(positions[i]);

                tileObject.GetComponent<SpriteRenderer>().sortingOrder = -positions[i].y - TileManager.Instance.TileLimits[1].y + 1;

                openGrassTiles.Remove(positions[i]);
                await Task.Delay(delay / 2);
            }
        } else
        {
            foreach (string tileObjectString in TileObjectTerrain.Keys)
            {
                for (int i = 0; i < TileObjectTerrain[tileObjectString].Count; i++)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        // Cleanup or handle cancellation as needed
                        return;
                    }
                    counter++;
                    TileObject tileObject = Instantiate(TileObjects.Find(x => x.name == tileObjectString), transform);

                    // Set position to obstacleTerrain[key][POSITION] and get the center using GetTileWorldCenter()
                    tileObject.transform.position = TileManager.Instance.GetTileWorldCenter(TileObjectTerrain[tileObjectString][i]);

                    tileObject.GetComponent<SpriteRenderer>().sortingOrder = -TileObjectTerrain[tileObjectString][i].y - TileManager.Instance.TileLimits[1].y + 1;

                    openGrassTiles.Remove(TileObjectTerrain[tileObjectString][i]);
                    await Task.Delay(delay / 2);
                }
            }
        }
    }

    // TILE OBJECT Menu version

    public Dictionary<Vector2Int, TileBonus> TileBonuses { get; set; } = new Dictionary<Vector2Int, TileBonus>();


    private List<Node> allowedNodesFilterPickup = new List<Node>();
    private Dictionary<Vector2Int, Node> allowedNodes = new Dictionary<Vector2Int, Node>();
    private Dictionary<Vector2Int, Node> blockedNodes = new Dictionary<Vector2Int, Node>();

    private List<BasePickup> basePickups = new List<BasePickup>();

    public List<BasePickup> CollectedBasePickups { get; set; } = new List<BasePickup>();

    private int maxPickups = 3;
    public int WavesBetweenPickupSpawns { get; set; } = 3;
    public List<BasePickup> BasePickups { get => basePickups; set => basePickups = value; }

    public void PlaceTileBonus(List<Vector2Int> availablePositions, int amount = 1)
    {
        // Copy list so we dont remove from the original.
        List<Vector2Int> positions = new List<Vector2Int>(availablePositions);

        // Prevent placing more tilebonuses than their are open tiles
        if (amount > positions.Count)
        {
            amount = positions.Count;
        }

        for (int i = 0; i < amount; i++)
        {
            TileBonus tileBonus = Instantiate(tileBonusPrefab, transform).GetComponent<TileBonus>();
            Vector2Int position = positions[TerrainRandom.Next(positions.Count)];
            tileBonus.GridPosition = position;

            tileBonus.transform.position = TileManager.Instance.GetTileWorldCenter(position);
            if (!TileBonuses.ContainsKey(position))
            {
                TileBonuses.Add(position, tileBonus);
            }
        }
    }
}