using System.Globalization;
using TMPro;
using UnityEngine;

namespace QuantumRoom.UI
{
    /// <summary>
    /// Telemetria kriostatu na bocznym monitorze. Kubity nadprzewodzące pracują w temperaturze
    /// kilkunastu milikelwinów – stąd wartości rzędu 10 mK.
    /// </summary>
    public sealed class CryostatTelemetryUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text text;
        [SerializeField] private float updateInterval = 0.5f;
        [SerializeField] private float baseTemperatureMk = 11.8f;

        private float _temperature;
        private float _nextUpdate;
        private int _tick;

        private void Awake() => _temperature = baseTemperatureMk;

        private void Update()
        {
            if (text == null || Time.time < _nextUpdate) return;
            _nextUpdate = Time.time + updateInterval;
            _tick++;

            // Błądzenie losowe ściągane do wartości bazowej.
            _temperature += Random.Range(-0.08f, 0.08f) + (baseTemperatureMk - _temperature) * 0.1f;
            float pressure = 2.1f + Mathf.Sin(Time.time * 0.3f) * 0.05f;
            string pulse = _tick % 2 == 0 ? "●" : "○";

            var inv = CultureInfo.InvariantCulture;
            text.text =
                "<color=#3A7A55>KRIOSTAT  Q-01</color>\n\n" +
                $"T(mix)   {_temperature.ToString("0.00", inv)} mK\n" +
                $"p        {pressure.ToString("0.00", inv)}e-7 mbar\n" +
                $"q0 T2    94 µs\n" +
                $"POMPA    {pulse} 1.4 Hz\n\n" +
                "<color=#3A7A55>STATUS: STABILNY</color>";
        }
    }
}
