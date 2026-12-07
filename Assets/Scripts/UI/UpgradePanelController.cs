using AstralGuardians.Gameplay;
using AstralGuardians.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AstralGuardians.UI
{
    public class UpgradePanelController : MonoBehaviour
    {
        [Header("패널 레이아웃 (타워 반대편 자동 배치)")]
        [SerializeField] private RectTransform panelRect;
        [SerializeField] private TextMeshProUGUI towerTitleText;
        [SerializeField] private TextMeshProUGUI popCountText;
        [SerializeField] private TextMeshProUGUI targetPriorityText;
        [SerializeField] private TextMeshProUGUI sellAmountText;

        [Header("3경로 업그레이드 버튼 (0:상단, 1:중단, 2:하단)")]
        [SerializeField] private Button[] pathButtons = new Button[3];
        [SerializeField] private TextMeshProUGUI[] pathCostTexts = new TextMeshProUGUI[3];
        [SerializeField] private GameObject[] lockOverlays = new GameObject[3];

        private TowerController _selectedTower;

        private void OnEnable() => LocalizationManager.OnLanguageChanged += RefreshUI;
        private void OnDisable() => LocalizationManager.OnLanguageChanged -= RefreshUI;

        public void OpenForTower(TowerController tower, Vector3 screenPos)
        {
            _selectedTower = tower;
            gameObject.SetActive(true);

            bool towerOnRight = screenPos.x > Screen.width * 0.5f;
            panelRect.anchorMin = towerOnRight ? new Vector2(0f, 0f) : new Vector2(1f, 0f);
            panelRect.anchorMax = towerOnRight ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
            panelRect.pivot = towerOnRight ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;

            RefreshUI();
        }

        public void RefreshUI()
        {
            if (_selectedTower == null || LocalizationManager.Instance == null) return;

            var loc = LocalizationManager.Instance;
            towerTitleText.text = loc.GetText(_selectedTower.towerNameKey);
            popCountText.text = $"Pops: {_selectedTower.PopCount:N0}";
            sellAmountText.text = $"{loc.GetText("UI_BTN_SELL")} +${_selectedTower.GetSellRefund():N0}";

            string targetKey = $"UI_TARGET_{_selectedTower.Priority.ToString().ToUpper()}";
            targetPriorityText.text = loc.GetText(targetKey);

            for (int i = 0; i < 3; i++)
            {
                bool locked = _selectedTower.IsPathLocked(i);
                lockOverlays[i].SetActive(locked && _selectedTower.pathTiers[i] < 5);
                pathButtons[i].interactable = !locked;

                if (_selectedTower.pathTiers[i] >= 5)
                    pathCostTexts[i].text = "MAX";
                else if (locked)
                    pathCostTexts[i].text = loc.GetText("UI_LOCKED_PATH");
                else
                    pathCostTexts[i].text = $"{loc.GetText("UI_BTN_UPGRADE")} ${_selectedTower.nextUpgradeCosts[i]:N0}";
            }
        }

        public void OnClickUpgradePath(int pathIndex)
        {
            if (_selectedTower != null && _selectedTower.TryUpgradePath(pathIndex))
                RefreshUI();
        }

        public void OnClickCycleTarget(int dir)
        {
            if (_selectedTower != null)
            {
                _selectedTower.CycleTargetPriority(dir);
                RefreshUI();
            }
        }

        public void OnClickSell()
        {
            if (_selectedTower != null)
            {
                _selectedTower.SellTower();
                gameObject.SetActive(false);
            }
        }
    }
}
