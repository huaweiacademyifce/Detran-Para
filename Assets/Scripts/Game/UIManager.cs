using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PedestreSeguro
{
    // Atualiza textos e botões da HUD. Usa TextMeshProUGUI (TMP).
    public class UIManager : MonoBehaviour
    {
        [Header("Textos (TMP)")]
        [SerializeField] private TMP_Text missionText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text feedbackText;

        [Header("Botão de reiniciar")]
        [SerializeField] private Button restartButton;

        [Header("Referências")]
        [SerializeField] private MissionManager missionManager;

        void Start()
        {
            if (restartButton != null)
            {
                restartButton.onClick.RemoveAllListeners();
                restartButton.onClick.AddListener(OnRestartClicked);
            }
        }

        private void OnRestartClicked()
        {
            if (missionManager != null) missionManager.RestartLevel();
        }

        public void SetMission(string text)
        {
            if (missionText != null) missionText.text = text;
        }

        public void SetScore(int score)
        {
            if (scoreText != null) scoreText.text = $"Pontuação: {score}";
        }

        public void SetFeedback(string text)
        {
            if (feedbackText != null) feedbackText.text = text;
        }

        public void ClearFeedback()
        {
            if (feedbackText != null) feedbackText.text = string.Empty;
        }

        public void ShowRestartButton()
        {
            if (restartButton != null) restartButton.gameObject.SetActive(true);
        }

        public void HideRestartButton()
        {
            if (restartButton != null) restartButton.gameObject.SetActive(false);
        }
    }
}
