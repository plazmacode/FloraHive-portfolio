using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public class AStar : Singleton<AStar>
{
    private Node current;

    private HashSet<Node> openList;
    private HashSet<Node> closedList;

    private List<Node> path;

    private Node startNode;
    private Node goalNode;

    public bool PathBlocked { get; set; }
    public List<string> debugList = new List<string>();

    /// <summary>
    /// Initializes open and clsoed list, sets current node to startPosition.
    /// </summary>
    private void Initialize()
    {
        Pathfinding.Instance.ResetNodes();   // Reset the Parent value in the AllNodes List
        current = startNode;
        path = null;

        openList = new HashSet<Node>();
        closedList = new HashSet<Node>();
        openList.Add(current);
    }

    /// <summary>
    /// Most basic pathfinding function, avoids diagonal moves around corners
    /// </summary>
    /// <param name="start"></param>
    /// <param name="goal"></param>
    /// <param name="allowedNodes">List of nodes added as neighbors. Including nodes that do not exist causes an exeption</param>
    /// <param name="blockedNodes">List of impassable Nodes for this instance of GetPath, used for avoiding corner diagonals</param>
    /// <returns>List of Nodes in the path, in order first to last</returns>
    public List<Node> GetPath(Node start, Node goal, Dictionary<Vector2Int, Node> allowedNodes, Dictionary<Vector2Int, Node> blockedNodes, bool orthogonalOnly = false, bool isDebug = false)
    {
        startNode = start;
        goalNode = goal;

        if (current == null)
        {
            Initialize();
        }

        int i = 0;
        while (openList.Count > 0 && path == null && i < 1000)   // Repeats until all tiles have been searched, a path is found or it has tried 1000 nodes (1k nodes may be too low for very large maps)
        {
            List<Node> neighbors = FindNeighbors(current, allowedNodes, orthogonalOnly);   // Finds neighbor Nodes that actually exist
            ExamineNeighbors(neighbors, current, blockedNodes, isDebug:isDebug);   // Filters neighbor Nodes and scores those that pass the filter

            UpdateCurrentNode(ref current);   // Add current Node to the closed List and find the next current Node
            if (isDebug)
            {
                debugList.Add($"{current.GridPosition} {current.F} {current.G} {current.H} ");
            }
            path = TryGeneratePath(current, isDebug);   // Check if the new current Node is the goal Node and generate the final path List if true

            i++;
        }
        if (isDebug)
        {
            Debug.Log("current:" + current.GridPosition);
            Debug.Log("goalNode:" + goalNode.GridPosition);
            DebugSave();
        }

        current = null;

        return path;
    }

    private void DebugSave()
    {
        string filePath = "output.txt";

        // Use StreamWriter to write the list of strings to a text file
        using (StreamWriter writer = new StreamWriter(filePath))
        {
            foreach (string line in debugList)
            {
                writer.WriteLine(line); // Write each string as a new line
            }
        }
    }

    /// <summary>
    /// Variant basic pathfinding function, accepts diagonal moves across corners <br></br>
    /// Connected corners are still considered impassable
    /// </summary>
    /// <param name="start"></param>
    /// <param name="goal"></param>
    /// <param name="allNodes">List of nodes added as neighbors. Including nodes that do not exist causes an exeption</param>
    /// <param name="blockedNodes">List of impassable Nodes for this instance of GetPath, used for avoiding corner diagonals</param>
    /// <returns>List of Nodes in the path, in order first to last</returns>
    public List<Node> GetPathIgnoreCorners(Node start, Node goal, Dictionary<Vector2Int, Node> allNodes, Dictionary<Vector2Int, Node> blockedNodes)
    {
        startNode = start;
        goalNode = goal;

        if (current == null)
        {
            Initialize();
        }

        int i = 0;
        while (openList.Count > 0 && path == null && i < 1000)   // Repeats until all tiles have been searched, a path is found or it has tried 1000 nodes (1k nodes may be too low for very large maps)
        {
            List<Node> neighbors = FindNeighbors(current, allNodes);   // Finds neighbor Nodes that actually exist

            ExamineNeighbors(neighbors, current, blockedNodes);   // Filters neighbor Nodes and scores those that pass the filter

            UpdateCurrentNode(ref current);   // Add current Node to the closed List and find the next current Node

            path = TryGeneratePath(current);   // Check if the new current Node is the goal Node and generate the final path List if true

            i++;
        }

        current = null;

        return path;
    }

    /// <summary>
    /// Finds neighbors that actually exist
    /// </summary>
    /// <param name="currentNode">Node being checked for</param>
    /// <param name="allowedNodes">List of nodes added as neighbors. Including nodes that do not exist causes an exeption</param>
    /// <returns>List of neighboring Nodes</returns>
    public List<Node> FindNeighbors(Node currentNode, Dictionary<Vector2Int, Node> allowedNodes, bool orthogonal = false)
    {
        List<Node> neighbors = new List<Node>();

        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                if (!orthogonal)
                {
                    if (y != 0 || x != 0) // NORMAL
                    {
                        Node neighborNode;
                        // Checks that the neighbor position actually exists within our tile map, and isn't outside it
                        allowedNodes.TryGetValue(new Vector2Int(currentNode.GridPosition.x - x, currentNode.GridPosition.y - y), out neighborNode);

                        if (neighborNode != startNode && neighborNode != null)
                        {
                            neighbors.Add(neighborNode);
                        }
                    }
                } else
                {
                    if ((x == 0 || y == 0) && (x != 0 || y != 0)) // ORTHOGONAL
                    {
                        Node neighborNode;
                        // Checks that the neighbor position actually exists within our tile map, and isn't outside it
                        allowedNodes.TryGetValue(new Vector2Int(currentNode.GridPosition.x - x, currentNode.GridPosition.y - y), out neighborNode);

                        if (neighborNode != startNode && neighborNode != null)
                        {
                            neighbors.Add(neighborNode);
                        }
                    }
                }
            }
        }

        return neighbors;
    }

    /// <summary>
    /// Filters neighbor Nodes and scores those that pass the filter
    /// </summary>
    /// <param name="neighbors">List of neighboring Nodes</param>
    /// <param name="currentNode">Node being checked for</param>
    /// <param name="blockedNodes">List of Nodes to ignore</param>
    /// <param name="avoidCornerDiagonals"></param>
    private void ExamineNeighbors(List<Node> neighbors, Node currentNode, Dictionary<Vector2Int, Node> blockedNodes, bool avoidCornerDiagonals = true, bool isDebug = false)
    {
        for (int i = 0; i < neighbors.Count; i++)   // For every neighbor
        {
            Node neighbor = neighbors[i];

            if (!PathConnectedDiagonally(currentNode, neighbor, blockedNodes))
            {
                // Skip neighbor if not connected diagonally
                continue;
            }

            int gScore = DetermineGScore(neighbors[i].GridPosition, currentNode.GridPosition);

            if (openList.Contains(neighbor))   // If the Node is already calculated, recalculate only if the new path to it is cheaper
            {
                if (currentNode.G + gScore < neighbor.G)
                {
                    CalculateValues(currentNode, neighbor, gScore, isDebug);
                }
            }
            else if (!closedList.Contains(neighbor))   // Else, calculate and add it to the open list
            {
                CalculateValues(currentNode, neighbor, gScore, isDebug);

                openList.Add(neighbor);
            }
        }
    }

    /// <summary>
    /// Returns true if a diagonal connection is allowed
    /// </summary>
    /// <param name="currentNode">Node being checked for</param>
    /// <param name="neighborNode">Neighbor Node being checked against</param>
    /// <param name="blockedNodes">List of Nodes that can block the diagonal connection</param>
    /// <returns></returns>
    private bool PathConnectedDiagonally(Node currentNode, Node neighborNode, Dictionary<Vector2Int, Node> blockedNodes)
    {
        Vector2Int direction = neighborNode.GridPosition - currentNode.GridPosition;   // Relative position of current to neighbor

        // Try to set the two Nodes potentially blocking diagonal movement
        Node first;
        blockedNodes.TryGetValue(new Vector2Int(currentNode.GridPosition.x + direction.x, currentNode.GridPosition.y), out first);
        Node second;
        blockedNodes.TryGetValue(new Vector2Int(currentNode.GridPosition.x, currentNode.GridPosition.y + direction.y), out second);

        // Check if the First and Second nodes were found on the Blocked List
        if (first != null || second != null)
        {
            return false;
        }

        // Path IS connected diagonally if BOTH First and Second Nodes are null
        return true;
    }

    private void CalculateValues(Node parent, Node neighbor, int cost, bool isDebug = false)
    {
        neighbor.Parent = parent;
        if (isDebug)
        {
            Debug.Log("called");
        }
        neighbor.G = parent.G + cost;

        neighbor.H = (Math.Abs(neighbor.GridPosition.x - goalNode.GridPosition.x) + Math.Abs(neighbor.GridPosition.y - goalNode.GridPosition.y)) * 10;

        neighbor.F = neighbor.G + neighbor.H;
    }

    private int DetermineGScore(Vector2Int neighbor, Vector2Int current)
    {
        int gScore = 0;
        int x = current.x - neighbor.x;
        int y = current.y - neighbor.y;

        if (Math.Abs(x - y) % 2 == 1)
        {
            gScore = 10;
        }
        else
        {
            gScore = 14;
        }
        return gScore;
    }

    /// <summary>
    /// Add current Node to the closed List and find the next current Node
    /// </summary>
    /// <param name="current"></param>
    private void UpdateCurrentNode(ref Node current)
    {
        openList.Remove(current);

        closedList.Add(current);

        if (openList.Count > 0)
        {
            // Find node with lowest F score
            current = openList.OrderBy(x => x.F).First();
        }
    }

    /// <summary>
    /// Check if the new current Node is the goal Node and generate the final path List if true
    /// </summary>
    /// <param name="current"></param>
    /// <returns>Final path Node List if successful, null if failed</returns>
    private List<Node> TryGeneratePath(Node current, bool isDebug = false)
    {
        if (current.GridPosition == goalNode.GridPosition)
        {
            int cc = 0;
            foreach (Node node in Pathfinding.Instance.AllNodes.Values)
            {
                if (node.Parent == null)
                {
                    cc++;
                }
            }

            if (isDebug)
            {
                Debug.Log(cc);
            }

            List<Node> finalPath = new List<Node>();
            int loop = 0;
            while (current.GridPosition != startNode.GridPosition && loop < 1000)
            {
                loop++;
                finalPath.Add(current);

                current = current.Parent;
            }

            finalPath.Add(current);

            finalPath.Reverse();
            return finalPath;
        }
        return null;
    }
}