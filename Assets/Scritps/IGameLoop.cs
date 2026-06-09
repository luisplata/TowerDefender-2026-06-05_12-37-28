using System;

namespace Scritps
{
    public interface IGameLoop
    {
        float Money { get; }
        bool IsGameOver { get; }
        void AddMoney(float amount);
        bool SpendMoney(float amount);
        void SetGameOver();
        event Action<float> MoneyChanged;
    }
}
