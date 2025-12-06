using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Used for placing and updating Tile Bonuses, & Base Pickups maybe more stuff in the future.
/// </summary>
public class TileObjectManager : Singleton<TileObjectManager>
{
    [SerializeField] private GameObject tileBonusPrefab;
    [SerializeField] private BasePickup basePickupPrefab;
    [field: SerializeField] public List<GameObject> TileVisualPrefabs { get; set; }
    /// <summary>
    /// List of all tilebonusses on the map
    /// </summary>
    public Dictionary<Vector2Int, TileBonus> TileBonuses { get; set; } = new Dictionary<Vector2Int, TileBonus>();

    public Dictionary<Vector2Int, TileVisual> ActiveTileVisuals { get; set; } = new Dictionary<Vector2Int, TileVisual>();

    private List<Node> allowedNodesFilterPickup = new List<Node>();
    private Dictionary<Vector2Int, Node> allowedNodes = new Dictionary<Vector2Int, Node>();
    private Dictionary<Vector2Int, Node> blockedNodes = new Dictionary<Vector2Int, Node>();

    private List<BasePickup> basePickups = new List<BasePickup>();

    /// <summary>
    /// Used for undoing collected pickups
    /// </summary>
    public List<BasePickup> CollectedBasePickups { get; set; } = new List<BasePickup>();

    public int WavesBetweenPickupSpawns { get; set; } = 3;
    public List<BasePickup> BasePickups { get => basePickups; set => basePickups = value; }
    public List<string> TowerUnlocks { get; set; } = new List<string>();

    public List<BasePickupType> PickupTypes { get; set; } = new List<BasePickupType>();
    public GameObject TileBonusPrefab { get => tileBonusPrefab; set => tileBonusPrefab = value; }
    public BasePickup BasePickupPrefab { get => basePickupPrefab; set => basePickupPrefab = value; }

    private List<BattleModifier> battleModifiers = new List<BattleModifier>();
    public int MaxPickupsModifier { get; set; } = 0;

    public void Start()
    {
        if (SceneManager.GetActiveScene().name.Contains("mainmenu", comparisonType: StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        // subscription to unused UpdateTileBonuses
        EventManager.Instance.WaveCompleteEvent += UpdateTileBonuses;

        SetupNodeFilters();

        battleModifiers = BattleModifierSystem.Instance.GetTileObjectModifiers();
        foreach (BattleModifier mod in battleModifiers)
        {
            mod.ApplyModifier(this);
        }


        // Do not create tile visuals if they are loaded by the save system
        if(!BattleSaveSystem.Instance.IsLoading)
        {
            CreateTileVisuals();
        }
    }

    private void CreateTileVisuals()
    {
        if (TileVisualPrefabs.Count == 0)
        {
            Debug.LogWarning("Missing tile visual prefabs in TileObjectManager. Todo: what if we could like run tests so that this check would be separate from the logic?");
        }
        if (ActiveTileVisuals.Count > 0)
        {
            Debug.LogWarning("Load Tile Visuals was called when visuals were already populated");
        }
        System.Random random = new System.Random(TerrainGenerator.Instance.TerrainSeed);
        List<Vector2Int> possibleTiles = TileManager.Instance.TileValues.Keys.ToList();
        foreach (GameObject go in TileVisualPrefabs)
        {
            TileVisual visual = go.GetComponent<TileVisual>();
            // Only instanties visuals that match applied battle modifiers.
            if (!battleModifiers
                .Any(x => x.TileObjectModifiers
                .Any(x => x.GetType().Name == visual.BattleModifierName))) // compare tile object modifier name with current visual
            {
                continue;
            }
            for (int i = 0; i < possibleTiles.Count; i++)
            {
                if (random.Next(0, 100) < visual.Chance)
                {
                    Vector2Int randomPos = possibleTiles[random.Next(0, possibleTiles.Count)];
                    visual.gameObject.name = visual.BattleModifierName;
                    TileManager.Instance.TileValues[randomPos].TileEffectHandler.AddTileEffect(
                        damage: 5, slow: 0, duration: 5000, waveCreatedOn: 1, visual.BattleModifierName, isPlayerTile: false, towerId: -1, visuals:visual.gameObject);
                    possibleTiles.Remove(randomPos);
                }
            }
        }
    }

    private void SetupNodeFilters()
    {
        Node allowedPickupNode = new Node(true);
        allowedPickupNode.Tile.HasObstacle = false; // eg. Forest tiles
        allowedPickupNode.Tile.IsPermanentObstacle = false; // eg. Hole tiles
        allowedPickupNode.Tile.HasTower = false;

        allowedNodesFilterPickup.Add(allowedPickupNode);
    }

    /// <summary>
    /// Decreases tile bonus if there is a tower <br></br>
    /// TRY ALTERNATE IMPLEMENTATION: NO EXPIRATION
    /// </summary>
    private void UpdateTileBonuses()
    {
        foreach (TileBonus tileBonus in TileBonuses.Values)
        {
            tileBonus.UpdateTile();
        }
    }

    public void DestroyAllPickups()
    {
        foreach (BasePickup pickup in BasePickups)
        {
            Destroy(pickup);
        }

        BasePickups.Clear();
    }

    /// <summary>
    /// Takes a list of open positions (should be grass tiles without any levelObjects on them) and an amount to place Tile Bonuses
    /// </summary>
    /// <param name="availablePositions"></param>
    /// <param name="amount"></param>
    public void PlaceTileBonus(HashSet<Vector2Int> availablePositions, int amount = 1)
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
            TileBonus tileBonus = Instantiate(TileBonusPrefab, transform).GetComponent<TileBonus>();
            Vector2Int position = positions[TerrainGenerator.Instance.TerrainRandom.Next(positions.Count)];
            tileBonus.GridPosition = position;

            tileBonus.transform.position = TileManager.Instance.GetTileWorldCenter(position);

            if (!TileBonuses.ContainsKey(position))
            {
                TileBonuses.Add(position, tileBonus);
                positions.Remove(position);
            }
        }
    }

    /// <summary>
    /// Used to spawn multiple pickups
    /// </summary>
    public void SpawnPickups()
    {
        for (int i = 0; i < Balance.Data.General.BasePickupBalance.MutationPickupsMax + MaxPickupsModifier; i++)
        {
            SpawnPickup();
        }

        // Disabled and replaced by getting 3 tower picks on new run's map screen.
        //SwapNearestTowerUnlockByDistance();
    }

    public BasePickup GetNearestPickup()
    {
        // find nearest to player
        BasePickup nearestPickup = null;

        Node filter = ResourceSystem.Instance.TowerMoveFilter["Default"];

        Dictionary<Vector2Int, Node> allowedNodesList = Pathfinding.Instance.FilterNodes(Pathfinding.Instance.AllNodes, new List<Node> { filter });
        Dictionary<Vector2Int, Node> blockedNodesList = Pathfinding.Instance.GetBlockedNodes(allowedNodesList);

        foreach (BasePickup basePickup in BasePickups)
        {
            if (nearestPickup == null)
            {
                nearestPickup = basePickup;
                continue;
            }
            List<Node> path = AStar.Instance.GetPath(nearestPickup.GridPosition.GetNode(), PlayerBase.Instance.GridPosition.GetNode(), allowedNodesList, blockedNodesList, true);
            List<Node> path2 = AStar.Instance.GetPath(basePickup.GridPosition.GetNode(), PlayerBase.Instance.GridPosition.GetNode(), allowedNodesList, blockedNodesList, true);

            if (path == null || path2 == null)
            {
                return null;
            }

            if (path.Count > path2.Count)
            {
                nearestPickup = basePickup;
            }
        }
        return nearestPickup;
    }

    private void SwapNearestTowerUnlockByDistance()
    {
        if (RunManager.Instance.CurrentBattle > 1)
        {
            return;
        }
        if (Balance.Data.Mutations.GuaranteedTowerUnlockOnFirstPickup && MutationSystem.Instance.ActiveMutations.Count == 0)
        {
            BasePickup hasTowerUnlock = null;
            BasePickup nearestPickup = GetNearestPickup();
            foreach (BasePickup basePickup in BasePickups)
            {
                if (basePickup.Mutations.Any(x => x.Type == MutationType.TowerUnlock))
                {
                    hasTowerUnlock = basePickup;
                }
            }
            if (nearestPickup == null)
            {
                return;
            }
            if (!nearestPickup.Mutations.Any(x => x.Type == MutationType.TowerUnlock) && hasTowerUnlock != null)
            {
                // swap nearest with one that has tower unlock
                List<Mutation> temp = nearestPickup.Mutations;
                nearestPickup.Mutations = hasTowerUnlock.Mutations;
                hasTowerUnlock.Mutations = temp;
            }
        }
    }

    public BasePickup SpawnPickup(bool forceSpawn = false, BasePickupType pickupType = BasePickupType.Mutation)
    {
        int maxMutationPickups = Balance.Data.General.BasePickupBalance.MutationPickupsMax + GameManager.Instance.PlayerStats.BonusMutationPickups + MaxPickupsModifier;
        if (pickupType == BasePickupType.Mutation && BasePickups.Count(x => x.Type == BasePickupType.Mutation) >= maxMutationPickups && !forceSpawn)
        {
            return null;
        }
        if (pickupType == BasePickupType.Health && BasePickups.Count(x => x.Type == BasePickupType.Health) > 3 && !forceSpawn)
        {
            return null;
        }
        Dictionary<Vector2Int, Node> randomAvailableSector = GetRandomSectorNodes();

        // Update allowed nodes pickups can be spawned on
        allowedNodes = Pathfinding.Instance.FilterNodes(randomAvailableSector, allowedNodesFilterPickup);
        LevelManager.Instance.Spawners.ForEach(x => allowedNodes.Remove(x.Node.GridPosition));
        LevelManager.Instance.SupplyStations.ForEach(x => allowedNodes.Remove(x.Node.GridPosition));
        // Use filter created earlier and GetExludedPickupNodes() to correctly get a position for the pickups
        Vector2Int pos = Pathfinding.Instance.GetRandomNode(allowedNodes).GridPosition;

        BasePickup basePickup = Instantiate(BasePickupPrefab, transform);
        basePickup.transform.position = TileManager.Instance.GetTileWorldCenter(pos);
        basePickup.GridPosition = pos;
        basePickup.Type = pickupType;
        BasePickups.Add(basePickup);
        basePickup.SetupDisplayInfo();
        return basePickup;
    }

    /// <summary>
    /// Takes all nodes and splits in 4 sectors, then select a random sector which doesn't already have a pickup
    /// </summary>
    /// <returns>List of Nodes in an available sector</returns>
    private Dictionary<Vector2Int, Node> GetRandomSectorNodes()
    {
        // Define 4 sectors to split level in 4 almost equal sizes
        List<Node> sector1 = Pathfinding.Instance.AllNodes.Values.Where(x => x.GridPosition.x <= -1 && x.GridPosition.y <= -1).ToList();
        List<Node> sector2 = Pathfinding.Instance.AllNodes.Values.Where(x => x.GridPosition.x <= -1 && x.GridPosition.y >= 0).ToList();
        List<Node> sector3 = Pathfinding.Instance.AllNodes.Values.Where(x => x.GridPosition.x >= 0 && x.GridPosition.y <= -1).ToList();
        List<Node> sector4 = Pathfinding.Instance.AllNodes.Values.Where(x => x.GridPosition.x >= 0 && x.GridPosition.y >= 0).ToList();

        List<Node>[] sectors = new List<Node>[] {sector1, sector2, sector3, sector4 };
        List<List<Node>> availableSectors = new List<List<Node>>();
        foreach (List<Node> sector in sectors)
        {
            bool available = true;
            foreach (BasePickup basePickup in BasePickups)
            {
                if (sector.Any(x => x.GridPosition == basePickup.GridPosition))
                {
                    available = false;
                }
            }
            if (available)
            {
                availableSectors.Add(sector);
            }
        }
        if (availableSectors.Count == 0) // if no available sectors then we can spawn anywhere
        {
            availableSectors = new List<List<Node>>
            {
                sector1, sector2, sector3, sector4
            };
        }

        // return random available sector
        List<Node> resultNodes = availableSectors[UnityEngine.Random.Range(0, availableSectors.Count)];
        Dictionary<Vector2Int, Node> result = new Dictionary<Vector2Int, Node>();
        foreach (Node node in resultNodes)
        {
            result.Add(node.GridPosition, node);
        }

        if (result == null || result.Count == 0)
        {
            Debug.LogWarning("No availble nodes found");
        }

        return result;
    }

    private List<Node> GetExcludedPickupNodes()
    {
        // Exclude spawner nodes
        List<Node> excludedNodes = new List<Node>();
        
        for (int i = 0; i < LevelManager.Instance.Spawners.Count; i++)
        {
            excludedNodes.Add(LevelManager.Instance.Spawners[i].Node);
        }

        // Exlude supply station nodes
        for (int i = 0; i < LevelManager.Instance.SupplyStations.Count; i++)
        {
            excludedNodes.Add(LevelManager.Instance.SupplyStations[i].Node);
        }
        return excludedNodes;
    }

    /// <summary>
    /// Destroys a BasePickup
    /// Called when a SupplyStation or Spawner is created
    /// </summary>
    /// <param name="position"></param>
    public void RemoveBasePickup(Vector2Int position)
    {
        BasePickup basePickup = BasePickups.Find(x => x.GridPosition == position);
        if (basePickup != null)
        {
            BasePickups.Remove(basePickup);
            Destroy(basePickup.gameObject);
        }
    }
}
