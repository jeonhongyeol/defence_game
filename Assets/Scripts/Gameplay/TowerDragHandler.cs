using AstralGuardians.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AstralGuardians.Gameplay
{
    public class TowerDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("배치 타워 프리팹 및 비용")]
        [SerializeField] private GameObject towerPrefab;
        [SerializeField] private GameObject previewPrefab;
        [SerializeField] private int towerCost = 250;
        [SerializeField] private float footprintRadius = 0.65f;
        [SerializeField] private LayerMask blockedLayers;
        [SerializeField] private Vector3 mobileTouchOffset = new Vector3(0f, 1.15f, 0f);

        private GameObject _preview;
        private SpriteRenderer _previewRenderer;
        private Camera _cam;

        private void Awake() => _cam = Camera.main;

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (GameManager.Instance.CurrentGold < towerCost || previewPrefab == null) return;
            _preview = Instantiate(previewPrefab);
            _previewRenderer = _preview.GetComponentInChildren<SpriteRenderer>();
            UpdatePreview(eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_preview != null) UpdatePreview(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_preview == null) return;

            Vector3 pos = _preview.transform.position;
            if (CanPlaceAt(pos) && GameManager.Instance.TrySpendGold(towerCost))
            {
                Instantiate(towerPrefab, pos, Quaternion.identity);
            }

            Destroy(_preview);
            _preview = null;
        }

        private void UpdatePreview(Vector2 screenPos)
        {
            if (_cam == null) _cam = Camera.main;
            Vector3 world = _cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 10f));
            world.z = 0f;
            world += mobileTouchOffset;
            _preview.transform.position = world;

            if (_previewRenderer != null)
            {
                bool valid = CanPlaceAt(world);
                _previewRenderer.color = valid
                    ? new Color(0.2f, 0.9f, 0.4f, 0.55f)
                    : new Color(0.95f, 0.25f, 0.25f, 0.55f);
            }
        }

        private bool CanPlaceAt(Vector3 position)
        {
            if (Physics2D.OverlapCircle(position, footprintRadius, blockedLayers) != null)
                return false;

            foreach (var existing in TowerController.ActiveTowers)
            {
                if (Vector3.Distance(position, existing.transform.position) < footprintRadius * 1.8f)
                    return false;
            }
            return true;
        }
    }
}
