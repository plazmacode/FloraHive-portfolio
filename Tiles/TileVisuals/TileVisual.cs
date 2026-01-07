using UnityEngine;

/// <summary>
/// Used in TileManager to provide visual effects for anomalies or other things.
/// </summary>
public class TileVisual : MonoBehaviour
{
    [field: SerializeField] public string BattleModifierName;
    [field: SerializeField] public float Chance;
    [field: SerializeField] public Vector3 offset;
    [field: SerializeField] protected SpriteRenderer spriteRenderer;
    [field: SerializeField] protected ParticleSystem particles;
}