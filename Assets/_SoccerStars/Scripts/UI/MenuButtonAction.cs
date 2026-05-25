using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SoccerStars.UI
{
    [RequireComponent(typeof(Button))]
    public sealed class MenuButtonAction : MonoBehaviour
    {
        public enum MenuAction
        {
            LoadScene,
            QuitGame,
            ShowMessage
        }

        public MenuAction action = MenuAction.LoadScene;
        public string sceneName;
        public Text messageText;
        public string message = "Em breve";
        public float messageSeconds = 1.4f;

        Button _button;
        Coroutine _messageRoutine;

        void OnEnable()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(HandleClick);
        }

        void OnDisable()
        {
            if (_button != null)
                _button.onClick.RemoveListener(HandleClick);
        }

        void HandleClick()
        {
            switch (action)
            {
                case MenuAction.LoadScene:
                    if (!string.IsNullOrWhiteSpace(sceneName))
                        SceneManager.LoadScene(sceneName);
                    break;
                case MenuAction.QuitGame:
                    Application.Quit();
                    break;
                case MenuAction.ShowMessage:
                    if (messageText != null)
                    {
                        if (_messageRoutine != null)
                            StopCoroutine(_messageRoutine);
                        _messageRoutine = StartCoroutine(ShowMessageRoutine());
                    }
                    break;
            }
        }

        IEnumerator ShowMessageRoutine()
        {
            messageText.text = message;
            messageText.gameObject.SetActive(true);
            yield return new WaitForSeconds(messageSeconds);
            messageText.gameObject.SetActive(false);
            _messageRoutine = null;
        }
    }
}
