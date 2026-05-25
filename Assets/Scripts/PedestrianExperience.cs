// PedestrianExperience.cs
// Orquestrador da cena "Atravessar Onibus" em VR (Meta Quest / OVRCameraRig).
//
// Diferencas em relacao a versao desktop:
//   - Nao depende de CharacterController para detectar o player. Usa a posicao
//     da cabeca (CenterEyeAnchor) e checagens de Bounds.Contains por frame.
//   - UI montada em WorldSpace e ancorada num "HUD follower" preso a cabeca,
//     em vez de ScreenSpaceOverlay (que nao renderiza estereo em VR).
//   - Restart via botao A do controle direito (OVRInput.Button.One). Se o
//     Meta XR SDK nao estiver disponivel em build, o codigo ainda compila
//     gracas ao #if abaixo, e o jogador pode reiniciar pela cena.
//   - Sem Cursor.lockState (irrelevante em VR).

using System;
using System.Collections;
using Detran.Traffic.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PedestrianExperience : MonoBehaviour
{
    [Header("HUD novo (Spec UI/UX VR v1.0 — Elementos 9, 10, 11)")]
    [Tooltip("Se atribuido, o HUD da Spec eh usado e a UI inline antiga eh desligada. " +
             "Crie via menu Detran/Cena Onibus/Build HUD.")]
    public BusStopHUDUI hud;

    [Header("Scene References (auto-found by name/tag if blank)")]
    [Tooltip("Raiz do OVRCameraRig (geralmente tagueada 'Player').")]
    public Transform playerTransform;

    [Tooltip("CenterEyeAnchor do OVRCameraRig. Se vazio, tenta Camera.main.")]
    public Transform playerHead;

    public Transform busTransform;
    public Transform carTransform;

    [Header("Scenario Layout")]
    public Vector3 busParkedPosition = new Vector3(0f, 1.6f, 1.75f);
    public Vector3 carHiddenPosition = new Vector3(-80f, 0.75f, -1.75f);
    public Vector3 carDispatchStart = new Vector3(-50f, 0.75f, -1.75f);
    public Vector3 carDispatchTarget = new Vector3(80f, 0.75f, -1.75f);
    public float carDispatchSpeed = 28f;

    [Header("Trigger Zones (checadas pela posicao XZ da cabeca)")]
    public Vector3 dangerZoneCenter = new Vector3(-4.25f, 1f, 0f);
    public Vector3 dangerZoneSize = new Vector3(21.5f, 2.5f, 7f);
    public Vector3 safeZoneCenter = new Vector3(0f, 1f, -4.25f);
    public Vector3 safeZoneSize = new Vector3(120f, 2.5f, 1.5f);

    [Header("Transicao para proxima cena")]
    [Tooltip("Se true, ao concluir com seguranca (safe arrival), avanca para a proxima cena do GameFlow.")]
    public bool autoAdvanceOnSafeArrival = true;
    [Tooltip("Tempo (s) que a licao fica visivel antes de carregar a proxima cena.")]
    public float autoAdvanceSeconds = 6f;

    [Header("HUD VR")]
    [Tooltip("Distancia (m) do HUD ate a cabeca do player.")]
    public float hudDistance = 2.0f;
    [Tooltip("Altura vertical do HUD relativa a cabeca (m). Negativo = mais baixo.")]
    public float hudVerticalOffset = -0.05f;
    [Tooltip("Suavizacao do HUD ao seguir a cabeca. 0 = trava (head-locked), 1 = sem suavizacao (segue exato).")]
    [Range(0f, 1f)] public float hudFollowSmoothing = 0.12f;
    [Tooltip("Tamanho mundial (m) que cada unidade do canvas ocupa. Mantenha pequeno para nao ficar gigante na cara do player.")]
    public float canvasWorldScale = 0.0015f;

    // Runtime state
    BusMover busMover;
    BusMover carMover;
    bool carDriving;
    bool gameOver;
    Vector3 currentCarTarget;

    // Zonas (Bounds em world space)
    Bounds dangerBounds;
    Bounds safeBounds;

    // UI
    Canvas canvas;
    RectTransform canvasRT;
    Text instructionText;
    Text reminderText;
    GameObject lessonPanel;
    Text lessonTitle;
    Text lessonBody;
    Text restartHint;

    static Material smokeMaterialCache;

    void Start()
    {
        FindSceneReferences();
        ParkBus();
        StageCar();
        BuildZones();

        // Se o HUD novo (Spec) foi atribuido, ele assume; senao monta a UI inline antiga.
        if (hud != null)
        {
            if (hud.playerHead == null) hud.playerHead = playerHead;
            hud.ShowEntry();
            if (hud.conclusionRestartButton != null)
            {
                hud.conclusionRestartButton.onClick.RemoveAllListeners();
                hud.conclusionRestartButton.onClick.AddListener(
                    () => SceneManager.LoadScene(SceneManager.GetActiveScene().name));
            }
        }
        else
        {
            BuildVRCanvas();
            ShowInstruction(
                "Você acabou de descer do ônibus.\n" +
                "Atravesse para a calçada do outro lado.\n" +
                "<size=22><color=#cccccc>Joystick esquerdo: andar    Botão A: reiniciar</color></size>"
            );
        }

        BuildExhausts();
    }

    void Update()
    {
        DriveCar();
        if (hud == null) FollowHead(); // HUD novo cuida do head-follow internamente
        CheckZones();
        CheckRestartInput();
    }

    // ─── Scene wiring ──────────────────────────────────────────────

    void FindSceneReferences()
    {
        if (busTransform == null)
        {
            var go = GameObject.Find("Bus");
            if (go != null) busTransform = go.transform;
        }
        if (carTransform == null)
        {
            var go = GameObject.Find("Car");
            if (go != null) carTransform = go.transform;
        }
        if (playerTransform == null)
        {
            GameObject go = null;
            try { go = GameObject.FindGameObjectWithTag("Player"); } catch { /* tag not defined */ }
            if (go != null) playerTransform = go.transform;
        }
        if (playerHead == null)
        {
            // Procura CenterEyeAnchor sob o rig; fallback p/ Camera.main.
            if (playerTransform != null)
            {
                var t = FindDeep(playerTransform, "CenterEyeAnchor");
                if (t != null) playerHead = t;
            }
            if (playerHead == null && Camera.main != null)
                playerHead = Camera.main.transform;
        }
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var r = FindDeep(root.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }

    void ParkBus()
    {
        if (busTransform == null) return;
        busMover = busTransform.GetComponent<BusMover>();
        if (busMover != null) busMover.enabled = false;
        busTransform.position = busParkedPosition;
    }

    void StageCar()
    {
        if (carTransform == null) return;
        carMover = carTransform.GetComponent<BusMover>();
        if (carMover != null) carMover.enabled = false;
        carTransform.position = carHiddenPosition;
    }

    void DriveCar()
    {
        if (!carDriving || carTransform == null) return;
        carTransform.position = Vector3.MoveTowards(
            carTransform.position, currentCarTarget,
            carDispatchSpeed * Time.deltaTime);
        if (Vector3.Distance(carTransform.position, currentCarTarget) < 0.1f)
            carDriving = false;
    }

    // ─── Zonas (sem trigger colliders — checa Bounds vs cabeca) ────

    void BuildZones()
    {
        dangerBounds = new Bounds(dangerZoneCenter, dangerZoneSize);
        safeBounds   = new Bounds(safeZoneCenter,   safeZoneSize);
    }

    void CheckZones()
    {
        if (gameOver) return;
        if (playerHead == null) return;

        Vector3 p = playerHead.position;

        if (dangerBounds.Contains(p))
        {
            gameOver = true;
            StartCoroutine(DangerSequence());
            return;
        }

        if (safeBounds.Contains(p))
        {
            gameOver = true;

            if (hud != null)
            {
                hud.ShowConclusion(BusStopHUDUI.ConclusionTone.Safe);
            }
            else
            {
                ShowLesson(
                    "Travessia segura!",
                    "Boa! Você se afastou do ônibus antes de atravessar, " +
                    "garantindo visão clara do tráfego nos dois sentidos.\n\n" +
                    "<b>Lembre-se:</b>\n" +
                    "Nunca atravesse logo atrás (nem na frente) de um ônibus parado. " +
                    "O veículo bloqueia a visão dos motoristas que se aproximam — " +
                    "e a sua deles.\n\n" +
                    "Sempre prefira faixas de pedestres ou pontos onde a visibilidade " +
                    "do tráfego é total.",
                    new Color(0.55f, 1f, 0.55f)
                );
            }

            if (autoAdvanceOnSafeArrival)
                StartCoroutine(AdvanceAfterDelay());
        }
    }

    IEnumerator AdvanceAfterDelay()
    {
        yield return new WaitForSeconds(autoAdvanceSeconds);
        Detran.GameFlow.LoadNext();
    }

    IEnumerator DangerSequence()
    {
        if (carTransform != null)
        {
            carTransform.position = carDispatchStart;
            currentCarTarget = carDispatchTarget;
            carDriving = true;
        }

        if (hud == null)
        {
            ShowInstruction("");
            if (reminderText != null) reminderText.text = "";
        }

        yield return new WaitForSeconds(0.9f);

        if (hud != null)
        {
            hud.ShowConclusion(BusStopHUDUI.ConclusionTone.Danger);
        }
        else
        {
            ShowLesson(
                "Por que isso é perigoso?",
                "Você atravessou logo atrás do ônibus parado.\n\n" +
                "O ônibus bloqueia a visão dos motoristas que se aproximam — e a sua. " +
                "O motorista do carro vermelho não te enxergou sair detrás do ônibus, " +
                "e você não enxergou o carro chegando.\n\n" +
                "<b>O que fazer:</b>\n" +
                "• Espere o ônibus sair do ponto antes de atravessar.\n" +
                "• Ou caminhe até uma faixa de pedestres com visão limpa nos dois sentidos.\n" +
                "• Só atravesse quando você consegue ver o tráfego — e ser visto por ele.",
                new Color(1f, 0.45f, 0.35f)
            );
        }
    }

    void OnDrawGizmosSelected()
    {
        // Visualizacao das zonas no Editor.
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.25f);
        Gizmos.DrawCube(dangerZoneCenter, dangerZoneSize);
        Gizmos.color = new Color(0.3f, 1f, 0.3f, 0.25f);
        Gizmos.DrawCube(safeZoneCenter, safeZoneSize);
    }

    // ─── UI (WorldSpace, head-following) ──────────────────────────

    void BuildVRCanvas()
    {
        var canvasGO = new GameObject("PedestrianCanvasVR");
        canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 100;
        canvasGO.AddComponent<GraphicRaycaster>();

        canvasRT = canvas.GetComponent<RectTransform>();
        canvasRT.sizeDelta = new Vector2(1600f, 900f);
        canvasRT.localScale = Vector3.one * canvasWorldScale;

        // Banner de instrucao (parte superior)
        var banner = new GameObject("InstructionBanner");
        banner.transform.SetParent(canvas.transform, false);
        var bRT = banner.AddComponent<RectTransform>();
        bRT.anchorMin = new Vector2(0.5f, 1f);
        bRT.anchorMax = new Vector2(0.5f, 1f);
        bRT.pivot = new Vector2(0.5f, 1f);
        bRT.anchoredPosition = new Vector2(0f, -40f);
        bRT.sizeDelta = new Vector2(1200f, 230f);
        var bImg = banner.AddComponent<Image>();
        bImg.color = new Color(0f, 0f, 0f, 0.75f);

        instructionText = MakeText(banner.transform, "", 36, TextAnchor.MiddleCenter);
        var iRT = instructionText.GetComponent<RectTransform>();
        iRT.anchorMin = Vector2.zero;
        iRT.anchorMax = Vector2.one;
        iRT.offsetMin = new Vector2(28f, 18f);
        iRT.offsetMax = new Vector2(-28f, -18f);

        // Lembrete (parte inferior)
        var reminder = new GameObject("Reminder");
        reminder.transform.SetParent(canvas.transform, false);
        var rRT = reminder.AddComponent<RectTransform>();
        rRT.anchorMin = new Vector2(0.5f, 0f);
        rRT.anchorMax = new Vector2(0.5f, 0f);
        rRT.pivot = new Vector2(0.5f, 0f);
        rRT.sizeDelta = new Vector2(1200f, 90f);
        rRT.anchoredPosition = new Vector2(0f, 30f);
        var reminderBg = reminder.AddComponent<Image>();
        reminderBg.color = new Color(0f, 0f, 0f, 0.55f);

        reminderText = MakeText(reminder.transform, "", 28, TextAnchor.MiddleCenter);
        reminderText.color = new Color(1f, 0.95f, 0.7f, 0.95f);
        reminderText.text = "<b>Dica:</b> nunca atravesse logo atrás de um ônibus parado.";
        var reminderTextRT = reminderText.GetComponent<RectTransform>();
        reminderTextRT.anchorMin = Vector2.zero;
        reminderTextRT.anchorMax = Vector2.one;
        reminderTextRT.offsetMin = new Vector2(20f, 8f);
        reminderTextRT.offsetMax = new Vector2(-20f, -8f);

        // Painel de licao (escondido inicialmente)
        lessonPanel = new GameObject("LessonPanel");
        lessonPanel.transform.SetParent(canvas.transform, false);
        var lRT = lessonPanel.AddComponent<RectTransform>();
        lRT.anchorMin = new Vector2(0.5f, 0.5f);
        lRT.anchorMax = new Vector2(0.5f, 0.5f);
        lRT.pivot = new Vector2(0.5f, 0.5f);
        lRT.sizeDelta = new Vector2(1300f, 700f);
        var lImg = lessonPanel.AddComponent<Image>();
        lImg.color = new Color(0.06f, 0.06f, 0.08f, 0.95f);

        lessonTitle = MakeText(lessonPanel.transform, "", 56, TextAnchor.UpperCenter);
        lessonTitle.fontStyle = FontStyle.Bold;
        var ltRT = lessonTitle.GetComponent<RectTransform>();
        ltRT.anchorMin = new Vector2(0f, 1f);
        ltRT.anchorMax = new Vector2(1f, 1f);
        ltRT.pivot = new Vector2(0.5f, 1f);
        ltRT.sizeDelta = new Vector2(0f, 120f);
        ltRT.anchoredPosition = new Vector2(0f, -28f);

        lessonBody = MakeText(lessonPanel.transform, "", 30, TextAnchor.UpperLeft);
        var lbRT = lessonBody.GetComponent<RectTransform>();
        lbRT.anchorMin = new Vector2(0f, 0f);
        lbRT.anchorMax = new Vector2(1f, 1f);
        lbRT.offsetMin = new Vector2(56f, 96f);
        lbRT.offsetMax = new Vector2(-56f, -170f);

        restartHint = MakeText(lessonPanel.transform, "Pressione [A] no controle para reiniciar", 28, TextAnchor.LowerCenter);
        restartHint.color = new Color(0.85f, 0.85f, 0.85f);
        var hRT = restartHint.GetComponent<RectTransform>();
        hRT.anchorMin = new Vector2(0f, 0f);
        hRT.anchorMax = new Vector2(1f, 0f);
        hRT.pivot = new Vector2(0.5f, 0f);
        hRT.sizeDelta = new Vector2(0f, 56f);
        hRT.anchoredPosition = new Vector2(0f, 30f);

        lessonPanel.SetActive(false);

        // Posicao inicial: ja em frente a cabeca, sem espera.
        if (playerHead != null)
        {
            canvasRT.position = playerHead.position + playerHead.forward * hudDistance
                                + Vector3.up * hudVerticalOffset;
            canvasRT.rotation = Quaternion.LookRotation(canvasRT.position - playerHead.position, Vector3.up);
        }
    }

    void FollowHead()
    {
        if (canvasRT == null || playerHead == null) return;

        // Pose-alvo: em frente a cabeca, mantendo yaw (sem incliar com pitch/roll
        // para nao deixar o player tonto).
        Vector3 headPos = playerHead.position;
        Vector3 fwd = playerHead.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;
        fwd.Normalize();

        Vector3 targetPos = headPos + fwd * hudDistance + Vector3.up * hudVerticalOffset;
        Quaternion targetRot = Quaternion.LookRotation(targetPos - headPos, Vector3.up);

        // hudFollowSmoothing perto de 0 = HUD basicamente travado a cabeca.
        // Perto de 1 = HUD instantaneo (segue exato a cada frame).
        float t = Mathf.Clamp01(hudFollowSmoothing);
        // Lerp baseado em frame; multiplico por 30 pra ter uma escala razoavel.
        float k = 1f - Mathf.Pow(1f - t, Time.deltaTime * 30f);
        canvasRT.position = Vector3.Lerp(canvasRT.position, targetPos, k);
        canvasRT.rotation = Quaternion.Slerp(canvasRT.rotation, targetRot, k);
    }

    Text MakeText(Transform parent, string content, int fontSize, TextAnchor align)
    {
        var go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = fontSize;
        t.alignment = align;
        t.text = content;
        t.color = Color.white;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    void ShowInstruction(string msg)
    {
        if (instructionText != null) instructionText.text = msg;
    }

    void ShowLesson(string title, string body, Color titleColor)
    {
        if (lessonTitle != null) { lessonTitle.text = title; lessonTitle.color = titleColor; }
        if (lessonBody != null) lessonBody.text = body;
        if (lessonPanel != null) lessonPanel.SetActive(true);
    }

    // ─── Restart (botao A do controle direito) ────────────────────

    void CheckRestartInput()
    {
        bool restartPressed = false;

#if UNITY_2018_1_OR_NEWER
        // OVRInput vem do Meta XR SDK (com.meta.xr.sdk.core), ja presente no projeto.
        try
        {
            if (OVRInput.GetDown(OVRInput.Button.One) ||              // A
                OVRInput.GetDown(OVRInput.Button.Three) ||            // X (left)
                OVRInput.GetDown(OVRInput.Button.Start))              // Menu
            {
                restartPressed = true;
            }
        }
        catch { /* SDK ausente em algum contexto — ignora */ }
#endif

        if (restartPressed)
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // ─── Particle exhaust (idem versao anterior) ──────────────────

    void BuildExhausts()
    {
        if (busTransform != null)
            CreateExhaust("BusExhaust", busTransform,
                new Vector3(-0.525f, -0.4f, -0.22f), 0.42f, 9f);
        if (carTransform != null)
            CreateExhaust("CarExhaust", carTransform,
                new Vector3(-0.555f, -0.367f, 0.194f), 0.24f, 7f);
    }

    void CreateExhaust(string name, Transform parent, Vector3 localPos, float startSize, float rate)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        // Compensa a escala nao-uniforme do veiculo (e um cubo escalado).
        Vector3 ps = parent.localScale;
        if (ps.x != 0f && ps.y != 0f && ps.z != 0f)
            go.transform.localScale = new Vector3(1f / ps.x, 1f / ps.y, 1f / ps.z);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;

        var psys = go.AddComponent<ParticleSystem>();

        var main = psys.main;
        main.duration = 5f;
        main.loop = true;
        main.startLifetime = 1.6f;
        main.startSpeed = 1.2f;
        main.startSize = startSize;
        main.startColor = new Color(0.55f, 0.55f, 0.55f, 0.7f);
        main.maxParticles = 80;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = -0.03f;
        main.playOnAwake = true;

        var emission = psys.emission;
        emission.rateOverTime = rate;

        var shape = psys.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 18f;
        shape.radius = 0.08f;
        shape.rotation = new Vector3(0f, -90f, 0f);

        var sizeOverLife = psys.sizeOverLifetime;
        sizeOverLife.enabled = true;
        var sizeCurve = new AnimationCurve(
            new Keyframe(0f, 0.6f),
            new Keyframe(1f, 2.4f));
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        var colorOverLife = psys.colorOverLifetime;
        colorOverLife.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(new Color(0.35f, 0.35f, 0.35f), 0f),
                new GradientColorKey(new Color(0.75f, 0.75f, 0.75f), 1f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.7f, 0f),
                new GradientAlphaKey(0.4f, 0.5f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLife.color = new ParticleSystem.MinMaxGradient(grad);

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = GetSmokeMaterial();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
    }

    Material GetSmokeMaterial()
    {
        if (smokeMaterialCache != null) return smokeMaterialCache;

        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        var mat = new Material(sh);

        Color smokeColor = new Color(0.6f, 0.6f, 0.6f, 0.75f);
        mat.color = smokeColor;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", smokeColor);

        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

        smokeMaterialCache = mat;
        return mat;
    }
}
