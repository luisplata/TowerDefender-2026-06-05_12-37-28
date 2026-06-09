using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Scritps
{
    public class HudController : MonoBehaviour
    {
        [SerializeField] private VisualTreeAsset hudUxml;

        private UIDocument _uiDocument;
        private VisualElement _root;
        private Label _goldLabel;
        private Label _healthLabel;

        private IGameLoop _gameLoop;
        private ICastilloHealth _castilloHealth;

        private void Awake()
        {
            // Self-creating: add UIDocument if missing
            _uiDocument = GetComponent<UIDocument>();
            if (_uiDocument == null)
            {
                _uiDocument = gameObject.AddComponent<UIDocument>();
                if (hudUxml != null)
                    _uiDocument.visualTreeAsset = hudUxml;
            }

            _root = _uiDocument.rootVisualElement;
            _goldLabel = _root.Q<Label>("GoldLabel");
            _healthLabel = _root.Q<Label>("HealthLabel");
        }

        private void Start()
        {
            // Resolver servicios después de que todos los Awake() se ejecutaron
            _gameLoop = ServiceLocator.Get<IGameLoop>();
            _castilloHealth = ServiceLocator.Get<ICastilloHealth>();

            // Subscribe to events
            if (_gameLoop != null)
            {
                _gameLoop.MoneyChanged += OnMoneyChanged;
                UpdateGoldLabel(_gameLoop.Money);
            }

            if (_castilloHealth != null)
            {
                _castilloHealth.HealthChanged += OnHealthChanged;
                UpdateHealthLabel(_castilloHealth.CurrentHealth, _castilloHealth.MaxHealth);
            }
        }

        private void OnDestroy()
        {
            if (_gameLoop != null)
                _gameLoop.MoneyChanged -= OnMoneyChanged;

            if (_castilloHealth != null)
                _castilloHealth.HealthChanged -= OnHealthChanged;
        }

        private void OnMoneyChanged(float newBalance)
        {
            UpdateGoldLabel(newBalance);
        }

        private void OnHealthChanged(float newHealth)
        {
            if (_castilloHealth != null)
                UpdateHealthLabel(newHealth, _castilloHealth.MaxHealth);
        }

        private void UpdateGoldLabel(float value)
        {
            if (_goldLabel != null)
                _goldLabel.text = $"Gold: {value}";
        }

        private void UpdateHealthLabel(float current, float max)
        {
            if (_healthLabel != null)
                _healthLabel.text = $"Health: {current}/{max}";
        }
    }
}
