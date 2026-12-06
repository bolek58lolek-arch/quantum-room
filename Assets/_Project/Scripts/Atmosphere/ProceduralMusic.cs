using QuantumRoom.Gameplay;
using UnityEngine;

namespace QuantumRoom.Atmosphere
{
    /// <summary>
    /// Muzyka generowana na żywo (OnAudioFilterRead) – ciekawiąca i niepokojąca jednocześnie:
    /// • niski dron (prymy + kwinta, lekko rozstrojone, powolne „oddychanie”),
    /// • ciemny pad w skali molowej, akordy zmieniają się co kilkanaście sekund,
    /// • pozytywka: rzadkie dzwoneczki z frygijskiej skali z echem – element „zagadki”,
    /// • co jakiś czas narastający dysonans (tryton + mała sekunda) – element grozy,
    /// • reakcje na pomiar: nieudany → niski uderzenie i krótki dysonans, udany → jasne arpeggio.
    /// Każda komora ma inną tonację. Synteza w wątku audio – bez UnityEngine.Random i API Unity.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class ProceduralMusic : MonoBehaviour
    {
        [SerializeField] private ExperimentController experiment;
        [Tooltip("Półtony względem A (55 Hz). Jeśli -1 – tonacja wg numeru komory.")]
        [SerializeField] private int rootSemitone = -1;
        [SerializeField, Range(0f, 1f)] private float volume = 0.55f;
        [SerializeField, Range(0f, 1f)] private float droneLevel = 0.5f;
        [SerializeField, Range(0f, 1f)] private float padLevel = 0.35f;
        [SerializeField, Range(0f, 1f)] private float bellLevel = 0.4f;
        [SerializeField, Range(0f, 1f)] private float tensionLevel = 0.35f;
        [Tooltip("Spokojniejsza wersja (menu): rzadsze dysonanse, bez reakcji na pomiar.")]
        [SerializeField] private bool calm;

        // Skala frygijska (półtony) – ciemna, „obca”
        private static readonly int[] Scale = { 0, 1, 3, 5, 7, 8, 10 };
        // Akordy padu (stopnie skali): i, VI, iv, II(neapolitański) – molowo i niepokojąco
        private static readonly int[][] Chords = { new[] { 0, 3, 7 }, new[] { 8, 12, 15 }, new[] { 5, 8, 12 }, new[] { 1, 5, 8 } };
        private static readonly int[] SuccessArp = { 0, 4, 7, 12, 16 };

        private const int MaxBells = 10;

        private struct Bell
        {
            public double Freq, Phase, Phase2, Amp, Decay;
            public float Pan;
        }

        private readonly Bell[] _bells = new Bell[MaxBells];
        private System.Random _rng;
        private double _sampleRate;
        private double _baseFreq;
        private double _t;

        private double _dronePhase1, _dronePhase2, _dronePhase3, _droneLp;
        private readonly double[] _padPhase = new double[6];
        private int _chord, _nextChord;
        private double _chordMix = 1, _chordTimer;
        private double _bellTimer;
        private double _tension, _tensionTarget, _tensionTimer;
        private double _swellPhase1, _swellPhase2;
        private double _hit, _hitPhase;
        private int _arpIndex = -1;
        private double _arpTimer;

        private float[] _delayL, _delayR;
        private int _delayPos;

        private volatile bool _pendingFail, _pendingSuccess;
        private float _volume;

        private void Awake()
        {
            _rng = new System.Random(System.Environment.TickCount);
            _sampleRate = AudioSettings.outputSampleRate;
            if (rootSemitone < 0)
            {
                string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                int lab = 0;
                foreach (char ch in scene) if (char.IsDigit(ch)) lab = lab * 10 + (ch - '0');
                int[] roots = { 0, 0, -4, 5, -3, 2, -2, 3 }; // A, A, F, D, F#, B, G, C
                rootSemitone = roots[Mathf.Clamp(lab, 0, roots.Length - 1)];
            }
            _baseFreq = 55.0 * System.Math.Pow(2, rootSemitone / 12.0);

            int delaySamples = (int)(_sampleRate * 0.43);
            _delayL = new float[delaySamples];
            _delayR = new float[(int)(_sampleRate * 0.57)];

            _bellTimer = 3;
            _chordTimer = 14;
            _tensionTimer = calm ? 50 : 25;
            _volume = volume;

            var source = GetComponent<AudioSource>();
            source.clip = null;
            source.loop = true;
            source.spatialBlend = 0f;
            source.playOnAwake = false;
            source.Play();
        }

        private void OnEnable()
        {
            if (experiment != null) experiment.Measured += OnMeasured;
        }

        private void OnDisable()
        {
            if (experiment != null) experiment.Measured -= OnMeasured;
        }

        private void Update() => _volume = volume;

        private void OnMeasured(MeasurementOutcome outcome)
        {
            if (calm) return;
            if (outcome.Success) _pendingSuccess = true;
            else _pendingFail = true;
        }

        private double Rand() => _rng.NextDouble();

        private double Note(int semitones, int octave = 0) => _baseFreq * System.Math.Pow(2, semitones / 12.0 + octave);

        private void OnAudioFilterRead(float[] data, int channels)
        {
            if (_sampleRate <= 0) return;
            double dt = 1.0 / _sampleRate;
            const double TwoPi = System.Math.PI * 2;

            if (_pendingFail) { _pendingFail = false; _hit = 1; _hitPhase = 0; _tension = System.Math.Max(_tension, 0.8); }
            if (_pendingSuccess) { _pendingSuccess = false; _arpIndex = 0; _arpTimer = 0; _tensionTarget = 0; _tension *= 0.3; }

            for (int i = 0; i < data.Length; i += channels)
            {
                _t += dt;

                // ── Struktura w czasie ──
                _chordTimer -= dt;
                if (_chordTimer <= 0)
                {
                    _chordTimer = 12 + Rand() * 10;
                    _chord = _nextChord;
                    _nextChord = (_chord + 1 + _rng.Next(Chords.Length - 1)) % Chords.Length;
                    _chordMix = 0;
                }
                _chordMix = System.Math.Min(1, _chordMix + dt / 6.0);

                _bellTimer -= dt;
                if (_bellTimer <= 0)
                {
                    _bellTimer = (calm ? 2.5 : 1.6) + Rand() * (calm ? 4 : 3.5);
                    // Czasem dwa dzwoneczki naraz (interwał niepokojący)
                    SpawnBell(Scale[_rng.Next(Scale.Length)], 3 + _rng.Next(2), 0.6 + Rand() * 0.4);
                    if (Rand() < 0.25) SpawnBell(Scale[_rng.Next(Scale.Length)] + 1, 3, 0.35);
                }

                _tensionTimer -= dt;
                if (_tensionTimer <= 0)
                {
                    _tensionTimer = (calm ? 45 : 22) + Rand() * 25;
                    _tensionTarget = _tensionTarget > 0.5 ? 0 : 1;
                }
                double tensionSpeed = _tensionTarget > _tension ? 1.0 / 9.0 : 1.0 / 5.0;
                _tension += (_tensionTarget - _tension) * dt * tensionSpeed * 3;
                if (_tensionTarget > 0.5 && _tension > 0.95) _tensionTarget = 0; // szczyt → opadanie

                if (_arpIndex >= 0)
                {
                    _arpTimer -= dt;
                    if (_arpTimer <= 0)
                    {
                        SpawnBell(SuccessArp[_arpIndex], 3, 0.9, major: true);
                        _arpIndex++;
                        _arpTimer = 0.14;
                        if (_arpIndex >= SuccessArp.Length) _arpIndex = -1;
                    }
                }

                // ── Dron ──
                double breathe = 0.75 + 0.25 * System.Math.Sin(TwoPi * _t / 11.0);
                _dronePhase1 += Note(0) * dt;
                _dronePhase2 += Note(0) * 1.004 * dt;
                _dronePhase3 += Note(7) * dt;
                double saw = Saw(_dronePhase1) + Saw(_dronePhase2) + 0.5 * Saw(_dronePhase3);
                double cutoff = 0.02 + 0.015 * System.Math.Sin(TwoPi * _t / 17.0) + 0.03 * _tension;
                _droneLp += (saw - _droneLp) * cutoff;
                double drone = (_droneLp * 0.35 + 0.4 * System.Math.Sin(TwoPi * _dronePhase1 * 0.5)) * breathe * droneLevel * 0.5;

                // ── Pad (przejście między akordami) ──
                double pad = 0;
                int[] a = Chords[_chord], b = Chords[_nextChord];
                for (int k = 0; k < 3; k++)
                {
                    _padPhase[k] += Note(a[k], 2) * dt;
                    _padPhase[k + 3] += Note(b[k], 2) * 1.002 * dt;
                    pad += System.Math.Sin(TwoPi * _padPhase[k]) * (1 - _chordMix) + System.Math.Sin(TwoPi * _padPhase[k + 3]) * _chordMix;
                }
                pad *= 0.12 * padLevel * (0.8 + 0.2 * System.Math.Sin(TwoPi * _t / 7.0));

                // ── Dysonans narastający ──
                _swellPhase1 += Note(6, 2) * dt;  // tryton
                _swellPhase2 += Note(1, 3) * dt;  // mała sekunda wyżej
                double shimmer = 1 + 0.3 * System.Math.Sin(TwoPi * _t * 5.3);
                double swell = (System.Math.Sin(TwoPi * _swellPhase1) + 0.6 * Saw(_swellPhase2) * 0.4) * _tension * _tension * 0.18 * shimmer * tensionLevel;

                // ── Uderzenie po nieudanym pomiarze ──
                double hit = 0;
                if (_hit > 0.0005)
                {
                    _hitPhase += (Note(0, -1) * (1 + _hit)) * dt;
                    hit = System.Math.Sin(TwoPi * _hitPhase) * _hit * 0.8;
                    _hit *= 1 - dt * 1.6;
                }

                // ── Dzwoneczki ──
                double bellL = 0, bellR = 0;
                for (int k = 0; k < MaxBells; k++)
                {
                    if (_bells[k].Amp < 0.0005) continue;
                    _bells[k].Phase += _bells[k].Freq * dt;
                    _bells[k].Phase2 += _bells[k].Freq * 2.76 * dt; // nieharmoniczna składowa = dzwonek
                    double s = (System.Math.Sin(TwoPi * _bells[k].Phase) + 0.3 * System.Math.Sin(TwoPi * _bells[k].Phase2)) * _bells[k].Amp;
                    _bells[k].Amp *= 1 - dt * _bells[k].Decay;
                    bellL += s * (1 - _bells[k].Pan);
                    bellR += s * _bells[k].Pan;
                }
                bellL *= 0.22 * bellLevel;
                bellR *= 0.22 * bellLevel;

                // ── Echo (różne czasy L/P = przestrzeń) ──
                float echoL = _delayL[_delayPos % _delayL.Length];
                float echoR = _delayR[_delayPos % _delayR.Length];
                _delayL[_delayPos % _delayL.Length] = (float)(bellL + echoR * 0.45);
                _delayR[_delayPos % _delayR.Length] = (float)(bellR + echoL * 0.45);
                _delayPos++;
                if (_delayPos > 1 << 30) _delayPos = 0;

                double mono = drone + pad + swell + hit;
                float left = (float)System.Math.Tanh((mono + bellL + echoL * 0.6) * _volume);
                float right = (float)System.Math.Tanh((mono + bellR + echoR * 0.6) * _volume);

                if (channels == 1) data[i] += (left + right) * 0.5f;
                else
                {
                    data[i] += left;
                    data[i + 1] += right;
                    for (int c = 2; c < channels; c++) data[i + c] += (left + right) * 0.5f;
                }
            }
        }

        private void SpawnBell(int semitone, int octave, double amp, bool major = false)
        {
            for (int k = 0; k < MaxBells; k++)
            {
                if (_bells[k].Amp >= 0.0005) continue;
                _bells[k] = new Bell
                {
                    Freq = Note(semitone, octave) * (major ? 1 : 1 + (Rand() - 0.5) * 0.004),
                    Amp = amp,
                    Decay = 0.9 + Rand() * 0.8,
                    Pan = (float)(0.2 + Rand() * 0.6),
                };
                return;
            }
        }

        private static double Saw(double phase) => 2 * (phase - System.Math.Floor(phase + 0.5));
    }
}
