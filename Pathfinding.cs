using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// More specific pathfinding functions, such as waypoints between Start and Goal
/// </summary>
public class Pathfinding : Singleton<Pathfinding>
{
    private HashSet<Vector2Int> blockedNodePositions = new HashSet<Vector2Int>();
    private HashSet<Vector2Int> permanentBlockedNodePositions = new HashSet<Vector2Int>();

    public Dictionary<Vector2Int, Node> AllNodes { get; set; } = new Dictionary<Vector2Int, Node>();
    public HashSet<Vector2Int> BlockedNodePositions { get => blockedNodePositions; set => blockedNodePositions = value; }
    public HashSet<Vector2Int> PermenentBlockedNodePositions { get => permanentBlockedNodePositions; set => permanentBlockedNodePositions = value; }

    // Needs to be expanded as we figure out what terrain and obstacle types exist in the game
    // Consider if a filter List makes sense. Should it be a single node?
    /// <summary>
    /// Filters Nodes against a list of nodes that should be allowed
    /// </summary>
    /// <param name="unfilteredNodes">Dictionary of Nodes, Vector2Int keys</param>
    /// <param name="allowedNodesList">List of Nodes, just one Node is enough</param>
    /// <returns>A filtered Dictionary of Nodes, Vector2Int keys</returns>
    public Dictionary<Vector2Int, Node> FilterNodes(Dictionary<Vector2Int, Node> unfilteredNodes, List<Node> allowedNodesList, bool allowTower = false, bool ignoreObstacles = false)
    {
        Dictionary<Vector2Int, Node> filteredNodes = new Dictionary<Vector2Int, Node>();

        // Caching tileValue saves 2 ms every right click

        foreach (Node node in unfilteredNodes.Values)
        {
            TileValue nodeTile = node.Tile; // Cache the TileValue for better performance

            // Checks if ALL values match the filter before adding the Node
            for (int i = 0; i < allowedNodesList.Count; i++)
            {
                TileValue allowedTile = allowedNodesList[i].Tile; // Cache the TileValue for better performance

                bool matchObstacle = false;

                if (allowedTile.HasObstacle != nodeTile.HasObstacle || ignoreObstacles)
                {
                    matchObstacle = true;
                }

                // Compare the cached values
                if (allowedTile.IsPermanentObstacle != nodeTile.IsPermanentObstacle ||
                    allowedTile.HasTower != nodeTile.HasTower ||
                    matchObstacle)
                {
                    // if towers allowed then it can be an obstacle but still allow passage if tower is true
                    if (allowTower && nodeTile.HasTower)
                    {
                        filteredNodes.Add(node.GridPosition, node);
                        continue;
                    }
                    continue;
                }

                filteredNodes.Add(node.GridPosition, node);
            }
        }

        return filteredNodes;
    }

    public Dictionary<Vector2Int, Node> GetCenterNodes(Dictionary<Vector2Int, Node> allowedNodes, int length)
    {
        Dictionary<Vector2Int, Node> filteredNodes = new Dictionary<Vector2Int, Node>();

        // Create and add center node
        Node centerNode = new Node(Vector2Int.zero);
        List<Node> nodes = new List<Node>();
        nodes.Add(centerNode);

        // For each length we extend the range of the nodes we are searching.
        // length 1 = 3x3 ie. the 8 neigbhors sorrounding the center.
        for (int i = 0; i < length; i++)
        {
            List<Node> newNodes = new List<Node>();
            // Search neighbors of current list of nodes and add them to the list of nodes.
            // the outer for loop combined with this loop makes this list bigger each time.
            for (int j = 0; j < nodes.Count; j++)
            {
                newNodes.AddRange(AStar.Instance.FindNeighbors(nodes[j], allowedNodes));
            }
            nodes.AddRange(newNodes);
        }

        // Convert list to dictionary
        foreach (Node node in nodes)
        {
            filteredNodes.TryAdd(node.GridPosition, node);
        }
        return filteredNodes;
    }

    /// <summary>
    /// Inverts the filtered nodes list to find blocked nodes
    /// </summary>
    public Dictionary<Vector2Int, Node> GetBlockedNodes(Dictionary<Vector2Int, Node> filteredNodes)
    {
        Dictionary<Vector2Int, Node> blockedNodes = new Dictionary<Vector2Int, Node>();

        // CHECK NODES
        foreach (Node node in AllNodes.Values)
        {
            // Find nodes that are not in the filtered nodes list
            if (!filteredNodes.ContainsKey(node.GridPosition))
            {
                // Add THIS node to blocked list
                blockedNodes.Add(node.GridPosition, node);
            }
        }

        return blockedNodes;
    }

    /// <summary>
    /// Inverts the filtered nodes list to find blocked nodes using a List of Nodes
    /// </summary>
    public Dictionary<Vector2Int, Node> GetBlockedNodes(List<Node> filteredNodes)
    {
        Dictionary<Vector2Int, Node> blockedNodes = new Dictionary<Vector2Int, Node>();

        // CHECK NODES
        foreach (Node node in AllNodes.Values)
        {
            // Find nodes that are not in the filtered nodes list
            if (!filteredNodes.Any(x => x.GridPosition == node.GridPosition))
            {
                // Add THIS node to blocked list
                blockedNodes.Add(node.GridPosition, node);
            }
        }

        return blockedNodes;
    }

    /// <summary>
    /// Gets path between a list of continuous path nodes
    /// </summary>
    /// <param name="pathNodes">List of Nodes, minimum of 2 <br></br> First Node is Start, Last Node is Goal</param>
    /// <param name="allowedNodes">Dictionary of Nodes that should be used in the pathfinding</param>
    /// <param name="blockedNodes">Dictionary of Nodes that should block movement</param>
    /// <returns>Returns a path as an orderd List of Nodes</returns>
    public List<Node> GetMultiNodePath(List<Node> pathNodes, Dictionary<Vector2Int, Node> allowedNodes, Dictionary<Vector2Int, Node> blockedNodes)
    {
        List<Node> nodePath = new List<Node>();

        if (pathNodes == null)
        {
            // Happens if path is blocked, usually right in front of the entry.
            return null;
        }

        // Runs a basic GetPath call per Node set in path Nodes List
        for (int i = 0; i < pathNodes.Count - 1; i++)
        {
            // Get path to next Node
            List<Node> pathToNode = AStar.Instance.GetPath(pathNodes[i], pathNodes[i + 1], allowedNodes, blockedNodes);
            // Null check to prevent throwing errors.
            if (pathToNode == null)
            {
                // The path is null.
                // Meaning it is stuck.

                List<Node> pathList1 = new List<Node>();

                // Make and return the failed path.
                for (int j = 0; j < nodePath.Count; j++)
                {
                    pathList1.Add(nodePath[j]);
                }
                // Path blocked
                return pathList1;
            }

            // Add the current path to the total path
            nodePath.AddRange(pathToNode);
        }

        return nodePath;
    }

    /// <summary>
    /// Finds all nodes connected to a starting node using orthogonal neighbors
    /// </summary>
    public List<Node> FindAllConnectedNodes(Node startNode, List<Node> allowedNodes)
    {
        List<Node> closedList = new List<Node>();
        List<Node> openList = new List<Node>();

        openList.Add(startNode);

        while (openList.Count > 0)
        {
            Node currentNode = openList[0];
            openList.RemoveAt(0);

            if (!closedList.Contains(currentNode))
            {
                closedList.Add(currentNode);

                List<Node> orthogonalNeighbors = PathManager.Instance.FindOrthogonalNeighbors(currentNode, allowedNodes);

                foreach (Node neighborNode in orthogonalNeighbors)
                {
                    openList.Add(neighborNode);
                }
            }
        }

        return closedList;
    }

    /// <summary>
    /// Returns a list of nodes that are connected and has the given size
    /// </summary>
    /// <param name="size"></param>
    /// <param name="allowedNodes"></param>
    /// <returns></returns>
    public List<Node> FindNodeAreaWithSize(int size, List<Node> allowedNodes)
    {
        List<Node> allowedNodesCopy = new List<Node>(allowedNodes);
        List<Node> resultNodeArea = new List<Node>();

        while (allowedNodesCopy.Count > 0)
        {
            resultNodeArea = FindAllConnectedNodes(allowedNodesCopy.First(), allowedNodes);

            if (resultNodeArea.Count > size)
            {
                // remove nodes in area that was below the size
                for (int i = 0; i < resultNodeArea.Count; i++)
                {
                    allowedNodesCopy.Remove(resultNodeArea[i]);
                }
            }
            else
            {
                return resultNodeArea;
            }
        }

        return resultNodeArea;
    }

    /// <summary>
    /// Sorts list of connecting nodes to make shortest path <br></br>
    /// Only optimizes the order of Nodes between the first and last. Has no effect on path Node Lists with less than 4 Nodes
    /// </summary>
    /// <param name="pathNodes"></param>
    /// <returns></returns>
    public List<Node> GetShortestMultiNodePath(List<Node> pathNodes, Dictionary<Vector2Int, Node> nodes, Dictionary<Vector2Int, Node> blockedNodes)
    {
        List<Node> pathNodesCopy = new List<Node>(pathNodes);
        // List of new order of waypoints.
        // Sorted so waypoints are visited in an order of closest to the start/previous waypoint.
        List<Node> shortestWaypointOrder = new List<Node>();

        // Add start node.
        shortestWaypointOrder.Add(pathNodes[0]);

        // While higher than 2 because we dont remove the start and goal Nodes.
        while (pathNodesCopy.Count > 2)
        {
            // Save path between two elements, so this paths length can be compared later.
            // Could be saved to an int to save memory?
            List<Node> shortestPathToWaypoint = AStar.Instance.GetPath(shortestWaypointOrder[shortestWaypointOrder.Count - 1], pathNodesCopy[1], nodes, blockedNodes);


            if (shortestPathToWaypoint == null)
            {
                // Return the current failed path.
                return GetMultiNodePath(shortestWaypointOrder, nodes, blockedNodes);
            }

            // Save the position of the waypoint used in the above path.
            Node nextWaypoint = pathNodesCopy[1];

            for (int i = 1; i < pathNodesCopy.Count - 1; i++)
            {
                // Make new path between waypoints
                List<Node> wayPointPath = AStar.Instance.GetPath(shortestWaypointOrder[shortestWaypointOrder.Count - 1], pathNodesCopy[i], nodes, blockedNodes);

                // Extra null check to prevent throwing an error if GetPath() returns null.
                if (wayPointPath == null)
                {
                    // Return the current failed path.
                    return GetMultiNodePath(shortestWaypointOrder, nodes, blockedNodes);
                }

                // If new paths length is shorter than previous shortest.
                if (wayPointPath.Count < shortestPathToWaypoint.Count)
                {
                    // Update path and position of shortest path.
                    shortestPathToWaypoint = wayPointPath;
                    nextWaypoint = pathNodesCopy[i];
                }
            }
            // Add it to the order so the while loop can continue from here.
            shortestWaypointOrder.Add(nextWaypoint);
            // Remove the waypoint which was closed so we cannot visit it again.
            pathNodesCopy.Remove(nextWaypoint);
        }
        shortestWaypointOrder.Add(pathNodes[pathNodes.Count - 1]);

        // This line should be moved outside the AStar script.
        // Or this entire function should belong in a separate class for different pathfinding.
        return GetMultiNodePath(shortestWaypointOrder, nodes, blockedNodes);
    }

    /// <summary>
    /// OBSOLETE: CURRENTLY SETS ALL NODES, INCLUDING START AND GOAL <br></br>
    /// Generates random List of Nodes with minimum distance to any other Node
    /// </summary>
    /// <param name="start"></param>
    /// <param name="nodeCount"></param>
    /// <param name="minNodeSeparationDistance"></param>
    /// <returns></returns>
    public List<Node> GetMinMultiNodePath(Node start, int nodeCount, int minNodeSeparationDistance, Dictionary<Vector2Int, Node> nodes, Dictionary<Vector2Int, Node> blockedNodes)
    {
        List<Node> nodePath = new List<Node>();
        nodePath.Add(start);

        // While the returned list count is lower than the required waypoint count.
        while (nodePath.Count - 1 < nodeCount)
        {
            // Get random position with a node.
            Node randomPosition = GetRandomNode();

            bool accepted = true;
            // Check random position with current Nodes.
            for (int i = 0; i < nodePath.Count; i++)
            {
                // Make a path between Node and a random position
                List<Node> currentPath = AStar.Instance.GetPath(nodePath[i], randomPosition, nodes, blockedNodes);
                if (currentPath.Count < minNodeSeparationDistance)
                {
                    // Do not add Node if path length is lower than minimum distant
                    accepted = false;
                    // Idea:
                    // Save a variable of how many times the function failed randomly finding a viable Node.
                    // Might be useful for debugging.
                }
            }

            if (accepted)
            {
                // Add random position to Node path List.
                // Once enough have been added the while loop will be finished.
                nodePath.Add(randomPosition);
            }

        }

        return nodePath;
    }

    /// <summary>
    /// Returns any random node on the allowed Nodes List <br></br>
    /// WARNING: Allowed Nodes should EXCLUDE Start, Goal and Waypoint Nodes unless these are the ones being set <br></br>
    /// WARNING: usage with GetPath() can be null if start and goal is the same
    /// </summary>
    /// <param name="allowedNodes"></param>
    /// <param name="ignorePermanentBlocker"></param>
    /// <returns></returns>
    public Node GetRandomNode(Dictionary<Vector2Int, Node> allowedNodes = null)
    {
        // TO DO: Remove the use of IsPermanentObstacle and HasObstacle, remove these entires in allowed Nodes input instead

        // UnityEngine.Random uses same seed as terrain. See InitState()
        // Terrain currently has a set seed in the editor
        // Random waypoints are always the same with this implementation

        // Uses AllNodes if no allowed Nodes List is provided

        if (allowedNodes == null)
        {
            allowedNodes = AllNodes;
        }
        List<Node> notPermanentBlockedNodes = new List<Node>();

        foreach (Node node in allowedNodes.Values)
        {
            // TODO: add optional parameter for this comparison to the method.
            if (!node.Tile.IsPermanentObstacle || !node.Tile.HasObstacle)
            {
                notPermanentBlockedNodes.Add(node);
            }
        }

        Node randomNode = notPermanentBlockedNodes.ElementAt(Random.Range(0, notPermanentBlockedNodes.Count));
        return randomNode;
    }

    /// <summary>
    /// Get a random accessible node
    /// </summary>
    /// <param name="checkNode">Node access is being checked against</param>
    /// <param name="allowedNodes"></param>
    /// <param name="blockedNodes"></param>
    /// <param name="minDistance"></param>
    /// <param name="maxDistance"></param>
    /// <returns>The random Node that is accessible, Null on failure</returns>
    public Node GetRandomAccessibleNode(Node checkNode, Dictionary<Vector2Int, Node> allowedNodes, Dictionary<Vector2Int, Node> blockedNodes, int minDistance = 0, int maxDistance = int.MaxValue, List<Node> excludedNodes = null)
    {
        bool blocked = true;
        Node randomNode;
        int loop = 0;

        Dictionary<Vector2Int, Node> allowedNodesCopy = new Dictionary<Vector2Int, Node>(allowedNodes);

        if (excludedNodes != null)
        {
            // Remove excluded nodes. Used for preventing supplyStation spawn on spawner/base.
            for (int i = 0; i < excludedNodes.Count; i++)
            {
                allowedNodesCopy.Remove(excludedNodes[i].GridPosition);
            }
        }

        // Runs through every entry on allowed nodes copy, until empty or a path has been confirmed
        while (blocked && loop < 1000)
        {
            loop++;
            randomNode = GetRandomNode(allowedNodesCopy);

            List<Node> checkPath = AStar.Instance.GetPath(randomNode, checkNode, allowedNodes, blockedNodes);

            if (checkPath != null && checkPath.Count > minDistance && checkPath.Count < maxDistance)
            {
                return randomNode;
            }
            allowedNodesCopy.Remove(randomNode.GridPosition);
            if (allowedNodesCopy.Count == 0)
            {
                blocked = false;
            }
        }
        
        //Debug.Log("Cannot get unblocked position"); //Uncomment this for debugging.
        
        return null;
    }

    /// <summary>
    /// Get a random node accessible from multiple nodes. Returns highest distance node if failed to get node within distance.
    /// </summary>
    /// <param name="checkNodes">Nodes access is being checked against</param>
    /// <param name="allowedNodes"></param>
    /// <param name="blockedNodes"></param>
    /// <param name="minDistance"></param>
    /// <param name="maxDistance"></param>
    /// <returns>The random Node that is accessible, Null on failure</returns>
    public Node GetRandomMultiAccessibleNode(List<Node> checkNodes, Dictionary<Vector2Int, Node> allowedNodes, Dictionary<Vector2Int, Node> blockedNodes, int minDistance = 0, int maxDistance = int.MaxValue, List<Node> excludedNodes = null)
    {
        bool blocked = true;
        Node randomNode;
        int loop = 0;

        Dictionary<Vector2Int, Node> allowedNodesCopy = new Dictionary<Vector2Int, Node>(allowedNodes);
        Dictionary<Node, int> accessibleButWrongDistancePaths = new Dictionary<Node, int>();

        if (excludedNodes != null)
        {
            for (int i = 0; i < excludedNodes.Count; i++)
            {
                allowedNodesCopy.Remove(excludedNodes[i].GridPosition);
            }
        }


        // Runs through every entry on allowed nodes copy, until empty or a path has been confirmed
        while (blocked && loop < 1000 && allowedNodesCopy.Count > 0)
        {
            loop++;

            randomNode = GetRandomNode(allowedNodesCopy);

            // Discards if the random node is in the checkNodes list.
            if (checkNodes.Contains(randomNode))
            {
                allowedNodesCopy.Remove(randomNode.GridPosition);
                continue;
            }

            // Check if every node in checkNodes is accessible and has correct distance.
            bool checkNodeFailed = false;
            int nodeCheckPathSum = 0;
            for (int i = 0; i < checkNodes.Count; i++)
            {
                List<Node> checkPath = AStar.Instance.GetPath(randomNode, checkNodes[i], allowedNodes, blockedNodes);

                // check if node failed being accessible or wrong distance
                if (checkPath == null || checkPath.Count < minDistance || checkPath.Count > maxDistance)
                {
                    checkNodeFailed = true;

                    // Adds non-null path to list of returnable paths
                    if (checkPath != null)
                    {
                        nodeCheckPathSum += checkPath.Count;
                        accessibleButWrongDistancePaths[randomNode] = nodeCheckPathSum;
                    }
                }
            }

            if (!checkNodeFailed)
            {
                // RETURNS CORRECT NODE
                return randomNode;
            }

            allowedNodesCopy.Remove(randomNode.GridPosition);

            if (allowedNodesCopy.Count == 0)
            {
                blocked = true;
            }
        }

        //Debug.Log("Cannot get unblocked position"); //Uncomment this for debugging.

        if (accessibleButWrongDistancePaths.Count == 0)
        {
            // Every path failed
            return null;
        }

        // Returns the longest of the failed paths
        Node highestPathSumNode = accessibleButWrongDistancePaths.OrderByDescending(kv => kv.Value).First().Key;
        return highestPathSumNode;
    }

    /// <summary>
    /// Get the Node at the supplied Vector2Int positon
    /// </summary>
    /// <param name="position"></param>
    /// <returns></returns>
    public Node GetNode(Vector2Int position)
    {
        if (AllNodes.ContainsKey(position))
        {
            return AllNodes[position];
        }
        return null;
    }

    /// <summary>
    /// Removes immediately consecutive duplicate Nodes in paths <br></br>
    /// Happens when joining paths, as previous goal and new start share a Node
    /// </summary>
    /// <param name="badPath"></param>
    /// <returns></returns>
    public List<Node> RemoveRevisits(List<Node> badPath)
    {
        // TO DO: Rewrite to be more readable now that it uses Lists instead of Stacks

        List<Node> fixedPath = new List<Node>();

        while (badPath.Count > 0)
        {
            // Checks for duplicates by comparing the last entry of both paths
            // Fixed path always contains the previous entry on bad path, so any duplicates will make the two to have the same Last entry
            if (fixedPath.Count == 0 || fixedPath.Last() != badPath.Last())
            {
                fixedPath.Add(badPath.Last());
                badPath.RemoveAt(badPath.Count - 1);
            }
            else
            {
                // Remove node that gets immediately revisted.
                badPath.RemoveAt(badPath.Count - 1);
            }
        }
        return fixedPath;
    }

    /// <summary>
    /// Reset the Parent value in the AllNodes List
    /// </summary>
    public void ResetNodes()
    {
        foreach (Node node in AllNodes.Values)
        {
            node.Parent = null;
            //node.F = 0;
            //node.G = 0;
            //node.H = 0;
        }
    }
}



//// Watch this fucking shit:

//// This gives us a reversed copy
//Stack<Node> pathStackCopy = new Stack<Node>(pathStack);
//Debug.Log(pathStack.Peek().GridPosition);
//Debug.Log(pathStackCopy.Peek().GridPosition);

//// This shit doesn't work, and still gives us a reversed copy
//Stack<Node> pathStackCopy = new Stack<Node>(pathStack);
//pathStackCopy.Reverse();
//Debug.Log(pathStack.Peek().GridPosition);
//Debug.Log(pathStackCopy.Peek().GridPosition);

//// BUT THIS SHIT WORKS, GIVING US A COPY WITH THE SAME FUCKING ORDER
//Stack<Node> pathStackCopy = new Stack<Node>(pathStack.Reverse());
//Debug.Log(pathStack.Peek().GridPosition);
//Debug.Log(pathStackCopy.Peek().GridPosition);