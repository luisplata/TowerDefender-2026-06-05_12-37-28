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
        private Label _waveLabel;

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
            _waveLabel = _root.Q<Label>("WaveLabel");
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
                _gameLoop.WaveChanged += OnWaveChanged;
                UpdateGoldLabel(_gameLoop.Money);
                UpdateWaveLabel(_gameLoop.CurrentWave, _gameLoop.TotalWaves);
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
            {
                _gameLoop.MoneyChanged -= OnMoneyChanged;
                _gameLoop.WaveChanged -= OnWaveChanged;
            }

            if (_castilloHealth != null)
                _castilloHealth.HealthChanged -= OnHealthChanged;
        }

        private void OnMoneyChanged(float newBalance)
        {
            UpdateGoldLabel(newBalance);
        }

        private void OnWaveChanged(int current, int total)
        {
            UpdateWaveLabel(current, total);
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

        private void UpdateWaveLabel(int current, int total)
        {
            if (_waveLabel != null)
                _waveLabel.text = $"Wave: {current} / {total}";
        }
    }
}
