using System.Text;
using TMPro;
using UnityEngine;

namespace MotoChecklist
{
    /// <summary>
    /// Script único para VR: quando o controle toca um objeto do checklist,
    /// faz highlight no objeto e mostra o painel-checklist no POV do jogador.
    ///
    /// Setup:
    ///   1. Coloque este script na Main Camera (ou qualquer GO).
    ///   2. Arraste o ChecklistManager no campo "manager".
    ///   3. No controle VR: SphereCollider (isTrigger) + Rigidbody (isKinematic) + tag "GameController".
    ///   4. Os objetos do checklist já devem ter ChecklistItem + Collider.
    /// </summary>
    public class VRGrabChecklist : MonoBehaviour
    {
        [Header("Referências")]
        [SerializeField] private ChecklistManager manager;

        [Header("Detecção")]
        [Tooltip("Tag do collider-trigger do controle VR.")]
        [SerializeField] private string controllerTag = "GameController";

        [Header("Highlight")]
        [SerializeField] private Color highlightColor = new Color(0.4f, 0.75f, 1f, 1f);
        [SerializeField] private float highlightIntensity = 2f;

        [Header("Painel UI")]
        [Tooltip("Distância do painel em relação à câmera.")]
        [SerializeField] private float panelDistance = 2f;
        [SerializeField] private float panelVerticalOffset = -0.15f;
        [SerializeField] private float panelScale = 0.0018f;
        [SerializeField] private float displayDuration = 4f;
        [SerializeField] private float fadeSpeed = 4f;

        // UI gerada em runtime
        private Canvas worldCanvas;
        private CanvasGroup canvasGroup;
        private TMP_Text listText;
        private TMP_Text scoreText;
        private RectTransform panelRect;

        // Estado
        private float hideTimer;
        private bool panelVisible;
        private Camera cam;
        private readonly StringBuilder sb = new StringBuilder();

        // Highlight
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private Renderer lastHighlighted;
        private MaterialPropertyBlock propBlock;

        void Awake()
        {
            cam = Camera.main;
            propBlock = new MaterialPropertyBlock();
            BuildUI();
        }

        void Start()
        {
            if (manager != null)
            {
                manager.OnStateChanged += RefreshUI;
                manager.OnReset += OnReset;
            }
            RefreshUI();
        }

        void OnDestroy()
        {
            if (manager != null)
            {
                manager.OnStateChanged -= RefreshUI;
                manager.OnReset -= OnReset;
            }
        }

        void LateUpdate()
        {
            // Fade
            if (panelVisible)
            {
                hideTimer -= Time.deltaTime;
                if (hideTimer <= 0f) panelVisible = false;
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 1f, fadeSpeed * Time.deltaTime);
            }
            else
            {
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 0f, fadeSpeed * Time.deltaTime);
            }

            // Posicionar na frente da câmera
            if (canvasGroup.alpha > 0.01f)
                PositionPanel();
        }

        // ──────────── API pública (chamada pelos triggers) ────────────

        /// <summary>
        /// Coloque um TriggerRelay nos objetos OU chame este método de qualquer grab system.
        /// </summary>
        public void HandleGrab(ChecklistItem item, Renderer renderer)
        {
            if (item == null || item.AlreadyChecked) return;

            // Highlight
            ClearHighlight();
            ApplyHighlight(renderer);

            // Trigger checklist
            item.Trigger();

            // Mostra painel
            panelVisible = true;
            hideTimer = displayDuration;
            RefreshUI();
        }

        // ──────────── Trigger estático em cada objeto ────────────

        /// <summary>
        /// Componente-helper interno. Adicione-o aos objetos via código ou Inspector.
        /// </summary>
        [RequireComponent(typeof(ChecklistItem))]
        public class TriggerRelay : MonoBehaviour
        {
            private ChecklistItem item;
            private Renderer rend;
            private VRGrabChecklist owner;

            void Awake()
            {
                item = GetComponent<ChecklistItem>();
                rend = GetComponentInChildren<Renderer>();
                owner = FindFirstObjectByType<VRGrabChecklist>();
            }

            void OnTriggerEnter(Collider other)
            {
                if (owner == null) return;
                if (!other.CompareTag(owner.controllerTag)) return;
                owner.HandleGrab(item, rend);
            }
        }

        // ──────────── Highlight ────────────

        private void ApplyHighlight(Renderer rend)
        {
            if (rend == null) return;
            lastHighlighted = rend;
            rend.GetPropertyBlock(propBlock);
            propBlock.SetColor(EmissionColor, highlightColor * highlightIntensity);
            rend.SetPropertyBlock(propBlock);
        }

        private void ClearHighlight()
        {
            if (lastHighlighted == null) return;
            lastHighlighted.GetPropertyBlock(propBlock);
            propBlock.SetColor(EmissionColor, Color.black);
            lastHighlighted.SetPropertyBlock(propBlock);
            lastHighlighted = null;
        }

        // ──────────── UI ────────────

        private void RefreshUI()
        {
            if (manager == null || listText == null) return;

            sb.Clear();
            foreach (var group in ChecklistManager.AllGroups)
            {
                bool done = manager.IsGroupCompleted(group);
                string icon = done ? "<color=#4CD964>✓</color>" : "<color=#FF3B30>☐</color>";
                string label = manager.GetLabel(group);
                sb.AppendLine($"  {icon}  {label}");
            }
            listText.text = sb.ToString();

            if (scoreText != null)
                scoreText.text = $"{manager.Score} / {manager.MaxScore}  pts";
        }

        private void OnReset()
        {
            ClearHighlight();
            panelVisible = false;
            RefreshUI();
        }

        private void PositionPanel()
        {
            if (cam == null) { cam = Camera.main; if (cam == null) return; }

            Vector3 fwd = cam.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = cam.transform.forward;
            fwd.Normalize();

            Vector3 target = cam.transform.position + fwd * panelDistance + Vector3.up * panelVerticalOffset;

            worldCanvas.transform.position = Vector3.Lerp(worldCanvas.transform.position, target, Time.deltaTime * 6f);

            Vector3 look = worldCanvas.transform.position - cam.transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.001f)
                worldCanvas.transform.rotation = Quaternion.Slerp(
                    worldCanvas.transform.rotation,
                    Quaternion.LookRotation(look, Vector3.up),
                    Time.deltaTime * 6f);
        }

        // ──────────── Build do Canvas em runtime ────────────

        private void BuildUI()
        {
            // Root
            var go = new GameObject("VR_ChecklistPanel");
            go.transform.SetParent(transform, false);

            worldCanvas = go.AddComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace;
            worldCanvas.sortingOrder = 100;

            canvasGroup = go.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;

            var rt = worldCanvas.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(420, 340);
            rt.localScale = Vector3.one * panelScale;

            // Fundo
            var bg = CreateChild(rt, "BG", new Vector2(420, 340));
            var bgImg = bg.gameObject.AddComponent<UnityEngine.UI.Image>();
            bgImg.color = new Color(0.08f, 0.08f, 0.12f, 0.92f);

            // Título
            var titleGo = CreateChild(rt, "Title", new Vector2(400, 44));
            titleGo.anchoredPosition = new Vector2(0, 130);
            var titleTmp = titleGo.gameObject.AddComponent<TextMeshProUGUI>();
            titleTmp.text = "Checklist da Moto";
            titleTmp.fontSize = 28;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.color = Color.white;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.textWrappingMode = TextWrappingModes.NoWrap;

            // Linha separadora
            var lineGo = CreateChild(rt, "Line", new Vector2(380, 2));
            lineGo.anchoredPosition = new Vector2(0, 104);
            var lineImg = lineGo.gameObject.AddComponent<UnityEngine.UI.Image>();
            lineImg.color = new Color(1f, 1f, 1f, 0.2f);

            // Lista
            var listGo = CreateChild(rt, "List", new Vector2(390, 200));
            listGo.anchoredPosition = new Vector2(0, -10);
            listText = listGo.gameObject.AddComponent<TextMeshProUGUI>();
            listText.fontSize = 22;
            listText.color = Color.white;
            listText.alignment = TextAlignmentOptions.TopLeft;
            listText.lineSpacing = 12;
            listText.textWrappingMode = TextWrappingModes.NoWrap;

            // Score
            var scoreGo = CreateChild(rt, "Score", new Vector2(400, 36));
            scoreGo.anchoredPosition = new Vector2(0, -145);
            scoreText = scoreGo.gameObject.AddComponent<TextMeshProUGUI>();
            scoreText.fontSize = 22;
            scoreText.fontStyle = FontStyles.Bold;
            scoreText.color = new Color(0.3f, 0.85f, 0.4f);
            scoreText.alignment = TextAlignmentOptions.Center;
            scoreText.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private static RectTransform CreateChild(RectTransform parent, string name, Vector2 size)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
            return rt;
        }
    }
}
