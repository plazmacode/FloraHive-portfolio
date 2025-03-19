using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;
using System.Threading;
using System.Collections;
using UnityEngine.SceneManagement;
using Unity.VisualScripting;
using UnityEngine.InputSystem;

/// <summary>
/// Handles Generating the terrain for the MAIN MENU.  Uses slowed down generation for visual effect.
/// </summary>
public class MenuTerrainGenerator : Singleton<MenuTerrainGenerator>
{
    [SerializeField] private int delay = 100;
    [SerializeField] private int delayFactor = 10;
    [SerializeField] private bool repeat = false;

    private CancellationTokenSource cancellationTokenSource;

    private int id;

    private void Awake()
    {
    }


    async void Start()
    {
        cancellationTokenSource = new CancellationTokenSource();

        // If we exit the scene the async threads will stop, this will make a lot of errors, which we can ignore as this class is only used visually.
        try
        {
            id = gameObject.GetInstanceID();
            TerrainGenerator.Instance.SetupTerrainNoiseSettings();
            await GenerateTerrain();
        }
        catch (Exception e)
        {
            if (cancellationTokenSource.IsCancellationRequested)
            {
                return;
            }
            Debug.LogWarning(e);
        }
    }

    private void OnDisable()
    {
        if (cancellationTokenSource != null)
        {
            cancellationTokenSource.Cancel();
        }
    }

    private void OnDestroy()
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

            TerrainGenerator.Instance.InitializeSeed(); // Or set a specific seed here for repeatable testing
            //List<string> terrainTypes = TerrainGenerator.Instance.TerrainTypes.Keys.ToList();
            //TerrainGenerator.Instance.TerrainType = terrainTypes[UnityEngine.Random.Range(0, terrainTypes.Count)];
            TerrainGenerator.Instance.TerrainType = "Sparse Forest";
            TerrainGenerator.Instance.GenerateOffsets();

            ResetTileMap();
            TileObjectManager.Instance.transform.DestroyChildren();
            TileObjectManager.Instance.TileBonuses.Clear();
            TerrainGenerator.Instance.TileObjectTerrainPositions.Clear();
            await GenerateTerrainWithDelay(cancellationTokenSource.Token);

            await Task.Delay(5000);  // pause before repeating

            if (SceneManager.GetActiveScene().name != "MainMenuExperimental")
            {
                repeat = false;
                return;
            }
        }

        if (!repeat)
        {
            TerrainGenerator.Instance.InitializeSeed();
            TerrainGenerator.Instance.GenerateOffsets();

            ResetTileMap();

            await GenerateTerrainWithDelay(cancellationTokenSource.Token);
        }
    }

    /// <summary>
    ///  Calls TerrainGenerator's generation, but inserts delays for visualization
    /// </summary>
    private async Task GenerateTerrainWithDelay(CancellationToken cancellationToken)
    {
        HashSet<Vector2Int> walkableTerrain = new HashSet<Vector2Int>(Pathfinding.Instance.AllNodes.Keys);
        //TerrainGenerator.Instance.WalkableTerrain = walkableTerrain;
        HashSet<Vector2Int> allowed = new HashSet<Vector2Int>(walkableTerrain);

        // Begin terrain Generation with delays.  Use TerrainGenerators methods for the actual generation logic.
        await PlaceDefaultGroundTileWithDelay("grass", walkableTerrain, cancellationToken);
        await GenerateGroundWithDelay("sand", walkableTerrain, cancellationToken);
        await GenerateGroundWithDelay("stone", walkableTerrain, cancellationToken);

        // OBSTACLES
        TileValue forestObjectTile = new TileValue();
        forestObjectTile.HasObstacle = true;

        TileValue mountainTile = new TileValue();
        mountainTile.HasObstacle = true;

        await GenerateTileObjectGroundWithDelay("ForestObject", forestObjectTile, walkableTerrain, allowed, Color.grey, cancellationToken);
        await GenerateTileObjectGroundWithDelay("MountainObject", mountainTile, walkableTerrain, allowed, Color.red, cancellationToken);

        // OBJECT TILES
        await GenerateObjectTilesWithDelay(allowed, walkableTerrain, cancellationToken);  //TODO - This method could probably get optimized more!

        GenerateTileBonuses(walkableTerrain, cancellationToken);
    }

    private async Task ShorterDelay(int counter, int factor, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            // Cleanup or handle cancellation as needed
            return;
        }
        if (counter % (factor * delayFactor) == 0)
        {
            await Task.Delay(delay);
        }
    }

    private async Task PlaceDefaultGroundTileWithDelay(string groundTileName, HashSet<Vector2Int> terrainPositions, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        Tile groundTile = TerrainGenerator.Instance.TerrainSprites.GetTile(groundTileName);
        int counter = 0;
        foreach (Vector2Int position in terrainPositions)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            TileManager.Instance.Tilemap.SetTile((Vector3Int)position, groundTile);
            counter++;
            await ShorterDelay(counter, 2, cancellationToken);
        }
    }

    private async Task GenerateGroundWithDelay(string terrainSettingName, HashSet<Vector2Int> terrainPositions, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        TerrainNoiseSettings terrainNoiseSettings = TerrainGenerator.Instance.TerrainTypes[TerrainGenerator.Instance.TerrainType].TerrainNoiseSettingsDictionary[terrainSettingName];
        int counter = 0;

        foreach (Vector2Int position in terrainPositions)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            float perlinValue = Mathf.PerlinNoise(
                (position.x + terrainNoiseSettings.Offset) * terrainNoiseSettings.NoiseScale,
                (position.y + terrainNoiseSettings.Offset) * terrainNoiseSettings.NoiseScale
            );

            if (perlinValue < terrainNoiseSettings.Threshold)
            {
                Tile tile = terrainNoiseSettings.GroundTiles[UnityEngine.Random.Range(0, terrainNoiseSettings.GroundTiles.Count)];
                TileManager.Instance.Tilemap.SetTile((Vector3Int)position, tile);
            }

            counter++;
            await ShorterDelay(counter, 1, cancellationToken);
        }
    }

    private async Task GenerateTileObjectGroundWithDelay(string obstacleName, TileValue obstacleSettings, HashSet<Vector2Int> terrainPositions, HashSet<Vector2Int> allowed, Color color, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        List<Vector2Int> obstacles = new List<Vector2Int>();
        int counter = 0;

        int minX = terrainPositions.Min(x => x.x);
        int maxX = terrainPositions.Max(x => x.x);
        int minY = terrainPositions.Min(x => x.y);
        int maxY = terrainPositions.Max(x => x.y);

        for (int x = minX; x <= maxX; x++)
        {
            for (int y = maxY; y >= minY; y--)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return;
                }

                Vector2Int currentGridPosition = new Vector2Int(x, y); // Used for setting tileValues
                Vector3Int tileMapPosition = new Vector3Int(x, y, 0); // Used for setting Tilemap tiles

                if (!allowed.Contains(currentGridPosition))
                {
                    // Skip this position if it is not allowed to be changed by our allowed collection.
                    continue;
                }

                if (TerrainGenerator.Instance.TileObjectTerrainPositions.Values.Any(x => x.Contains(currentGridPosition)))
                {
                    // Refactor: in the future we might want double placements in some cases
                    // Skip this tile because it is already occupied by another Tile Object
                    continue;
                }

                TerrainNoiseSettings TileObjectSetting = TerrainGenerator.Instance.TerrainTypes[TerrainGenerator.Instance.TerrainType].TerrainNoiseSettingsDictionary[obstacleName];

                float perlinValue = Mathf.PerlinNoise(
                    (currentGridPosition.x + TileObjectSetting.Offset) * TileObjectSetting.NoiseScale,
                    (currentGridPosition.y + TileObjectSetting.Offset) * TileObjectSetting.NoiseScale
                );

                if (perlinValue >= TileObjectSetting.Threshold && TileObjectSetting.GroundTiles.Contains(TileManager.Instance.Tilemap.GetTile(tileMapPosition)))
                {
                    // Update TileValue to match obstacle setting
                    TileManager.Instance.TileValues.TryGetValue(currentGridPosition, out TileValue tile);

                    if (tile != null)
                    {
                        tile.IsPermanentObstacle = obstacleSettings.IsPermanentObstacle;
                        tile.HasObstacle = obstacleSettings.HasObstacle;
                    }

                    obstacles.Add(currentGridPosition);
                    terrainPositions.Remove(currentGridPosition);
                    counter++;
                    await ShorterDelay(counter, 1, cancellationToken);  //DELAY
                }
            }
        }

        if (!TerrainGenerator.Instance.TileObjectTerrainPositions.TryAdd(obstacleName, obstacles))
        {
            TerrainGenerator.Instance.TileObjectTerrainPositions[obstacleName].AddRange(obstacles);
        }

    }

    private async Task GenerateObjectTilesWithDelay(HashSet<Vector2Int> allowed, HashSet<Vector2Int> terrainPositions, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        int counter = 0;
        foreach (KeyValuePair<string, List<Vector2Int>> tileObjectPair in TerrainGenerator.Instance.TileObjectTerrainPositions)
        {
            // Makes this foreach only compare using the terrain positions send to this method.
            for (int i = 0; i < TerrainGenerator.Instance.TileObjectTerrainPositions[tileObjectPair.Key].Count; i++)
            {
                Vector2Int currentPosition = TerrainGenerator.Instance.TileObjectTerrainPositions[tileObjectPair.Key][i];

                if (!terrainPositions.Contains(currentPosition) && // must not be in terrainPositions, which has the open terrain
                    allowed.Contains(currentPosition)) // must be inside the allowed list, which limits to play area or border area.
                {
                    TileObject tileObject = Instantiate(TerrainGenerator.Instance.TileObjectsPrefab.Find(x => x.name == tileObjectPair.Key), transform).GetComponent<TileObject>();  //FROM TileObject

                    // Set position to obstacleTerrain[key][POSITION] and get the center using GetTileWorldCenter()
                    tileObject.transform.position = TileManager.Instance.GetTileWorldCenter(currentPosition);
                    tileObject.SetLayer(currentPosition.y);  //FROM .sortingOrder = -TileObjectTerrain[tileObjectString][i].y - TileManager.Instance.TileLimits[1].y + 1;

                    counter++;
                    await Task.Delay(delay / 2);
                }
            }
        }
    }

    private void GenerateTileBonuses(HashSet<Vector2Int> allowed, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        TileObjectManager.Instance.PlaceTileBonus(allowed, 5);
    }
}