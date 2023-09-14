using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

public class BackgroundGenerator : MonoBehaviour
{
    [SerializeField] private int textureWidth = 512;
    [SerializeField] private int textureHeight = 512;
    [SerializeField] private float scale;
    [SerializeField] private float scaling;
    [SerializeField] private float offsetMoveSpeed;

    private float offset;

    private void Start()
    {
        GenerateBackgroundTexture();
        textureWidth = (int)(textureWidth / scaling);
        textureHeight = (int)(textureHeight / scaling);
        //offset = Random.Range(-10000, 10000);
    }

    private void Update()
    {
        //AnimateOffset();
        //GenerateBackgroundTexture();
    }

    private void AnimateOffset()
    {
        offset += Random.Range(offsetMoveSpeed / scaling, offsetMoveSpeed / scaling * 1.05f);
    }

    private void GenerateBackgroundTexture()
    {
        // Create a new texture
 
        Texture2D backgroundTexture = new Texture2D(textureWidth, textureHeight);

        // Generate Perlin noise values and map them to colors
        Color[] pixels = new Color[textureWidth * textureHeight];


        for (int x = 0; x < textureWidth; x++)
        {
            for (int y = 0; y < textureHeight; y++)
            {
                float xCoord = (float)x / textureWidth * scale;
                float yCoord = (float)y / textureHeight * scale;
                float perlinValue = Mathf.PerlinNoise(
                (xCoord + offset),
                (yCoord + offset)
            );
                perlinValue *= 0.4f;
                perlinValue += 0.2f;
                // You can adjust the color mapping based on your desired result
                Color color = new Color(perlinValue * 0.5f, perlinValue * 0.8f, perlinValue * 0.2f);
                pixels[x + y * textureWidth] = color;
            }
        }

        // Apply the Perlin noise texture
        backgroundTexture.SetPixels(pixels);
        backgroundTexture.Apply();

        // Attach the texture to a Sprite Renderer component
        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = Sprite.Create(
                backgroundTexture,
                new Rect(0, 0, textureWidth, textureHeight),
                new Vector2(0.5f, 0.5f)
            );
            transform.localScale = new Vector2(scaling, scaling);
        }
    }


    /// <summary>
    /// Yeah custom gizmos
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        // Draw a wireframe cube around the GameObject to represent the dimensions
        Gizmos.color = Color.white;
        Vector3 size = new Vector3(textureWidth / 100.0f, textureHeight / 100.0f, 0.1f); // Scale down for better visualization
        Gizmos.DrawWireCube(transform.position, size);

        // Display the width and height as labels
        GUIStyle style = new GUIStyle();
        style.normal.textColor = Color.white;
        style.alignment = TextAnchor.MiddleCenter;

        Vector3 labelPosition = transform.position + Vector3.up * size.y * 0.6f;
        Handles.Label(labelPosition, $"Width: {textureWidth}px", style);

        labelPosition = transform.position + Vector3.right * size.x * 0.6f;
        Handles.Label(labelPosition, $"Height: {textureHeight}px", style);
    }
}
