using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;

namespace Scritps
{
    public class GameOverController : MonoBehaviour
    {
        private VisualElement _overlay;
        private Label _resultLabel;
        private Button _menuButton;
        private IGameLoop _gameLoop;

        private void Awake()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _overlay = root.Q<VisualElement>("overlay");
            _resultLabel = root.Q<Label>("ResultLabel");
            _menuButton = root.Q<Button>("MenuButton");

            if (_menuButton != null)
            {
                _menuButton.clicked += OnMenuButtonClicked;
            }
        }

        private void Start()
        {
            _gameLoop = ServiceLocator.Get<IGameLoop>();
            if (_gameLoop != null)
            {
                _gameLoop.GameOverChanged += OnGameOver;
            }
        }

        private void OnDestroy()
        {
            if (_gameLoop != null)
            {
                _gameLoop.GameOverChanged -= OnGameOver;
            }
        }

        private void OnGameOver(bool isVictory)
        {
            if (_overlay != null)
            {
                _overlay.RemoveFromClassList("hidden");
            }

            if (_resultLabel != null)
            {
                _resultLabel.text = isVictory ? "VICTORY" : "DEFEAT";
                _resultLabel.AddToClassList(isVictory ? "victory" : "defeat");
            }
        }

        private void OnMenuButtonClicked()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }
    }
}
