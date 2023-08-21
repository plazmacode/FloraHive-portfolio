using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public class TileValue
{
    public Node TileNode
    {
        get
        {
            return Pathfinding.Instance.GetNode(GridPosition);
        }

        set
        {
            Pathfinding.Instance.AllNodes[GridPosition] = value;
        }
    }


    public Vector2Int GridPosition { get; set; }
    public Vector3 WorldPosition { get; set; }

    private float tileSize = 0.32f;
    public TileBonus TileBonus {
        get
        {
            return TerrainManager.Instance.TileBonuses[GridPosition]; // TODO: check if this can be null checked without giving errors?
        }
    }
    public bool IsPermanentObstacle { get; set; } = false;
    public bool HasObstacle { get; set; } = false;
    public bool HasTower { get; set; } = false;
    public Tower Tower { get; set; }

    public TileValue(Vector2Int position, bool isTemporary = false)
    {
        if (isTemporary)
        {
            // Skip the rest of the constructor
            // Temporary tiles used in terrain generator to set settings
            // TODO: make a similiar implementation of nodes for filtering
            return;
        }
        GridPosition = position;

        // This tiles position using World coordinates
        WorldPosition = TileManager.Instance.Tilemap.CellToWorld((Vector3Int)position);

        // Add offset to make position be the middle of the tile.
        // Used to center enemies inside pathfinding
        WorldPosition += new Vector3(tileSize, tileSize, 0);

        Pathfinding.Instance.AllNodes.Add(GridPosition, new Node(GridPosition));
    }
}
