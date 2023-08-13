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
    // TODO: add obstacle sliders
    // This is a debug class code is only for quick debug purposes.

    // As long as this class only references the TerrainGenerator, while no other class is dependent on it. Then their wont be any spaghetti code.

    [SerializeField] private GameObject sliderWithTextPrefab;
    [SerializeField] private RectTransform patchMenuTransform;

    private List<GameObject> slidersWithText = new List<GameObject>();

    private void Start()
    {
        GenerateSliders();
    }

    private void GenerateSliders()
    {
        int currentPatchIndex = 0; // patch index is separate because it increments half the time. Because their are two sliders per patch

        // Increments twice for each iteration over twice the PatchNames Count
        // We create two sliders per iteration
        // We use the index to access sliders from slidersWithText List
        // Two are created for each iteration to handle threshold and scale
        for (int i = 0; i < TerrainGenerator.Instance.PatchNames.Count * 2; i += 2)
        {
            // save patch name for easier access
            string currentPatchName = TerrainGenerator.Instance.PatchNames[currentPatchIndex];
            int currentIndex = i; // Value must be stored here for the AddListener delegate to work.
            GameObject thresholdSlider = Instantiate(sliderWithTextPrefab, patchMenuTransform);
            GameObject scaleSlider = Instantiate(sliderWithTextPrefab, patchMenuTransform);

            // Set the initial text
            thresholdSlider.GetComponentInChildren<TextMeshProUGUI>().text = currentPatchName + " threshold: " + TerrainGenerator.Instance.TerrainPatchDataDictionary[currentPatchName].Threshold.ToString();
            scaleSlider.GetComponentInChildren<TextMeshProUGUI>().text = currentPatchName + " scale: " + TerrainGenerator.Instance.TerrainPatchDataDictionary[currentPatchName].NoiseScale.ToString();

            // Set the position of the prefab
            RectTransform thresholdTransform = thresholdSlider.GetComponent<RectTransform>();
            int yPosition = i * -20;
            thresholdTransform.localPosition = new Vector3(thresholdTransform.localPosition.x, yPosition, thresholdTransform.localPosition.z);

            RectTransform scaleTransform = scaleSlider.GetComponent<RectTransform>();
            scaleTransform.localPosition = new Vector3(scaleTransform.localPosition.x, yPosition - 20, scaleTransform.localPosition.z);

            // Set the sliders value and add the onValueChanged to call UpdatePatchData()
            thresholdSlider.GetComponentInChildren<Slider>().value = TerrainGenerator.Instance.TerrainPatchDataDictionary[currentPatchName].Threshold;
            thresholdSlider.GetComponentInChildren<Slider>().onValueChanged.AddListener(delegate { UpdatePatchData(currentIndex, currentPatchName, "threshold"); });
            
            scaleSlider.GetComponentInChildren<Slider>().value = TerrainGenerator.Instance.TerrainPatchDataDictionary[currentPatchName].NoiseScale;
            scaleSlider.GetComponentInChildren<Slider>().onValueChanged.AddListener(delegate { UpdatePatchData(currentIndex + 1, currentPatchName, "scale"); });

            slidersWithText.Add(thresholdSlider);
            slidersWithText.Add(scaleSlider);
            currentPatchIndex++;
        }
    }

    private void UpdatePatchData(int index, string currentPatchName, string setting)
    {
        GameObject slider = slidersWithText[index];
        switch (setting)
        {
            case "threshold":
                slider.GetComponentInChildren<TextMeshProUGUI>().text = currentPatchName + " threshold: " + TerrainGenerator.Instance.TerrainPatchDataDictionary[currentPatchName].Threshold.ToString(); // Updates the text

                TerrainGenerator.Instance.TerrainPatchDataDictionary[currentPatchName].Threshold = slider.GetComponentInChildren<Slider>().value; // Updates the Patch Data
                break;

            case "scale":
                slider.GetComponentInChildren<TextMeshProUGUI>().text = currentPatchName + " scale: " + TerrainGenerator.Instance.TerrainPatchDataDictionary[currentPatchName].NoiseScale.ToString(); // Updates the text

                TerrainGenerator.Instance.TerrainPatchDataDictionary[currentPatchName].NoiseScale = slider.GetComponentInChildren<Slider>().value; // Updates the Patch Data
                break;
            default:
                break;
        }
        RegenerateTerrain();



    }

    private void RegenerateTerrain()
    {
        //TerrainGenerator.Instance.SetPatchData();
        TerrainGenerator.Instance.GenerateTerrain();
    }
}
