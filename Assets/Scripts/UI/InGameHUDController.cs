using AstralGuardians.Core;
using AstralGuardians.Gameplay;
using AstralGuardians.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AstralGuardians.UI
{
    public class InGameHUDController : MonoBehaviour
    {
        [Header("상단 자원 HUD")]
        [SerializeField] private TextMeshProUGUI livesText;
        [SerializeField] private TextMeshProUGUI goldText;
        [SerializeField] private TextMeshProUGUI waveText;

        [Header("좌측 하단 영웅 스킬 쿨타임 오버레이 (Radial 360)")]
        [SerializeField] private Image skill1CooldownFill;
        [SerializeField] private Image skill2CooldownFill;

        private void OnEnable()
        {
            LocalizationManager.OnLanguageChanged += RefreshWaveLabel;
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= RefreshWaveLabel;
        }

        public void UpdateLivesDisplay(int lives)
        {
            if (livesText != null) livesText.text = lives.ToString("N0");
        }

        public void UpdateGoldDisplay(int gold)
        {
            if (goldText != null) goldText.text = gold.ToString("N0");
        }

        public void UpdateWaveDisplay(int current, int total)
        {
            if (waveText != null && LocalizationManager.Instance != null)
                waveText.text = LocalizationManager.Instance.GetText("UI_HUD_WAVE", current, total);
        }

        public void UpdateSkill1Cooldown(float ratio)
        {
            if (skill1CooldownFill != null) skill1CooldownFill.fillAmount = ratio;
        }

        public void UpdateSkill2Cooldown(float ratio)
        {
            if (skill2CooldownFill != null) skill2CooldownFill.fillAmount = ratio;
        }

        private void RefreshWaveLabel()
        {
            if (GameManager.Instance != null)
                UpdateWaveDisplay(GameManager.Instance.CurrentWave, GameManager.Instance.TotalWaves);
        }
    }
}
