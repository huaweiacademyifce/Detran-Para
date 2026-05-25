using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MotoChecklist.EditorTools
{
    // Constrói a cena "Checklist da Moto" em modo primeira pessoa com crosshair central.
    // Menu: Moto Checklist > Build Garage Scene.
    public static class MotoChecklistSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/MotoChecklistGarage.unity";

        [MenuItem("Moto Checklist/Build Garage Scene")]
        public static void BuildScene()
        {
            if (!Application.isBatchMode &&
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // =====================================================
            //                         GARAGEM
            // =====================================================
            var garage = new GameObject("Garage");

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.SetParent(garage.transform);
            floor.transform.localScale = new Vector3(1.5f, 1f, 1.5f);
            SetMaterial(floor, MakeMat("M_Floor", new Color(0.35f, 0.36f, 0.38f)));

            var walls = new GameObject("Walls");
            walls.transform.SetParent(garage.transform);

            CreateWall("Wall_Back",  new Vector3(0f,    2.5f,  7.5f), new Vector3(15f, 5f,   0.2f), walls.transform);
            CreateWall("Wall_Left",  new Vector3(-7.5f, 2.5f,  0f),   new Vector3(0.2f, 5f, 15f),   walls.transform);
            CreateWall("Wall_Right", new Vector3(7.5f,  2.5f,  0f),   new Vector3(0.2f, 5f, 15f),   walls.transform);

            var ceiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ceiling.name = "Ceiling";
            ceiling.transform.SetParent(garage.transform);
            ceiling.transform.position = new Vector3(0f, 5f, 0f);
            ceiling.transform.localScale = new Vector3(15f, 0.2f, 15f);
            SetMaterial(ceiling, MakeMat("M_Ceiling", new Color(0.85f, 0.85f, 0.85f)));
            Object.DestroyImmediate(ceiling.GetComponent<Collider>());

            var garageDoor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            garageDoor.name = "GarageDoor";
            garageDoor.transform.SetParent(garage.transform);
            garageDoor.transform.position = new Vector3(0f, 2.5f, -7.5f);
            garageDoor.transform.localScale = new Vector3(15f, 5f, 0.2f);
            SetMaterial(garageDoor, MakeMat("M_GarageDoor", new Color(0.28f, 0.34f, 0.46f)));

            var lampGO = new GameObject("CeilingLamp");
            lampGO.transform.SetParent(garage.transform);
            lampGO.transform.position = new Vector3(0f, 4.8f, 0f);
            var lamp = lampGO.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.95f, 0.85f);
            lamp.intensity = 2.5f;
            lamp.range = 14f;

            // =====================================================
            //                  BANCADA + CAPACETE
            // =====================================================
            var bench = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bench.name = "Bench";
            bench.transform.position = new Vector3(-3.5f, 0.5f, -2f);
            bench.transform.localScale = new Vector3(1.6f, 1f, 1.2f);
            SetMaterial(bench, MakeMat("M_Bench", new Color(0.55f, 0.42f, 0.3f)));

            var helmet = new GameObject("Helmet");
            helmet.transform.position = new Vector3(-3.5f, 1.2f, -2f);

            var helmetMesh = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            helmetMesh.name = "HelmetMesh";
            helmetMesh.transform.SetParent(helmet.transform, false);
            helmetMesh.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
            SetMaterial(helmetMesh, MakeMat("M_Helmet", new Color(0.7f, 0.12f, 0.12f)));
            Object.DestroyImmediate(helmetMesh.GetComponent<Collider>());

            var helmetCol = helmet.AddComponent<SphereCollider>();
            helmetCol.radius = 0.27f;
            helmetCol.center = new Vector3(0f, 0f, 0.06f);
            helmetCol.isTrigger = true;

            var visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visor.name = "Visor";
            visor.transform.SetParent(helmet.transform, false);
            visor.transform.localPosition = new Vector3(0f, 0.02f, -0.32f);
            visor.transform.localScale = new Vector3(0.45f, 0.22f, 0.06f);
            SetMaterial(visor, MakeMat("M_Visor", new Color(0.18f, 0.22f, 0.3f)));

            // =====================================================
            //                        MOTO
            // =====================================================
            var moto = new GameObject("Motorcycle");
            moto.transform.position = Vector3.zero;

            MakePart(moto.transform, "Body",
                new Vector3(0f, 0.7f, 0f), new Vector3(0.6f, 0.5f, 1.8f),
                new Color(0.15f, 0.15f, 0.18f), removeCollider: true);

            MakePart(moto.transform, "Seat",
                new Vector3(0f, 1.0f, 0.4f), new Vector3(0.5f, 0.1f, 0.7f),
                new Color(0.05f, 0.05f, 0.05f), removeCollider: true);

            MakePart(moto.transform, "Handlebar",
                new Vector3(0f, 1.15f, -0.7f), new Vector3(0.8f, 0.05f, 0.05f),
                new Color(0.3f, 0.3f, 0.3f), removeCollider: true);

            MakePart(moto.transform, "Dashboard",
                new Vector3(0f, 1.18f, -0.55f), new Vector3(0.3f, 0.08f, 0.12f),
                new Color(0.05f, 0.05f, 0.05f), removeCollider: true);

            var frontTire = MakeWheel(moto.transform, "FrontTire", new Vector3(0f, 0.4f, -0.85f));
            var rearTire  = MakeWheel(moto.transform, "RearTire",  new Vector3(0f, 0.4f,  0.9f));

            var headlight = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            headlight.name = "Headlight";
            headlight.transform.SetParent(moto.transform, false);
            headlight.transform.localPosition = new Vector3(0f, 0.85f, -1f);
            headlight.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);
            SetMaterial(headlight, MakeMat("M_Headlight", new Color(0.95f, 0.92f, 0.65f), emission: true));

            var fuelTank = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fuelTank.name = "FuelTank";
            fuelTank.transform.SetParent(moto.transform, false);
            fuelTank.transform.localPosition = new Vector3(0f, 1.0f, -0.15f);
            fuelTank.transform.localScale = new Vector3(0.55f, 0.35f, 0.7f);
            SetMaterial(fuelTank, MakeMat("M_FuelTank", new Color(0.65f, 0.15f, 0.15f)));

            var leftMirror  = MakeMirror(moto.transform, "LeftMirror",  new Vector3(-0.4f, 1.3f, -0.6f));
            var rightMirror = MakeMirror(moto.transform, "RightMirror", new Vector3( 0.4f, 1.3f, -0.6f));

            // =====================================================
            //          BOTÃO "DIRIGIR MOTO" 3D (no mundo)
            // =====================================================
            // Quiosque à direita da moto, visível desde o ponto inicial do jogador.
            var kiosk = new GameObject("DriveKiosk");
            kiosk.transform.position = new Vector3(3.5f, 0f, -3f);

            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pillar.name = "Pillar";
            pillar.transform.SetParent(kiosk.transform, false);
            pillar.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            pillar.transform.localScale = new Vector3(0.3f, 1.1f, 0.3f);
            SetMaterial(pillar, MakeMat("M_KioskPillar", new Color(0.25f, 0.25f, 0.28f)));

            var drivePanel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            drivePanel.name = "DriveButton3D";
            drivePanel.transform.SetParent(kiosk.transform, false);
            drivePanel.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            drivePanel.transform.localRotation = Quaternion.Euler(0f, -25f, 0f);
            drivePanel.transform.localScale = new Vector3(1.1f, 0.55f, 0.08f);
            SetMaterial(drivePanel, MakeMat("M_DriveButton", new Color(0.92f, 0.55f, 0.12f), emission: true));

            var driveLabelGO = new GameObject("Label");
            driveLabelGO.transform.SetParent(drivePanel.transform, false);
            driveLabelGO.transform.localPosition = new Vector3(0f, 0f, -0.55f);
            driveLabelGO.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            driveLabelGO.transform.localScale = new Vector3(0.95f, 1.9f, 1f);
            var driveLabel = driveLabelGO.AddComponent<TextMeshPro>();
            driveLabel.text = "DIRIGIR\nMOTO";
            driveLabel.fontSize = 2.2f;
            driveLabel.alignment = TextAlignmentOptions.Center;
            driveLabel.color = Color.white;
            driveLabel.fontStyle = FontStyles.Bold;

            // =====================================================
            //                      PLAYER (FPS)
            // =====================================================
            var player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 1f, -5f);
            // Olha para +Z (em direção à moto e ao quiosque).
            player.transform.rotation = Quaternion.identity;

            var cc = player.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0f, 0f);
            cc.height = 1.8f;
            cc.radius = 0.35f;

            var fpc = player.AddComponent<FirstPersonController>();

            // =====================================================
            //                CÂMERA (filha do Player)
            // =====================================================
            var mainCam = Camera.main;
            if (mainCam == null)
            {
                var camGO = new GameObject("Main Camera");
                camGO.tag = "MainCamera";
                mainCam = camGO.AddComponent<Camera>();
                camGO.AddComponent<AudioListener>();
            }
            mainCam.gameObject.name = "Main Camera";
            mainCam.clearFlags = CameraClearFlags.Skybox;
            mainCam.fieldOfView = 70f;
            mainCam.nearClipPlane = 0.05f;

            // Remove componentes de câmera antigos se existirem (orbital).
            var oldCamCtrl = mainCam.GetComponent<CameraController>();
            if (oldCamCtrl != null) Object.DestroyImmediate(oldCamCtrl);

            mainCam.transform.SetParent(player.transform, false);
            mainCam.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            mainCam.transform.localRotation = Quaternion.identity;

            SetPrivate(fpc, "cameraPivot", mainCam.transform);

            var raycaster = mainCam.GetComponent<PointerRaycaster>();
            if (raycaster == null) raycaster = mainCam.gameObject.AddComponent<PointerRaycaster>();
            SetPrivate(raycaster, "cam", mainCam);
            // Garante modo ScreenCenter para usar com crosshair.
            SetPrivateEnum(raycaster, "origin", (int)PointerRaycaster.RaycastOrigin.ScreenCenter);

            // =====================================================
            //                LEVEL MANAGER
            // =====================================================
            var levelManagerGO = new GameObject("LevelManager");
            var checklist = levelManagerGO.AddComponent<ChecklistManager>();
            var levelMgr = levelManagerGO.AddComponent<MotorcycleGarageLevelManager>();
            SetPrivate(levelMgr, "checklistManager", checklist);

            // =====================================================
            //                ITENS INTERATIVOS
            // =====================================================
            var items = new List<ChecklistItem>();
            var interactables = new List<DesktopInteractableObject>();

            // Checklist simplificado: 4 itens (Helmet, Headlight, Mirror, LicensePlate).
            // Os GameObjects 'visor', 'fuelTank', 'frontTire', 'rearTire' continuam sendo
            // criados visualmente como decoracao, mas sem ChecklistItem.
            SetupInteractive(helmet,      ChecklistItemType.Helmet,       checklist, items, interactables, helmetMesh.GetComponent<Renderer>());
            SetupInteractive(headlight,   ChecklistItemType.Headlight,    checklist, items, interactables);
            SetupInteractive(leftMirror,  ChecklistItemType.Mirror,       checklist, items, interactables);
            SetupInteractive(rightMirror, ChecklistItemType.Mirror,       checklist, items, interactables);
            // Placa: se voce tiver um GameObject "licensePlate" criado em outro lugar,
            // chame SetupInteractive aqui passando ChecklistItemType.LicensePlate.

            // Botão Dirigir Moto 3D: usa o mesmo pipeline (DesktopInteractableObject + HighlightOnHover),
            // mas o evento de clique chama checklist.FinishChecklist.
            SetupDriveButton(drivePanel, checklist, interactables);

            SetPrivateObjectList(levelMgr, "interactables", interactables);
            SetPrivateObjectList(levelMgr, "items", items);

            // =====================================================
            //                    CANVAS / UI
            // =====================================================
            EnsureEventSystem();

            var canvasGO = new GameObject("Canvas_UI",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var ui = canvasGO.AddComponent<ChecklistUIManager>();
            SetPrivate(ui, "manager", checklist);

            BuildHUDAndResult(canvasGO.transform, ui);
            BuildCrosshair(canvasGO.transform);

            // =====================================================
            //                    SALVAR CENA
            // =====================================================
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[Moto Checklist] Cena criada em {ScenePath}.");
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    "Moto Checklist",
                    $"Cena criada em:\n{ScenePath}\n\n" +
                    "Controles: WASD anda, mouse olha, clique esquerdo interage com o crosshair.\n" +
                    "Esc libera o cursor.\n\n" +
                    "Se os textos da UI estiverem em branco, importe TMP Essentials " +
                    "(Window > TextMeshPro > Import TMP Essential Resources).",
                    "OK");
            }
        }

        // =====================================================
        //                    UI: HUD + RESULT
        // =====================================================
        private static void BuildHUDAndResult(Transform canvas, ChecklistUIManager ui)
        {
            var title = MakeText("TitleText", canvas, "Checklist da Moto",
                anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f),
                pivot: new Vector2(0f, 1f),
                anchoredPos: new Vector2(40f, -40f), size: new Vector2(800f, 70f),
                fontSize: 48, align: TextAlignmentOptions.Left,
                color: Color.white, fontStyle: FontStyles.Bold);

            var instruction = MakeText("InstructionText", canvas,
                "Verifique os itens antes de sair. WASD anda, mouse olha, clique interage.",
                anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f),
                pivot: new Vector2(0f, 1f),
                anchoredPos: new Vector2(40f, -115f), size: new Vector2(1000f, 40f),
                fontSize: 24, align: TextAlignmentOptions.Left,
                color: new Color(0.85f, 0.85f, 0.85f));

            // Painel de fundo das linhas do checklist.
            var checklistBg = new GameObject("ChecklistPanel",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            checklistBg.transform.SetParent(canvas, false);
            var bgRT = checklistBg.GetComponent<RectTransform>();
            bgRT.anchorMin = bgRT.anchorMax = new Vector2(0f, 1f);
            bgRT.pivot = new Vector2(0f, 1f);
            bgRT.anchoredPosition = new Vector2(40f, -170f);
            bgRT.sizeDelta = new Vector2(560f, 420f);
            checklistBg.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            checklistBg.GetComponent<Image>().raycastTarget = false;

            var vlg = checklistBg.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(20, 20, 20, 20);
            vlg.spacing = 8;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var lineTexts = new List<TMP_Text>();
            string[] labels = {
                "Capacete colocado",
                "Viseira instalada ou abaixada",
                "Gasolina suficiente",
                "Retrovisores ajustados",
                "Pneus em boas condições",
                "Farol funcionando"
            };
            for (int i = 0; i < 6; i++)
            {
                var line = MakeText($"Line_{(ChecklistGroup)i}", checklistBg.transform,
                    "☐ " + labels[i],
                    anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(1f, 1f),
                    pivot: new Vector2(0f, 1f),
                    anchoredPos: Vector2.zero, size: new Vector2(0f, 52f),
                    fontSize: 28, align: TextAlignmentOptions.Left,
                    color: Color.white);
                line.raycastTarget = false;
                var le = line.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 52f;
                lineTexts.Add(line);
            }

            var score = MakeText("ScoreText", canvas, "Pontuação: 0/100",
                anchorMin: new Vector2(1f, 1f), anchorMax: new Vector2(1f, 1f),
                pivot: new Vector2(1f, 1f),
                anchoredPos: new Vector2(-40f, -40f), size: new Vector2(420f, 70f),
                fontSize: 38, align: TextAlignmentOptions.Right,
                color: Color.white, fontStyle: FontStyles.Bold);
            score.raycastTarget = false;

            var feedbackBg = new GameObject("FeedbackPanel",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            feedbackBg.transform.SetParent(canvas, false);
            var fbRT = feedbackBg.GetComponent<RectTransform>();
            fbRT.anchorMin = new Vector2(0.5f, 0f);
            fbRT.anchorMax = new Vector2(0.5f, 0f);
            fbRT.pivot = new Vector2(0.5f, 0f);
            fbRT.anchoredPosition = new Vector2(0f, 120f);
            fbRT.sizeDelta = new Vector2(1300f, 110f);
            feedbackBg.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
            feedbackBg.GetComponent<Image>().raycastTarget = false;

            var feedback = MakeText("FeedbackText", feedbackBg.transform, "",
                anchorMin: Vector2.zero, anchorMax: Vector2.one,
                pivot: new Vector2(0.5f, 0.5f),
                anchoredPos: Vector2.zero, size: Vector2.zero,
                fontSize: 28, align: TextAlignmentOptions.Center,
                color: new Color(1f, 0.95f, 0.7f));
            feedback.raycastTarget = false;
            feedback.margin = new Vector4(20, 10, 20, 10);

            // Painel de resultado (oculto).
            var resultPanel = new GameObject("ResultPanel",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            resultPanel.transform.SetParent(canvas, false);
            var rpRT = resultPanel.GetComponent<RectTransform>();
            rpRT.anchorMin = Vector2.zero;
            rpRT.anchorMax = Vector2.one;
            rpRT.offsetMin = rpRT.offsetMax = Vector2.zero;
            resultPanel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.78f);

            var card = new GameObject("ResultCard",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            card.transform.SetParent(resultPanel.transform, false);
            var cardRT = card.GetComponent<RectTransform>();
            cardRT.anchorMin = cardRT.anchorMax = new Vector2(0.5f, 0.5f);
            cardRT.pivot = new Vector2(0.5f, 0.5f);
            cardRT.anchoredPosition = Vector2.zero;
            cardRT.sizeDelta = new Vector2(1200f, 820f);
            card.GetComponent<Image>().color = new Color(0.1f, 0.1f, 0.14f, 0.96f);

            var resultTitle = MakeText("ResultTitle", card.transform, "Resultado do Checklist",
                anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f),
                pivot: new Vector2(0.5f, 1f),
                anchoredPos: new Vector2(0f, -30f), size: new Vector2(1100f, 90f),
                fontSize: 56, align: TextAlignmentOptions.Center,
                color: Color.white, fontStyle: FontStyles.Bold);

            var resultScore = MakeText("ResultScoreText", card.transform,
                "Pontuação final: 0/100\nItens concluídos: 0/6\nItens pendentes: 6/6",
                anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f),
                pivot: new Vector2(0.5f, 1f),
                anchoredPos: new Vector2(0f, -150f), size: new Vector2(1000f, 140f),
                fontSize: 32, align: TextAlignmentOptions.Center,
                color: new Color(0.9f, 0.9f, 0.9f));

            var resultCompleted = MakeText("ResultCompletedList", card.transform, "",
                anchorMin: new Vector2(0f, 0f), anchorMax: new Vector2(0.5f, 1f),
                pivot: new Vector2(0f, 1f),
                anchoredPos: new Vector2(40f, -320f), size: new Vector2(-60f, -480f),
                fontSize: 26, align: TextAlignmentOptions.TopLeft,
                color: new Color(0.6f, 0.95f, 0.6f));

            var resultPending = MakeText("ResultPendingList", card.transform, "",
                anchorMin: new Vector2(0.5f, 0f), anchorMax: new Vector2(1f, 1f),
                pivot: new Vector2(0f, 1f),
                anchoredPos: new Vector2(20f, -320f), size: new Vector2(-60f, -480f),
                fontSize: 26, align: TextAlignmentOptions.TopLeft,
                color: new Color(1f, 0.85f, 0.4f));

            var resultMessage = MakeText("ResultFinalMessage", card.transform, "",
                anchorMin: new Vector2(0.5f, 0f), anchorMax: new Vector2(0.5f, 0f),
                pivot: new Vector2(0.5f, 0f),
                anchoredPos: new Vector2(0f, 160f), size: new Vector2(1100f, 120f),
                fontSize: 30, align: TextAlignmentOptions.Center,
                color: new Color(1f, 0.95f, 0.7f));

            var restartBtn = MakeButton("RestartButton", card.transform, "Refazer Checklist",
                anchorMin: new Vector2(0.5f, 0f), anchorMax: new Vector2(0.5f, 0f),
                pivot: new Vector2(0.5f, 0f),
                anchoredPos: new Vector2(0f, 40f), size: new Vector2(380f, 100f),
                bgColor: new Color(0.85f, 0.55f, 0.15f, 1f), fontSize: 36);

            resultPanel.SetActive(false);

            // Wire UI refs (driveButton fica null — usamos botão 3D no mundo).
            SetPrivate(ui, "titleText", title);
            SetPrivate(ui, "instructionText", instruction);
            SetPrivate(ui, "scoreText", score);
            SetPrivate(ui, "feedbackText", feedback);
            SetPrivate(ui, "restartButton", restartBtn);
            SetPrivate(ui, "resultPanel", resultPanel);
            SetPrivate(ui, "resultTitleText", resultTitle);
            SetPrivate(ui, "resultScoreText", resultScore);
            SetPrivate(ui, "resultCompletedListText", resultCompleted);
            SetPrivate(ui, "resultPendingListText", resultPending);
            SetPrivate(ui, "resultFinalMessageText", resultMessage);

            var so = new SerializedObject(ui);
            var linesProp = so.FindProperty("lines");
            linesProp.arraySize = 6;
            for (int i = 0; i < 6; i++)
            {
                var element = linesProp.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("group").enumValueIndex = i;
                element.FindPropertyRelative("label").objectReferenceValue = lineTexts[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // =====================================================
        //                  CROSSHAIR
        // =====================================================
        private static void BuildCrosshair(Transform canvas)
        {
            var crGO = new GameObject("Crosshair", typeof(RectTransform));
            crGO.transform.SetParent(canvas, false);
            var rt = crGO.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(60f, 60f);

            var tmp = crGO.AddComponent<TextMeshProUGUI>();
            tmp.text = "+";
            tmp.fontSize = 64;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 1f, 1f, 0.9f);
            tmp.fontStyle = FontStyles.Bold;
            tmp.raycastTarget = false; // não bloqueia cliques na UI
        }

        // =====================================================
        //               BOTÃO 3D "DIRIGIR MOTO"
        // =====================================================
        private static void SetupDriveButton(GameObject panel, ChecklistManager checklist,
                                              List<DesktopInteractableObject> interactables)
        {
            // O cubo do painel já tem BoxCollider (das primitivas).
            var col = panel.GetComponent<Collider>();
            if (col != null) col.isTrigger = false; // o painel é sólido (kiosk-like)

            var highlight = panel.AddComponent<HighlightOnHover>();
            SetPrivate(highlight, "targetRenderer", panel.GetComponent<Renderer>());

            var interactable = panel.AddComponent<DesktopInteractableObject>();
            UnityEventTools.AddPersistentListener(interactable.OnClickedEvent,
                new UnityAction(checklist.FinishChecklist));
            UnityEventTools.AddPersistentListener(interactable.OnHoverEnterEvent,
                new UnityAction(highlight.HoverEnter));
            UnityEventTools.AddPersistentListener(interactable.OnHoverExitEvent,
                new UnityAction(highlight.HoverExit));

            interactables.Add(interactable);
        }

        // =====================================================
        //                  HELPERS GERAIS
        // =====================================================

        private static void CreateWall(string name, Vector3 pos, Vector3 size, Transform parent)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent);
            wall.transform.position = pos;
            wall.transform.localScale = size;
            SetMaterial(wall, MakeMat("M_" + name, new Color(0.75f, 0.7f, 0.6f)));
        }

        private static GameObject MakePart(Transform parent, string name, Vector3 localPos,
                                            Vector3 localScale, Color color, bool removeCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            SetMaterial(go, MakeMat("M_" + name, color));
            if (removeCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject MakeWheel(Transform parent, string name, Vector3 localPos)
        {
            var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wheel.name = name;
            wheel.transform.SetParent(parent, false);
            wheel.transform.localPosition = localPos;
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            wheel.transform.localScale = new Vector3(0.7f, 0.1f, 0.7f);
            SetMaterial(wheel, MakeMat("M_" + name, new Color(0.08f, 0.08f, 0.08f)));
            return wheel;
        }

        private static GameObject MakeMirror(Transform parent, string name, Vector3 localPos)
        {
            var mirrorHead = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mirrorHead.name = name;
            mirrorHead.transform.SetParent(parent, false);
            mirrorHead.transform.localPosition = localPos;
            mirrorHead.transform.localScale = new Vector3(0.18f, 0.18f, 0.18f);
            SetMaterial(mirrorHead, MakeMat("M_" + name, new Color(0.75f, 0.78f, 0.85f)));

            var stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stem.name = name + "_Stem";
            stem.transform.SetParent(mirrorHead.transform, false);
            stem.transform.localPosition = new Vector3(0f, -0.7f, 0f);
            stem.transform.localScale = new Vector3(0.15f, 0.7f, 0.15f);
            SetMaterial(stem, MakeMat("M_" + name + "_Stem", new Color(0.3f, 0.3f, 0.3f)));
            Object.DestroyImmediate(stem.GetComponent<Collider>());

            return mirrorHead;
        }

        private static void SetupInteractive(GameObject go, ChecklistItemType type,
                                              ChecklistManager manager,
                                              List<ChecklistItem> items,
                                              List<DesktopInteractableObject> interactables,
                                              Renderer overrideRenderer = null)
        {
            var col = go.GetComponent<Collider>();
            if (col == null) col = go.AddComponent<BoxCollider>();
            // Trigger: o jogador não esbarra no item, mas o raycast (QueryTriggerInteraction.Collide) detecta.
            col.isTrigger = true;

            var rend = overrideRenderer != null ? overrideRenderer : go.GetComponent<Renderer>();

            var item = go.AddComponent<ChecklistItem>();
            SetPrivateEnum(item, "itemType", (int)type);
            SetPrivate(item, "manager", manager);
            SetPrivate(item, "targetRenderer", rend);

            var highlight = go.AddComponent<HighlightOnHover>();
            SetPrivate(highlight, "targetRenderer", rend);

            var interactable = go.AddComponent<DesktopInteractableObject>();
            UnityEventTools.AddPersistentListener(interactable.OnClickedEvent,    new UnityAction(item.Trigger));
            UnityEventTools.AddPersistentListener(interactable.OnHoverEnterEvent, new UnityAction(highlight.HoverEnter));
            UnityEventTools.AddPersistentListener(interactable.OnHoverExitEvent,  new UnityAction(highlight.HoverExit));

            items.Add(item);
            interactables.Add(interactable);
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        private static TMP_Text MakeText(string name, Transform parent, string text,
                                          Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
                                          Vector2 anchoredPos, Vector2 size,
                                          int fontSize, TextAlignmentOptions align,
                                          Color color, FontStyles fontStyle = FontStyles.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.color = color;
            tmp.fontStyle = fontStyle;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static Button MakeButton(string name, Transform parent, string label,
                                          Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
                                          Vector2 anchoredPos, Vector2 size,
                                          Color bgColor, int fontSize)
        {
            var go = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            go.GetComponent<Image>().color = bgColor;

            var labelGO = new GameObject("Label", typeof(RectTransform));
            labelGO.transform.SetParent(go.transform, false);
            var labelRT = labelGO.GetComponent<RectTransform>();
            labelRT.anchorMin = Vector2.zero;
            labelRT.anchorMax = Vector2.one;
            labelRT.offsetMin = labelRT.offsetMax = Vector2.zero;
            var tmp = labelGO.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.fontStyle = FontStyles.Bold;

            return go.GetComponent<Button>();
        }

        // ---------- Materiais ----------
        private static Material MakeMat(string name, Color color, bool emission = false)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);

            // CRÍTICO: sempre habilitar a keyword _EMISSION para que MaterialPropertyBlock
            // consiga injetar _EmissionColor em runtime (caso contrário a keyword fica off
            // e o shader pula totalmente a emissão).
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", emission ? color * 2f : Color.black);

            return mat;
        }

        private static void SetMaterial(GameObject go, Material mat)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }

        // ---------- Wiring de campos [SerializeField] privados ----------
        private static void SetPrivate(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p != null) { p.objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        private static void SetPrivateEnum(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p != null) { p.enumValueIndex = value; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        private static void SetPrivateObjectList<T>(Object target, string field, IList<T> values)
            where T : Object
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) return;
            p.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
                p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
