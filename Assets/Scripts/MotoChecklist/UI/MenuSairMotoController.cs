// MenuSairMotoController.cs
// Painel World Space "Sair com a Moto" que segue o jogador.
//
// Fluxo:
//   Estado 1 (Prompt)   -> Titulo + texto + botao "Sair com a Moto"
//                          Clicar -> FinishChecklist -> SEMPRE vai para Estado 2
//   Estado 2 (Result)   -> Mostra resumo do checklist (acertos e erros)
//                          Botao "Continuar"  -> avanca pra proxima cena
//                          Botao "Reiniciar"  -> recarrega a cena (so aparece se houve pendencias)
//
// Setup minimo no Editor:
//   1. Anexe este script ao GameObject "MenuSairMoto" (que ja tem Canvas WorldSpace).
//   2. Arraste o ChecklistManager no campo correspondente (ou deixe vazio: ele acha).
//   3. Pressione Play. A UI eh gerada automaticamente dentro do canvas.
//
// Opcional:
//   - Para customizar a UI, monte voce mesmo Title/Body/Button como filhos do canvas
//     e arraste eles nos campos titleText / bodyText / actionButton. O script
//     respeita o que voce ja colocou; so cria o que estiver faltando.

using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Oculus.Interaction;
using Oculus.Interaction.Surfaces;

namespace MotoChecklist
{
    [RequireComponent(typeof(Canvas))]
    public class MenuSairMotoController : MonoBehaviour
    {
        [Header("Referencias")]
        [Tooltip("ChecklistManager da cena. Se vazio, busca via FindFirstObjectByType.")]
        [SerializeField] private ChecklistManager checklistManager;

        [Tooltip("Camera do jogador (CenterEyeAnchor em VR). Se vazio, usa Camera.main.")]
        [SerializeField] private Transform playerCamera;

        [Header("UI (opcional — se vazio, o script cria)")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [Tooltip("Botao principal. No Prompt diz 'Sair com a Moto'. No Result diz 'Continuar' (avanca pra proxima cena).")]
        [SerializeField] private Button   actionButton;
        [SerializeField] private TMP_Text actionButtonLabel;
        [Tooltip("Botao secundario, so aparece no estado de Resultado. Diz 'Reiniciar' (recarrega a cena para refazer).")]
        [SerializeField] private Button   secondaryButton;
        [SerializeField] private TMP_Text secondaryButtonLabel;

        [Header("Comportamento — Follow Player")]
        [Tooltip("Distancia (m) do menu ate o jogador.")]
        [SerializeField] private float distance = 2.2f;
        [Tooltip("Velocidade do follow de POSICAO. 0 = menu parado onde foi posicionado no Editor.")]
        [SerializeField] private float followSpeed = 0f;

        [Tooltip("Velocidade da rotacao para encarar o jogador. 0 = nao rotaciona; >0 = encara mesmo com followSpeed = 0.")]
        [SerializeField] private float faceSpeed = 6f;

        [Tooltip("Se true, a rotacao so muda no eixo Y (yaw). Recomendado para nao tonar.")]
        [SerializeField] private bool followYawOnly = true;

        [Header("Altura do menu")]
        [Tooltip("Se true (recomendado), o menu fica sempre a 'fixedHeight' metros do chao do mundo. " +
                 "Se false, segue a altura da cabeca + verticalOffset. Use false somente se o tracking VR " +
                 "ja estiver garantindo a altura correta da camera.")]
        [SerializeField] private bool useFixedHeight = true;

        [Tooltip("Altura fixa do menu em metros (Y do mundo). Usado quando 'Use Fixed Height' = true.")]
        [SerializeField] private float fixedHeight = 1.5f;

        [Tooltip("Offset vertical relativo a cabeca (m). Usado quando 'Use Fixed Height' = false.")]
        [SerializeField] private float verticalOffset = -0.05f;

        [Tooltip("Garante uma altura minima absoluta no mundo (impede o menu de afundar no chao). " +
                 "Aplicado nos dois modos como rede de seguranca.")]
        [SerializeField] private float minimumWorldY = 1.0f;

        [Header("Textos do Estado Prompt")]
        [SerializeField] private string promptTitle = "Sair com a Moto";
        [TextArea(3, 6)]
        [SerializeField] private string promptMessage =
            "Quando voce estiver pronto, confirme abaixo para sair com a moto.\n" +
            "O checklist de seguranca sera conferido.";
        [SerializeField] private string promptButtonLabel = "Sair com a Moto";

        [Header("Textos do Estado Resultado")]
        [SerializeField] private string resultTitleSuccess  = "Checklist Concluido!";
        [SerializeField] private string resultTitlePending  = "Checklist Incompleto";
        [Tooltip("Label do botao PRIMARIO no Result. Avanca pra proxima cena do GameFlow.")]
        [SerializeField] private string continueButtonLabel = "Continuar";
        [Tooltip("Label do botao SECUNDARIO no Result. Recarrega a cena (so aparece se houve pendencias).")]
        [SerializeField] private string restartButtonLabel  = "Reiniciar";

        [Tooltip("Cor do botao secundario (Reiniciar). Default = cinza/laranja sutil.")]
        [SerializeField] private Color secondaryButtonColor      = new Color(0.55f, 0.35f, 0.2f);
        [SerializeField] private Color secondaryButtonHoverColor = new Color(0.75f, 0.5f, 0.3f);

        [Header("Fluxo de conclusao")]
        [Tooltip("Cena carregada quando o checklist for concluido com sucesso. Vazio = recarrega esta cena.")]
        [SerializeField] private string menuSceneName = "";

        [Header("Aparencia")]
        [SerializeField] private Color backgroundColor    = new Color(0.06f, 0.08f, 0.12f, 0.95f);
        [SerializeField] private Color titleAccentColor   = new Color(0.95f, 0.7f, 0.2f);
        [SerializeField] private Color buttonColor        = new Color(0.18f, 0.45f, 0.85f);
        [SerializeField] private Color buttonHoverColor   = new Color(0.28f, 0.6f, 1f);
        [SerializeField] private Color buttonTextColor    = Color.white;

        private enum State { Prompt, Result }
        private State state = State.Prompt;
        private Canvas worldCanvas;
        private readonly StringBuilder sb = new StringBuilder();

        // ──────────── Lifecycle ────────────

        void Awake()
        {
            worldCanvas = GetComponent<Canvas>();
            if (worldCanvas != null && worldCanvas.renderMode != RenderMode.WorldSpace)
            {
                Debug.LogWarning("[MenuSairMotoController] Canvas nao esta em WorldSpace. Forcando.", this);
                worldCanvas.renderMode = RenderMode.WorldSpace;
            }
        }

        void Start()
        {
            if (checklistManager == null)
                checklistManager = FindFirstObjectByType<ChecklistManager>();

            if (playerCamera == null && Camera.main != null)
                playerCamera = Camera.main.transform;

            BuildUIIfMissing();
            EnsureVRClickable();
            WireButton();
            ShowPrompt();
        }

        void LateUpdate()
        {
            FollowPlayer();
        }

        // ──────────── Follow Player ────────────

        private void FollowPlayer()
        {
            if (playerCamera == null) return;
            if (followSpeed <= 0f && faceSpeed <= 0f) return;

            // ── POSICAO ─────────────────────────────────────────────
            // So move se followSpeed > 0. Caso contrario mantem posicao atual.
            if (followSpeed > 0f)
            {
                Vector3 fwd = playerCamera.forward;
                if (followYawOnly) fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
                fwd.Normalize();

                Vector3 xz = playerCamera.position + fwd * distance;
                float y = useFixedHeight
                    ? fixedHeight
                    : playerCamera.position.y + verticalOffset;
                if (y < minimumWorldY) y = minimumWorldY;

                Vector3 targetPos = new Vector3(xz.x, y, xz.z);
                float tp = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
                transform.position = Vector3.Lerp(transform.position, targetPos, tp);
            }

            // ── ROTACAO (encarar o jogador) ─────────────────────────
            // Sempre rotaciona se faceSpeed > 0, mesmo quando a posicao esta travada.
            if (faceSpeed > 0f)
            {
                Vector3 toCamera = transform.position - playerCamera.position;
                if (followYawOnly) toCamera.y = 0f;
                if (toCamera.sqrMagnitude < 0.0001f) return;

                Quaternion targetRot = Quaternion.LookRotation(toCamera, Vector3.up);
                float tr = 1f - Mathf.Exp(-faceSpeed * Time.deltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, tr);
            }
        }

        // ──────────── Estados ────────────

        private void ShowPrompt()
        {
            state = State.Prompt;
            if (titleText != null) { titleText.text = promptTitle;    titleText.color = titleAccentColor; }
            if (bodyText  != null)   bodyText.text  = promptMessage;
            if (actionButtonLabel != null) actionButtonLabel.text = promptButtonLabel;

            // Esconde o botao secundario no estado inicial — so 1 botao.
            if (secondaryButton != null) secondaryButton.gameObject.SetActive(false);
        }

        private void ShowResult(ChecklistResult result)
        {
            state = State.Result;

            bool allDone = result.AllCompleted;

            // Titulo: verde se tudo certo, laranja se pendente.
            if (titleText != null)
            {
                titleText.text  = allDone ? resultTitleSuccess : resultTitlePending;
                titleText.color = allDone ? new Color(0.3f, 0.9f, 0.4f) : new Color(1f, 0.45f, 0.3f);
            }

            if (bodyText != null)
            {
                sb.Clear();
                sb.AppendLine($"<b>Pontuacao:</b> {result.Score} / {result.MaxScore}");
                sb.AppendLine($"Verificados: {result.CompletedCount} / {result.TotalGroups}    " +
                              $"Pendentes: {result.PendingCount} / {result.TotalGroups}");
                sb.AppendLine();

                if (result.PendingCount > 0)
                {
                    sb.AppendLine("<b><color=#FF6B5E>O que faltou:</color></b>");
                    foreach (var label in result.PendingLabels)
                        sb.AppendLine($"  <color=#FF6B5E>✗</color> {label}");
                    sb.AppendLine();
                }

                if (result.CompletedCount > 0)
                {
                    sb.AppendLine("<b><color=#4CD964>Voce verificou:</color></b>");
                    foreach (var label in result.CompletedLabels)
                        sb.AppendLine($"  <color=#4CD964>✓</color> {label}");
                    sb.AppendLine();
                }

                sb.AppendLine(result.FinalMessage);
                bodyText.text = sb.ToString();
            }

            // Botao primario sempre "Continuar" -> avanca de cena.
            if (actionButtonLabel != null) actionButtonLabel.text = continueButtonLabel;

            // Botao secundario "Reiniciar" so aparece quando ha pendencias.
            if (secondaryButton != null)
            {
                secondaryButton.gameObject.SetActive(!allDone);
                if (secondaryButtonLabel != null) secondaryButtonLabel.text = restartButtonLabel;
            }
        }

        // ──────────── Acoes do botao ────────────

        private void WireButton()
        {
            if (actionButton != null)
            {
                actionButton.onClick.RemoveAllListeners();
                actionButton.onClick.AddListener(OnActionClicked);
            }
            if (secondaryButton != null)
            {
                secondaryButton.onClick.RemoveAllListeners();
                secondaryButton.onClick.AddListener(OnSecondaryClicked);
            }
        }

        // Botao PRIMARIO.
        //   Prompt  -> dispara FinishChecklist e SEMPRE vai para o canvas de Resultado.
        //              (independente de tudo estar certo ou nao, o usuario ve o resumo antes
        //               de mudar de cena).
        //   Result  -> AVANCA pra proxima cena (usuario ja viu o resumo e clicou "Continuar").
        private void OnActionClicked()
        {
            if (state == State.Prompt)
            {
                if (checklistManager == null)
                {
                    Debug.LogError("[MenuSairMotoController] ChecklistManager nulo — nao da pra finalizar.", this);
                    return;
                }

                // FinishChecklist eh sincrono — OnFinished dispara antes do retorno.
                // Sempre mostramos o resultado; o usuario decide se continua ou reinicia.
                System.Action<ChecklistResult> handler = null;
                handler = result =>
                {
                    checklistManager.OnFinished -= handler;
                    ShowResult(result);   // <-- SEMPRE abre o canvas de resultado
                };
                checklistManager.OnFinished += handler;
                checklistManager.FinishChecklist();
            }
            else // State.Result -> usuario clicou "Continuar" apos ler o resumo
            {
                GoToMenu();
            }
        }

        // Botao SECUNDARIO (so visivel no Result): RECARREGA a cena atual
        // para refazer o checklist.
        private void OnSecondaryClicked()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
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

        // ──────────── Construcao automatica da UI ────────────

        private void BuildUIIfMissing()
        {
            var canvasRT = transform as RectTransform;
            if (canvasRT == null)
            {
                Debug.LogError("[MenuSairMotoController] O GameObject precisa ter RectTransform (Canvas WorldSpace).", this);
                return;
            }

            // Garante um tamanho razoavel se ninguem configurou.
            if (canvasRT.sizeDelta.x < 100 || canvasRT.sizeDelta.y < 100)
                canvasRT.sizeDelta = new Vector2(1200f, 700f);

            // Background — cria se nao tiver nenhum Image filho.
            if (transform.Find("BG") == null && GetComponentInChildren<Image>(true) == null)
            {
                var bg = CreateChild(canvasRT, "BG", canvasRT.sizeDelta, Vector2.zero);
                var img = bg.gameObject.AddComponent<Image>();
                img.color = backgroundColor;
                img.raycastTarget = false;
            }

            // Title
            if (titleText == null)
            {
                var go = CreateChild(canvasRT, "Title", new Vector2(canvasRT.sizeDelta.x - 80f, 80f),
                                     new Vector2(0f, canvasRT.sizeDelta.y * 0.5f - 70f));
                var tmp = go.gameObject.AddComponent<TextMeshProUGUI>();
                tmp.fontSize = 48;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = titleAccentColor;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                titleText = tmp;
            }

            // Body
            if (bodyText == null)
            {
                float buttonAreaH = 130f;
                var go = CreateChild(canvasRT, "Body",
                    new Vector2(canvasRT.sizeDelta.x - 100f, canvasRT.sizeDelta.y - 80f - 120f - buttonAreaH),
                    new Vector2(0f, -buttonAreaH * 0.5f + 20f));
                var tmp = go.gameObject.AddComponent<TextMeshProUGUI>();
                tmp.fontSize = 28;
                tmp.alignment = TextAlignmentOptions.Top;
                tmp.color = Color.white;
                tmp.textWrappingMode = TextWrappingModes.Normal;
                bodyText = tmp;
            }

            // Botoes — primario (esquerda/centro) e secundario (direita).
            // Quando ha 2 botoes, o primario fica deslocado pra esquerda e o
            // secundario aparece a direita. No estado Prompt o secundario fica
            // oculto, deixando o primario "visualmente centralizado".
            float buttonY = -canvasRT.sizeDelta.y * 0.5f + 70f;
            Vector2 primarySize = new Vector2(380f, 90f);
            Vector2 secondarySize = new Vector2(280f, 90f);
            float gap = 30f;
            Vector2 primaryPos   = new Vector2(-(secondarySize.x + gap) * 0.5f, buttonY);
            Vector2 secondaryPos = new Vector2((primarySize.x + gap) * 0.5f, buttonY);

            if (actionButton == null)
            {
                actionButton = CreateButton(canvasRT, "ActionButton", primarySize, primaryPos,
                    buttonColor, buttonHoverColor, out actionButtonLabel);
            }
            else if (actionButtonLabel == null)
            {
                actionButtonLabel = actionButton.GetComponentInChildren<TMP_Text>(true);
            }

            if (secondaryButton == null)
            {
                secondaryButton = CreateButton(canvasRT, "SecondaryButton", secondarySize, secondaryPos,
                    secondaryButtonColor, secondaryButtonHoverColor, out secondaryButtonLabel);
            }
            else if (secondaryButtonLabel == null)
            {
                secondaryButtonLabel = secondaryButton.GetComponentInChildren<TMP_Text>(true);
            }

            // Garante que o Canvas tem GraphicRaycaster para o botao receber clique
            // (em VR, raycast vem do ray interactor do Meta SDK).
            if (GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();
        }

        // ──────────── Setup VR clickability (Meta XR Interaction SDK) ────────────
        //
        // Para o controle conseguir clicar neste canvas via Ray Interactor, precisamos de:
        //   1) PointableCanvas no proprio canvas, com referencia ao Canvas.
        //   2) Uma "superficie" raycastavel: GameObject filho com BoxCollider +
        //      ColliderSurface + RayInteractable (apontando pra ColliderSurface).
        //   3) PointableCanvasModule no EventSystem da cena.
        //   4) [Pre-requisito no rig] Um RayInteractor em cada controle. Isso vem
        //      do Building Block "Controller Tracking" / "Hand Tracking" do Meta SDK.
        //      Se nao houver, o ray nao existe e nao da pra clicar.
        private void EnsureVRClickable()
        {
            var canvasRT = transform as RectTransform;
            if (canvasRT == null || worldCanvas == null) return;

            // 1) Garante GraphicRaycaster no Canvas (PointableCanvas exige).
            if (GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();

            // 2) Remove PointableCanvas DUPLICADO eventualmente colocado na raiz —
            //    no padrao oficial Meta, ele fica no mesmo GameObject do
            //    RayInteractable (o filho RayInteractionSurface).
            var oldPointable = GetComponent<PointableCanvas>();
            if (oldPointable != null) Destroy(oldPointable);

            // 3) Cria/garante o filho com BoxCollider + ColliderSurface +
            //    PointableCanvas + RayInteractable.
            const string surfaceName = "RayInteractionSurface";
            Transform existing = transform.Find(surfaceName);
            GameObject surfaceGO;

            if (existing != null)
            {
                surfaceGO = existing.gameObject;
            }
            else
            {
                surfaceGO = new GameObject(surfaceName);
                var srt = surfaceGO.AddComponent<RectTransform>();
                srt.SetParent(transform, false);
                srt.anchorMin = Vector2.zero;
                srt.anchorMax = Vector2.one;
                srt.pivot = new Vector2(0.5f, 0.5f);
                srt.sizeDelta = Vector2.zero;
                srt.anchoredPosition = Vector2.zero;
                srt.localPosition = Vector3.zero;
                srt.localRotation = Quaternion.identity;
                srt.localScale = Vector3.one;
            }

            // BoxCollider cobrindo o canvas inteiro (espessura fina no Z).
            var box = surfaceGO.GetComponent<BoxCollider>();
            if (box == null) box = surfaceGO.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = Vector3.zero;
            box.size = new Vector3(canvasRT.sizeDelta.x, canvasRT.sizeDelta.y, 0.01f);

            // ColliderSurface aponta pro BoxCollider.
            var surface = surfaceGO.GetComponent<ColliderSurface>();
            if (surface == null)
            {
                surface = surfaceGO.AddComponent<ColliderSurface>();
                surface.InjectCollider(box);
            }

            // PointableCanvas no MESMO GameObject do RayInteractable, apontando
            // pro Canvas pai. Eh esse PointableCanvas que roteia o click pro UI.
            var pointable = surfaceGO.GetComponent<PointableCanvas>();
            if (pointable == null)
            {
                pointable = surfaceGO.AddComponent<PointableCanvas>();
                pointable.InjectCanvas(worldCanvas);
            }

            // RayInteractable conecta superficie + pointable element.
            // Sem o InjectOptionalPointableElement abaixo, o ray detecta o hit
            // mas NAO encaminha o click — bug classico de aim funciona mas
            // botao nao clica.
            var rayInteractable = surfaceGO.GetComponent<RayInteractable>();
            if (rayInteractable == null)
            {
                rayInteractable = surfaceGO.AddComponent<RayInteractable>();
                rayInteractable.InjectSurface(surface);
            }
            rayInteractable.InjectOptionalPointableElement(pointable);

            // 4) Garante PointableCanvasModule no EventSystem.
            EnsurePointableCanvasModule();

            // 5) Verifica se existe pelo menos um RayInteractor na cena —
            //    SEM ele, nenhum ray eh lancado pelos controles e o botao
            //    NUNCA clica, mesmo com tudo aqui certo.
            WarnIfNoRayInteractor();
        }

        private static void WarnIfNoRayInteractor()
        {
            var ray = FindFirstObjectByType<RayInteractor>(FindObjectsInactive.Include);
            if (ray != null) return;

            Debug.LogError(
                "[MenuSairMotoController] Nenhum RayInteractor encontrado na cena.\n" +
                "Sem ele, o controle aponta mas nao clica. Solucao mais rapida:\n" +
                "  1. Selecione o GameObject 'MenuSairMoto' na hierarchy.\n" +
                "  2. Menu da Unity: Meta > Tools > Building Blocks > Add Ray Interaction to Canvas\n" +
                "     (ou clique direito no Canvas > Interaction SDK > Add Ray Interaction to Canvas).\n" +
                "  3. O wizard vai adicionar o RayInteractor em cada controle automaticamente.\n" +
                "Apos rodar o wizard, pressione Play novamente."
            );
        }

        private static void EnsurePointableCanvasModule()
        {
            var es = FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                // Cria EventSystem se nao existir.
                var go = new GameObject("EventSystem");
                es = go.AddComponent<EventSystem>();
            }

            // PointableCanvasModule eh o input module que roteia eventos do Meta SDK pro UI.
            if (es.GetComponent<PointableCanvasModule>() == null)
                es.gameObject.AddComponent<PointableCanvasModule>();

            // O StandaloneInputModule pode coexistir, mas para evitar conflitos
            // de cliques em VR eh comum desabilita-lo.
            var standalone = es.GetComponent<StandaloneInputModule>();
            if (standalone != null) standalone.enabled = false;
        }

        private static RectTransform CreateChild(RectTransform parent, string name, Vector2 size, Vector2 anchoredPos)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot     = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;
            return rt;
        }

        private Button CreateButton(RectTransform parent, string name, Vector2 size, Vector2 anchoredPos,
                                    Color normalColor, Color hoverColor, out TMP_Text outLabel)
        {
            var rt = CreateChild(parent, name, size, anchoredPos);

            var img = rt.gameObject.AddComponent<Image>();
            img.color = normalColor;
            img.raycastTarget = true;

            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;

            var colors = button.colors;
            colors.normalColor      = normalColor;
            colors.highlightedColor = hoverColor;
            colors.pressedColor     = hoverColor * 0.85f;
            colors.selectedColor    = hoverColor;
            colors.disabledColor    = new Color(0.3f, 0.3f, 0.3f, 1f);
            button.colors = colors;

            var labelRT = CreateChild(rt, "Label", new Vector2(size.x - 20f, size.y - 10f), Vector2.zero);
            var labelTmp = labelRT.gameObject.AddComponent<TextMeshProUGUI>();
            labelTmp.fontSize = 30;
            labelTmp.fontStyle = FontStyles.Bold;
            labelTmp.alignment = TextAlignmentOptions.Center;
            labelTmp.color = buttonTextColor;
            labelTmp.textWrappingMode = TextWrappingModes.NoWrap;
            labelTmp.raycastTarget = false;

            outLabel = labelTmp;
            return button;
        }
    }
}
