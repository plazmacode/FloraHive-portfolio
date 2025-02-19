using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Handles calls to the astar to calculate/recalculate path
/// Calculates available start positions / changes start position
/// </summary>
public class PathManager : Singleton<PathManager>
{
    List<Node> filter = new List<Node>();

    List<Node> movementList = new List<Node>();

    public List<Node> MovementList { get => movementList; set => movementList = value; }


    /// <summary>
    /// Custom Minimum Spanning Tree-inspired algorithm to find the missing nodes to connect a collection of node lists
    /// </summary>
    /// <param name="allowedNodes"></param>
    /// <returns></returns>
    public List<Node> CalculateNodeAreaConnections(Dictionary<Vector2Int, Node> allowedNodes)
    {
        Dictionary<int, List<Node>> nodeAreas = FindNodesAreas(allowedNodes);
        List<Node> connectingNodes = new List<Node>();
        List<int> areaKeys = new List<int>(nodeAreas.Keys);

        while (areaKeys.Count > 1)
        {
            float minDistance = float.MaxValue;
            int closestArea1 = -1;
            int closestArea2 = -1;
            (float, (Node, Node)) distanceResult = default;

            for (int i = 0; i < areaKeys.Count; i++)
            {
                for (int j = i + 1; j < areaKeys.Count; j++)
                {
                    int area1 = areaKeys[i];
                    int area2 = areaKeys[j];
                    var currentDistanceResult = FindMinimumDistance(nodeAreas[area1], nodeAreas[area2]);

                    if (currentDistanceResult.Item1 < minDistance)
                    {
                        minDistance = currentDistanceResult.Item1;
                        closestArea1 = area1;
                        closestArea2 = area2;
                        distanceResult = currentDistanceResult; // Update distanceResult here
                    }
                }
            }

            if (closestArea1 != -1 && closestArea2 != -1)
            {
                List<Node> connection = FindConnectingNodes(distanceResult.Item2.Item1, distanceResult.Item2.Item2);
                connectingNodes.AddRange(connection);
                nodeAreas[closestArea1].AddRange(nodeAreas[closestArea2]);
                nodeAreas.Remove(closestArea2);
                areaKeys.Remove(closestArea2);
            }
        }

        return connectingNodes;
    }

    private List<Node> FindConnectingNodes(Node start, Node end)
    {
        // Get path from start to end, allowed nodes includes all nodes, blocked nodes is empty, true for orthogonal neighbors
        return AStar.Instance.GetPath(start, end, Pathfinding.Instance.AllNodes, new Dictionary<Vector2Int, Node>(), true);
    }

    /// <summary>
    /// Finds the minimum distance between two lists of nodes.
    /// </summary>
    /// <param name="list1"></param>
    /// <param name="list2"></param>
    /// <returns>A Tuple with the min distance and a the two nodes that connect the lists (the two nodes are inside another tuple)</returns>
    /// <exception cref="ArgumentException"></exception>
    public (float, (Node, Node)) FindMinimumDistance(List<Node> list1, List<Node> list2)
    {
        if (list1 == null || list2 == null || list1.Count == 0 || list2.Count == 0)
        {
            throw new ArgumentException("Input lists must not be null or empty.");
        }

        float minDistance = float.MaxValue;
        Node nodeStart = list1.First();
        Node nodeEnd = list2.First();

        foreach (var node1 in list1)
        {
            foreach (var node2 in list2)
            {
                float distance = Vector2Int.Distance(node1.GridPosition, node2.GridPosition);
                if (distance < minDistance)
                {
                    minDistance = distance;
                    nodeStart = node1;
                    nodeEnd = node2;
                }
            }
        }

        return (minDistance, (nodeStart, nodeEnd));
    }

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
            // first check is with multi path node
            if (!path.Any(x => x.GridPosition == node.GridPosition))
            {
                isBlocked = true;
            }
        }

        return (isBlocked, path);
    }

    /// <summary>
    /// Filtered version single step
    /// </summary>
    /// <param name="node"></param>
    /// <returns></returns>
    public List<Node> FindOrthogonalNeighbors(Node node, List<Node> allowedNodes)
    {
        List<Node> newList = new List<Node>();

        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                if ((x == 0 || y == 0) && (x != 0 || y != 0))
                {
                    Node neighbor = Pathfinding.Instance.GetNode(new Vector2Int(node.GridPosition.x + x, node.GridPosition.y + y));
                    if (neighbor != null)
                    {
                        if (allowedNodes.Contains(neighbor) && !newList.Contains(neighbor))
                        {
                            newList.Add(neighbor);
                        }
                    }
                }
            }
        }
        return newList;
    }

    /// <summary>
    /// Finds orthogonal neighbors to neighbors currently in the list. WARNING filter is hardcoded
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
                    if ((x == 0 || y == 0) && (x != 0 || y != 0))
                    {
                        Node neighbor;
                        Pathfinding.Instance.AllNodes.TryGetValue(new Vector2Int(node.GridPosition.x + x, node.GridPosition.y + y), out neighbor);
                        if (neighbor != null)
                        {
                            if (!neighbor.Tile.IsPermanentObstacle && !neighbor.Tile.HasObstacle && !newList.Contains(neighbor))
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
    /// Filtered version
    /// </summary>
    /// <param name="node"></param>
    /// <returns></returns>
    public List<Node> FindOrthogonalNeighbors(List<Node> nodeList, List<Node> allowedNodes)
    {
        List<Node> newList = new List<Node>(nodeList);
        foreach (Node node in nodeList)
        {
            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    if ((x == 0 || y == 0) && (x != 0 || y != 0))
                    {
                        Node neighbor;
                        Pathfinding.Instance.AllNodes.TryGetValue(new Vector2Int(node.GridPosition.x + x, node.GridPosition.y + y), out neighbor);
                        if (neighbor != null)
                        {
                            if (allowedNodes.Contains(neighbor) && !newList.Contains(neighbor))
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
    /// Returns a list of node areas (a node area is a list of nodes that are connected). Connection determined by allowedNodes and being orthogonal neighbors :)
    /// </summary>
    /// <param name="allowedNodes"></param>
    /// <returns></returns>
    public Dictionary<int, List<Node>> FindNodesAreas(Dictionary<Vector2Int, Node> allowedNodes)
    {
        Dictionary<int, List<Node>> nodeAreas = new Dictionary<int, List<Node>>();
        List<Node> uncheckedNodes = new List<Node>(allowedNodes.Values);
        int counter = 0;

        while (uncheckedNodes.Count > 0 && counter < 100)
        {
            counter++;
            Node startNode = uncheckedNodes.Last();
            uncheckedNodes.Remove(startNode);

            List<Node> connected = Pathfinding.Instance.FindAllConnectedNodes(startNode, allowedNodes.Values.ToList());
            nodeAreas.Add(counter, connected);
            for (int i = 0; i < connected.Count; i++)
            {
                uncheckedNodes.Remove(connected[i]);
            }
        }
        return nodeAreas;
    }

    public bool CheckSwapMovement(Tower tower1, Tower tower2)
    {
        if (tower1 == tower2)
        {
            return false;
        }
        List<Node> tower1Moves = new List<Node>();
        List<Node> tower2Moves = new List<Node>();

        Node tower1Node = tower1.GridPosition.GetNode();
        Node tower2Node = tower2.GridPosition.GetNode();
        tower1Moves.Add(tower1Node);
        tower2Moves.Add(tower2Node);

        Node filter = new Node(true);
        filter.Tile.IsPermanentObstacle = false;
        filter.Tile.HasObstacle = false;
        List<Node> allowedNodes = Pathfinding.Instance.FilterNodes(Pathfinding.Instance.AllNodes, new List<Node> { filter }).Values.ToList();


        for (int i = 0; i < tower1.TowerScriptableObject.MovementRange; i++)
        {
            tower1Moves = FindOrthogonalNeighbors(tower1Moves);
        }

        // Get tower 2 possible move nodes
        for (int i = 0; i < tower2.TowerScriptableObject.MovementRange; i++)
        {
            tower2Moves = FindOrthogonalNeighbors(tower2Moves);
        }

        // Check that they can move to each other
        if (tower1Moves.Contains(tower2Node) && tower2Moves.Contains(tower1Node))
        {
            return true;
        }

        return false;
    }


    /// <summary>
    /// Colors tiles within movement range through orthogonal movement
    /// </summary>
    /// <param name="startNode"></param>
    /// <param name="range"></param>
    public void HighlightMovement(Node startNode, int range, bool baseHighlight = false, Color color = default, TileValue tileValue = null, bool previewMovement = true)
    {
        ICustomMovement customMovement = null;
        if (tileValue != null && tileValue.Tower != null)
        {
            ResourceSystem.Instance.CustomMovements.TryGetValue(tileValue.Tower.TowerName, out customMovement);
        }

        Node filter = ResourceSystem.Instance.TowerMoveFilter["Default"];
        if (color == default)
        {
            color = new Color(0, 0, 1, 1f); // can move color
        }

        if (customMovement != null)
        {
            MovementList = customMovement.GetMovementList(startNode, range);
        }
        else
        {
            MovementList.Add(startNode);

            List<Node> allowedNodes = Pathfinding.Instance.FilterNodes(Pathfinding.Instance.AllNodes, new List<Node> { filter }, allowTower: true).Values.ToList();

            for (int i = 0; i < range; i++)
            {
                MovementList = FindOrthogonalNeighbors(MovementList, allowedNodes);
            }
        }
        PathVisualizer.Instance.EnablePreviewPath(!baseHighlight, baseHighlight);
        TileManager.Instance.HighlightTiles(MovementList, color);
        if (previewMovement)
        {
            TowerMovementPreview.Instance?.EnablePreview(startNode.Tile, MovementList, customMovement);
        }
    }

    /// <summary>
    /// Clears highlighted movement
    /// </summary>
    public void ClearHighlightMovement()
    {
        TileManager.Instance.ColorTiles(MovementList, Color.white, 0.0f);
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