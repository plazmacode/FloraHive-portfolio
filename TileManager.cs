using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using UnityEngine;
using UnityEngine.Tilemaps;
/// <summary>
/// Handles creating and editing tiles
/// </summary>
public class TileManager : Singleton<TileManager>
{
    [SerializeField]
    private Tilemap tilemap;

    Dictionary<Vector2Int, TileValue> tileValues = new Dictionary<Vector2Int, TileValue>();

    [SerializeField]
    private Vector2Int[] tileLimits = new Vector2Int[2] { new Vector2Int(-12, 5), new Vector2Int(8, -7) };
    public Vector2Int[] TileLimits { get => tileLimits; set => tileLimits = value; }

    public Tilemap Tilemap { get => tilemap; set => tilemap = value; }
    public Dictionary<Vector2Int, TileValue> TileValues { get => tileValues; set => tileValues = value; }

    void Awake()
    {
        InitializeTileMap();
    }

    /// <summary>
    /// Creates nodes and tileValues.
    /// changing of tileValues and nodes happens under terrain generation.
    /// </summary>
    private void InitializeTileMap()
    {
        // TileLimits contains two positions for the top left and bottom right corner of the playable area
        // The nested for loop uses the tileLimits two positions to create every tile in the playable area
        // Every tile in the area also contains the Nodes used in the AStar class.
        for (int x = TileLimits[0].x; x <= TileLimits[1].x; x++)
        {
            for (int y = TileLimits[0].y; y >= TileLimits[1].y; y--)
            {
                Vector2Int currentTilePosition = new Vector2Int(x, y);

                TileValue newTile = new TileValue(currentTilePosition);

                tileValues.Add(currentTilePosition, newTile);
            }
        }
    }

    public void SetTile(Vector2Int position, TileValue tile)
    {
        if (tileValues.ContainsKey(position))
        {
            tileValues[position] = tile;
        }
    }

}
