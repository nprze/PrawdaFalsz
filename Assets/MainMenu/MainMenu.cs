
using AreYouSure;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Audio;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject optionsPanel;

    [Header("Scene")]
    [SerializeField] private string gameScene = "SampleScene_Blockout";

    [Header("Audio")]
    [SerializeField] private AudioMixer mainMixer;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider sfxVolumeSlider;

    [Header("Mouse")]
    [SerializeField] private Slider sensitivitySlider;

    private (TMP_Text text, float size, float max, Color color)[] accessibilityLabels;

    private void OnEnable()
    {
        var canvas = GetComponentInParent<Canvas>();
        var labels = canvas ? canvas.GetComponentsInChildren<TMP_Text>(true) : GetComponentsInChildren<TMP_Text>(true);
        accessibilityLabels = new (TMP_Text, float, float, Color)[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            var label = labels[i];
            accessibilityLabels[i] = (label, label.fontSize, label.fontSizeMax, label.color);
        }
        AYSAccessibility.Changed += ApplyAccessibility;
        ApplyAccessibility();
    }

    private void OnDisable()
    {
        AYSAccessibility.Changed -= ApplyAccessibility;
        foreach (var label in accessibilityLabels)
        {
            if (!label.text) continue;
            label.text.fontSize = label.size;
            label.text.fontSizeMax = label.max;
            label.text.color = label.color;
        }
    }

    private void ApplyAccessibility()
    {
        float scale = AYSAccessibility.Current.textScale;
        foreach (var label in accessibilityLabels)
        {
            if (!label.text) continue;
            label.text.fontSize = label.size * scale;
            label.text.fontSizeMax = label.max * scale;
            label.text.color = AYSAccessibility.ContrastColor(label.color, text: true);
        }
    }

    private void Start()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        mainMenuPanel.SetActive(true);
        optionsPanel.SetActive(false);

        musicVolumeSlider.value = PlayerPrefs.GetFloat("MusicVolume", 0.75f);
        sfxVolumeSlider.value = PlayerPrefs.GetFloat("SFXVolume", 0.75f);
        sensitivitySlider.value = PlayerPrefs.GetFloat("MouseSensitivity", 1f);

        musicVolumeSlider.onValueChanged.AddListener(SetMusicVolume);
        sfxVolumeSlider.onValueChanged.AddListener(SetSFXVolume);
        sensitivitySlider.onValueChanged.AddListener(SetSensitivity);

        SetMusicVolume(musicVolumeSlider.value);
        SetSFXVolume(sfxVolumeSlider.value);
    }

    public void StartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameScene);
    }

    public void OpenOptions()
    {
        mainMenuPanel.SetActive(false);
        optionsPanel.SetActive(true);
    }

    public void CloseOptions()
    {
        optionsPanel.SetActive(false);
        mainMenuPanel.SetActive(true);
    }

    public void SetMusicVolume(float value)
    {
        mainMixer.SetFloat("MusicVolume", value <= 0.0001f ? -80f : Mathf.Log10(value) * 20f);
        PlayerPrefs.SetFloat("MusicVolume", value);
    }

    public void SetSFXVolume(float value)
    {
        mainMixer.SetFloat("SFXVolume", value <= 0.0001f ? -80f : Mathf.Log10(value) * 20f);
        PlayerPrefs.SetFloat("SFXVolume", value);
    }

    public void SetSensitivity(float value)
    {
        PlayerPrefs.SetFloat("MouseSensitivity", value);
    }

    public void ExitGame()
    {
        Application.Quit();

        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }
}
