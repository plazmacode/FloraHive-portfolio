using System;
using UnityEngine;

public class Node
{
    // Temp values are for populating filters without generating or overwriting real Nodes/Tiles
    private TileValue temporaryTile = new TileValue();

    public TileValue Tile
    {
        get
        {
            if (tempNode)
            {
                return temporaryTile;
            } else
            {
                return TileManager.Instance.TileValues[GridPosition];
            }
        }
        set
        {
            if (tempNode)
            {
                temporaryTile = value;
            } else
            {
                TileManager.Instance.TileValues[GridPosition] = value;
            }
        }
    }
    bool tempNode = false;

    public Vector2Int GridPosition { get; set; }

    public int G { get; set; }
    public int H { get; set; }
    public int F { get; set; }
    public Node Parent { get; set; }

    /// <summary>
    /// Constructs a Node at the given grid position <br></br>
    /// Overwrites any existing node at this position
    /// </summary>
    /// <param name="gridPosition"></param>
    public Node(Vector2Int gridPosition)
    {
        GridPosition = gridPosition;
    }

    /// <summary>
    /// Constructs a temporary Node <br></br>
    /// Does not interfere with the real tile map
    /// </summary>
    /// <param name="temp"></param>
    public Node(bool temp)
    {
        tempNode = temp;
    }

    public bool Adjacent(Node end)
    {
        return (Math.Abs(GridPosition.x - end.GridPosition.x) == 1 &&
            GridPosition.y == end.GridPosition.y) || (GridPosition.x == end.GridPosition.x &&
            Math.Abs(GridPosition.y - end.GridPosition.y) == 1);
    }
}