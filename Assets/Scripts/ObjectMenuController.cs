// ObjectMenuController.cs
// Componente generico para QUALQUER objeto agarravel do checklist (capacete,
// viseira, retrovisores, pneus, farol, etc.). Funciona em VR via Meta XR
// Interaction SDK (Grabbable + IPointableElement).
//
// Como usar:
//   1. Anexe este componente ao objeto agarravel (mesmo GameObject que tem o
//      Grabbable do Meta SDK).
//   2. Arraste o Grabbable no campo "grabbable".
//   3. Escolha o "checklistItemType" correspondente.
//   4. (Opcional) Customize titulo, mensagem e cor de destaque.
//   5. (Opcional) Arraste um Canvas pre-posicionado no campo "menuCanvas".
//      Se vazio, um canvas World Space e gerado no offset configurado.
//
// O mesmo script ja serve para o capacete, viseira, retrovisores, pneus, farol
// e qualquer item futuro do checklist — basta uma instancia por objeto.

using UnityEngine;
using TMPro;
using Oculus.Interaction;
using MotoChecklist;

public class ObjectMenuController : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Canvas exibido ao pegar o objeto. Se vazio, um painel World Space e gerado automaticamente.")]
    [SerializeField] private GameObject menuCanvas;

    [Tooltip("Grabbable do Meta XR Interaction SDK neste objeto.")]
    [SerializeField] private Grabbable grabbable;

    [Header("Checklist")]
    [Tooltip("Marca este item no ChecklistManager ao pegar. Se vazio, busca um na cena.")]
    [SerializeField] private ChecklistManager checklistManager;
    [SerializeField] private ChecklistItemType checklistItemType = ChecklistItemType.Helmet;
    [SerializeField] private bool registerInChecklist = true;

    [Header("Conteudo do painel (se o canvas for gerado em runtime)")]
    [SerializeField] private string title = "Item verificado";

    [TextArea(3, 6)]
    [SerializeField] private string message =
        "Descricao educativa do item. Edite este texto no Inspector para cada objeto.";

    [Tooltip("Cor do titulo no painel gerado automaticamente.")]
    [SerializeField] private Color accentColor = new Color(0.4f, 0.9f, 0.5f);

    [Header("Posicionamento do painel")]
    [Tooltip("Offset (em metros) aplicado a posicao do objeto ao mostrar o painel gerado.")]
    [SerializeField] private Vector3 menuOffset = new Vector3(0f, 0.1f, 0f);

    [Tooltip("Se true, o painel gira automaticamente para olhar o jogador.")]
    [SerializeField] private bool menuFacesPlayer = true;

    [Header("Comportamento")]
    [Tooltip("Esconde o objeto agarravel ao confirmar (ideal para itens que somem ao serem 'colocados').")]
    [SerializeField] private bool hideObjectOnSelect = true;

    [Tooltip("Se > 0, fecha o painel automaticamente apos N segundos.")]
    [SerializeField] private float autoCloseAfterSeconds = 0f;

    private Transform playerCamera;
    private bool isMenuOpen;
    private IPointableElement pointableElement;
    private float closeTimer;

    void Start()
    {
        if (Camera.main != null)
            playerCamera = Camera.main.transform;

        if (registerInChecklist && checklistManager == null)
            checklistManager = FindFirstObjectByType<ChecklistManager>();

        // Sem canvas atribuido — gera um painel em runtime.
        if (menuCanvas == null)
            menuCanvas = BuildMessageCanvas();

        if (menuCanvas != null)
            menuCanvas.SetActive(false);
    }

    void OnEnable()
    {
        pointableElement = grabbable as IPointableElement;

        if (pointableElement != null)
            pointableElement.WhenPointerEventRaised += HandlePointerEvent;
        else
            Debug.LogError($"[ObjectMenuController] '{name}': Grabbable nao atribuido ou nao implementa IPointableElement.", this);
    }

    void OnDisable()
    {
        if (pointableElement != null)
            pointableElement.WhenPointerEventRaised -= HandlePointerEvent;
    }

    void Update()
    {
        // Painel fica olhando o jogador enquanto aberto.
        if (isMenuOpen && menuCanvas != null && menuFacesPlayer && playerCamera != null)
        {
            Vector3 dir = menuCanvas.transform.position - playerCamera.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                menuCanvas.transform.rotation = Quaternion.LookRotation(dir);
        }

        // Auto-close opcional.
        if (isMenuOpen && autoCloseAfterSeconds > 0f)
        {
            closeTimer -= Time.deltaTime;
            if (closeTimer <= 0f) OnMenuClose();
        }
    }

    private void HandlePointerEvent(PointerEvent evt)
    {
        // Select = grab confirmado (hand grab ou ray grab) | Unselect = soltou
        if (evt.Type == PointerEventType.Select && !isMenuOpen)
        {
            if (registerInChecklist && checklistManager != null)
                checklistManager.CheckItem(checklistItemType);

            ShowMenu(transform.position + menuOffset);

            if (hideObjectOnSelect)
                gameObject.SetActive(false);
        }
    }

    private void ShowMenu(Vector3 position)
    {
        if (menuCanvas == null) return;

        menuCanvas.transform.position = position;

        if (menuFacesPlayer && playerCamera != null)
        {
            Vector3 lookDir = menuCanvas.transform.position - playerCamera.position;
            lookDir.y = 0f;
            if (lookDir.sqrMagnitude > 0.001f)
                menuCanvas.transform.rotation = Quaternion.LookRotation(lookDir);
        }

        menuCanvas.SetActive(true);
        isMenuOpen = true;
        closeTimer = autoCloseAfterSeconds;
    }

    // ──────────── API publica para botoes do canvas ────────────

    public void OnMenuClose()
    {
        if (menuCanvas != null)
            menuCanvas.SetActive(false);
        isMenuOpen = false;
    }

    public void OnMenuConfirm()
    {
        OnMenuClose();
    }

    public void OnMenuCancel()
    {
        OnMenuClose();
    }

    // ──────────── Geracao do canvas em runtime ────────────

    private GameObject BuildMessageCanvas()
    {
        var root = new GameObject($"MenuCanvas_{checklistItemType}");

        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 100;

        var rt = canvas.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(640, 360);
        rt.localScale = Vector3.one * 0.0015f;

        // Fundo
        var bg = CreateChild(rt, "BG", new Vector2(640, 360), Vector2.zero);
        var bgImg = bg.gameObject.AddComponent<UnityEngine.UI.Image>();
        bgImg.color = new Color(0.08f, 0.1f, 0.14f, 0.95f);

        // Titulo
        var titleGo = CreateChild(rt, "Title", new Vector2(580, 60), new Vector2(0, 128));
        var titleTmp = titleGo.gameObject.AddComponent<TextMeshProUGUI>();
        titleTmp.text = title;
        titleTmp.fontSize = 38;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = accentColor;
        titleTmp.textWrappingMode = TextWrappingModes.NoWrap;

        // Linha separadora
        var line = CreateChild(rt, "Line", new Vector2(560, 2), new Vector2(0, 96));
        line.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(1f, 1f, 1f, 0.2f);

        // Mensagem
        var msgGo = CreateChild(rt, "Message", new Vector2(580, 240), new Vector2(0, -28));
        var msgTmp = msgGo.gameObject.AddComponent<TextMeshProUGUI>();
        msgTmp.text = message;
        msgTmp.fontSize = 28;
        msgTmp.alignment = TextAlignmentOptions.Top;
        msgTmp.color = Color.white;
        msgTmp.textWrappingMode = TextWrappingModes.Normal;

        return root;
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
