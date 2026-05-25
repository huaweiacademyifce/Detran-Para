using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PedestreSeguro.EditorTools
{
    // Constrói a primeira fase de "Pedestre Seguro" automaticamente.
    // Menu: Pedestre Seguro > Build First Phase Scene.
    // Cria a cena em Assets/Scenes/PedestreSeguro.unity já com todos os componentes,
    // referências e materiais URP devidamente configurados.
    public static class PedestreSeguroSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/PedestreSeguro.unity";

        [MenuItem("Pedestre Seguro/Build First Phase Scene")]
        public static void BuildScene()
        {
            // Em batch mode pulamos os prompts interativos.
            if (!Application.isBatchMode &&
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // ---------- CHÃO ----------
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(6f, 1f, 4f);
            SetMaterial(ground, MakeMat("M_Ground", new Color(0.32f, 0.5f, 0.22f)));

            // ---------- RUA ----------
            var road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name = "Road";
            road.transform.position = new Vector3(0f, 0.02f, 0f);
            road.transform.localScale = new Vector3(40f, 0.04f, 8f);
            SetMaterial(road, MakeMat("M_Road", new Color(0.18f, 0.18f, 0.18f)));
            Object.DestroyImmediate(road.GetComponent<Collider>());

            // ---------- CALÇADAS ----------
            var sidewalkStart = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sidewalkStart.name = "Sidewalk_Start";
            sidewalkStart.transform.position = new Vector3(0f, 0.1f, -6f);
            sidewalkStart.transform.localScale = new Vector3(40f, 0.2f, 4f);
            SetMaterial(sidewalkStart, MakeMat("M_Sidewalk", new Color(0.72f, 0.72f, 0.72f)));

            var sidewalkEnd = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sidewalkEnd.name = "Sidewalk_End";
            sidewalkEnd.transform.position = new Vector3(0f, 0.1f, 6f);
            sidewalkEnd.transform.localScale = new Vector3(40f, 0.2f, 4f);
            SetMaterial(sidewalkEnd, MakeMat("M_Sidewalk_End", new Color(0.72f, 0.72f, 0.72f)));

            // ---------- FAIXA DE PEDESTRES ----------
            var crosswalkRoot = new GameObject("Crosswalk");
            crosswalkRoot.transform.position = new Vector3(0f, 0.05f, 0f);
            var stripeMat = MakeMat("M_CrosswalkStripe", Color.white);
            const int stripeCount = 6;
            const float stripeSpacing = 1.4f;
            float startZ = -((stripeCount - 1) * stripeSpacing) * 0.5f;
            for (int i = 0; i < stripeCount; i++)
            {
                var stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stripe.name = $"Stripe_{i:00}";
                stripe.transform.SetParent(crosswalkRoot.transform);
                stripe.transform.localPosition = new Vector3(0f, 0f, startZ + i * stripeSpacing);
                stripe.transform.localScale = new Vector3(3f, 0.04f, 0.6f);
                SetMaterial(stripe, stripeMat);
                Object.DestroyImmediate(stripe.GetComponent<Collider>());
            }

            // ---------- SEMÁFORO ----------
            var trafficLightGO = new GameObject("TrafficLight");
            trafficLightGO.transform.position = new Vector3(2.6f, 0f, -4.2f);

            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "Pole";
            pole.transform.SetParent(trafficLightGO.transform);
            pole.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            pole.transform.localScale = new Vector3(0.15f, 1.5f, 0.15f);
            SetMaterial(pole, MakeMat("M_Pole", new Color(0.2f, 0.2f, 0.2f)));
            Object.DestroyImmediate(pole.GetComponent<Collider>());

            var housing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            housing.name = "Housing";
            housing.transform.SetParent(trafficLightGO.transform);
            housing.transform.localPosition = new Vector3(0f, 2.7f, 0f);
            housing.transform.localScale = new Vector3(0.5f, 1.1f, 0.3f);
            SetMaterial(housing, MakeMat("M_Housing", new Color(0.1f, 0.1f, 0.1f)));
            Object.DestroyImmediate(housing.GetComponent<Collider>());

            var redLight = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            redLight.name = "RedLight";
            redLight.transform.SetParent(trafficLightGO.transform);
            redLight.transform.localPosition = new Vector3(0f, 3.05f, -0.16f);
            redLight.transform.localScale = new Vector3(0.32f, 0.32f, 0.32f);
            SetMaterial(redLight, MakeMat("M_RedLight", new Color(1f, 0.1f, 0.1f), emission: true));
            Object.DestroyImmediate(redLight.GetComponent<Collider>());

            var greenLight = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            greenLight.name = "GreenLight";
            greenLight.transform.SetParent(trafficLightGO.transform);
            greenLight.transform.localPosition = new Vector3(0f, 2.5f, -0.16f);
            greenLight.transform.localScale = new Vector3(0.32f, 0.32f, 0.32f);
            SetMaterial(greenLight, MakeMat("M_GreenLight", new Color(0.1f, 1f, 0.2f), emission: true));
            Object.DestroyImmediate(greenLight.GetComponent<Collider>());

            // ---------- CARROS ----------
            var carsRoot = new GameObject("Cars");

            var laneA_Start = MakeWaypoint("Lane_A_Start", new Vector3(-22f, 0.5f, -1.6f), carsRoot.transform);
            var laneA_End = MakeWaypoint("Lane_A_End", new Vector3(22f, 0.5f, -1.6f), carsRoot.transform);
            var laneB_Start = MakeWaypoint("Lane_B_Start", new Vector3(22f, 0.5f, 1.6f), carsRoot.transform);
            var laneB_End = MakeWaypoint("Lane_B_End", new Vector3(-22f, 0.5f, 1.6f), carsRoot.transform);

            var car1 = MakeCar("Car_01", new Color(0.85f, 0.2f, 0.2f), laneA_Start.position);
            car1.transform.SetParent(carsRoot.transform);
            var car2 = MakeCar("Car_02", new Color(0.2f, 0.5f, 0.9f), laneB_Start.position);
            car2.transform.SetParent(carsRoot.transform);

            // ---------- TRIGGERS ----------
            var triggersRoot = new GameObject("Triggers");
            CreateTrigger("Trigger_Road",        new Vector3(0f, 1f, 0f), new Vector3(40f, 2f, 8f), ZoneType.Road,        triggersRoot.transform);
            CreateTrigger("Trigger_Crosswalk",   new Vector3(0f, 1f, 0f), new Vector3(3f,  2f, 9f), ZoneType.Crosswalk,   triggersRoot.transform);
            CreateTrigger("Trigger_Destination", new Vector3(0f, 1f, 6f), new Vector3(40f, 2f, 4f), ZoneType.Destination, triggersRoot.transform);

            // ---------- JOGADOR ----------
            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 1.1f, -6.5f);
            Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
            var charCtrl = player.AddComponent<CharacterController>();
            charCtrl.center = Vector3.zero;
            charCtrl.height = 2f;
            charCtrl.radius = 0.5f;
            var playerCtrl = player.AddComponent<PlayerController>();
            SetMaterial(player, MakeMat("M_Player", new Color(0.95f, 0.7f, 0.4f)));

            // ---------- CÂMERA ----------
            var mainCam = Camera.main;
            if (mainCam == null)
            {
                var camGO = new GameObject("Main Camera");
                camGO.tag = "MainCamera";
                mainCam = camGO.AddComponent<Camera>();
                camGO.AddComponent<AudioListener>();
            }
            else
            {
                mainCam.gameObject.name = "Main Camera";
            }

            var thirdPerson = mainCam.GetComponent<ThirdPersonCamera>();
            if (thirdPerson == null) thirdPerson = mainCam.gameObject.AddComponent<ThirdPersonCamera>();
            SetPrivate(thirdPerson, "target", player.transform);
            SetPrivate(playerCtrl, "cameraTransform", mainCam.transform);

            // ---------- GAME MANAGER (Mission + TrafficLight) ----------
            var gameManager = new GameObject("GameManager");
            var trafficMgr = gameManager.AddComponent<TrafficLightManager>();
            SetPrivate(trafficMgr, "redLightRenderer", redLight.GetComponent<Renderer>());
            SetPrivate(trafficMgr, "greenLightRenderer", greenLight.GetComponent<Renderer>());

            var missionMgr = gameManager.AddComponent<MissionManager>();
            SetPrivate(missionMgr, "trafficLight", trafficMgr);

            // Vincula carros ao semáforo agora que o manager existe.
            var car1Mover = car1.AddComponent<CarMover>();
            SetPrivate(car1Mover, "startPoint", laneA_Start);
            SetPrivate(car1Mover, "endPoint", laneA_End);
            SetPrivate(car1Mover, "trafficLight", trafficMgr);
            SetPrivate(car1Mover, "speed", 9f);

            var car2Mover = car2.AddComponent<CarMover>();
            SetPrivate(car2Mover, "startPoint", laneB_Start);
            SetPrivate(car2Mover, "endPoint", laneB_End);
            SetPrivate(car2Mover, "trafficLight", trafficMgr);
            SetPrivate(car2Mover, "speed", 7f);

            // ---------- UI ----------
            var canvasGO = new GameObject("Canvas_UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // EventSystem com módulo do novo Input System (ativeInputHandler = 1).
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(null);
            }

            var missionTextGO = MakeTextTMP(
                "MissionText", canvasGO.transform,
                "Aguarde o sinal verde para pedestres e atravesse pela faixa.",
                anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f),
                anchoredPos: new Vector2(0f, -60f), size: new Vector2(1400f, 80f),
                fontSize: 36, alignment: TextAlignmentOptions.Center);

            var scoreTextGO = MakeTextTMP(
                "ScoreText", canvasGO.transform,
                "Pontuação: 0",
                anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f),
                anchoredPos: new Vector2(220f, -50f), size: new Vector2(420f, 60f),
                fontSize: 36, alignment: TextAlignmentOptions.Left);

            var feedbackTextGO = MakeTextTMP(
                "FeedbackText", canvasGO.transform,
                "",
                anchorMin: new Vector2(0.5f, 0.3f), anchorMax: new Vector2(0.5f, 0.3f),
                anchoredPos: Vector2.zero, size: new Vector2(1500f, 120f),
                fontSize: 42, alignment: TextAlignmentOptions.Center,
                color: new Color(1f, 0.95f, 0.6f));

            // Botão de reiniciar (oculto até o fim da fase).
            var restartGO = new GameObject("RestartButton", typeof(RectTransform), typeof(Image), typeof(Button));
            restartGO.transform.SetParent(canvasGO.transform, false);
            var restartRT = restartGO.GetComponent<RectTransform>();
            restartRT.anchorMin = restartRT.anchorMax = new Vector2(0.5f, 0.15f);
            restartRT.anchoredPosition = Vector2.zero;
            restartRT.sizeDelta = new Vector2(300f, 80f);
            restartGO.GetComponent<Image>().color = new Color(0.15f, 0.55f, 0.85f, 0.95f);

            var labelGO = new GameObject("Label", typeof(RectTransform));
            labelGO.transform.SetParent(restartGO.transform, false);
            var labelRT = labelGO.GetComponent<RectTransform>();
            labelRT.anchorMin = Vector2.zero;
            labelRT.anchorMax = Vector2.one;
            labelRT.offsetMin = labelRT.offsetMax = Vector2.zero;
            var labelTMP = labelGO.AddComponent<TextMeshProUGUI>();
            labelTMP.text = "Reiniciar";
            labelTMP.fontSize = 36;
            labelTMP.alignment = TextAlignmentOptions.Center;
            labelTMP.color = Color.white;
            restartGO.SetActive(false);

            var uiManager = canvasGO.AddComponent<UIManager>();
            SetPrivate(uiManager, "missionText", missionTextGO.GetComponent<TextMeshProUGUI>());
            SetPrivate(uiManager, "scoreText", scoreTextGO.GetComponent<TextMeshProUGUI>());
            SetPrivate(uiManager, "feedbackText", feedbackTextGO.GetComponent<TextMeshProUGUI>());
            SetPrivate(uiManager, "restartButton", restartGO.GetComponent<Button>());
            SetPrivate(uiManager, "missionManager", missionMgr);

            // Fecha o ciclo: MissionManager precisa conhecer o UIManager.
            SetPrivate(missionMgr, "uiManager", uiManager);

            // ---------- SALVAR CENA ----------
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[Pedestre Seguro] Cena criada em {ScenePath}.");

            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    "Pedestre Seguro",
                    $"Cena criada com sucesso em:\n{ScenePath}\n\n" +
                    "Aperte Play para testar. Se os textos da UI estiverem vazios, " +
                    "importe \"TMP Essentials\" pelo menu Window > TextMeshPro > Import TMP Essential Resources.",
                    "OK");
            }
        }

        // ---------- HELPERS ----------

        private static Transform MakeWaypoint(string name, Vector3 pos, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            go.transform.SetParent(parent);
            return go.transform;
        }

        private static GameObject MakeCar(string name, Color color, Vector3 position)
        {
            var car = new GameObject(name);
            car.transform.position = position;

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(car.transform, false);
            body.transform.localPosition = Vector3.zero;
            body.transform.localScale = new Vector3(2.2f, 1f, 4f);
            SetMaterial(body, MakeMat($"M_{name}_Body", color));
            Object.DestroyImmediate(body.GetComponent<Collider>());

            var top = GameObject.CreatePrimitive(PrimitiveType.Cube);
            top.name = "Top";
            top.transform.SetParent(car.transform, false);
            top.transform.localPosition = new Vector3(0f, 0.6f, -0.3f);
            top.transform.localScale = new Vector3(2f, 0.7f, 2f);
            SetMaterial(top, MakeMat($"M_{name}_Top", color * 0.55f + new Color(0.05f, 0.05f, 0.05f)));
            Object.DestroyImmediate(top.GetComponent<Collider>());

            return car;
        }

        private static void CreateTrigger(string name, Vector3 worldPos, Vector3 size, ZoneType zone, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.position = worldPos;
            go.transform.SetParent(parent);

            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;

            var tz = go.AddComponent<TriggerZone>();
            SetPrivateEnum(tz, "zoneType", (int)zone);
        }

        private static GameObject MakeTextTMP(
            string name, Transform parent, string text,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 size,
            int fontSize, TextAlignmentOptions alignment,
            Color? color = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = color ?? Color.white;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return go;
        }

        private static Material MakeMat(string name, Color color, bool emission = false)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = new Material(shader) { name = name };

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);

            if (emission)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", color * 2.5f);
            }
            return mat;
        }

        private static void SetMaterial(GameObject go, Material mat)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }

        // Atribui referência em campo [SerializeField] privado de forma segura.
        private static void SetPrivate(Object target, string fieldName, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetPrivate(Object target, string fieldName, float value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.floatValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetPrivateEnum(Object target, string fieldName, int enumIndex)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.enumValueIndex = enumIndex;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
