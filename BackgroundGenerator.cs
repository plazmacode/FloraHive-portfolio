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
    [SerializeField] private Color color;

    /// <summary>
    /// Higher value makes the texture width height smaller (better performance) <br></br>
    /// Keeps same width and height by using transform scale to increase size again.
    /// </summary>
    [SerializeField] private float performanceScaler;

    [SerializeField] private float multipliedBrightness;
    [SerializeField] private float addedBrightness;
    [SerializeField] private float alpha;
    [SerializeField] private float borderDarkness;

    [SerializeField] private float offsetMoveSpeed;

    private float offset;

    private void Start()
    {
        textureWidth = (int)(textureWidth / performanceScaler);
        textureHeight = (int)(textureHeight / performanceScaler);
        GenerateBackgroundTexture();
        //offset = Random.Range(-10000, 10000);
    }

    private void Update()
    {
        if (offsetMoveSpeed > 0)
        {
            AnimateOffset();
            GenerateBackgroundTexture();
        }
    }

    private void AnimateOffset()
    {
        offset += Random.Range(offsetMoveSpeed / performanceScaler, offsetMoveSpeed / performanceScaler * 1.05f);
    }

    private void GenerateBackgroundTexture()
    {
        // Create a new texture
 
        Texture2D backgroundTexture = new Texture2D(textureWidth, textureHeight);

        // Generate Perlin noise values and map them to colors
        Color[] pixels = new Color[textureWidth * textureHeight];
        Vector2 center = new Vector2(textureWidth / 2f, textureHeight / 2f);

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
                perlinValue *= multipliedBrightness;
                perlinValue += addedBrightness;

                Vector2 pixelPosition = new Vector2(x, y);
                float distanceFromCenter = Vector2.Distance(center, pixelPosition);

                // Calculate the darkness based on the distance from the center
                float darkness = borderDarkness - (distanceFromCenter / (textureWidth / 2f));
                if (borderDarkness == 0)
                {
                    darkness = 1; // disable dark border
                }
                // Apply darkness to the color
                perlinValue *= darkness;

                Color textureColor = new Color(perlinValue * color.r, perlinValue * color.g, perlinValue * color.b);
                pixels[x + y * textureWidth] = textureColor;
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
            transform.localScale = new Vector2(performanceScaler, performanceScaler);
            spriteRenderer.color = new Color(1, 1, 1, alpha);
        }
    }

#if UNITY_EDITOR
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
#endif
}
