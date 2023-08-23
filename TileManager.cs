using System;
using System.Collections;
using System.Collections.Generic;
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
        //TestTileMap();
    }
    
    /// <summary>
    /// Clears the tilemap and and initializes it again.
    /// </summary>
    public void ResetTilemap()
    {
        Tilemap.ClearAllTiles();
        TileValues.Clear();
        Pathfinding.Instance.AllNodes.Clear();
        InitializeTileMap();
    }

    /// <summary>
    /// Colors the playable tiles in red and the tilelimits corners in blue
    /// </summary>
    private void TestTileMap()
    {
        // Color all tiles red to test if they are correct
        foreach (TileValue tileValue in TileValues.Values)
        {
            ColorTile(tileValue.GridPosition, Color.red);
        }


        ColorTile(TileValues[tileLimits[0]].GridPosition, Color.blue);
        ColorTile(TileValues[tileLimits[1]].GridPosition, Color.blue);
    }

    /// <summary>
    /// Creates nodes and tileValues.
    /// changing of tileValues and nodes happens under terrain generation.
    /// </summary>
    public void InitializeTileMap()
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

    /// <summary>
    /// Returns the center of a tiles gridposition as a vector3/worldposition. Used for updating transform.position
    /// </summary>
    /// <param name="gridPosition"></param>
    /// <returns></returns>
    public Vector3 GetTileWorldCenter(Vector2Int gridPosition)
    {
        Vector3 centerPosition = Tilemap.CellToWorld((Vector3Int)gridPosition);
        centerPosition += new Vector3(0.32f, 0.32f, 0); // hardcoded center point of tiles lol
        return centerPosition;

    }

    /// <summary>
    /// Used for coloring tiles
    /// </summary>
    /// <param name="position"></param>
    /// <param name="color"></param>
    public void ColorTile(Vector2Int position, Color color)
    {
        Tilemap.SetTileFlags((Vector3Int)position, TileFlags.None);
        Tilemap.SetColor((Vector3Int)position, color);
    }

    public void ColorTiles(List<Node> nodeList, Color color)
    {
        foreach (Node node in nodeList)
        {
            ColorTile(node.GridPosition, color);
        }
    }

    /// <summary>
    /// Check if tile is inside limits of play area.
    /// </summary>
    /// <param name="tile"></param>
    /// <returns></returns>
    public bool TileInsidePlayArea(TileValue tile)
    {
        if (tile.GridPosition.x < tileLimits[0].x || tile.GridPosition.x > tileLimits[1].x)
            return false;

        // Check if the tile's Y position is within the limits
        if (tile.GridPosition.y < tileLimits[1].y || tile.GridPosition.y > tileLimits[0].y)
            return false;

        // Tile is inside the limits
        return true;
    }

    /// <summary>
    /// Check if grid position is inside limits of play area.
    /// </summary>
    /// <param name="tile"></param>
    /// <returns></returns>
    public bool GridPositionInsidePlayArea(Vector2Int position)
    {
        if (position.x < tileLimits[0].x || position.x > tileLimits[1].x)
            return false;

        // Check if the tile's Y position is within the limits
        if (position.y < tileLimits[1].y || position.y > tileLimits[0].y)
            return false;

        // Tile is inside the limits
        return true;
    }

    public void SetTile(Vector2Int position, TileValue tile)
    {
        if (tileValues.ContainsKey(position))
        {
            tileValues[position] = tile;
        }
    }

}
