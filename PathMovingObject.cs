using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class MovingObject : MonoBehaviour
{
    [SerializeField] SpriteRenderer colorFillSprite;
    [SerializeField] Light2D light2D;
    public void SetColor(Color color)
    {
        colorFillSprite.color = color;
        light2D.color = color;
    }
}
