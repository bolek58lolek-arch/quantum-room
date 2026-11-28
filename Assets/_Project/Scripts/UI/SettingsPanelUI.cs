using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace QuantumRoom.UI
{
    /// <summary>
    /// Panel ustawień (wspólny dla menu głównego i pauzy). Zmiany działają od razu,
    /// zapis do PlayerPrefs następuje przy zamknięciu panelu.
    /// </summary>
    public sealed class SettingsPanelUI : MonoBehaviour
    {
        [SerializeField] private Slider sensitivity;
        [SerializeField] private TMP_Text sensitivityValue;
        [SerializeField] private Toggle invertY;
        [SerializeField] private Slider fieldOfView;
        [SerializeField] private TMP_Text fieldOfViewValue;
        [SerializeField] private Toggle headBob;
        [SerializeField] private Slider volume;
        [SerializeField] private TMP_Text volumeValue;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button backButton;

        public event Action Closed;
        public bool IsOpen => gameObject.activeSelf;

        private void Awake()
        {
            sensitivity.onValueChanged.AddListener(v => { GameSettings.MouseSensitivity = v; RefreshLabels(); });
            invertY.onValueChanged.AddListener(v => GameSettings.InvertY = v);
            fieldOfView.onValueChanged.AddListener(v => { GameSettings.FieldOfView = v; RefreshLabels(); });
            headBob.onValueChanged.AddListener(v => GameSettings.HeadBob = v);
            volume.onValueChanged.AddListener(v => { GameSettings.MasterVolume = v; RefreshLabels(); });
            resetButton.onClick.AddListener(() => { GameSettings.ResetToDefaults(); LoadValues(); });
            backButton.onClick.AddListener(Close);
        }

        public void Open()
        {
            gameObject.SetActive(true);
            LoadValues();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(sensitivity.gameObject);
        }

        public void Close()
        {
            if (!IsOpen) return;
            GameSettings.Save();
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        private void LoadValues()
        {
            sensitivity.SetValueWithoutNotify(GameSettings.MouseSensitivity);
            invertY.SetIsOnWithoutNotify(GameSettings.InvertY);
            fieldOfView.SetValueWithoutNotify(GameSettings.FieldOfView);
            headBob.SetIsOnWithoutNotify(GameSettings.HeadBob);
            volume.SetValueWithoutNotify(GameSettings.MasterVolume);
            RefreshLabels();
        }

        private void RefreshLabels()
        {
            var inv = CultureInfo.InvariantCulture;
            sensitivityValue.text = sensitivity.value.ToString("0.00", inv);

            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f;
            float horizontal = GameSettings.HorizontalFov(fieldOfView.value, aspect);
            fieldOfViewValue.text = $"{fieldOfView.value.ToString("0", inv)}°  <size=70%>(poz. {horizontal.ToString("0", inv)}°)</size>";

            volumeValue.text = (volume.value * 100f).ToString("0", inv) + "%";
        }
    }
}
