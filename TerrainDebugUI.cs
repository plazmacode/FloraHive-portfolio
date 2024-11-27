using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Handles updating the terrain by using sliders from the TerrainUI Prefab
/// </summary>
public class TerrainDebugUI : MonoBehaviour
{
    // TODO: Add reset button

    // This is a debug class code is only for quick debug purposes.
    // As long as this class only references the TerrainGenerator, while no other class is dependent on it. Then their wont be any spaghetti code.

    // Should this class be a singleton?

    [SerializeField] private GameObject sliderWithTextPrefab;
    [SerializeField] private GameObject togglePrefab;
    [SerializeField] private GameObject inputFieldPrefab;
    [SerializeField] private RectTransform leftSide;
    [SerializeField] private RectTransform rightSide;

    private List<GameObject> slidersWithText = new List<GameObject>();

    private void Start()
    {
        GenerateSliders();
        InstantiateOffsetSlider();
        InstantiateSeedInput();
    }

    private void InstantiateSeedInput()
    {
        GameObject seedInputField = Instantiate(inputFieldPrefab, leftSide);
        seedInputField.transform.position -= new Vector3(0, -100, 0);
        seedInputField.GetComponent<TMP_InputField>().text = TerrainGenerator.Instance.TerrainSeed.ToString();
        seedInputField.GetComponent<TMP_InputField>().onValueChanged.AddListener(UpdateTerrainSeed);
    }

    private void InstantiateOffsetSlider()
    {
        GameObject OffsetToggle = Instantiate(togglePrefab, leftSide);
        OffsetToggle.transform.position -= new Vector3(-50, 0, 0);
        int yPosition = slidersWithText.Count * -40; // Set y position to fit below the sliders

        OffsetToggle.GetComponentInChildren<Text>().text = "Keep Random Offset";
        OffsetToggle.GetComponent<Toggle>().isOn = TerrainGenerator.Instance.KeepRandomOffset;

        RectTransform offsetToggleTransform = OffsetToggle.GetComponent<RectTransform>();
        offsetToggleTransform.localPosition = new Vector3(offsetToggleTransform.localPosition.x, yPosition, offsetToggleTransform.localPosition.z);

        OffsetToggle.GetComponent<Toggle>().onValueChanged.AddListener(UpdateKeepRandomOffset);
    }

    /// <summary>
    /// Dynamically instantiates sliders for each terrain setting. <see cref="TerrainGenerator.TerrainTypes"/>
    /// </summary>
    private void GenerateSliders()
    {
        // Should this method be refactored to be more easily readable/modifiable in the future?

        int currentSettingsIndex = 0; // setting index is separate because it increments half the time. Because their are two sliders per noise setting

        // Increments twice for each iteration over twice the TerrainNoiseNames Count
        // We create two sliders per iteration
        // We use the index to access sliders from slidersWithText List
        // Two are created for each iteration to handle threshold and scale
        for (int i = 0; i < TerrainGenerator.Instance.TerrainNoiseNames.Count * 2; i += 2)
        {
            // save settings name for easier access
            string currentSettingsName = TerrainGenerator.Instance.TerrainNoiseNames[currentSettingsIndex];
            int currentIndex = i; // Value must be stored here for the AddListener delegate to work.
            GameObject thresholdSlider = Instantiate(sliderWithTextPrefab, leftSide);
            GameObject scaleSlider = Instantiate(sliderWithTextPrefab, leftSide);

            // Set the initial text
            thresholdSlider.GetComponentInChildren<TextMeshProUGUI>().text = currentSettingsName + " threshold: " + TerrainGenerator.Instance.TerrainTypes["defaultTerrain"].TerrainNoiseSettingsDictionary[currentSettingsName].Threshold.ToString();
            scaleSlider.GetComponentInChildren<TextMeshProUGUI>().text = currentSettingsName + " scale: " + TerrainGenerator.Instance.TerrainTypes["defaultTerrain"].TerrainNoiseSettingsDictionary[currentSettingsName].NoiseScale.ToString();

            // Set the position of the prefab
            RectTransform thresholdTransform = thresholdSlider.GetComponent<RectTransform>();
            int yPosition = i * -40;
            thresholdTransform.localPosition = new Vector3(thresholdTransform.localPosition.x, yPosition, thresholdTransform.localPosition.z);

            RectTransform scaleTransform = scaleSlider.GetComponent<RectTransform>();
            scaleTransform.localPosition = new Vector3(scaleTransform.localPosition.x, yPosition - 40, scaleTransform.localPosition.z);

            // Set the sliders value and add the onValueChanged to call UpdateTerrainNoiseSettings()
            thresholdSlider.GetComponentInChildren<Slider>().value = TerrainGenerator.Instance.TerrainTypes["defaultTerrain"].TerrainNoiseSettingsDictionary[currentSettingsName].Threshold;
            thresholdSlider.GetComponentInChildren<Slider>().onValueChanged.AddListener(delegate { UpdateTerrainNoiseSettings(currentIndex, currentSettingsName, "threshold"); });
            
            scaleSlider.GetComponentInChildren<Slider>().value = TerrainGenerator.Instance.TerrainTypes["defaultTerrain"].TerrainNoiseSettingsDictionary[currentSettingsName].NoiseScale;
            scaleSlider.GetComponentInChildren<Slider>().onValueChanged.AddListener(delegate { UpdateTerrainNoiseSettings(currentIndex + 1, currentSettingsName, "scale"); });

            slidersWithText.Add(thresholdSlider);
            slidersWithText.Add(scaleSlider);
            currentSettingsIndex++;
        }
    }

    private void UpdateKeepRandomOffset(bool offset)
    {
        TerrainGenerator.Instance.KeepRandomOffset = offset;
    }

    private void UpdateTerrainSeed(string seedText)
    {
        int seed;
        if (int.TryParse(seedText, out seed))
        {
            TerrainGenerator.Instance.TerrainRandom = new System.Random(seed);
            TerrainGenerator.Instance.TerrainSeed = seed;
        }
        else
        {
            // Convert text such as "amogus" to numbers
            int hash = seedText.GetHashCode(); // Use hash code as a numeric representation
            TerrainGenerator.Instance.TerrainRandom = new System.Random(hash);
            TerrainGenerator.Instance.TerrainSeed = hash;
        }
        TerrainGenerator.Instance.GenerateOffsets();
        RegenerateTerrain();
    }

    /// <summary>
    /// Takes the index, name of a tile to change the property of a TerrainNoiseSetting
    /// </summary>
    /// <param name="index">index of element in the <see cref="slidersWithText"/></param>
    /// <param name="currentSettingsName">string with the name of the tile</param>
    /// <param name="propertyName">threshold or scale</param>
    private void UpdateTerrainNoiseSettings(int index, string currentSettingsName, string propertyName)
    {
        GameObject slider = slidersWithText[index];
        switch (propertyName)
        {
            case "threshold":
                slider.GetComponentInChildren<TextMeshProUGUI>().text = currentSettingsName + " threshold: " + TerrainGenerator.Instance.TerrainTypes["defaultTerrain"].TerrainNoiseSettingsDictionary[currentSettingsName].Threshold.ToString(); // Updates the text

                TerrainGenerator.Instance.TerrainTypes["defaultTerrain"].TerrainNoiseSettingsDictionary[currentSettingsName].Threshold = slider.GetComponentInChildren<Slider>().value; // Updates the value in the dictionary to the slider value
                break;

            case "scale":
                slider.GetComponentInChildren<TextMeshProUGUI>().text = currentSettingsName + " scale: " + TerrainGenerator.Instance.TerrainTypes["defaultTerrain"].TerrainNoiseSettingsDictionary[currentSettingsName].NoiseScale.ToString(); // Updates the text

                TerrainGenerator.Instance.TerrainTypes["defaultTerrain"].TerrainNoiseSettingsDictionary[currentSettingsName].NoiseScale = slider.GetComponentInChildren<Slider>().value; // Updates the value in the dictionary to the slider value
                break;
            default:
                break;
        }

        // After the properties have been changed the terrain will be generated again.
        RegenerateTerrain();
    }

    /// <summary>
    /// Rengerates the terrain and creates a new path.
    /// </summary>
    private void RegenerateTerrain()
    {
        TerrainGenerator.Instance.TotalRegens = 0;
        TerrainGenerator.Instance.TerrainUtility.RegenerateTerrain();
    }
}
