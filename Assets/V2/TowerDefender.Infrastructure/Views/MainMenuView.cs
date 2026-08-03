using System;
using TowerDefender.Infrastructure.Presenters;
using UnityEngine;
using UnityEngine.UIElements;

namespace TowerDefender.Infrastructure.Views
{
    /// <summary>
    /// UI Toolkit view for the Main Menu. Requires a UIDocument, finds the
    /// StartButton by name and raises StartedClicked when clicked. Thin view —
    /// no LoadScene, no timeScale (spec: those live in the adapter/bootstrapper).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MainMenuView : MonoBehaviour, IMainMenuView
    {
        private const string StartButtonName = "StartButton";
        private UIDocument _uiDocument;
        private Button _startButton;

        public event Action StartedClicked;

        private void OnEnable()
        {
            _uiDocument = GetComponent<UIDocument>();
            _startButton = _uiDocument.rootVisualElement.Q<Button>(StartButtonName);
            if (_startButton != null) _startButton.clicked += OnStartButtonClicked;
        }

        private void OnDisable()
        {
            if (_startButton != null) _startButton.clicked -= OnStartButtonClicked;
        }

        private void OnStartButtonClicked() => StartedClicked?.Invoke();
    }
}