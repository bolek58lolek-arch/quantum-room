using System.Collections;
using QuantumRoom.Gameplay;
using QuantumRoom.UI;
using UnityEngine;

namespace QuantumRoom.Atmosphere
{
    /// <summary>
    /// Reżyser napięcia: spokojny log systemu na bocznym monitorze, a po pierwszym nieudanym
    /// pomiarze jedno niepokojące zdarzenie – światło gaśnie, a w logu pojawia się zapis
    /// poprzedniego uczestnika, który mierzył skolapsowany kubit w kółko.
    /// Bez jumpscare'ów – napięcie z atmosfery i fabuły.
    /// </summary>
    public sealed class AtmosphereDirector : MonoBehaviour
    {
        [SerializeField] private ExperimentController experiment;
        [SerializeField] private LightFlicker ceilingLight;
        [SerializeField] private SideMonitorUI logMonitor;
        [SerializeField] private AudioSource stingerSource;

        [Header("Log w tle")]
        [SerializeField] private int initialLines = 3;
        [SerializeField] private Vector2 ambientInterval = new Vector2(6f, 12f);
        [TextArea(1, 2)]
        [SerializeField] private string[] ambientLog =
        {
            "[02:58:10] Kriostat: T = 11.9 mK",
            "[02:58:42] Kalibracja bramki H: OK",
            "[02:59:03] Drzwi D-1: zablokowane",
            "[02:59:30] Wentylacja: tryb nocny",
            "[03:00:11] Kubit q0: koherencja 94 µs",
            "[03:01:00] Operator: brak",
            "[03:01:45] Kamera K-2: brak sygnału",
            "[03:02:20] Eksperyment 01: oczekuje",
        };

        [Header("Zdarzenie po pierwszym wyniku ≠ wymaganego")]
        [SerializeField] private float eventDelay = 2.5f;
        [SerializeField] private float blackoutDuration = 1.8f;
        [SerializeField] private Color eventColor = new Color(1f, 0.55f, 0.3f);
        [TextArea(1, 2)]
        [SerializeField] private string[] eventLog =
        {
            "[--:--:--] ODTWARZANIE: SESJA 07",
            "[01:12:44] UCZESTNIK 07: wynik 1",
            "[01:12:51] UCZESTNIK 07: wynik 1",
            "[01:12:58] UCZESTNIK 07: wynik 1",
            "[01:13:02] UCZESTNIK 07: dlaczego wciąż 1",
            "[01:13:40] SESJA 07 PRZERWANA",
        };

        private bool _eventPlayed;

        private void OnEnable()
        {
            if (experiment != null) experiment.Measured += OnMeasured;
        }

        private void OnDisable()
        {
            if (experiment != null) experiment.Measured -= OnMeasured;
        }

        private void Start()
        {
            if (logMonitor != null) StartCoroutine(AmbientLog());
        }

        private IEnumerator AmbientLog()
        {
            for (int i = 0; i < ambientLog.Length; i++)
            {
                logMonitor.AddLine(ambientLog[i]);
                if (i >= initialLines - 1)
                    yield return new WaitForSeconds(Random.Range(ambientInterval.x, ambientInterval.y));
            }
        }

        private void OnMeasured(MeasurementOutcome outcome)
        {
            if (_eventPlayed || outcome.Success) return;
            _eventPlayed = true;
            StartCoroutine(UnsettlingEvent());
        }

        private IEnumerator UnsettlingEvent()
        {
            yield return new WaitForSeconds(eventDelay);

            if (ceilingLight != null) ceilingLight.Blackout(blackoutDuration);
            if (stingerSource != null) stingerSource.Play();

            yield return new WaitForSeconds(0.5f);
            if (logMonitor == null) yield break;

            foreach (string line in eventLog)
            {
                logMonitor.AddLine(line, eventColor);
                yield return new WaitForSeconds(0.35f);
            }
        }
    }
}
