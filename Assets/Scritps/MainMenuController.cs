using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;

namespace Scritps
{
    public class MainMenuController : MonoBehaviour
    {
        private void Awake()
        {
            Time.timeScale = 1f;
            var root = GetComponent<UIDocument>().rootVisualElement;
            var startButton = root.Q<Button>("StartButton");
            
            if (startButton != null)
            {
                startButton.clicked += OnStartButtonClicked;
            }
        }

        private void OnStartButtonClicked()
        {
            SceneManager.LoadScene("SampleScene");
        }
    }
}
