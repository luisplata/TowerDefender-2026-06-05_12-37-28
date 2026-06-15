using System;
using UnityEngine;

namespace Scritps
{
    public class GameLoop : MonoBehaviour, IGameLoop
    {
        [SerializeField] private float initialMoney = 100f;

        public float Money { get; private set; }
        public bool IsGameOver { get; private set; }
        public bool IsVictory { get; private set; }
        public int CurrentWave { get; private set; }
        public int TotalWaves { get; private set; }

        public event Action<float> MoneyChanged;
        public event Action<int, int> WaveChanged;
        public event Action<bool> GameOverChanged;

        private void Awake()
        {
            Money = initialMoney;
            ServiceLocator.Register<IGameLoop>(this);
        }

        private void OnDestroy()
        {
            ServiceLocator.Clear<IGameLoop>();
        }

        public void AddMoney(float amount)
        {
            if (IsGameOver) return;
            Money += amount;
            MoneyChanged?.Invoke(Money);
        }

        public bool SpendMoney(float amount)
        {
            if (IsGameOver || Money < amount) return false;
            Money -= amount;
            MoneyChanged?.Invoke(Money);
            return true;
        }

        public void UpdateWave(int current, int total)
        {
            CurrentWave = current;
            TotalWaves = total;
            WaveChanged?.Invoke(CurrentWave, TotalWaves);
        }

        public void SetGameOver()
        {
            if (IsGameOver) return;
            IsGameOver = true;
            Time.timeScale = 0f;
            GameOverChanged?.Invoke(false);
        }

        public void SetVictory()
        {
            if (IsGameOver) return;
            IsGameOver = true;
            IsVictory = true;
            Time.timeScale = 0f;
            GameOverChanged?.Invoke(true);
        }
    }
}
