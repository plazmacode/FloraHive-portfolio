using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Used for placing and updating Tile Bonuses, & Base Pickups maybe more stuff in the future.
/// </summary>
public class TileObjectManager : Singleton<TileObjectManager>
{
    [SerializeField] private GameObject tileBonusPrefab;
    [SerializeField] private BasePickup basePickupPrefab;

    /// <summary>
    /// List of all tilebonusses on the map
    /// </summary>
    public Dictionary<Vector2Int, TileBonus> TileBonuses { get; set; } = new Dictionary<Vector2Int, TileBonus>();


    private List<Node> allowedNodesFilterPickup = new List<Node>();
    private Dictionary<Vector2Int, Node> allowedNodes = new Dictionary<Vector2Int, Node>();
    private Dictionary<Vector2Int, Node> blockedNodes = new Dictionary<Vector2Int, Node>();

    private List<BasePickup> basePickups = new List<BasePickup>();

    /// <summary>
    /// Might be obsolete as pickups only give mutations now.
    /// Pickups that have been collected and will be used to Calculate the current Pickup bonuses <br></br>
    /// See <see cref="GetPickupDamage"/>
    /// </summary>
    public List<BasePickup> CollectedBasePickups { get; set; } = new List<BasePickup>();

    private int maxPickups = 3;
    public int WavesBetweenPickupSpawns { get; set; } = 3;
    public List<BasePickup> BasePickups { get => basePickups; set => basePickups = value; }

    public List<BasePickupType> PickupTypes { get; set; } = new List<BasePickupType>();
    public GameObject TileBonusPrefab { get => tileBonusPrefab; set => tileBonusPrefab = value; }
    public BasePickup BasePickupPrefab { get => basePickupPrefab; set => basePickupPrefab = value; }

    public void Start()
    {
        // subscription to unused UpdateTileBonuses
        EventManager.Instance.WaveCompleteEvent += UpdateTileBonuses;

        SetupNodeFilters();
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
    /// Returns the Bonus Damage percentage multiplier from base pickups
    /// </summary>
    /// <returns></returns>
    public float GetPickupDamage()
    {
        float bonusDamage = 1;

        for (int i = 0; i < CollectedBasePickups.Count; i++)
        {
            bonusDamage += CollectedBasePickups[i].CurrentBonusDamage;
        }

        return bonusDamage;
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

    /// <summary>
    /// Takes a list of open positions (should be grass tiles without any levelObjects on them) and an amount to place Tile Bonuses
    /// </summary>
    /// <param name="availablePositions"></param>
    /// <param name="amount"></param>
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
        for (int i = 0; i < maxPickups; i++)
        {
            SpawnPickup();
        }
    }

    /// <summary>
    /// Returns a string from PickupTypes List
    /// </summary>
    /// <returns></returns>
    public BasePickupType GetPickupType()
    {
        // Reset new random order list of types
        if (PickupTypes.Count == 0)
        {
            PickupTypes.Add(BasePickupType.GlobalDamageBonus);
            PickupTypes.Add(BasePickupType.Mutation);
            PickupTypes.Shuffle();
        }


        // return random type from list and remove it
        int random = UnityEngine.Random.Range(0, PickupTypes.Count);
        BasePickupType pickupType = PickupTypes[random];
        PickupTypes.RemoveAt(random);
        return pickupType;
    }

    public void SpawnPickup()
    {
        if (BasePickups.Count < maxPickups)
        {
            // Update allowed nodes pickups can be spawned on
            allowedNodes = Pathfinding.Instance.FilterNodes(Pathfinding.Instance.AllNodes, allowedNodesFilterPickup);

            blockedNodes = Pathfinding.Instance.GetBlockedNodes(allowedNodes);

            // Add player base and basePickups to checkNode list so the pickup is spawned in an acccesible location which is a distance away form other pickups.
            List<Node> checkNodes = new List<Node>();
            checkNodes.Add(WaveManager.Instance.EnemyPathTargetNodes.Last());

            for (int i = 0; i < BasePickups.Count; i++)
            {
                checkNodes.Add(BasePickups[i].GridPosition.GetNode());
            }
            // Use filter creates earlier and GetExludedPickupNodes() to correctly get a position for the pickups
            Vector2Int pos = Pathfinding.Instance.GetRandomMultiAccessibleNode(
                checkNodes, allowedNodes, blockedNodes,
                minDistance:5, maxDistance:10,
                excludedNodes:GetExcludedPickupNodes()).GridPosition;

            BasePickup basePickup = Instantiate(BasePickupPrefab, transform);
            basePickup.transform.position = TileManager.Instance.GetTileWorldCenter(pos);
            basePickup.GridPosition = pos;
            BasePickups.Add(basePickup);
        }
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
