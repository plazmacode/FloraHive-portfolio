using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using UnityEngine;
using UnityEngine.Tilemaps;
/// <summary>
/// Handles creating and editing tiles
/// </summary>
public class TileManager : Singleton<TileManager>
{
    [SerializeField]
    private Tilemap tilemap;

    Dictionary<Vector2Int, TileValue> tileValues = new Dictionary<Vector2Int, TileValue>();

    [SerializeField]
    private Vector2Int[] tileLimits = new Vector2Int[2] { new Vector2Int(-12, 5), new Vector2Int(8, -7) };
    public Vector2Int[] TileLimits { get => tileLimits; set => tileLimits = value; }

    public Tilemap Tilemap { get => tilemap; set => tilemap = value; }
    public Dictionary<Vector2Int, TileValue> TileValues { get => tileValues; set => tileValues = value; }

    protected override void Awake()
    {
        InitializeTileMap();
    }

    private void InitializeTileMap()
    {
        for (int x = TileLimits[0].x; x <= TileLimits[1].x; x++)
        {
            for (int y = TileLimits[0].y; y >= TileLimits[1].y; y--)
            {
                
            }
        }
    }

}
