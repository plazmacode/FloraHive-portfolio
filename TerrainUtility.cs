using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public class TerrainUtility
{
    private TerrainGenerator terrainGenerator { get; set; }

    public int CustomRegens { get; set; } = 0;

    private int criteriaReached;

    public TerrainUtility(TerrainGenerator terrainGenerator)
    {
        this.terrainGenerator = terrainGenerator;
    }

    public int CriteriaReached { 
        get
        {
            return criteriaReached;
        } 
        set
        {
            criteriaReached = value;
            if (criteriaReached >= 2)
            {
                FullTerrainRegeneration();
            }
        } 
    }

    /// <summary>
    /// Resets many variables and calls GenerateTerrain(). REMEBMER to change the seed before regenerating terrain.
    /// </summary>
    public void RegenerateTerrain()
    {
        DestroyTerrain();

        LevelManager.Instance.transform.DestroyChildren(); // Fixes Terrain regeneration with UI, because entry/base is already instantiated.
        LevelManager.Instance.Spawners.Clear();
        WaveManager.Instance.EnemyPath = null;
        LevelManager.Instance.PlayerBaseNode = null;

        GameManager.Instance.ActiveTowers.ForEach(x => Object.Destroy(x));
        GameManager.Instance.ActiveTowers.Clear();

        // Generate new terrain
        terrainGenerator.GenerateTerrain();
        terrainGenerator.GenerateBorderTerrain();

        WaveManager.Instance.GenerateFirstPath();
    }

    public void FindCustomTerrainByCriteria()
    {
        terrainGenerator.NoInstantiate = true;

        //---------------------------------
        // CLEAR
        //---------------------------------

        DestroyTerrain();

        LevelManager.Instance.transform.DestroyChildren(); // Fixes Terrain regeneration with UI, because entry/base is already instantiated.
        LevelManager.Instance.Spawners.Clear();
        WaveManager.Instance.EnemyPath = null;
        LevelManager.Instance.PlayerBaseNode = null;

        TileObjectManager.Instance.DestroyAllPickups();

        //---------------------------------
        // GENERATE
        //---------------------------------

        terrainGenerator.GenerateTerrain();

        terrainGenerator.GenerateBorderTerrain();

        WaveManager.Instance.Setup();
        WaveManager.Instance.UpdateEnemyFilteredNodes();
        terrainGenerator.TotalRegens = 0; // since we are regenerating from this method we must remember to reset TotalRegens between each try. 
        WaveManager.Instance.EnemyPathTargetNodes = WaveManager.Instance.GetValidPathNodes();
        TileObjectManager.Instance.Start();
        TileObjectManager.Instance.SpawnPickups();
        //---------------------------------
        // CRITERIA
        //---------------------------------

        //List<Vector2Int> forestPositions = terrainGenerator.TileObjectTerrainPositions["ForestObject"];

        //foreach (Vector2Int pos in forestPositions)
        //{
        //    var nextTo = new Vector2Int(pos.x + 1, pos.y);
        //    if (terrainGenerator.TileObjectTerrainPositions["ForestObject"].Contains(nextTo))
        //    {
        //        Debug.Log("Regens: " + terrainGenerator.TotalRegens + $", Found: Forest Object {pos} next to Forest Object{nextTo}");
        //        return;
        //    }
        //}

        //Find terrain with spawner/ supply on top of a mutation pickup

        if (TileObjectManager.Instance.BasePickups.Any(x => WaveManager.Instance.EnemyPathTargetNodes.Contains(x.GridPosition.GetNode())))
        {
            Debug.Log("Regens: " + terrainGenerator.TotalRegens + ", Found: " + TileObjectManager.Instance.BasePickups.First(x => WaveManager.Instance.EnemyPathTargetNodes.Contains(x.GridPosition.GetNode())).GridPosition);
            Debug.Log(terrainGenerator.TerrainSeed);
            return;
        }

        //--------------------------------
        // REGENERATE
        //--------------------------------

        if (CustomRegens > 1)
        {
            Debug.Log($"TotalRegens: {terrainGenerator.TotalRegens}, MaxRegens: {terrainGenerator.MaxRegens}: Failed finding level from seed by custom criteria");
            return;
        }

        //terrainGenerator.MaxRegens = 15;
        CustomRegens++;
        terrainGenerator.GenerateRandomSeed();
        FindCustomTerrainByCriteria();
    }


    public void UpdateBorderFog(Color fogColor, int[] bounds)
    {
        for (int x = bounds[0] - 2; x < bounds[1]+1; x++)
        {
            for (int y = bounds[2] -2; y < bounds[3]+1; y++)
            {
                Vector3Int position = new Vector3Int(x, y);
                TileManager.Instance.FogTilemap.SetTileFlags(position, TileFlags.None);

                int innerMin = -7, innerMax = 7; // Inner square bounds
                int outerMax = 11; // Outer bounds

                // Calculate the "distance" from the nearest edge of the inner square
                int dx = Mathf.Max(0, innerMin - x, x - innerMax); // Distance in X
                int dy = Mathf.Max(0, innerMin - y, y - innerMax); // Distance in Y
                int distanceFromInnerSquare = Mathf.Max(dx, dy);

                // Map the distance to an alpha value (0 to 1)
                float alpha = Mathf.InverseLerp(0, outerMax - innerMax, distanceFromInnerSquare);
                alpha += 0.2f;

                TileManager.Instance.FogTilemap.SetColor(position, new Color(fogColor.r, fogColor.g, fogColor.b, alpha)); // camera background color
            }
        }
    }

    public void DestroyTerrain()
    {

        // Clear tiles, nodes and initialize agian
        TileManager.Instance.ResetTilemap();

        PathVisualizer.Instance.ClearAllVisualizers();

        //TerrainTypes.Clear();
        //SetupTerrainNoiseSettings();

        terrainGenerator.transform.DestroyChildren();
    }

    public void FullTerrainRegeneration()
    {
        RunManager.Instance.TargetWave = 15;
        DataPersistenceSystem.Instance.DisableSaveSystem = true;
        RunManager.Instance.CurrentBattleData = null;
        SceneManager.LoadScene("Battle");
    }

    public void GenerateSpaceTower(HashSet<Vector2Int> allowed)
    {
        if (!RunManager.Instance.CurrentBattleData.BossBattle)
        {
            return;
        }

        List<Vector2Int> centerPositions = new List<Vector2Int>()
        {
            new Vector2Int(0, 0),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0),
            new Vector2Int(-1, -1)
        };

        List<TileValue> tiles = new List<TileValue>();
        centerPositions.ForEach(x => { tiles.Add(TileManager.Instance.TileValues[x]); allowed.Remove(x); TerrainGenerator.Instance.WalkableTerrain.Remove(x); });

        Vector2? center2x2 = MouseManager.Instance.GetCenter2x2(tiles);
        Vector3 worldPosition = (Vector3)center2x2;
        if (tiles.FirstOrDefault().Tower != null)
        {
            return;
        }
        SpaceTower spaceTower = (SpaceTower)ResourceSystem.Instance.TowerTypes.Find(x => x.TowerName == "Space Tower");
        Tower tower = Object.Instantiate(spaceTower, worldPosition, Quaternion.identity, GameObject.Find("Environment").transform);

        tower.MovementCooldown = tower.TowerScriptableObject.MovementCooldownReset;
        tower.TowerScriptableObject.Level = 0;
        tower.TowerUI.UpdateUI(level: 0);
        foreach (TileValue tile in tiles)
        {
            tile.HasTower = true;
            tile.Tower = tower;
        }
        TileValue firstTile = tiles.FirstOrDefault();
        firstTile.Tower.SetLayer(firstTile);
        tower.GridPosition = firstTile.GridPosition;
        tower.GridPositions = tiles.Select(x => x.GridPosition).ToList();
        tiles.ForEach(x => { x.HasTower = true; x.IsPermanentObstacle = true; x.HasObstacle = true; });
        GameManager.Instance.ActiveTowers.Add(tower);
    }

}