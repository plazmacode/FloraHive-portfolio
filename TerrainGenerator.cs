using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
/// <summary>
/// Handles Generating the terrain
/// </summary>
public class TerrainGenerator : Singleton<TerrainGenerator>
{
    [SerializeField]
    private float obstacleTemperature = 0.57f;

    [SerializeField]
    private float sandTemperature = 0.59f;

    [SerializeField]
    private float noiseScale = 0.57f;

    [SerializeField]
    private List<Tile> terrainTiles = new List<Tile>();

    [SerializeField]
    private int terrainSeed = 0;
    // 402523240

    // TODO: Move to Pathfinding class
    public HashSet<Vector2Int> BlockedNodes { get; set; } = new HashSet<Vector2Int>();
    public int TerrainSeed { get => terrainSeed; set => terrainSeed = value; }

    private void Awake()
    {
        InitializeSeed();
    }

    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("Terrain gene start");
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
        for (int x = TileManager.Instance.TileLimits[0].x; x <= TileManager.Instance.TileLimits[1].x; x++)
        {
            for (int y = TileManager.Instance.TileLimits[0].y; y >= TileManager.Instance.TileLimits[1].y; y--)
            {
                Vector2Int currentTilePosition = new Vector2Int(x, y); // Used for setting tileValues
                Vector3Int tileMapPosition = new Vector3Int(x, y, 0); // Used for setting Tilemap tiles

                // Use noise scale and temperature to adjust
                float perlinNoise = Mathf.PerlinNoise(tileMapPosition.x * noiseScale + UnityEngine.Random.value, tileMapPosition.y * noiseScale + UnityEngine.Random.value);

                if (perlinNoise < sandTemperature)
                {
                    // UNUSED: Looks bad right now
                    // To make different biome generation look better another noise layer at higher scale could be used.
                    TileManager.Instance.Tilemap.SetTile(tileMapPosition, terrainTiles.Find(x => x.name == "sand"));
                }
                else if (perlinNoise < obstacleTemperature)
                {
                    TileManager.Instance.Tilemap.SetTile(tileMapPosition, terrainTiles.Find(x => x.name == "grass"));
                }
                else
                {
                    // BLOCKED
                    BlockedNodes.Add(currentTilePosition);
                    TileManager.Instance.Tilemap.SetTile(tileMapPosition, terrainTiles.Find(x => x.name == "stone"));
                    TileManager.Instance.TileValues[currentTilePosition].IsPermanentObstacle = true;
                }
            }
        }
    }
}
