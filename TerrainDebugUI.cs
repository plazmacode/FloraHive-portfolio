using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Handles updating the terrain by using sliders from the TerrainUI Prefab
/// </summary>
public class TerrainDebugUI : MonoBehaviour
{

    // This is a debug class code is only for quick debug purposes.

    // As long as this class only references the TerrainGenerator, while no other class is dependent on it. Then their wont be any spaghetti code.

    [SerializeField] private Slider obstacleNoiseScaleSlider;
    [SerializeField] private Slider sandScaleSlider;
    [SerializeField] private Slider obstacleThresholdSlider;
    [SerializeField] private Slider sandThresholdSlider;

    private void Start()
    {
        obstacleNoiseScaleSlider.value = TerrainGenerator.Instance.NoiseScale;
        sandScaleSlider.value = TerrainGenerator.Instance.SandScale;
        obstacleThresholdSlider.value = TerrainGenerator.Instance.ObstacleThreshold;
        sandThresholdSlider.value = TerrainGenerator.Instance.SandThreshold;

        obstacleNoiseScaleSlider.onValueChanged.AddListener(UpdateNoiseScale);
        sandScaleSlider.onValueChanged.AddListener(UpdateSandScale);
        obstacleThresholdSlider.onValueChanged.AddListener(UpdateObstacleThreshold);
        sandThresholdSlider.onValueChanged.AddListener(UpdateSandThreshold);
    }

    private void UpdateNoiseScale(float value)
    {
        TerrainGenerator.Instance.NoiseScale = value;
        TerrainGenerator.Instance.GenerateDefaultTerrainType();
    }
    private void UpdateSandScale(float value)
    {
        TerrainGenerator.Instance.SandScale = value;
        TerrainGenerator.Instance.GenerateDefaultTerrainType();
    }
    private void UpdateObstacleThreshold(float value)
    {
        TerrainGenerator.Instance.ObstacleThreshold = value;
        TerrainGenerator.Instance.GenerateDefaultTerrainType();
    }
    private void UpdateSandThreshold(float value)
    {
        TerrainGenerator.Instance.SandThreshold = value;
        TerrainGenerator.Instance.GenerateDefaultTerrainType();
    }
}
