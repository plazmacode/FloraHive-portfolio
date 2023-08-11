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
    // 402523240

    private HashSet<Vector2Int> walkableTerrain = new HashSet<Vector2Int>();

    public int TerrainSeed { get => terrainSeed; set => terrainSeed = value; }

    private void Awake()
    {
        InitializeSeed();
    }

    // Start is called before the first frame update
    void Start()
    {
        GenerateTerrain();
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

    private void GenerateTerrain()
    {
        GenerateBlockedTerrain();
        GenerateWalkableTerrain();
    }

    private void GenerateWalkableTerrain()
    {
        foreach (Vector2Int position in walkableTerrain)
        {
            // Get random offset
            float randomOffset = UnityEngine.Random.Range(-10000f, 10000f);

            // Generate Perlin Noise
            float perlinValue = Mathf.PerlinNoise(
                (position.x + randomOffset) * sandScale,
                (position.y + randomOffset) * sandScale
            );

            // Use threshold to set terrain tiles
            if (perlinValue > sandThreshold)
            {
                TileManager.Instance.Tilemap.SetTile((Vector3Int)position, terrainTiles.Find(x => x.name == "grass"));
            }
            else
            {
                TileManager.Instance.Tilemap.SetTile((Vector3Int)position, terrainTiles.Find(x => x.name == "sand"));
            }
        }
    }

    private void GenerateBlockedTerrain()
    {
        for (int x = TileManager.Instance.TileLimits[0].x; x <= TileManager.Instance.TileLimits[1].x; x++)
        {
            for (int y = TileManager.Instance.TileLimits[0].y; y >= TileManager.Instance.TileLimits[1].y; y--)
            {
                Vector2Int currentGridPosition = new Vector2Int(x, y); // Used for setting tileValues
                Vector3Int tileMapPosition = new Vector3Int(x, y, 0); // Used for setting Tilemap tiles

                // Use noise scale and threshold to adjust
                float perlinNoise = Mathf.PerlinNoise(tileMapPosition.x * noiseScale + UnityEngine.Random.value, tileMapPosition.y * noiseScale + UnityEngine.Random.value);

                if (perlinNoise >= obstacleThreshold)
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
