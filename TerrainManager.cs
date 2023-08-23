using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Used for placing and updating Tile Bonuses, maybe more stuff in the future.
/// </summary>
public class TerrainManager : Singleton<TerrainManager>
{
    [SerializeField] private GameObject tileBonusPrefab;

    public Dictionary<Vector2Int, TileBonus> TileBonuses { get; set; } = new Dictionary<Vector2Int, TileBonus>();

    private void Start()
    {
        EventManager.Instance.WaveCompleteEvent += UpdateTileBonuses;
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
}
