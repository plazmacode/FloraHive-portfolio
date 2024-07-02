using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TileEffectHandler
{
    private List<TileEffect> tileEffects = new List<TileEffect>();
    private TileValue tile;

    public TileEffectHandler(TileValue tile)
    {
        EventManager.Instance.WaveCompleteEvent += WaveComplete;
        this.tile = tile;
    }

    public void AddTileEffect()
    {
        new TileEffect(0, 0, 1);
        TileManager.Instance.ColorTile(tile.GridPosition, Color.yellow);
    }

    private void WaveComplete()
    {
        List<TileEffect> remainingTileEffects = new List<TileEffect>();
        foreach (TileEffect tileEffect in tileEffects)
        {
            tileEffect.duration--;
            if (tileEffect.duration > 0)
            {
                remainingTileEffects.Add(tileEffect);
            }
        }
        tileEffects = remainingTileEffects;
        if(tileEffects.Count == 0)
        {
            Disable();
        }
    }

    private void Disable()
    {
        TileManager.Instance.ColorTile(tile.GridPosition, Color.white);
    }
}
