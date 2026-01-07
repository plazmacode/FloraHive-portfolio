using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TileEffectHandler
{
    private List<TileEffect> tileEffects = new List<TileEffect>();
    private readonly TileValue tile;

    private float damage;
    private float slow;

    public float Damage { get => damage; set => damage = value; }
    public float Slow { get => slow; set => slow = value; }
    public List<TileEffect> TileEffects { get; set; } = new List<TileEffect>();
    public Tower ParentDamage { get; set; }
    public List<string> DisplayInfo { get; set; } = new List<string>();
    public Dictionary<string, float> StatDictionary { get; set; } = new Dictionary<string, float>();

    public TileEffectHandler(TileValue tile)
    {
        EventManager.Instance.WaveCompleteEvent += WaveComplete;
        this.tile = tile;
    }

    /// <summary>
    /// Used by towers
    /// </summary>
    /// <param name="towerSO"></param>
    public void AddTileEffect(TowerScriptableObject towerSO, int towerId)
    {
        TileEffect tileEffect = new TileEffect(towerSO.TileEffectDamage * towerSO.DamageFactor, towerSO.TileEffectSlow, towerSO.TileEffectDuration, towerId);
        TileEffects.Add(tileEffect);
        TileManager.Instance.SpawnTileEffect(tile.GridPosition, new Color(1, 0, 0, 1), tileEffect);
        UpdateTileEffect();
    }

    /// <summary>
    /// Overload for use with actual visuals. Overload to keep the original for debugging
    /// </summary>
    /// <param name="towerSO"></param>
    public void AddTileEffect(TowerScriptableObject towerSO, GameObject visuals, string tileVisualName)
    {
        TileEffect tileEffect = new TileEffect(towerSO.TileEffectDamage * towerSO.DamageFactor, towerSO.TileEffectSlow, towerSO.TileEffectDuration, towerSO.TowerID) { TileVisualName = tileVisualName};
        TileEffects.Add(tileEffect);
        TileManager.Instance.SpawnTileEffect(tile.GridPosition, new Color(1, 0, 0, 1), tileEffect, visuals);
        UpdateTileEffect();
    }

    /// <summary>
    /// Used for player and save system
    /// </summary>
    /// <param name="damage"></param>
    /// <param name="slow"></param>
    /// <param name="duration"></param>
    /// <param name="waveCreatedOn"></param>
    /// <param name="isPlayerTile"></param>
    public GameObject AddTileEffect(float damage, float slow, int duration, int waveCreatedOn, string tileVisualName, bool isPlayerTile = false, int towerId = -1, GameObject visuals = null)
    {
        GameObject go;
        TileEffect tileEffect = new TileEffect(damage, slow, duration, towerId) { PlayerTile = isPlayerTile, WaveCreatedOn = waveCreatedOn, TileVisualName = tileVisualName };
        TileEffects.Add(tileEffect);
        if (visuals)
        {
            go = TileManager.Instance.SpawnTileEffect(tile.GridPosition, new Color(1, 0, 0, 1), tileEffect, visuals);
        }
        else
        {
            go = TileManager.Instance.SpawnTileEffect(tile.GridPosition, new Color(1, 0, 0, 1), tileEffect);
        }
        UpdateTileEffect();

        return go;
    }

    public void UndoPlayerMoveEffect()
    {
        TileEffect moveEffect = TileEffects.FirstOrDefault(x => x.WaveCreatedOn == WaveManager.Instance.CurrentWave && x.PlayerTile);
        if (moveEffect != null)
        {
            TileEffects.Remove(moveEffect);
            UpdateTileEffect();

            if (TileEffects.Count == 0)
            {
                Disable();
            }
        }
    }

    /// <summary>
    /// Updates actual damage and slow values used by TileEffectComponent used on Enemies 
    /// </summary>
    public void UpdateTileEffect()
    {
        damage = 0;
        slow = 0;
        //Visualize();
        List<string> displayInfo = new();
        Dictionary<string, float> statDictionary = new();
        foreach (TileEffect tileEffect in TileEffects)
        {
            if(tileEffect.damage > damage)
            {
                damage = tileEffect.damage;
                ParentDamage = GameManager.Instance.ActiveTowers.Find(x => x.TowerScriptableObject.TowerID == tileEffect.TowerID);
            }

            if (tileEffect.slow > slow)
            {
                slow = tileEffect.slow;
            }
        }
        if (damage > 0)
        {
            displayInfo.Add("Dps");
            statDictionary.Add("Dps", damage);
        }
        if (slow > 0)
        {
            displayInfo.Add("Slow");
            statDictionary.Add("Slow", slow);
        }
        DisplayInfo = displayInfo;
        StatDictionary = statDictionary;
    }

    private void WaveComplete()
    {
        List<TileEffect> remainingTileEffects = new List<TileEffect>();
        foreach (TileEffect tileEffect in TileEffects)
        {
            tileEffect.duration--;
            if (tileEffect.duration > 0)
            {
                remainingTileEffects.Add(tileEffect);
            } else
            {
                if (TileManager.Instance.TileEffectObjects.TryGetValue(tileEffect, out GameObject tf))
                {
                    Object.Destroy(tf);
                    TileManager.Instance.TileEffectObjects.Remove(tileEffect);
                }
            }
        }
        TileEffects = remainingTileEffects;
        UpdateTileEffect();
        // If no more tile effects remain, remove tile effect visuals
        if(TileEffects.Count == 0)
        {
            //Disable();
        }
    }

    private void Disable()
    {

    }

    /// <summary>
    /// To be used when we create an advanced polished visualization for tile effects. For now just used when loading tileffects
    /// </summary>
    public void Visualize()
    {
        if (TileEffects.Count > 0)
        {

        }
    }
}
