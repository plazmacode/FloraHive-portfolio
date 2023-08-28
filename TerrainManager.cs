using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Used for placing and updating Tile Bonuses, & Base Pickups maybe more stuff in the future.
/// </summary>
public class TerrainManager : Singleton<TerrainManager>
{
    // TODO: Add UI to show pickup damage

    // Could be renamed to TileObjectManager? if BasePickups seem to distinct from "terrain-management"

    [SerializeField] private GameObject tileBonusPrefab;
    [SerializeField] private BasePickup basePickupPrefab;
    public Dictionary<Vector2Int, TileBonus> TileBonuses { get; set; } = new Dictionary<Vector2Int, TileBonus>();


    private List<Node> allowedNodesFilterPickup = new List<Node>();
    private Dictionary<Vector2Int, Node> allowedNodes = new Dictionary<Vector2Int, Node>();
    private Dictionary<Vector2Int, Node> blockedNodes = new Dictionary<Vector2Int, Node>();

    private List<BasePickup> basePickups = new List<BasePickup>();

    public List<BasePickup> CollectedBasePickups { get; set; } = new List<BasePickup>();

    private int maxPickups = 3;
    public int WavesBetweenPickupSpawns { get; set; } = 3;


    private void Start()
    {
        EventManager.Instance.WaveCompleteEvent += UpdateTileBonuses;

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
            bonusDamage += CollectedBasePickups[i].BonusDamage;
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
            Vector2Int position = positions[TerrainGenerator.Instance.TerrainRandom.Next(positions.Count)];
            tileBonus.GridPosition = position;

            tileBonus.transform.position = TileManager.Instance.GetTileWorldCenter(position);
            if (!TileBonuses.ContainsKey(position))
            {
                TileBonuses.Add(position, tileBonus);
            }
        }
    }

    public void SpawnPickup()
    {
        if (basePickups.Count < maxPickups)
        {
            // Update allowed nodes pickups can be spawned on
            allowedNodes = Pathfinding.Instance.FilterNodes(Pathfinding.Instance.AllNodes, allowedNodesFilterPickup);

            blockedNodes = Pathfinding.Instance.GetBlockedNodes(allowedNodes);

            // Add player base and basePickups to checkNode list so the pickup is spawned in an acccesible location which is a distance away form other pickups.
            List<Node> checkNodes = new List<Node>();
            checkNodes.Add(WaveManager.Instance.EnemyPathTargetNodes.Last());

            for (int i = 0; i < basePickups.Count; i++)
            {
                checkNodes.Add(Pathfinding.Instance.GetNode(basePickups[i].GridPosition));
            }
            Vector2Int pos = Pathfinding.Instance.GetRandomMultiAccessibleNode(checkNodes, allowedNodes, blockedNodes, 25).GridPosition;

            BasePickup basePickup = Instantiate(basePickupPrefab, transform);
            basePickup.transform.position = TileManager.Instance.GetTileWorldCenter(pos);
            basePickup.GridPosition = pos;
            basePickups.Add(basePickup);
        }
    }
}
