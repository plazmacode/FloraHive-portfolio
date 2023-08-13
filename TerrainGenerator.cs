using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
/// <summary>
/// Handles Generating the terrain
/// </summary>
public class TerrainGenerator : Singleton<TerrainGenerator>
{
    // TODO: rename TerrainPatchData to terrainNoiseSetting and add obstacle setting to it.

    // TODO: change the terrainTiles list structure
    // If we want many types of grass tiles do we create a list of lists?
    // Or does the list stay a single list, but instead of inserting Tile into it we create a custom class that when referenced can return multiple asset types
    // This class is then a scriptableObject with its own list?

    // TODO: Refactor this class from time to time when terrain generation specifications change.
    // Such as needing a range of values to use for threshold or scale.

    /// <summary>
    /// Use <see cref="SetPatchData"/> to change settings
    /// </summary>
    private Dictionary<string, TerrainPatchData> terrainPatchDataDictionary = new Dictionary<string, TerrainPatchData>();

    [SerializeField] private float obstacleThreshold = 0.57f;

    [SerializeField] private float sandThreshold = 0.42f;

    [SerializeField] private float obstacleScale = 0.57f;

    [SerializeField] private float sandScale = 0.13f;

    [SerializeField]
    private List<Tile> terrainTiles = new List<Tile>();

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

    private float randomOffset = 0;

    public List<string> PatchNames { get; set; } = new List<string>();

    public int TerrainSeed { get => terrainSeed; set => terrainSeed = value; }
    public float ObstacleThreshold { get => obstacleThreshold; set => obstacleThreshold = value; }
    public float SandThreshold { get => sandThreshold; set => sandThreshold = value; }
    public float ObstacleScale { get => obstacleScale; set => obstacleScale = value; }
    public float SandScale { get => sandScale; set => sandScale = value; }
    internal Dictionary<string, TerrainPatchData> TerrainPatchDataDictionary { get => terrainPatchDataDictionary; set => terrainPatchDataDictionary = value; }

    private void Awake()
    {
        InitializeSeed();
        SetPatchData();
    }

    public void SetPatchData()
    {
        // Do we want to fill the inspector?
        // Or do we just have one that can be changed in the inspector for easier adjusting.
        // Then keep all the other values here
        if (TerrainPatchDataDictionary.Count == 0)
        {
            // First time adding patch data
            TerrainPatchDataDictionary["sand"] = new TerrainPatchData(sandScale, sandThreshold);
            TerrainPatchDataDictionary["dirt"] = new TerrainPatchData(0.12f, 0.42f);
        } else
        {
            // only used with the debug ui for updating the values.
            TerrainPatchDataDictionary["sand"].NoiseScale = sandScale;
            TerrainPatchDataDictionary["sand"].Threshold = sandThreshold;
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
        }
        else
        {
            int currentSeed = UnityEngine.Random.Range(0, int.MaxValue);
            UnityEngine.Random.InitState(currentSeed);
            Debug.Log("Seed: " + currentSeed);
        }
    }

    /// <summary>
    /// Calls a specified terrain type.
    /// </summary>
    public void GenerateTerrain()
    {
        // Whether to keep the random offset or not.
        // Code must be here as we need to set random offset once.
        // But it is currently only useful for testing the terrain generator with the debug UI
        if (randomOffset == 0 || !keepRandomOffset)
        {
            // Get random offset
            randomOffset = UnityEngine.Random.Range(-10000f, 10000f);

            // Each patch of terrain must have a different offset, otherwise they would overlap eachother
            foreach (TerrainPatchData terrainPatch in TerrainPatchDataDictionary.Values)
            {
                terrainPatch.Offset = UnityEngine.Random.Range(-10000f, 10000f);
            }
        }

        walkableTerrain.Clear();

        // No terrain type made yet so we just call the "default" one
        GenerateDefaultTerrainType();
    }

    /// <summary>
    /// Generates the default terrain type.
    /// </summary>
    private void GenerateDefaultTerrainType()
    {
        // Later in the project we might make more terrain types so a function called GenerateTerrain() with a switch case for terrain type would be handy

        // walkableTerrain Dictionary must be cleared to run the terrain generator again during runtime.
        GenerateTerrainObstacles();
        GeneratePatches("sand");
        GeneratePatches("dirt");
        if (fillInaccessible)
        {
            // Call more times to remove more holes??? omg
            for (int i = 0; i < 5; i++)
            {
                Remove1x1InaccessibleAreas();
            }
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
    /// Takes the name of a terrain patch (dirt, sand) and uses its settings saved in <see cref="TerrainPatchDataDictionary"/> to generate patches of tiles
    /// </summary>
    /// <param name="terrainPatchName">The key used in <see cref="TerrainPatchDataDictionary"/> <br></br> It also has to match the name of the tile asset</param>
    private void GeneratePatches(string terrainPatchName)
    {
        // For phase one the only important part is making the terrain a little more visually interesting.

        // Get the terrain data from the dictioanry for the given terrainPatchName
        TerrainPatchData terrainPatch = TerrainPatchDataDictionary[terrainPatchName];

        //Places patches of specified terrain tiles
        foreach (Vector2Int position in walkableTerrain)
        {
            // Generate Perlin Noise
            float perlinValue = Mathf.PerlinNoise(
                (position.x + terrainPatch.Offset) * terrainPatch.NoiseScale,
                (position.y + terrainPatch.Offset) * terrainPatch.NoiseScale
            );

            // Use threshold to set terrain tiles
            if (perlinValue < terrainPatch.Threshold)
            {
                TileManager.Instance.Tilemap.SetTile((Vector3Int)position, terrainTiles.Find(x => x.name == terrainPatchName));
            }
        }

        if (!PatchNames.Contains(terrainPatchName))
        {
            PatchNames.Add(terrainPatchName);
        }
    }

    /// <summary>
    /// Removes 1x1 Holes
    /// </summary>
    private void Remove1x1InaccessibleAreas()
    {
        // A more advanced method of removing any inaccessible areas is required later

        // TODO: remove this once walkable nodes/ non obstacle nodes have been saved in the Pathfinding class as a dictionary for easier use later.
        List<Node> filter = new List<Node>();
        Node grassFilterNode = new Node(Vector2Int.zero);
        grassFilterNode.Tile.IsPermanentObstacle = false; // Makes the filter target anything that is not a stone tile. Because only stone tiles have this property set to true.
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

        //Finally remove the inaccessible 1x1 areas by filling it with stone
        for (int i = 0; i < inaccessiblePositions.Count; i++)
        {
            TileManager.Instance.Tilemap.SetTile((Vector3Int)inaccessiblePositions[i], terrainTiles.Find(x => x.name == "stone"));
            walkableTerrain.Remove(inaccessiblePositions[i]);
        }
    }

    private void GenerateTerrainObstacles()
    {
        for (int x = TileManager.Instance.TileLimits[0].x; x <= TileManager.Instance.TileLimits[1].x; x++)
        {
            for (int y = TileManager.Instance.TileLimits[0].y; y >= TileManager.Instance.TileLimits[1].y; y--)
            {
                Vector2Int currentGridPosition = new Vector2Int(x, y); // Used for setting tileValues
                Vector3Int tileMapPosition = new Vector3Int(x, y, 0); // Used for setting Tilemap tiles

                // Use noise scale and threshold to adjust
                float perlinNoise = Mathf.PerlinNoise(tileMapPosition.x * ObstacleScale + UnityEngine.Random.value, tileMapPosition.y * ObstacleScale + UnityEngine.Random.value);

                if (perlinNoise >= ObstacleThreshold)
                {
                    TileManager.Instance.Tilemap.SetTile(tileMapPosition, terrainTiles.Find(x => x.name == "stone"));
                    TileManager.Instance.TileValues[currentGridPosition].IsPermanentObstacle = true;
                } else
                {
                    TileManager.Instance.Tilemap.SetTile(tileMapPosition, terrainTiles.Find(x => x.name == "grass"));
                    TileManager.Instance.TileValues[currentGridPosition].IsPermanentObstacle = false;
                    walkableTerrain.Add(currentGridPosition);
                }
            }
        }
    }


    /// <summary>
    /// OBSOLETE: Use GeneratePatches("sand")
    /// Changes tiles of terrain that is walkable by enemies
    /// Implementation might change later when more game design is decided.
    /// </summary>
    private void GenerateSandPatches()
    {
        // For phase one the only important part is making the terrain a little more visually interesting.

        //Replaces some grass tiles with patches of dirt/sand
        foreach (Vector2Int position in walkableTerrain)
        {
            // Generate Perlin Noise
            float perlinValue = Mathf.PerlinNoise(
                (position.x + randomOffset) * SandScale,
                (position.y + randomOffset) * SandScale
            );

            // Use threshold to set terrain tiles
            if (perlinValue > SandThreshold)
            {
                TileManager.Instance.Tilemap.SetTile((Vector3Int)position, terrainTiles.Find(x => x.name == "grass"));
            }
            else
            {
                // Alternatively use "dirt" to place dirt
                TileManager.Instance.Tilemap.SetTile((Vector3Int)position, terrainTiles.Find(x => x.name == "sand"));
            }
        }
    }

}

/// <summary>
/// Simple class for storing scale and threshold of patches used in the terrain.
/// When generating sand patches we might want to do it in a different way than when generating dirt.
/// </summary>
class TerrainPatchData
{
    public float NoiseScale { get; set; } = 1.0f;
    public float Threshold { get; set; } = 1.0f;
    public float Offset { get; set; } = 0;
    public TerrainPatchData(float scale, float threshold)
    {
        NoiseScale = scale;
        Threshold = threshold;
    }
}
