using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class TileEffect
{
    public float damage;
    public float slow;
    public int duration;
    public int WaveCreatedOn { get; set; } = 0;
    public bool PlayerTile { get; set; }

    public TileEffect(float damage, float slow, int duration)
    {
        this.damage = damage;
        this.slow = slow;
        this.duration = duration;
        if (WaveManager.Instance != null)
        {
            WaveCreatedOn = WaveManager.Instance.CurrentWave;
        }
    }
}