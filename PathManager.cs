using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using System.Linq;
using UnityEngine;
using static UnityEngine.RuleTile.TilingRuleOutput;

/// <summary>
/// Handles calls to the astar to calculate/recalculate path
/// Calculates available start positions / changes start position
/// </summary>
public class PathManager : Singleton<PathManager>
{
    List<Node> filter = new List<Node>();

    List<Node> movementList = new List<Node>();

    public List<Node> MovementList { get => movementList; set => movementList = value; }

    public (bool, List<Node>) CheckPath(List<Node> allowedNodesFilter, List<Node> pathNodes, Dictionary<Vector2Int, Node> allowedNodes = null)
    {
        if (allowedNodes == null)
        {
            allowedNodes = Pathfinding.Instance.FilterNodes(Pathfinding.Instance.AllNodes, allowedNodesFilter);
        }
        Dictionary<Vector2Int, Node> blockedNodes = Pathfinding.Instance.GetBlockedNodes(allowedNodes);

        List<Node> path = Pathfinding.Instance.GetMultiNodePath(pathNodes, allowedNodes, blockedNodes);

        bool isBlocked;
        if (path == null || pathNodes == null)
        {
            isBlocked = true;
            return (isBlocked, path);
        }
        else
        {
            isBlocked = false;
        }

        // if a path Node is missing from the returned path then it is incomplete.
        foreach (Node node in pathNodes)
        {
            if (!path.Contains(node))
            {
                isBlocked = true;
            }
        }

        return (isBlocked, path);
    }

    /// <summary>
    /// TODO Add filter input + Move to proper class
    /// </summary>
    /// <param name="nodeList"></param>
    /// <returns></returns>
    public List<Node> FindOrthogonalNeighbors(List<Node> nodeList)
    {
        List<Node> newList = new List<Node>(nodeList);

        foreach (Node node in nodeList)
        {
            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    if((x == 0 || y == 0) && (x != 0 || y != 0))
                    {
                        Node neighbor;
                        Pathfinding.Instance.AllNodes.TryGetValue(new Vector2Int(node.GridPosition.x + x, node.GridPosition.y + y), out neighbor);
                        if (neighbor != null)
                        {
                            if (!neighbor.Tile.IsPermanentObstacle && !neighbor.Tile.HasObstacle && !neighbor.Tile.HasTower && !newList.Contains(neighbor))
                            {
                                newList.Add(neighbor);
                            }
                        }
                    }
                }
            }
        }      
        return newList;
    }

    /// <summary>
    /// Colors tiles within movement range through orthogonal movement
    /// </summary>
    /// <param name="startNode"></param>
    /// <param name="range"></param>
    public void HighlightMovement(Node startNode, int range, bool baseHighlight = false, Color color = default)
    {
        if (color == default)
        {
            color = Color.green;
        }

        MovementList.Add(startNode);
        for (int i = 0; i < range; i++)
        {
            MovementList = FindOrthogonalNeighbors(MovementList);
        }
        PathVisualizer.Instance.EnablePreviewPath(!baseHighlight, baseHighlight);
        TileManager.Instance.ColorTiles(MovementList, color);
    }

    /// <summary>
    /// Clears highlighted movement
    /// </summary>
    public void ClearHighlightMovement()
    {
        TileManager.Instance.ColorTiles(MovementList, Color.white);
        MovementList.Clear();
    }

    /// <summary>
    /// Checks if clicked tile is within highlighted movement range
    /// </summary>
    /// <param name="node">Clicked node</param>
    /// <returns></returns>
    public bool CheckMovement(Node node)
    {
        if (MovementList.Contains(node))
        {
            return true;
        }
        else
        {
            return false;
        }
    }
}