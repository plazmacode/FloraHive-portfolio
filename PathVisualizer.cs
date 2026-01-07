using System.Collections;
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
    
    [SerializeField] private int arrowCount = 3;
    
    [SerializeField] private Color arrowColor;

    private List<Vector2> pathPoints = new List<Vector2>();

    private List<Vector2> previewPoints = new List<Vector2>();

    private List<List<MovingObject>> activePathMovingObjects = new List<List<MovingObject>>();
    private List<MovingObject> previewPathMovingObjects = new List<MovingObject>();
    private Coroutine arrowCoroutine;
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
        if (arrowCoroutine != null)
        {
            StopCoroutine(arrowCoroutine);
        }
        pathPoints.Clear();
        activePathMovingObjects.Clear();
        lineRenderers.Clear();
    }
    
    private void FixedUpdate()
    {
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
                if (UIManager.Instance.CentralInfoText.text == this.Localize("Battle.PATHBLOCKED"))
                {
                    UIManager.Instance.CentralInfoUI.SetActive(false);
                }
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

    /// <summary>
    /// Coroutine that spawns three arrows, animates them along the entire path,
    /// </summary>
    private IEnumerator CycleArrowAnimation()
    {
        // Spawn arrow objects.
        List<MovingObject> arrows = new List<MovingObject>();
        for (int i = 0; i < arrowCount; i++)
        {
            MovingObject arrow = Instantiate(movingObject, movingPointsTransform);
            arrow.transform.position = new Vector3(-300, -300);
            arrow.GetComponent<SpriteRenderer>().sortingOrder = 3;
            arrows.Add(arrow);
            arrow.SetColor(arrowColor);
        }

        // Calculate the total distance along the path.
        float totalDistance = 0f;
        for (int i = 0; i < pathPoints.Count - 1; i++)
        {
            totalDistance += Vector2.Distance(pathPoints[i], pathPoints[i + 1]);
        }

        // Determine how long it takes an arrow to traverse the path.
        float totalDuration = totalDistance / pathSpeed;
        // Space the arrows evenly in time.
        float delayBetweenArrows = totalDuration / arrowCount;

        // Animate until the last arrow finishes its journey.
        float timer = 0f;
        // We run until the last arrow (which starts delayed) has completed.
        while (timer < totalDuration + delayBetweenArrows * (arrowCount - 1))
        {
            timer += Time.unscaledDeltaTime;
            for (int i = 0; i < arrowCount; i++)
            {
                if (arrows[i] == null)
                {
                    continue;
                }
                // Each arrow’s effective timer is offset by its delay.
                float arrowTimer = timer - i * delayBetweenArrows;
                if (arrowTimer < 0)
                    continue; // This arrow hasn’t started moving yet.

                // Compute normalized progress (0 at start, 1 at end).
                float progress = Mathf.Clamp01(arrowTimer / totalDuration);

                // Get the arrow’s position along the path.
                Vector2 pos = GetPositionAlongPath(progress);
                arrows[i].transform.position = pos;

                // Optionally update the arrow’s rotation so it faces forward along the path.
                if (progress < 1f)
                {
                    float nextProgress = Mathf.Clamp01(progress + 0.01f);
                    Vector2 nextPos = GetPositionAlongPath(nextProgress);
                    Vector2 direction = nextPos - pos;
                    if (direction != Vector2.zero)
                    {
                        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                        arrows[i].transform.rotation = Quaternion.Euler(0, 0, angle);
                    }
                }
            }
            yield return null;
        }

        // After the arrows complete, remove them.
        for (int i = 0; i < arrowCount; i++)
        {
            if (arrows[i] == null)
            {
                continue;
            }
            Destroy(arrows[i].gameObject);
        }

        yield return new WaitForSeconds(2f);

        // Restart the cycle.
        if (arrowCoroutine != null)
        {
            StopCoroutine(arrowCoroutine);
        }
        arrowCoroutine = StartCoroutine(CycleArrowAnimation());
    }

    /// <summary>
    /// Returns a point along the path (from 0 to 1) by calculating distance traveled.
    /// </summary>
    private Vector2 GetPositionAlongPath(float progress)
    {
        if (pathPoints == null || pathPoints.Count == 0)
            return Vector2.zero;
        if (pathPoints.Count == 1)
            return pathPoints[0];

        // First, calculate the total distance.
        float totalDistance = 0f;
        List<float> segmentDistances = new List<float>();
        for (int i = 0; i < pathPoints.Count - 1; i++)
        {
            float dist = Vector2.Distance(pathPoints[i], pathPoints[i + 1]);
            segmentDistances.Add(dist);
            totalDistance += dist;
        }

        // Determine the target distance along the path.
        float targetDistance = progress * totalDistance;
        float accumulatedDistance = 0f;
        // Find which segment the target distance falls into.
        for (int i = 0; i < segmentDistances.Count; i++)
        {
            if (accumulatedDistance + segmentDistances[i] >= targetDistance)
            {
                float segmentProgress = (targetDistance - accumulatedDistance) / segmentDistances[i];
                return Vector2.Lerp(pathPoints[i], pathPoints[i + 1], segmentProgress);
            }
            accumulatedDistance += segmentDistances[i];
        }

        // Fallback: return the final point.
        return pathPoints[pathPoints.Count - 1];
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
                activePathMovingObjects[i][j].SetColor(arrowColor);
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
    /// Called to set up the arrow visualizer.
    /// </summary>
    public void AddArrowVisualizer(List<Node> path, List<Node> pathNodes, bool isPreview = false)
    {
        pathPoints.Clear();
        if (arrowCoroutine != null)
        {
            StopCoroutine(arrowCoroutine);
        }
        // (Your original code removed revisits and reversed the path.)
        List<Node> nodes = new List<Node>(path);
        nodes = Pathfinding.Instance.RemoveRevisits(nodes);
        nodes.Reverse();
        
        // Compute the list of world positions.
        pathPoints = new List<Vector2>();
        for (int i = 0; i < nodes.Count; i++)
        {
            pathPoints.Add((Vector2)nodes[i].Tile.WorldPosition);
        }

        // In non-preview mode, start the arrow cycle.
        if (!isPreview)
        {
            if (arrowCoroutine != null)
            {
                StopCoroutine(arrowCoroutine);
            }
            arrowCoroutine = StartCoroutine(CycleArrowAnimation());
        }
        else
        {
            // (Your preview code here if needed.)
        }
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
                activePathMovingObjects[i][j].SetColor(arrowColor);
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
