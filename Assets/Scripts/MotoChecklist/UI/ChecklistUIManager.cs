using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MotoChecklist
{
    // Sincroniza a UI Screen-Space-Overlay com o estado do ChecklistManager.
    public class ChecklistUIManager : MonoBehaviour
    {
        [System.Serializable]
        public class GroupLine
        {
            public ChecklistGroup group;
            public TMP_Text label;
        }

        [Header("Referência principal")]
        [SerializeField] private ChecklistManager manager;

        [Header("HUD superior")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text instructionText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text feedbackText;

        [Header("Linhas do checklist (uma por grupo)")]
        [SerializeField] private List<GroupLine> lines = new List<GroupLine>();
        [SerializeField] private string checkedPrefix = "<color=#4CD964>✓</color> ";
        [SerializeField] private string uncheckedPrefix = "<color=#BBBBBB>☐</color> ";
        [SerializeField] private Color checkedColor = new Color(0.3f, 0.85f, 0.3f);
        [SerializeField] private Color uncheckedColor = Color.white;

        [Header("Botões")]
        [SerializeField] private Button driveButton;
        [SerializeField] private Button restartButton;

        [Header("Painel de resultado")]
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private TMP_Text resultTitleText;
        [SerializeField] private TMP_Text resultScoreText;
        [SerializeField] private TMP_Text resultCompletedListText;
        [SerializeField] private TMP_Text resultPendingListText;
        [SerializeField] private TMP_Text resultFinalMessageText;

        [Header("Textos fixos")]
        [SerializeField] private string titleString = "Checklist da Moto";
        [SerializeField] private string instructionString = "Verifique os itens antes de sair de casa.";
        [SerializeField] private string resultTitleString = "Resultado do Checklist";

        [Header("Cursor (modo FPS)")]
        [Tooltip("Se verdadeiro: destrava o cursor ao mostrar o painel de resultado e trava de volta ao resetar.")]
        [SerializeField] private bool controlCursorOnFinish = true;

        void Start()
        {
            if (titleText != null) titleText.text = titleString;
            if (instructionText != null) instructionText.text = instructionString;
            if (resultTitleText != null) resultTitleText.text = resultTitleString;
            if (resultPanel != null) resultPanel.SetActive(false);
            if (feedbackText != null) feedbackText.text = string.Empty;

            if (manager != null)
            {
                manager.OnStateChanged += HandleStateChanged;
                manager.OnFeedback += HandleFeedback;
                manager.OnFinished += HandleFinished;
                manager.OnReset += HandleReset;
            }

            if (driveButton != null)
            {
                driveButton.onClick.RemoveAllListeners();
                driveButton.onClick.AddListener(OnDriveClicked);
            }
            if (restartButton != null)
            {
                restartButton.onClick.RemoveAllListeners();
                restartButton.onClick.AddListener(OnRestartClicked);
            }

            RefreshChecklist();
        }

        void OnDestroy()
        {
            if (manager == null) return;
            manager.OnStateChanged -= HandleStateChanged;
            manager.OnFeedback -= HandleFeedback;
            manager.OnFinished -= HandleFinished;
            manager.OnReset -= HandleReset;
        }

        // ---------- Botões ----------
        private void OnDriveClicked()
        {
            if (manager != null) manager.FinishChecklist();
        }

        private void OnRestartClicked()
        {
            if (manager != null) manager.ResetChecklist();
        }

        // ---------- Handlers do ChecklistManager ----------
        private void HandleStateChanged() => RefreshChecklist();
        private void HandleFeedback(string msg)
        {
            if (feedbackText != null) feedbackText.text = msg;
        }

        private void HandleFinished(ChecklistResult result)
        {
            ShowResult(result);
            if (driveButton != null) driveButton.interactable = false;
            if (controlCursorOnFinish)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void HandleReset()
        {
            if (resultPanel != null) resultPanel.SetActive(false);
            if (feedbackText != null) feedbackText.text = string.Empty;
            if (driveButton != null) driveButton.interactable = true;
            if (controlCursorOnFinish)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        // ---------- Render ----------
        private void RefreshChecklist()
        {
            if (manager == null) return;
            foreach (var line in lines)
            {
                if (line.label == null) continue;
                bool done = manager.IsGroupCompleted(line.group);
                line.label.text = (done ? checkedPrefix : uncheckedPrefix) + manager.GetLabel(line.group);
                line.label.color = done ? checkedColor : uncheckedColor;
            }
            if (scoreText != null)
                scoreText.text = $"Pontuação: {manager.Score}/{manager.MaxScore}";
        }

        private void ShowResult(ChecklistResult result)
        {
            if (resultPanel != null) resultPanel.SetActive(true);

            if (resultScoreText != null)
            {
                resultScoreText.text =
                    $"Pontuação final: <b>{result.Score}/{result.MaxScore}</b>\n" +
                    $"Itens concluídos: {result.CompletedCount}/{result.TotalGroups}\n" +
                    $"Itens pendentes: {result.PendingCount}/{result.TotalGroups}";
            }

            if (resultCompletedListText != null)
                resultCompletedListText.text = BuildList("Itens concluídos:", result.CompletedLabels);

            if (resultPendingListText != null)
                resultPendingListText.text = BuildList("Itens pendentes:", result.PendingLabels);

            if (resultFinalMessageText != null)
                resultFinalMessageText.text = result.FinalMessage;
        }

        private static string BuildList(string title, List<string> items)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"<b>{title}</b>");
            if (items == null || items.Count == 0)
            {
                sb.AppendLine("• <i>(nenhum)</i>");
            }
            else
            {
                foreach (var s in items) sb.AppendLine("• " + s);
            }
            return sb.ToString();
        }
    }
}
