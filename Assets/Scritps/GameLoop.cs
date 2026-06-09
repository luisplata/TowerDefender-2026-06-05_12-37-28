using UnityEngine;

namespace Scritps
{
    public class GameLoop : MonoBehaviour, IGameLoop
    {
        [SerializeField] private float initialMoney = 100f;

        public float Money { get; private set; }
        public bool IsGameOver { get; private set; }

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
        }

        public bool SpendMoney(float amount)
        {
            if (IsGameOver || Money < amount) return false;
            Money -= amount;
            return true;
        }

        public void SetGameOver()
        {
            IsGameOver = true;
        }
    }
}
