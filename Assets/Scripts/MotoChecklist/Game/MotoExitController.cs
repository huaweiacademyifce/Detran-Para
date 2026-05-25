using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using Oculus.Interaction;

namespace MotoChecklist
{
    // Coloque este script no objeto "Sair com a Moto" — um objeto agarrável
    // posicionado sobre a moto, configurado com o grab do Meta SDK (hand grab /
    // ray grab), igual ao capacete.
    //
    // Ao pegar o objeto, o checklist é finalizado:
    //   - Tudo verificado  -> carrega o menu inicial.
    //   - Itens pendentes  -> mostra o resultado (o que faltou). Pegar de novo reinicia a cena.
    //
    // Canvas:
    //   - Se "existingCanvas" for atribuido no Inspector, o script usa o canvas
    //     que voce ja posicionou na cena (em cima da moto). Os campos
    //     "titleText" e "bodyText" podem ser arrastados ou serao auto-detectados
    //     entre os filhos do canvas.
    //   - Se "existingCanvas" estiver vazio, um canvas World Space e gerado
    //     automaticamente em "canvasAnchor" + "canvasOffset".
    public class MotoExitController : MonoBehaviour
    {
        [Header("Referências")]
        [SerializeField] private ChecklistManager checklistManager;
        [Tooltip("Grabbable do objeto 'Sair com a Moto'. Configure o grab como no capacete.")]
        [SerializeField] private Grabbable grabbable;

        [Header("Canvas em cena (opcional — recomendado)")]
        [Tooltip("Canvas pre-posicionado em cima da moto. Se vazio, um canvas eh gerado em runtime.")]
        [SerializeField] private GameObject existingCanvas;

        [Tooltip("Texto do titulo dentro de 'existingCanvas'. Se vazio, tenta achar o primeiro TMP_Text filho.")]
        [SerializeField] private TMP_Text titleTextOverride;

        [Tooltip("Texto do corpo dentro de 'existingCanvas'. Se vazio, tenta achar o segundo TMP_Text filho.")]
        [SerializeField] private TMP_Text bodyTextOverride;

        [Header("Canvas (gerado em runtime — usado apenas se 'existingCanvas' for vazio)")]
        [Tooltip("Ponto de ancoragem do canvas gerado. Se vazio, usa a posição deste objeto.")]
        [SerializeField] private Transform canvasAnchor;
        [SerializeField] private Vector3 canvasOffset = new Vector3(0f, 0.6f, 0f);
        [SerializeField] private bool canvasFacesPlayer = true;

        [Header("Fluxo de conclusão")]
        [Tooltip("Cena de menu carregada ao concluir o checklist com sucesso. " +
                 "Vazio = recarrega esta cena. A cena precisa estar em File > Build Settings.")]
        [SerializeField] private string menuSceneName = "";

        [Header("Textos")]
        [SerializeField] private string promptTitle = "Sair com a Moto";
        [TextArea(2, 4)]
        [SerializeField] private string promptMessage =
            "Pegue este objeto para sair com a moto.\n" +
            "O checklist de segurança será conferido.";

        private enum State { Prompt, Result }
        private State state = State.Prompt;

        private Transform playerCamera;
        private IPointableElement pointable;
        private Rigidbody body;
        private Vector3 homePos;
        private Quaternion homeRot;

        // UI
        private GameObject canvasRoot;
        private TMP_Text titleText;
        private TMP_Text bodyText;
        private bool canvasIsGenerated;
        private readonly StringBuilder sb = new StringBuilder();

        void Start()
        {
            if (checklistManager == null)
                checklistManager = FindFirstObjectByType<ChecklistManager>();

            if (Camera.main != null)
                playerCamera = Camera.main.transform;

            body = GetComponent<Rigidbody>();
            homePos = transform.position;
            homeRot = transform.rotation;

            SetupCanvas();
            ShowPrompt();

            if (checklistManager != null)
                checklistManager.OnFinished += HandleFinished;
        }

        void OnEnable()
        {
            pointable = grabbable as IPointableElement;
            if (pointable != null)
                pointable.WhenPointerEventRaised += HandlePointerEvent;
            else
                Debug.LogError("[MotoExitController] Grabbable não atribuído ou não implementa IPointableElement.");
        }

        void OnDisable()
        {
            if (pointable != null)
                pointable.WhenPointerEventRaised -= HandlePointerEvent;
        }

        void OnDestroy()
        {
            if (checklistManager != null)
                checklistManager.OnFinished -= HandleFinished;
        }

        void LateUpdate()
        {
            if (canvasRoot == null || !canvasFacesPlayer || playerCamera == null) return;
            // Apenas auto-rotaciona o canvas que GERAMOS — o canvas que o
            // usuario posicionou na cena fica como ele colocou.
            if (!canvasIsGenerated) return;

            Vector3 dir = canvasRoot.transform.position - playerCamera.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                canvasRoot.transform.rotation = Quaternion.LookRotation(dir);
        }

        private void HandlePointerEvent(PointerEvent evt)
        {
            switch (evt.Type)
            {
                case PointerEventType.Select:
                    if (state == State.Prompt)
                    {
                        // Dispara OnFinished de forma síncrona -> HandleFinished decide o destino.
                        if (checklistManager != null) checklistManager.FinishChecklist();
                    }
                    else // State.Result -> avancar pra proxima cena (feedback ja foi visto)
                    {
                        GoToMenu();
                    }
                    break;

                case PointerEventType.Unselect:
                    // Devolve o objeto ao lugar para continuar agarrável (ex.: para reiniciar).
                    SnapHome();
                    break;
            }
        }

        private void HandleFinished(ChecklistResult result)
        {
            if (result.AllCompleted)
                GoToMenu();
            else
            {
                state = State.Result;
                ShowResult(result);
            }
        }

        private void GoToMenu()
        {
            // Se uma cena especifica foi configurada, usa ela. Caso contrario,
            // delega para o GameFlow que sabe a ordem oficial do projeto.
            if (!string.IsNullOrWhiteSpace(menuSceneName))
                SceneManager.LoadScene(menuSceneName);
            else
                Detran.GameFlow.LoadNext();
        }

        private void SnapHome()
        {
            transform.SetPositionAndRotation(homePos, homeRot);
            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }

        // ──────────── UI ────────────

        private void ShowPrompt()
        {
            state = State.Prompt;
            if (titleText != null) titleText.text = promptTitle;
            if (bodyText  != null) bodyText.text  = promptMessage;
            if (canvasRoot != null) canvasRoot.SetActive(true);
        }

        private void ShowResult(ChecklistResult result)
        {
            if (titleText != null) titleText.text = "Resultado do Checklist";
            if (bodyText == null) return;

            sb.Clear();
            sb.AppendLine($"<b>Pontuação:</b> {result.Score}/{result.MaxScore}");
            sb.AppendLine($"Verificados: {result.CompletedCount}/{result.TotalGroups}   |   Pendentes: {result.PendingCount}/{result.TotalGroups}");
            sb.AppendLine();

            if (result.PendingCount > 0)
            {
                sb.AppendLine("<b><color=#FF6B5E>O que faltou verificar:</color></b>");
                foreach (var label in result.PendingLabels)
                    sb.AppendLine($"  <color=#FF6B5E>✗</color> {label}");
                sb.AppendLine();
            }

            if (result.CompletedCount > 0)
            {
                sb.AppendLine("<b><color=#4CD964>Itens verificados:</color></b>");
                foreach (var label in result.CompletedLabels)
                    sb.AppendLine($"  <color=#4CD964>✓</color> {label}");
                sb.AppendLine();
            }

            sb.AppendLine(result.FinalMessage);
            sb.AppendLine();
            sb.AppendLine("<b>Pegue este objeto novamente para CONTINUAR.</b>");

            bodyText.text = sb.ToString();
        }

        // ──────────── Setup do canvas ────────────

        private void SetupCanvas()
        {
            if (existingCanvas != null)
            {
                // Usa o canvas que voce ja colocou na cena.
                canvasRoot = existingCanvas;
                canvasIsGenerated = false;

                titleText = titleTextOverride;
                bodyText  = bodyTextOverride;

                // Auto-detecta TMP_Texts se nao foram atribuidos manualmente.
                if (titleText == null || bodyText == null)
                {
                    var texts = existingCanvas.GetComponentsInChildren<TMP_Text>(true);
                    if (titleText == null && texts.Length > 0) titleText = texts[0];
                    if (bodyText  == null && texts.Length > 1) bodyText  = texts[1];
                    if (bodyText  == null && texts.Length > 0 && titleText != texts[0])
                        bodyText = texts[0];
                }

                if (titleText == null || bodyText == null)
                {
                    Debug.LogWarning("[MotoExitController] 'existingCanvas' atribuido mas nao encontrei TMP_Text suficiente. " +
                                     "Arraste manualmente os campos 'titleTextOverride' e 'bodyTextOverride'.", this);
                }
            }
            else
            {
                BuildCanvas();
                canvasIsGenerated = true;
            }
        }

        private void BuildCanvas()
        {
            canvasRoot = new GameObject("MotoExitCanvas");

            Vector3 basePos = canvasAnchor != null ? canvasAnchor.position : transform.position;
            canvasRoot.transform.position = basePos + canvasOffset;

            var canvas = canvasRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 100;

            var rt = canvas.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(720, 680);
            rt.localScale = Vector3.one * 0.0015f;

            var bg = CreateChild(rt, "BG", new Vector2(720, 680), Vector2.zero);
            bg.gameObject.AddComponent<UnityEngine.UI.Image>().color =
                new Color(0.08f, 0.1f, 0.14f, 0.95f);

            var titleGo = CreateChild(rt, "Title", new Vector2(660, 66), new Vector2(0, 288));
            var t = titleGo.gameObject.AddComponent<TextMeshProUGUI>();
            t.fontSize = 42;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.color = new Color(0.95f, 0.7f, 0.2f);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            titleText = t;

            var line = CreateChild(rt, "Line", new Vector2(660, 2), new Vector2(0, 250));
            line.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(1f, 1f, 1f, 0.2f);

            var bodyGo = CreateChild(rt, "Body", new Vector2(660, 480), new Vector2(0, -28));
            var b = bodyGo.gameObject.AddComponent<TextMeshProUGUI>();
            b.fontSize = 24;
            b.alignment = TextAlignmentOptions.Top;
            b.color = Color.white;
            b.textWrappingMode = TextWrappingModes.Normal;
            bodyText = b;
        }

        private static RectTransform CreateChild(RectTransform parent, string name,
                                                 Vector2 size, Vector2 anchoredPos)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;
            return rt;
        }
    }
}
