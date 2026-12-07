using UnityEngine;
using UnityEngine.Events;

namespace AstralGuardians.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("초기 게임 설정")]
        [SerializeField] private int startingLives = 150;
        [SerializeField] private int startingGold = 650;
        [SerializeField] private int totalWaves = 80;

        [Header("노코드(Inspector) 연동 이벤트")]
        public UnityEvent<int> onGoldChanged;
        public UnityEvent<int> onLivesChanged;
        public UnityEvent<int, int> onWaveChanged;
        public UnityEvent onGameOver;
        public UnityEvent onStageClear;

        public int CurrentLives { get; private set; }
        public int CurrentGold { get; private set; }
        public int CurrentWave { get; private set; } = 1;
        public int TotalWaves => totalWaves;
        public bool IsFastForward { get; private set; }
        public bool IsPaused { get; private set; }
        public bool IsStageClear { get; private set; }
        public bool IsStageFailed { get; private set; }
        public bool IsFinished => IsStageClear || IsStageFailed;

        internal void ConfigureStage(int lives, int gold, int waveCount)
        {
            CurrentLives = lives;
            CurrentGold = gold;
            totalWaves = waveCount;
        }

        internal void CompleteStage()
        {
            if (IsFinished) return;
            IsStageClear = true;
            onStageClear?.Invoke();
        }

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            CurrentLives = startingLives;
            CurrentGold = startingGold;
        }

        private void Start()
        {
            onLivesChanged?.Invoke(CurrentLives);
            onGoldChanged?.Invoke(CurrentGold);
            onWaveChanged?.Invoke(CurrentWave, totalWaves);
        }

        public void AddGold(int amount)
        {
            CurrentGold += amount;
            onGoldChanged?.Invoke(CurrentGold);
        }

        public bool TrySpendGold(int amount)
        {
            if (CurrentGold < amount) return false;
            CurrentGold -= amount;
            onGoldChanged?.Invoke(CurrentGold);
            return true;
        }

        public void TakeCoreDamage(int damage)
        {
            if (IsFinished) return;
            CurrentLives = Mathf.Max(0, CurrentLives - damage);
            onLivesChanged?.Invoke(CurrentLives);

            if (CurrentLives <= 0) FailStage();
        }

        internal void FailStage()
        {
            if (IsFinished) return;
            IsStageFailed = true;
            Time.timeScale = 0f;
            onGameOver?.Invoke();
        }

        public void AdvanceWave(int nextWave)
        {
            CurrentWave = nextWave;
            onWaveChanged?.Invoke(CurrentWave, totalWaves);
            if (CurrentWave > totalWaves)
                onStageClear?.Invoke();
        }

        public void ToggleFastForward()
        {
            if (IsPaused || IsFinished) return;
            IsFastForward = !IsFastForward;
            Time.timeScale = IsFastForward ? 2.0f : 1.0f;
        }

        public void SetPaused(bool pause)
        {
            if (IsFinished) return;
            IsPaused = pause;
            Time.timeScale = pause ? 0f : (IsFastForward ? 2.0f : 1.0f);
        }
    }
}
