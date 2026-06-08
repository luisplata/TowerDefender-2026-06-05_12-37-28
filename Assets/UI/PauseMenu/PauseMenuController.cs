using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.InputSystem;

namespace TowerDefender.UI
{
    public class PauseMenuController : MonoBehaviour
    {
        private UIDocument _uiDocument;
        private VisualElement _root;
        private Button _resumeButton;
        private Button _quitButton;

        private bool _isPaused = false;

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
            _root = _uiDocument.rootVisualElement;

            // Initially hide the menu
            _root.style.display = DisplayStyle.None;

            _resumeButton = _root.Q<Button>("resumeButton");
            _quitButton = _root.Q<Button>("quitButton");

            _resumeButton.clicked += ResumeGame;
            _quitButton.clicked += QuitGame;
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (_isPaused)
                {
                    ResumeGame();
                }
                else
                {
                    PauseGame();
                }
            }
        }

        public void PauseGame()
        {
            _isPaused = true;
            _root.style.display = DisplayStyle.Flex;
            Time.timeScale = 0f;
            
            // Unlock cursor
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
        }

        public void ResumeGame()
        {
            _isPaused = false;
            _root.style.display = DisplayStyle.None;
            Time.timeScale = 1f;
        }

        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

