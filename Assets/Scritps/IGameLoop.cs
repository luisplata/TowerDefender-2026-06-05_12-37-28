using System;

namespace Scritps
{
    public interface IGameLoop
    {
        float Money { get; }
        bool IsGameOver { get; }
        bool IsVictory { get; }
        int CurrentWave { get; }
        int TotalWaves { get; }
        void AddMoney(float amount);
        bool SpendMoney(float amount);
        void SetGameOver();
        void SetVictory();
        void UpdateWave(int current, int total);
        event Action<float> MoneyChanged;
        event Action<int, int> WaveChanged;
        event Action<bool> GameOverChanged;
    }
}
