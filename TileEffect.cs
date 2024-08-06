using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TileEffect
{
    public float damage;
    public float slow;
    public int duration;

    public TileEffect(float damage, float slow, int duration)
    {
        this.damage = damage;
        this.slow = slow;
        this.duration = duration;
    }
}
