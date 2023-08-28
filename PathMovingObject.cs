using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MovingObject : MonoBehaviour
{
    [SerializeField] SpriteRenderer colorFillSprite;
    public void SetColor(Color color)
    {
        colorFillSprite.color = color;
    }
}
