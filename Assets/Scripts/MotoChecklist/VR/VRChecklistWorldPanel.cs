using System.Text;
using TMPro;
using UnityEngine;

namespace MotoChecklist
{
    /// <summary>
    /// Painel World Space que mostra o status do checklist quando o jogador pega um objeto.
    /// O painel aparece flutuando na frente do jogador (ou preso ao pulso/controle).
    ///
    /// Modo de uso:
    ///   1. Crie um Canvas (World Space) com um TMP_Text dentro.
    ///   2. Adicione este script ao Canvas.
    ///   3. Arraste o ChecklistManager e o TMP_Text no Inspector.
    ///   4. O VRGrabChecklistItem chama ShowPanel() automaticamente ao pegar um objeto.
    ///
    /// O painel pode ser configurado para:
    ///   - Seguir a camera (floatInFrontOfCamera = true)
    ///   - Ficar preso a um transform especifico (ex.: pulso do controle)
    /// </summary>
    public class VRChecklistWorldPanel : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private ChecklistManager manager;
        [SerializeField] private TMP_Text checklistText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text scoreText;

        [Header("Comportamento")]
        [Tooltip("Tempo em segundos que o painel fica visivel apos ser mostrado.")]
        [SerializeField] private float displayDuration = 5f;

        [Tooltip("Se verdadeiro, o painel flutua na frente da camera do jogador.")]
        [SerializeField] private bool floatInFrontOfCamera = true;

        [Tooltip("Distancia do painel em relacao a camera.")]
        [SerializeField] private float distanceFromCamera = 1.5f;

        [Tooltip("Offset vertical do painel (positivo = acima do centro da visao).")]
        [SerializeField] private float verticalOffset = -0.2f;

        [Tooltip("Se definido, o painel sera filho deste transform (ex.: pulso do controle). Ignora floatInFrontOfCamera.")]
        [SerializeField] private Transform attachPoint;

        [Header("Aparencia")]
        [SerializeField] private string panelTitle = "Checklist da Moto";
        [SerializeField] private string checkedSymbol = "<color=#4CD964>✓</color> ";
        [SerializeField] private string uncheckedSymbol = "<color=#FF3B30>☐</color> ";
        [SerializeField] private Color checkedTextColor = new Color(0.6f, 0.9f, 0.6f);
        [SerializeField] private Color uncheckedTextColor = Color.white;

        [Header("Animacao")]
        [SerializeField] private float fadeSpeed = 3f;

        private float hideTimer;
        private bool isVisible;
        private CanvasGroup canvasGroup;
        private Canvas canvas;
        private Camera playerCamera;

        private readonly StringBuilder sb = new StringBuilder();

        void Awake()
        {
            canvas = GetComponent<Canvas>();
            canvasGroup = GetComponent<CanvasGroup>();

            if (canvasGroup == null)
                canvasGroup = gameObject.AddComponent<CanvasGroup>();

            // Comeca invisivel
            canvasGroup.alpha = 0f;
            isVisible = false;

            playerCamera = Camera.main;
        }

        void Start()
        {
            if (manager != null)
            {
                manager.OnStateChanged += RefreshContent;
                manager.OnFinished += HandleFinished;
                manager.OnReset += HandleReset;
            }

            if (titleText != null)
                titleText.text = panelTitle;

            RefreshContent();
        }

        void OnDestroy()
        {
            if (manager != null)
            {
                manager.OnStateChanged -= RefreshContent;
                manager.OnFinished -= HandleFinished;
                manager.OnReset -= HandleReset;
            }
        }

        void LateUpdate()
        {
            // Posicionamento
            if (isVisible && floatInFrontOfCamera && attachPoint == null)
            {
                FollowCamera();
            }

            // Fade in/out
            UpdateVisibility();
        }

        /// <summary>
        /// Chamado pelo VRGrabChecklistItem quando o jogador pega um objeto.
        /// </summary>
        public void ShowPanel()
        {
            isVisible = true;
            hideTimer = displayDuration;
            RefreshContent();

            // Posiciona imediatamente na frente da camera
            if (floatInFrontOfCamera && attachPoint == null)
            {
                PositionInFrontOfCamera();
            }
        }

        /// <summary>
        /// Esconde o painel imediatamente.
        /// </summary>
        public void HidePanel()
        {
            isVisible = false;
        }

        /// <summary>
        /// Mostra o painel indefinidamente (sem timer). Util para resultado final.
        /// </summary>
        public void ShowPanelPermanent()
        {
            isVisible = true;
            hideTimer = float.MaxValue;
            RefreshContent();

            if (floatInFrontOfCamera && attachPoint == null)
                PositionInFrontOfCamera();
        }

        private void RefreshContent()
        {
            if (manager == null || checklistText == null) return;

            sb.Clear();

            foreach (var group in ChecklistManager.AllGroups)
            {
                bool done = manager.IsGroupCompleted(group);
                string label = manager.GetLabel(group);
                string symbol = done ? checkedSymbol : uncheckedSymbol;
                string colorHex = done
                    ? ColorUtility.ToHtmlStringRGB(checkedTextColor)
                    : ColorUtility.ToHtmlStringRGB(uncheckedTextColor);

                sb.AppendLine($"{symbol}<color=#{colorHex}>{label}</color>");
            }

            checklistText.text = sb.ToString();

            if (scoreText != null)
                scoreText.text = $"Pontuacao: {manager.Score}/{manager.MaxScore}";
        }

        private void HandleFinished(ChecklistResult result)
        {
            ShowPanelPermanent();
        }

        private void HandleReset()
        {
            RefreshContent();
            HidePanel();
        }

        private void UpdateVisibility()
        {
            if (isVisible)
            {
                hideTimer -= Time.deltaTime;
                if (hideTimer <= 0f)
                {
                    isVisible = false;
                }

                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 1f, fadeSpeed * Time.deltaTime);
            }
            else
            {
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 0f, fadeSpeed * Time.deltaTime);
            }

            // Desativa interacao quando invisivel
            canvasGroup.interactable = canvasGroup.alpha > 0.01f;
            canvasGroup.blocksRaycasts = canvasGroup.alpha > 0.01f;
        }

        private void FollowCamera()
        {
            if (playerCamera == null)
            {
                playerCamera = Camera.main;
                if (playerCamera == null) return;
            }

            // Suaviza a posicao para nao ficar grudado na camera
            Vector3 targetPos = GetTargetPosition();
            Quaternion targetRot = GetTargetRotation();

            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 5f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 5f);
        }

        private void PositionInFrontOfCamera()
        {
            if (playerCamera == null)
            {
                playerCamera = Camera.main;
                if (playerCamera == null) return;
            }

            transform.position = GetTargetPosition();
            transform.rotation = GetTargetRotation();
        }

        private Vector3 GetTargetPosition()
        {
            Vector3 forward = playerCamera.transform.forward;
            forward.y = 0f; // Mantém horizontal
            if (forward.sqrMagnitude < 0.001f)
                forward = playerCamera.transform.forward;
            forward.Normalize();

            return playerCamera.transform.position
                   + forward * distanceFromCamera
                   + Vector3.up * verticalOffset;
        }

        private Quaternion GetTargetRotation()
        {
            Vector3 lookDir = transform.position - playerCamera.transform.position;
            lookDir.y = 0f;
            if (lookDir.sqrMagnitude < 0.001f)
                lookDir = playerCamera.transform.forward;

            return Quaternion.LookRotation(lookDir.normalized, Vector3.up);
        }
    }
}
