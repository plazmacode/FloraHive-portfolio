using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// Generate temporary tileValues with empty constructor parameter
/// </summary>
public class TileValue
{
    public Node TileNode
    {
        get
        {
            return GridPosition.GetNode();
        }

        set
        {
            Pathfinding.Instance.AllNodes[GridPosition] = value;
        }
    }

    public Vector2Int GridPosition { get; set; }
    public Vector3 WorldPosition { get; set; }

    private float tileSize = 0.32f;

    private TileEffectHandler tileEffectHandler;

    public TileBonus TileBonus {
        get
        {
            TileBonus temp;
            TileObjectManager.Instance.TileBonuses.TryGetValue(GridPosition, out temp);
            return temp;
        }
    }

    public TileEffectHandler TileEffectHandler
    {
        get
        {
            if (tileEffectHandler == null)
            {
                tileEffectHandler = new TileEffectHandler(this);
            }
            return tileEffectHandler;
        }
        set { tileEffectHandler = value; }
    }


    public bool IsPermanentObstacle { get; set; } = false;
    public bool HasObstacle { get; set; } = false;
    public bool HasTower { get; set; } = false;
    public Tower Tower { get; set; }

    public TileValue(Vector2Int position)
    {
        GridPosition = position;

        // This tiles position using World coordinates
        WorldPosition = TileManager.Instance.Tilemap.CellToWorld((Vector3Int)position);

        // Add offset to make position be the middle of the tile.
        // Used to center enemies inside pathfinding
        WorldPosition += new Vector3(tileSize, tileSize, 0);

        Pathfinding.Instance.AllNodes.Add(GridPosition, new Node(GridPosition));
    }

    /// <summary>
    /// Generates temporary Tile Value
    /// </summary>
    public TileValue()
    {
        // GENERATES TEMPORARY TILEVALUE
    }

    public void OnHovered()
    {
        if (Tower == null)
        {
            return;
        }
        if (Tower.gameObject.GetComponent<OutlineObject>() != null)
        {
            Tower.gameObject.GetComponent<OutlineObject>().ShowHighlight();
        }
    }

    public void OnHoverExit()
    {
        if (Tower == null)
        {
            return;
        }
        if (Tower.gameObject.GetComponent<OutlineObject>() != null)
        {
            Tower.gameObject.GetComponent<OutlineObject>().HideHighlight();
        }
    }
}
