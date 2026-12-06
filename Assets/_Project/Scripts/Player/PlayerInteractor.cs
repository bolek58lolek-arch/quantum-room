using System;
using UnityEngine;

namespace QuantumRoom.Player
{
    /// <summary>
    /// Promień ze środka kamery wykrywa obiekty <see cref="IInteractable"/> w zasięgu ręki.
    /// Klawisz interakcji wywołuje Interact() na wskazanym obiekcie.
    /// </summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private float range = 3.5f;
        [Tooltip("Pomoc w celowaniu: gdy promień nie trafi w obiekt interaktywny, szukamy najbliższego w tym promieniu wokół celownika.")]
        [SerializeField] private float assistRadius = 0.25f;
        [SerializeField] private LayerMask layerMask = ~0;

        private readonly RaycastHit[] _hits = new RaycastHit[24];

        private bool _interactionEnabled = true;

        public IInteractable Current { get; private set; }
        public event Action<IInteractable> FocusChanged;

        public bool InteractionEnabled
        {
            get => _interactionEnabled;
            set
            {
                _interactionEnabled = value;
                if (!value) SetCurrent(null);
            }
        }

        private void Awake()
        {
            if (input == null) input = GetComponent<PlayerInputReader>();
            if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>();
            range = Mathf.Max(range, 3.5f); // sceny zbudowane wcześniej mają zapisane 2,5 m
        }

        private void Update()
        {
            if (!_interactionEnabled) return;

            SetCurrent(FindTarget());

            if (Current != null && input.InteractPressed)
                Current.Interact(this);
        }

        private IInteractable FindTarget()
        {
            Transform cam = viewCamera.transform;
            var ray = new Ray(cam.position, cam.forward);

            // 1. Dokładny promień ze środka ekranu
            float blockDistance = range;
            if (Physics.Raycast(ray, out RaycastHit hit, range, layerMask, QueryTriggerInteraction.Ignore))
            {
                var direct = hit.collider.GetComponentInParent<IInteractable>();
                if (direct != null && direct.CanInteract) return direct;
                blockDistance = hit.distance; // coś zasłania – nie szukamy za ścianą
            }

            // 2. Strefy interakcji (collidery-wyzwalacze, np. wysoka strefa wokół kartki na podłodze):
            //    nie blokują ruchu ani promienia, ale da się w nie trafić z wysokości wzroku.
            int zoneCount = Physics.RaycastNonAlloc(ray, _hits, range, layerMask, QueryTriggerInteraction.Collide);
            IInteractable zoneTarget = null;
            float zoneDistance = float.MaxValue;
            for (int i = 0; i < zoneCount; i++)
            {
                if (!_hits[i].collider.isTrigger || _hits[i].distance > blockDistance + 0.05f) continue;
                var candidate = _hits[i].collider.GetComponentInParent<IInteractable>();
                if (candidate == null || !candidate.CanInteract || _hits[i].distance >= zoneDistance) continue;
                zoneTarget = candidate;
                zoneDistance = _hits[i].distance;
            }
            if (zoneTarget != null) return zoneTarget;

            // 3. Pomoc w celowaniu: najbliższy osi celownika obiekt interaktywny w „grubym” promieniu
            if (assistRadius <= 0f) return null;
            int count = Physics.SphereCastNonAlloc(ray, assistRadius, _hits, range, layerMask, QueryTriggerInteraction.Ignore);
            IInteractable best = null;
            float bestOffset = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var candidate = _hits[i].collider.GetComponentInParent<IInteractable>();
                if (candidate == null || !candidate.CanInteract) continue;

                // Collider nachodzący na początek promienia zwraca distance = 0 i pusty punkt – bierzemy najbliższy punkt collidera.
                Vector3 point = _hits[i].distance > 0f ? _hits[i].point : _hits[i].collider.ClosestPoint(ray.origin + ray.direction * 0.5f);
                Vector3 toPoint = point - ray.origin;
                float along = Vector3.Dot(toPoint, ray.direction);
                if (along < 0f || along > blockDistance + 0.35f) continue;

                float offset = Vector3.Cross(ray.direction, toPoint).magnitude; // odległość od osi celownika
                if (offset < bestOffset)
                {
                    bestOffset = offset;
                    best = candidate;
                }
            }
            return best;
        }

        private void SetCurrent(IInteractable target)
        {
            if (ReferenceEquals(Current, target)) return;
            Current = target;
            FocusChanged?.Invoke(target);
        }
    }
}
