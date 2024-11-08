using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TileEffectHandler
{
    private List<TileEffect> tileEffects = new List<TileEffect>();
    private readonly TileValue tile;

    private float damage;
    private float slow;

    public float Damage { get => damage; set => damage = value; }
    public float Slow { get => slow; set => slow = value; }

    public TileEffectHandler(TileValue tile)
    {
        EventManager.Instance.WaveCompleteEvent += WaveComplete;
        this.tile = tile;
    }

    public void AddTileEffect(TowerScriptableObject towerSO)
    {
        tileEffects.Add(new TileEffect(towerSO.TileEffectDamage, towerSO.TileEffectSlow, towerSO.TileEffectDuration));
        TileManager.Instance.ColorTileCustomAlpha(tile.GridPosition, new Color(1, 0, 0, 1), terrain: true);
        UpdateTileEffect();
    }

    private void UpdateTileEffect()
    {
        damage = 0;
        slow = 0;
        foreach (TileEffect tileEffect in tileEffects)
        {
            if(tileEffect.damage > damage)
            {
                damage = tileEffect.damage;
            }

            if (tileEffect.slow > slow)
            {
                slow = tileEffect.slow;
            }
        }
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
        UpdateTileEffect();
        // If no more tile effects remain, remove tile effect visuals
        if(tileEffects.Count == 0)
        {
            Disable();
        }
    }

    private void Disable()
    {
        TileManager.Instance.ColorTileCustomAlpha(tile.GridPosition, new Color(1, 1, 1, 1), terrain:true);
    }
}
