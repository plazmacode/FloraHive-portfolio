using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Tilemaps;
using UnityEngine.UIElements;
/// <summary>
/// Handles Generating the terrain
/// </summary>
public class TerrainGenerator : Singleton<TerrainGenerator>
{
    // TODO: Generating patches and obstacles shares a lot of code, refactoring could unify these methods.

    // TODO: change the terrainTiles list structure
    // If we want many types of grass tiles do we create a list of lists?
    // Or does the list stay a single list, but instead of inserting Tile into it we create a custom class that when referenced can return multiple asset types
    // This class is then a scriptableObject with its own list?

    // TODO: Refactor this class from time to time when terrain generation specifications change.
    // Such as needing a range of values to use for threshold or scale.

    /// <summary>
    /// Use <see cref="SetupTerrainNoiseSettings"/> to change settings
    /// </summary>
    private Dictionary<string, TerrainNoiseSettings> terrainNoiseSettings = new Dictionary<string, TerrainNoiseSettings>();

    [SerializeField] private float obstacleThreshold = 0.57f;

    [SerializeField] private float sandThreshold = 0.42f;

    [SerializeField] private float obstacleScale = 0.57f;

    [SerializeField] private float sandScale = 0.13f;

    [SerializeField]
    private List<Tile> terrainTiles = new List<Tile>();


    [SerializeField]
    private List<TileObject> tileObjects = new List<TileObject>();

    private List<TileObject> sceneTileObjects = new List<TileObject>();

    [SerializeField]
    private int terrainSeed = 0;

    [SerializeField] private bool fillInaccessible;

    [Header("Debug UI")]
    [SerializeField] private bool DebugUIEnabled = false;

    [SerializeField] private bool keepRandomOffset = true;

    [SerializeField]
    private GameObject terrainUI;

    [SerializeField]
    private GameObject canvasesGameObject;

    private HashSet<Vector2Int> walkableTerrain = new HashSet<Vector2Int>();

    private System.Random terrainRandom;

    /// <summary>
    /// Used with <see cref="TerrainNoiseSettingsDictionary"/>
    /// </summary>
    public List<string> TerrainNoiseNames { get; set; } = new List<string>();

    public int TerrainSeed { get => terrainSeed; set => terrainSeed = value; }

    /// <summary>
    /// Stores values used in terrain generation. Used in <see cref="TerrainDebugUI"/>
    /// </summary>
    internal Dictionary<string, TerrainNoiseSettings> TerrainNoiseSettingsDictionary { get => terrainNoiseSettings; set => terrainNoiseSettings = value; }
    public bool KeepRandomOffset { get => keepRandomOffset; set => keepRandomOffset = value; }
    public System.Random TerrainRandom { get => terrainRandom; set => terrainRandom = value; }

    private void Awake()
    {
        InitializeSeed();
        SetupTerrainNoiseSettings();
    }

    public void SetupTerrainNoiseSettings()
    {
        // Do we want to fill the inspector?
        // Or do we just have one that can be changed in the inspector for easier adjusting.
        // Then keep all the other values here
        if (TerrainNoiseSettingsDictionary.Count == 0)
        {
            TerrainNoiseSettingsDictionary["forestObject"] = new TerrainNoiseSettings(obstacleScale, obstacleThreshold);
            TerrainNoiseSettingsDictionary["sand"] = new TerrainNoiseSettings(sandScale, sandThreshold);
            TerrainNoiseSettingsDictionary["dirt"] = new TerrainNoiseSettings(0.12f, 0.42f);
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        GenerateTerrain();
        DebugTerrainGenerator();
    }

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

    private void GenerateRandomSeed()
    {
        int currentSeed = UnityEngine.Random.Range(int.MinValue, int.MaxValue);
        UnityEngine.Random.InitState(currentSeed);
        TerrainRandom = new System.Random(currentSeed);

        TerrainSeed = currentSeed;
        Debug.Log("Seed: " + currentSeed);
    }

    /// <summary>
    /// Calls a specified terrain type.
    /// </summary>
    public void GenerateTerrain()
    {
        // Whether to keep the random offset or not.
        // Code must be here as we need to set random offset once.
        // But it is currently only useful for testing the terrain generator with the debug UI
        if (!KeepRandomOffset || TerrainNoiseSettingsDictionary.First().Value.Offset == 0)
        {
            GenerateOffsets();
        }

        walkableTerrain.Clear();

        // No terrain type made yet so we just call the "default" one
        GenerateDefaultTerrainType();
    }

    public void GenerateOffsets()
    {
        // Each part of the terrain must have a different offset, otherwise they would overlap eachother
        foreach (TerrainNoiseSettings terrainNoiseSettings in TerrainNoiseSettingsDictionary.Values)
        {
            terrainNoiseSettings.Offset = TerrainRandom.Next(-10000, 10000);
        }
    }

    /// <summary>
    /// Generates the default terrain type.
    /// </summary>
    private void GenerateDefaultTerrainType()
    {
        // Later in the project we might make more terrain types so a function called GenerateTerrain() with a switch case for terrain type would be handy

        // walkableTerrain Dictionary must be cleared to run the terrain generator again during runtime.
        GenerateForestObstacle("forestObject");
        GeneratePatches("sand");
        GeneratePatches("dirt");
        GenerateObjectTiles("forestObject", "ForestObject");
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
    /// Takes the name of a terrain patch (dirt, sand) and uses its settings saved in <see cref="TerrainNoiseSettingsDictionary"/> to generate patches of tiles
    /// </summary>
    /// <param name="terrainSettingName">The key used in <see cref="TerrainNoiseSettingsDictionary"/> <br></br> It also has to match the name of the tile asset</param>
    private void GeneratePatches(string terrainSettingName)
    {
        // For phase one the only important part is making the terrain a little more visually interesting.

        // Get the terrain data from the dictioanry for the given terrainPatchName
        TerrainNoiseSettings terrainNoiseSettings = TerrainNoiseSettingsDictionary[terrainSettingName];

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
                TileManager.Instance.Tilemap.SetTile((Vector3Int)position, terrainTiles.Find(x => x.name == terrainSettingName));
            }
        }

        if (!TerrainNoiseNames.Contains(terrainSettingName))
        {
            TerrainNoiseNames.Add(terrainSettingName);
        }
    }

    /// <summary>
    /// Removes 1x1 Holes. inaccessible for all 8 sides :(, orthogonal is ofc better but not doable with current AStar code.
    /// </summary>
    private void Remove1x1InaccessibleAreas()
    {
        // A more advanced method of removing any inaccessible areas is required later

        // TODO: remove this once walkable nodes/ non obstacle nodes have been saved in the Pathfinding class as a dictionary for easier use later.
        List<Node> filter = new List<Node>();
        Node grassFilterNode = new Node(Vector2Int.zero);
        grassFilterNode.Tile.IsPermanentObstacle = false; // Makes the filter target anything that is not a obstacle tile. Because only obstacle tiles have this property set to true.
        filter.Add(grassFilterNode);
        Dictionary<Vector2Int, Node> walkableNodes = Pathfinding.Instance.FilterNodes(Pathfinding.Instance.AllNodes, filter);

        // List used to fill inaccessible positions after all walkable terrain has been checked.
        List<Vector2Int> inaccessiblePositions = new List<Vector2Int>();

        foreach (Vector2Int position in walkableTerrain)
        {
            // GetNode() summary was wrong on the version i worked on here, hopefully fixed now future person not reading this.
            Node node = Pathfinding.Instance.GetNode(position);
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
            TileManager.Instance.Tilemap.SetTile((Vector3Int)inaccessiblePositions[i], terrainTiles.Find(x => x.name == "forestObject"));
            walkableTerrain.Remove(inaccessiblePositions[i]);
        }
    }

    /// <summary>
    /// Removes any completly inaccessible area. 
    /// </summary>
    public void RemoveInaccessibleAreas(float maxRemovedBeforeRegenerate = 0.5f, bool regenerateOnBadSeed = true)
    {
        // Performance drop noticeable only in the Terrain debug UI while using the sliders.

        // Crazy performance increase idea: instead of pathfinding to the base we just pathfind towards the base,
        // but if we hit a checked position we evaluate current path nodes based on if the hit node is accessible/inaccessible?
        // IN OTHER WORDS: pathfinding multiple times where if we reach an already evaluated node we copy the evaluation to current path nodes.

        // TEST SEEDS:
        //959029975

        if (fillInaccessible)
        {
            // Get base node
            Vector2Int checkPosition = PlayerBase.Instance.GridPosition;
            Node baseNode = Pathfinding.Instance.GetNode(checkPosition);

            // copy of walkableTerrain so we can modify the list during while loop.
            List<Vector2Int> unevaluated = new List<Vector2Int>(walkableTerrain);

            List<Vector2Int> inaccessibleNodes = new List<Vector2Int>();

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
                Node walkableTerrainNode = Pathfinding.Instance.GetNode(current);

                // We are calling AStar here maybe this is bad?
                // CheckPath cannot be used as it uses GetWaypointsPath, which requires at least 3 waypoints
                Stack<Node> result = AStar.Instance.GetPath(baseNode, walkableTerrainNode, WaveManager.Instance.EnemyFilteredNodes, WaveManager.Instance.EnemyBlockedNodes);

                if (result == null)
                {
                    inaccessibleNodes.Add(current);
                } else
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

            if (regenerateOnBadSeed && (float)inaccessibleNodes.Count / walkableTerrain.Count >= maxRemovedBeforeRegenerate)
            {
                GenerateRandomSeed();
                RegenerateTerrain();
            }
            else
            {
                for (int i = 0; i < inaccessibleNodes.Count; i++)
                {
                    TileManager.Instance.Tilemap.SetTile((Vector3Int)inaccessibleNodes[i], terrainTiles.Find(x => x.name == "forestObject"));
                    TileManager.Instance.TileValues[inaccessibleNodes[i]].IsPermanentObstacle = true;
                }
            }
        }
    }

    /// <summary>
    /// Generates forest obstacles. Yet to be determined what is a permanent blocker for all or only blocks movement of enemies but not towers.
    /// </summary>
    /// <param name="obstacleName"></param>
    private void GenerateForestObstacle(string obstacleName)
    {
        for (int x = TileManager.Instance.TileLimits[0].x; x <= TileManager.Instance.TileLimits[1].x; x++)
        {
            for (int y = TileManager.Instance.TileLimits[0].y; y >= TileManager.Instance.TileLimits[1].y; y--)
            {
                Vector2Int currentGridPosition = new Vector2Int(x, y); // Used for setting tileValues
                Vector3Int tileMapPosition = new Vector3Int(x, y, 0); // Used for setting Tilemap tiles

                TerrainNoiseSettings forestSettings = TerrainNoiseSettingsDictionary[obstacleName];


                float perlinValue = Mathf.PerlinNoise(
                    (currentGridPosition.x + forestSettings.Offset) * forestSettings.NoiseScale,
                    (currentGridPosition.y + forestSettings.Offset) * forestSettings.NoiseScale
                );

                if (perlinValue >= forestSettings.Threshold)
                {
                    TileManager.Instance.Tilemap.SetTile(tileMapPosition, terrainTiles.Find(x => x.name == obstacleName));
                    TileManager.Instance.TileValues[currentGridPosition].IsPermanentObstacle = true;
                }
                else
                {
                    TileManager.Instance.Tilemap.SetTile(tileMapPosition, terrainTiles.Find(x => x.name == "grass"));
                    TileManager.Instance.TileValues[currentGridPosition].IsPermanentObstacle = false;
                    walkableTerrain.Add(currentGridPosition);
                }
            }
        }
        if (!TerrainNoiseNames.Contains(obstacleName))
        {
            TerrainNoiseNames.Add(obstacleName);
        }
    }

    /// <summary>
    /// Find tiles in the tilemap and instantiate a tileObject in that position.
    /// </summary>
    /// <param name="tileName"></param>
    /// <param name="tileObjectName"></param>
    private void GenerateObjectTiles(string tileName, string tileObjectName)
    {
        foreach (TileValue tileValue in TileManager.Instance.TileValues.Values)
        {
            if (TileManager.Instance.Tilemap.GetTile((Vector3Int)tileValue.GridPosition).name == tileName)
            {
                TileObject tileObject = Instantiate(tileObjects.Find(x => x.name == tileObjectName), transform);
                tileObject.transform.position = tileValue.WorldPosition;
                tileObject.GetComponent<SpriteRenderer>().sortingOrder = -tileValue.GridPosition.y - TileManager.Instance.TileLimits[1].y +1;
                // TODO: add TileObject reference on TileValue and set it here.
            }
        }
    }

    private void DestroyObjectTiles()
    {
        // Remove all children of this gameobject (only ObjectTiles should be here, unless we wanna keep them somewhere else)
        int childCount = transform.childCount;

        // Iterate with -- to avoid indexing mismatch/ mainting the order.
        for (int i = childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            Destroy(child.gameObject);
        }
    }

    public void RegenerateTerrain()
    {
        // Clear tiles, nodes and initialize agian
        TileManager.Instance.ResetTilemap();

        PathVisualizer.Instance.ClearAllVisualizers();

        DestroyObjectTiles();
        
        // Generate new terrain
        GenerateTerrain();

        // The temporary sections below will be combined to a method inside WaveManager.

        // TEMPORARY: clears path variables and fixes NodesFilter
        // Nodes filter is bugged without setting IsPermanentObstacle = false
        // This is because the FilterNode is at vector(0.0) when a terrain is regenerated their is a chance that a permanent obstacle is at (0.0).
        // The permanent obstacle would then overwrite the IsPermanentObstacle to true. Which would flip the way FilteredNodes is calcualted inside TestGenerateWaypoints()
        WaveManager.Instance.TestWaypoints.Clear();
        WaveManager.Instance.AllowedNodesFilterEnemy[0].Tile.IsPermanentObstacle = false;

        // TEMPORARY: Create new path.
        // This should be replaced with a call to WaveManager to create a new Path for the waves, and reinitializing the path settings.
        WaveManager.Instance.TestGenerateWaypoints();
        WaveManager.Instance.CheckExistingPath();

        // TEMPORARY: SpawnBase with new path used to find base location
        LevelManager.Instance.SpawnBase();

        // TEMPORARY:
        PathVisualizer.Instance.AddVisualizer(WaveManager.Instance.EnemyPath, WaveManager.Instance.TestWaypoints);
        PathVisualizer.Instance.ColorPathTiles(WaveManager.Instance.EnemyPath, WaveManager.Instance.TestWaypoints);
    }
}

/// <summary>
/// Simple class for storing scale and threshold of values used in the terrains noise generation.
/// </summary>
class TerrainNoiseSettings
{
    public float NoiseScale { get; set; } = 1.0f;
    public float Threshold { get; set; } = 1.0f;
    public float Offset { get; set; } = 0;
    public TerrainNoiseSettings(float scale, float threshold)
    {
        NoiseScale = scale;
        Threshold = threshold;
    }
}
