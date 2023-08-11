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
    [SerializeField] private float obstacleThreshold = 0.57f;

    [SerializeField] private float sandThreshold = 0.59f;

    [SerializeField] private float noiseScale = 0.57f;

    [SerializeField] private float sandScale = 1.0f;

    [SerializeField]
    private List<Tile> terrainTiles = new List<Tile>();

    [SerializeField]
    private int terrainSeed = 0;

    [SerializeField]
    private bool DebugUIEnabled = false;
    
    [SerializeField]
    private bool keepRandomOffset = true;

    [SerializeField]
    private GameObject terrainUI;

    [SerializeField]
    private GameObject canvasesGameObject;

    private HashSet<Vector2Int> walkableTerrain = new HashSet<Vector2Int>();

    private float randomOffset = 0;

    private Texture2D noiseTexture;


    public int TerrainSeed { get => terrainSeed; set => terrainSeed = value; }
    public float ObstacleThreshold { get => obstacleThreshold; set => obstacleThreshold = value; }
    public float SandThreshold { get => sandThreshold; set => sandThreshold = value; }
    public float NoiseScale { get => noiseScale; set => noiseScale = value; }
    public float SandScale { get => sandScale; set => sandScale = value; }

    private void Awake()
    {
        InitializeSeed();
    }

    // Start is called before the first frame update
    void Start()
    {
        GenerateDefaultTerrainType();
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
            Debug.Log(currentSeed);
        }
    }

    /// <summary>
    /// Generates the default terrain type.
    /// </summary>
    public void GenerateDefaultTerrainType()
    {
        // Later in the project we might make more terrain types so a function called GenerateTerrain() with a switch case for terrain type would be handy

        // Whether to keep the random offset or not.
        // Code must be here as we need to set random offset once.
        // But it is currently only useful for testing the terrain generator with the debug UI
        if (randomOffset == 0 || !keepRandomOffset)
        {
            // Get random offset
            randomOffset = UnityEngine.Random.Range(-10000f, 10000f);
        }

        // walkableTerrain Dictionary must be cleared to run the terrain generator again during runtime.
        walkableTerrain.Clear();
        GenerateTerrainObstacles();
        GenerateSandPatches();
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

    private void GenerateTerrainObstacles()
    {
        for (int x = TileManager.Instance.TileLimits[0].x; x <= TileManager.Instance.TileLimits[1].x; x++)
        {
            for (int y = TileManager.Instance.TileLimits[0].y; y >= TileManager.Instance.TileLimits[1].y; y--)
            {
                Vector2Int currentGridPosition = new Vector2Int(x, y); // Used for setting tileValues
                Vector3Int tileMapPosition = new Vector3Int(x, y, 0); // Used for setting Tilemap tiles

                // Use noise scale and threshold to adjust
                float perlinNoise = Mathf.PerlinNoise(tileMapPosition.x * NoiseScale + UnityEngine.Random.value, tileMapPosition.y * NoiseScale + UnityEngine.Random.value);

                if (perlinNoise >= ObstacleThreshold)
                {
                    TileManager.Instance.Tilemap.SetTile(tileMapPosition, terrainTiles.Find(x => x.name == "stone"));
                    TileManager.Instance.TileValues[currentGridPosition].IsPermanentObstacle = true;
                } else
                {
                    walkableTerrain.Add(currentGridPosition);
                }
            }
        }
    }
}
