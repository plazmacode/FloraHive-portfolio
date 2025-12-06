using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Handles creating and editing tiles of the Tilemap
/// </summary>
public class TileManager : Singleton<TileManager>
{
    [SerializeField] private Tilemap tilemap;
    [SerializeField] private bool drawGizmos;
    [SerializeField] private Tilemap highlightTilemap;
    [SerializeField] private Tilemap fogTilemap;
    [SerializeField] private float highlightAlpha = 0.5f;

    [SerializeField] private RuleTile highlightTile;

    Dictionary<Vector2Int, TileValue> tileValues = new Dictionary<Vector2Int, TileValue>();

    [SerializeField]
    private Vector2Int[] tileLimits = new Vector2Int[2] { new Vector2Int(-12, 5), new Vector2Int(8, -7) };

    [SerializeField] private GameObject tileEffectPrefab;

    public Vector2Int[] TileLimits { get => tileLimits; set => tileLimits = value; }

    public Tilemap Tilemap { get => tilemap; set => tilemap = value; }
    public Dictionary<Vector2Int, TileValue> TileValues { get => tileValues; set => tileValues = value; }
    public float HighlightAlpha { get => highlightAlpha; set => highlightAlpha = value; }
    public Tilemap FogTilemap { get => fogTilemap; set => fogTilemap = value; }

    public Dictionary<TileEffect, GameObject> TileEffectObjects { get; set; } = new Dictionary<TileEffect, GameObject>();

    void Awake()
    {
        if (BattleSaveSystem.Instance.IsLoading || BattleSaveSystem.Instance.IsLoadingTutorial)
        {
            return;
        }

        if (tileValues == null)
        {
            InitializeTileMap();
        } else
        {
            ResetTilemap();
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (!drawGizmos)
        {
            return;
        }
        GUIStyle trueStyle = new GUIStyle();
        trueStyle.normal.textColor = Color.blue;
        trueStyle.fontSize = 18;
        trueStyle.alignment = TextAnchor.MiddleCenter;

        GUIStyle falseStyle = new GUIStyle();
        falseStyle.normal.textColor = Color.red;
        falseStyle.fontSize = 18;
        falseStyle.alignment = TextAnchor.MiddleCenter;

        foreach (KeyValuePair<Vector2Int, TileValue> kvp in TileValues)
        {
            if (!Pathfinding.Instance.AllNodes.ContainsKey(kvp.Value.GridPosition))
            {
                continue;
            }
            Vector3 labelPosition = kvp.Value.WorldPosition + Vector3.up * 0.3f;
            Vector3 labelPosition2 = kvp.Value.WorldPosition + Vector3.up * 0.3f + new Vector3(0, -0.05f);

            Handles.Label(labelPosition, $"GridPosition: {kvp.Value.GridPosition}", trueStyle);


            Vector3 labelF = kvp.Value.WorldPosition + Vector3.up * 0.3f + new Vector3(0, -0.1f);
            Vector3 labelG = kvp.Value.WorldPosition + Vector3.up * 0.3f + new Vector3(0, -0.15f);
            Vector3 labelH = kvp.Value.WorldPosition + Vector3.up * 0.3f + new Vector3(0, -0.2f);
            //Handles.Label(labelF, $"F: {kvp.Value.TileNode.F}", trueStyle);
            //Handles.Label(labelG, $"G: {kvp.Value.TileNode.G}", trueStyle);
            //Handles.Label(labelH, $"H: {kvp.Value.TileNode.H}", trueStyle);
            //Handles.Label(labelPosition, $"HasObstacle: {kvp.Value.HasObstacle}", kvp.Value.HasObstacle ? trueStyle : falseStyle);

            //Handles.Label(labelPosition2, kvp.Value.TileNode.Parent != null ? $"ParentNode: {kvp.Value.TileNode.Parent.GridPosition}" : "ParentNode: false", kvp.Value.TileNode.Parent != null ? trueStyle : falseStyle);

            //Vector3 labelPosition2 = kvp.Value.WorldPosition + Vector3.up * 0.1f;
            //Handles.Label(labelPosition2, $"PermanentObstacle: {kvp.Value.IsPermanentObstacle}", kvp.Value.IsPermanentObstacle ? trueStyle : falseStyle);

        }
    }
#endif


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
                //ColorTile(new Vector2Int(x, y), new Color(0, 0, 0, 0));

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

    public GameObject SpawnTileEffect(Vector2Int position, Color color, TileEffect tileEffect)
    {
        GameObject tileEffectObject = Instantiate(tileEffectPrefab, transform);
        tileEffectObject.GetComponent<SpriteRenderer>().color = color;
        tileEffectObject.transform.position = Tilemap.CellToWorld((Vector3Int)position) + new Vector3(0.32f, 0.32f);
        TileEffectObjects.Add(tileEffect, tileEffectObject);

        return tileEffectObject;
    }

    /// <summary>
    /// Overload that also takes a specific tile effect game object, for differentiated visuals.
    /// </summary>
    /// <param name="position"></param>
    /// <param name="color"></param>
    /// <param name="tileEffect"></param>
    /// <param name="suppliedTileEffectPrefab"></param>
    public GameObject SpawnTileEffect(Vector2Int position, Color color, TileEffect tileEffect, GameObject suppliedTileEffectPrefab)
    {
        GameObject tileEffectObject = Instantiate(suppliedTileEffectPrefab, transform);
        tileEffectObject.GetComponent<SpriteRenderer>().color = color;
        tileEffectObject.transform.position = Tilemap.CellToWorld((Vector3Int)position) + new Vector3(0.32f, 0.32f);
        TileEffectObjects.Add(tileEffect, tileEffectObject);

        return tileEffectObject;
    }

    /// <summary>
    /// Used for coloring tiles
    /// </summary>
    /// <param name="position"></param>
    /// <param name="color"></param>
    public void ColorTile(Vector2Int position, Color color, bool terrain = false)
    {
        if (terrain)
        {
            Tilemap.SetTileFlags((Vector3Int)position, TileFlags.None);
            Tilemap.SetColor((Vector3Int)position, new Color(color.r, color.g, color.b, HighlightAlpha));
        }
        else
        {
            highlightTilemap.SetTileFlags((Vector3Int)position, TileFlags.None);
            highlightTilemap.SetColor((Vector3Int)position, new Color(color.r, color.g, color.b, HighlightAlpha));
        }
    }

    /// <summary>
    /// Better performance as new Color() is not called to set alpha <br></br>
    /// Used for coloring tiles. Make sure to send color with a custom alpha. Use other method to just use the highlightAlpha value of 0.2f instead.
    /// </summary>
    /// <param name="position"></param>
    /// <param name="color"></param>
    /// <param name="terrain">True to highlight terrain, use for tileeffects. false to highlight movement tilemap</param>
    public void ColorTileCustomAlpha(Vector2Int position, Color color, bool terrain = false)
    {
        if (terrain)
        {
            Tilemap.SetTileFlags((Vector3Int)position, TileFlags.None);
            Tilemap.SetColor((Vector3Int)position, color);
        }
        else
        {
            highlightTilemap.SetTileFlags((Vector3Int)position, TileFlags.None);
            highlightTilemap.SetColor((Vector3Int)position, color);
        }
    }

    public void ColorTiles(List<Node> nodeList, Color color, float alpha, bool terrain = false)
    {
        foreach (Node node in nodeList)
        {
            ColorTileCustomAlpha(node.GridPosition, new Color(color.r, color.g, color.b, alpha), terrain);
        }
    }

    public void HighlightTiles(List<Node> nodeList, Color color)
    {
        highlightTilemap.ClearAllTiles();

        foreach (Node node in nodeList)
        {
            highlightTilemap.SetTile((Vector3Int)node.GridPosition, highlightTile);
            ColorTileCustomAlpha(node.GridPosition, color, false);
            //highlightedTiles.Add(node.GridPosition);
        }
    }

    public void ColorTiles(List<Node> nodeList, Color color, bool terrain = false)
    {
        foreach (Node node in nodeList)
        {
            ColorTileCustomAlpha(node.GridPosition, color, terrain);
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
