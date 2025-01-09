using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Takes a List of Nodes and renders an animated path along it. <br></br>
/// Shows preview paths
/// </summary>
public class PathVisualizer : Singleton<PathVisualizer>, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Transform movingPointsTransform;
    [SerializeField] private Transform lineRenderersTransform;
    [SerializeField] private Transform previewVisualizersTransform;
    [SerializeField] private GameObject lineRendererPrefab;

    [SerializeField] private float pathSpeed = 1.0f;

    [SerializeField] private MovingObject movingObject;

    [SerializeField] private List<Color> pathColors = new List<Color>();

    [SerializeField] private TileMarker tileMarkerPrefab;

    private List<List<Vector2>> points = new List<List<Vector2>>();

    private List<Vector2> previewPoints = new List<Vector2>();

    private List<List<MovingObject>> activePathMovingObjects = new List<List<MovingObject>>();
    private List<MovingObject> previewPathMovingObjects = new List<MovingObject>();
    
    public TileValue OldHoveredTile { get; set; }

    private List<LineRenderer> lineRenderers = new List<LineRenderer>();

    private bool sellPreivew = false;
    private bool previewEnabled = false;
    private bool towerMovementPreview = false;
    private bool baseMovementPreview = false;
    private Color originalPathColor = new Color(0.1f, 0.1f, 0.1f, 0.6f);


    private List<float> interpolateAmount = new List<float>();
    private float previewInterpolateAmount;

    public bool PreviewEnabled { get => previewEnabled; set => previewEnabled = value; }
    
    /// <summary>
    /// Clears list of visualizers and destroys their GameObjects
    /// </summary>
    public void ClearAllVisualizers()
    {
        interpolateAmount.Clear();
        movingPointsTransform.DestroyChildren();
        lineRenderersTransform.DestroyChildren();

        points.Clear();
        activePathMovingObjects.Clear();
        lineRenderers.Clear();
    }
    
    private void FixedUpdate()
    {
        UpdateVisualizers();
        CheckUpdatePreviewPath();
    }

    /// <summary>
    /// Creates a preview path by altering its own filtered list of allowed nodes by using the hovered tile.
    /// </summary>
    public void UpdatePreviewPath()
    {
        bool previewIsBlocked;
        List<Node> previewPath;

        Dictionary<Vector2Int, Node> EnemyFilteredNodes = Pathfinding.Instance.FilterNodes(Pathfinding.Instance.AllNodes, WaveManager.Instance.AllowedNodesFilterEnemy);
        List<Node> targetPath = new List<Node>(WaveManager.Instance.EnemyPathTargetNodes);

        // Add hovered tile to blocked nodes
        if (MouseManager.Instance.HoveredTile != null)
        {
            if (baseMovementPreview && PathManager.Instance.MovementList.Contains(MouseManager.Instance.HoveredTile?.TileNode))
            {
                // Move base preview
                targetPath[targetPath.Count-1] = MouseManager.Instance.HoveredTile.GridPosition.GetNode();
            } 
            else if (!baseMovementPreview)
            {
                if (!towerMovementPreview)
                {
                    // block preview node on tower placement
                    EnemyFilteredNodes.Remove(MouseManager.Instance.HoveredTile.GridPosition);
                }
                else if (PathManager.Instance.MovementList.Contains(MouseManager.Instance.HoveredTile?.TileNode))
                {
                    // unblock original position.
                    EnemyFilteredNodes.TryAdd(MouseManager.Instance.SelectedTile.GridPosition, MouseManager.Instance.SelectedTile.TileNode);
                    // block preview node if inside movement range
                    EnemyFilteredNodes.Remove(MouseManager.Instance.HoveredTile.GridPosition);
                }
            }
        }

        if (GameManager.Instance.State != GameState.Win && GameManager.Instance.State != GameState.Lose)
        {
            (previewIsBlocked, previewPath) = PathManager.Instance.CheckPath(WaveManager.Instance.AllowedNodesFilterEnemy, targetPath, EnemyFilteredNodes);
            if (!previewIsBlocked)
            {
                UIManager.Instance.CentralInfoUI.SetActive(false);
                //AddVisualizer(previewPath, WaveManager.Instance.PathNodes, true); // this breaks the game 
                AddLine(previewPath, true);
            }
            else
            {
                UIManager.Instance.CentralInfoUI.SetActive(true);
                UIManager.Instance.CentralInfoText.text = this.Localize("Battle.PATHBLOCKED");
            }
        }
    }

    /// <summary>
    /// Call on new hovered tile event thing when tower/base is picked/moved. TODO: replace ShowPreviewPath with this?
    /// </summary>
    private void CheckUpdatePreviewPath()
    {
        if (PreviewEnabled &&
            GameManager.Instance.State != GameState.Lose &&
            !sellPreivew &&
            MouseManager.Instance.HoveredTile != OldHoveredTile)
        {
            OldHoveredTile = MouseManager.Instance.HoveredTile;
            UpdatePreviewPath();
        }
    }

    private void UpdateVisualizers()
    {
        float scaledPathSpeed = Mathf.Clamp(pathSpeed * Time.timeScale, 0, 2.8f * pathSpeed); // clamp 4x speed to only make arrows 2.8x faster
        // Update moving arrows
        for (int j = 0; j < points.Count; j++)
        {

            interpolateAmount[j] = (interpolateAmount[j] + scaledPathSpeed * Time.unscaledDeltaTime) % 1f;

            for (int i = 0; i < points[j].Count - 1; i++)
            {
                activePathMovingObjects[j][i].transform.position = Vector2.Lerp(points[j][i], points[j][i + 1], interpolateAmount[j]);
            }
        }

        // UNUSED: Update preview path moving arrows
        for (int i = 0; i < previewPoints.Count; i++)
        {
            previewInterpolateAmount = (previewInterpolateAmount + Time.deltaTime * pathSpeed) % 1f;
            previewPathMovingObjects[i].transform.position = Vector2.Lerp(previewPoints[i], previewPoints[i + 1], previewInterpolateAmount);
        }
    }

    public void CreateTileMarker(Vector2Int gridPosition, Color color, int maxAliveTime)
    {
        TileMarker tileMarker = Instantiate(tileMarkerPrefab, transform);
        tileMarker.MaxAliveTime = maxAliveTime;
        tileMarker.MarkerColor = color;
        tileMarker.transform.position = TileManager.Instance.GetTileWorldCenter(gridPosition);
        tileMarker.Init();
    }

    /// <summary>
    /// Overload for changing WARN texts
    /// IS ORIGINAL STILL NEEDED?
    /// </summary>
    /// <param name="gridPosition"></param>
    /// <param name="color"></param>
    /// <param name="maxAliveTime"></param>
    /// <param name="a"></param>
    public TileMarker CreateTileMarker(Vector2Int gridPosition, Color color, int maxAliveTime, string topText = "WARN", string bottomText = "WARN")
    {
        TileMarker tileMarker = Instantiate(tileMarkerPrefab, transform);
        tileMarker.MaxAliveTime = maxAliveTime;
        tileMarker.MarkerColor = color;
        tileMarker.MarkerTopText = topText;
        tileMarker.MarkerBottomText = bottomText;
        tileMarker.transform.position = TileManager.Instance.GetTileWorldCenter(gridPosition);
        tileMarker.Init();
        return tileMarker;
    }

    /// <summary>
    /// Colors the active paths grey, and creates a preview path based on hovered tile. <br></br>
    /// Recolor of active path happens as long as you cannot deselect?
    /// </summary>
    /// <param name="towerMovement">bool for disabling preview when mouse outside movement range</param>
    /// <param name="baseMovement">bool for using base movement preview</param>
    public void EnablePreviewPath(bool towerMovement = false, bool baseMovement = false)
    {
        towerMovementPreview = towerMovement;
        baseMovementPreview = baseMovement;

        for (int i = 0; i < lineRenderers.Count; i++)
        {
            lineRenderers[i].startColor = originalPathColor;
            lineRenderers[i].endColor = originalPathColor;
        }
        for (int i = 0; i < activePathMovingObjects.Count; i++)
        {
            for (int j = 0; j < activePathMovingObjects[i].Count; j++)
            {
                activePathMovingObjects[i][j].SetColor(originalPathColor);
            }
        }
        PreviewEnabled = true;
        UpdatePreviewPath();
    }

    /// <summary>
    /// Also destroy preview path
    /// </summary>
    public void DisablePreviewPath(bool recalculatePath = true)
    {
        if (previewEnabled)
        {
            PreviewEnabled = false;
            previewVisualizersTransform.DestroyChildren();
            ClearAllVisualizers();
            AddArrowVisualizer(WaveManager.Instance.EnemyPath, WaveManager.Instance.EnemyPathTargetNodes);
            AddLine(WaveManager.Instance.EnemyPath);
            if (recalculatePath)
            {
                // if statement used to prevent calling recalc if already performed at an earlier step
                WaveManager.Instance.RecalculateEnemyPath(); // Updates path blocked ui
            }
        }
    }

    /// <summary>
    /// Requires AddVisualizer to be called first to populate points list.
    /// </summary>
    /// <param name="points"></param>
    public void AddLine(List<Node> path, bool isPreview = false)
    {
        List<Node> nodes = new List<Node>(path);
        nodes = Pathfinding.Instance.RemoveRevisits(nodes);
        LineRenderer lineRenderer;

        if (isPreview)
        {
            // PREVIEW USE:
            if (previewVisualizersTransform.childCount == 0)
            {
                // create new preview
                lineRenderer = Instantiate(lineRendererPrefab, previewVisualizersTransform).GetComponent<LineRenderer>();
            } else
            {
                // overwrite existing preview
                lineRenderer = previewVisualizersTransform.GetChild(0).GetComponent<LineRenderer>();
            }

        } else
        {
            // MAIN USE:
            lineRenderer = Instantiate(lineRendererPrefab, lineRenderersTransform).GetComponent<LineRenderer>();
        }

        // Set LineRenderer's positions
        lineRenderer.positionCount = 0; // clear lineRenderer;
        lineRenderer.positionCount = nodes.Count;
        lineRenderer.useWorldSpace = false;

        for (int i = 0; i < nodes.Count; i ++)
        {
            lineRenderer.SetPosition(i, new Vector3(nodes[i].Tile.WorldPosition.x, nodes[i].Tile.WorldPosition.y, 0));
        }
        if (!isPreview)
        {
            lineRenderers.Add(lineRenderer);
        }
    }

    /// <summary>
    /// Creates the arrows, colors them and stuff
    /// </summary>
    /// <param name="path"></param>
    /// <param name="pathNodes"></param>
    /// <param name="isPreview"></param>
    public void AddArrowVisualizer(List<Node> path, List<Node> pathNodes, bool isPreview = false)
    {
        // TODO: make sure this doesn't run twice unnessesarrilllly

        interpolateAmount.Add(0);
        List<Node> nodes = new List<Node>(path);
        nodes = Pathfinding.Instance.RemoveRevisits(nodes);
        nodes.Reverse();

        List<Vector2> newPoints = new List<Vector2>();
        List<MovingObject> newMovingObjects = new List<MovingObject>();
        int nodeCount = nodes.Count;
        for (int i = 0; i < nodeCount; i++)
        {
            // Points are all the position that make up the path
            // Make a point with every position.
            newPoints.Add((Vector2)nodes[i].Tile.WorldPosition);

            // Adds moving objects
            // Does not add a moving object for the last point because there is no more path to visualize after the last point/node
            if (i < nodeCount -1)
            {
                MovingObject newMovingObject;
                if (isPreview)
                {
                    newMovingObject = Instantiate(movingObject, previewVisualizersTransform);

                } else
                {
                    newMovingObject = Instantiate(movingObject, movingPointsTransform);
                }
                newMovingObject.GetComponent<SpriteRenderer>().sortingOrder = 3;
                newMovingObject.transform.rotation = GetRotation(nodes[i].GridPosition, nodes[i + 1].GridPosition);
                newMovingObjects.Add(newMovingObject);
            }
        }

        newMovingObjects = ColorPoints(newMovingObjects, path, pathNodes);
        if (!isPreview)
        {
            points.Add(newPoints);
            activePathMovingObjects.Add(newMovingObjects);
        } else
        {
            previewPoints = newPoints;
            previewPathMovingObjects = newMovingObjects;
        }
    }

    private Quaternion GetRotation(Vector2Int point1, Vector2Int point2)
    {
        // Calculate the direction vector from point1 to point2
        Vector2 direction = (point2 - point1);

        // Use LookRotation to calculate the rotation
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        return Quaternion.Euler(new Vector3(0f, 0f, angle));
    }

    private List<MovingObject> ColorPoints(List<MovingObject> movingObjects, List<Node> path, List<Node> pathNodes)
    {
        List<Node> nodes = new List<Node>(path);
        nodes = Pathfinding.Instance.RemoveRevisits(nodes);
        nodes.Reverse();
        List<Vector2Int> visitedPositions = new List<Vector2Int>();
        int currentColor = 0;
        for (int i = 0; i < movingObjects.Count; i++)
        {
            // increment movingObjects color for each path Node
            if (nodes[i].GridPosition == pathNodes[1].GridPosition && // Check if current path node is on a path Node
                !visitedPositions.Contains(nodes[i].GridPosition)) // Check that current path node is not an already visited position.
            {
                visitedPositions.Add(nodes[i].GridPosition);
                currentColor++;
            }

            movingObjects[i].SetColor(pathColors[currentColor]);
        }
        return movingObjects;
    }

    /// <summary>
    /// Called on hover sell
    /// </summary>
    public void EnablePreviewSell()
    {

        sellPreivew = true;

        // Recolor old path
        for (int i = 0; i < lineRenderers.Count; i++)
        {
            lineRenderers[i].startColor = originalPathColor;
            lineRenderers[i].endColor = originalPathColor;
        }
        for (int i = 0; i < activePathMovingObjects.Count; i++)
        {
            for (int j = 0; j < activePathMovingObjects[i].Count; j++)
            {
                activePathMovingObjects[i][j].SetColor(originalPathColor);
            }
        }

        // show sell preview path
        bool previewIsBlocked;
        List<Node> previewPath;

        Dictionary<Vector2Int, Node> EnemyFilteredNodes = Pathfinding.Instance.FilterNodes(Pathfinding.Instance.AllNodes, WaveManager.Instance.AllowedNodesFilterEnemy);
        List<Node> targetPath = new List<Node>(WaveManager.Instance.EnemyPathTargetNodes);
            
        EnemyFilteredNodes.TryAdd(MouseManager.Instance.SelectedTile.GridPosition, MouseManager.Instance.SelectedTile.TileNode);

        if (GameManager.Instance.State != GameState.Win && GameManager.Instance.State != GameState.Lose)
        {
            (previewIsBlocked, previewPath) = PathManager.Instance.CheckPath(WaveManager.Instance.AllowedNodesFilterEnemy, targetPath, EnemyFilteredNodes);

            if (!previewIsBlocked)
            {
                if (UIManager.Instance.CentralInfoText.text == this.Localize("Battle.PATHBLOCKED"))
                {
                    UIManager.Instance.CentralInfoUI.SetActive(false);
                }
                //AddArrowVisualizer(previewPath, previewPath, true); // this still breaks the game 
                AddLine(previewPath, true);
            }
            else
            {
                UIManager.Instance.CentralInfoUI.SetActive(true);
                UIManager.Instance.CentralInfoText.text = this.Localize("Battle.PATHBLOCKED");
            }
        }
    }

    public void DisableSellPreivew()
    {
        sellPreivew = false;
        WaveManager.Instance.RecalculateEnemyPath();
        previewVisualizersTransform.DestroyChildren();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {

    }

    public void OnPointerExit(PointerEventData eventData)
    {

    }
}
