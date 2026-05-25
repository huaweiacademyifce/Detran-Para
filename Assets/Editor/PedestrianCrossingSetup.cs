// PedestrianCrossingSetup.cs
// Monta a travessia educativa na cena ativa e religa o sistema de trafego:
//   - Semaforo de pedestre (poste preto + 2 luzes: vermelha/verde)
//   - Faixa de pedestres (listras brancas)
//   - Botao poke (prefab Meta OculusInteractionSamplePokeButton + TMP)
//   - Canvas de aviso (world-space, escondido)
//   - Zona de travessia (detecta cruzar no vermelho -> aviso + reset)
//   - Injeta o semaforo em todos os TrafficSpawner
//
// Geometria detectada automaticamente a partir dos spawn/despawn do TrafficSystem.
// Menu: Tools > Detran > Setup Pedestrian Crossing

using System.Collections.Generic;
using System.Linq;
using Detran.Traffic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Detran.EditorTools
{
    public static class PedestrianCrossingSetup
    {
        private const string MenuPath   = "Tools/Detran/Setup Pedestrian Crossing";
        private const string RootName   = "PedestrianCrossing";
        private const string PokeButtonPrefabName = "OculusInteractionSamplePokeButton";

        [MenuItem(MenuPath)]
        public static void Setup()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                EditorUtility.DisplayDialog("Pedestrian Crossing", "Nenhuma cena valida carregada.", "OK");
                return;
            }

            // 1. Coleta os spawners para inferir a geometria da rua.
            var spawners = Object.FindObjectsByType<TrafficSpawner>(FindObjectsSortMode.None);
            if (spawners.Length == 0 || spawners.Any(s => s.spawnPoint == null || s.despawnPoint == null))
            {
                EditorUtility.DisplayDialog("Pedestrian Crossing",
                    "TrafficSpawner com spawn/despawn nao encontrado. Rode 'Setup Traffic' antes.", "OK");
                return;
            }

            var pts = new List<Vector3>();
            foreach (var s in spawners)
            {
                pts.Add(s.spawnPoint.position);
                pts.Add(s.despawnPoint.position);
            }

            Vector3 roadCenter = Vector3.zero;
            foreach (var p in pts) roadCenter += p;
            roadCenter /= pts.Count;

            // Eixo da rua = direcao da faixa A (spawn->despawn do primeiro spawner).
            Vector3 roadAxis = (spawners[0].despawnPoint.position - spawners[0].spawnPoint.position);
            roadAxis.y = 0f;
            roadAxis = roadAxis.sqrMagnitude > 0.0001f ? roadAxis.normalized : Vector3.forward;
            Vector3 lateral = Vector3.Cross(Vector3.up, roadAxis).normalized;

            // Largura da rua = 2x maior distancia lateral de um spawn ao centro.
            float halfWidth = 0f;
            foreach (var p in pts)
                halfWidth = Mathf.Max(halfWidth, Mathf.Abs(Vector3.Dot(p - roadCenter, lateral)));
            float roadWidth     = Mathf.Max(halfWidth * 2f * 1.25f + 1f, 4f);
            float crosswalkDepth = Mathf.Clamp(roadWidth * 0.35f, 1.5f, roadWidth);
            float groundY        = roadCenter.y;

            Debug.Log($"[PedestrianCrossing] center={roadCenter} axis={roadAxis} lateral={lateral} " +
                      $"roadWidth={roadWidth:F2} crosswalkDepth={crosswalkDepth:F2}");

            // 2. Captura os ajustes manuais (pos/rot/scale) feitos pelo usuario nos
            //    filhos do PedestrianCrossing ANTES de destruir e reconstruir.
            //    Apos a reconstrucao, esses snapshots sao reaplicados pelo path,
            //    preservando seus ajustes finos entre re-runs do menu.
            Dictionary<string, TransformSnapshot> overrides = null;
            var oldRoot = GameObject.Find(RootName);
            if (oldRoot != null)
            {
                overrides = CaptureChildTransforms(oldRoot.transform);
                Debug.Log($"[PedestrianCrossing] Capturados {overrides.Count} ajustes manuais para preservar.");
                Object.DestroyImmediate(oldRoot);
            }

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Create PedestrianCrossing");
            root.transform.position = roadCenter;
            // Orienta o root: +Z = eixo da rua, +X = lateral.
            root.transform.rotation = Quaternion.LookRotation(roadAxis, Vector3.up);

            // 3. Materiais URP simples.
            var matBlack  = MakeMat("M_PedLight_Body",  new Color(0.05f, 0.05f, 0.06f));
            var matWhite  = MakeMat("M_Crosswalk",      Color.white);
            var matRed    = MakeMat("M_PedRed",   new Color(0.5f, 0.05f, 0.05f), emissive: true);
            var matGreen  = MakeMat("M_PedGreen", new Color(0.05f, 0.5f, 0.1f),  emissive: true);

            // 4. Faixa de pedestres (listras ao longo do eixo, atravessando a rua).
            var crosswalk = new GameObject("Crosswalk");
            crosswalk.transform.SetParent(root.transform, false);
            crosswalk.transform.localPosition = Vector3.zero;
            int stripes = Mathf.Max(3, Mathf.RoundToInt(crosswalkDepth / 0.6f));
            float stripeLen = crosswalkDepth / (stripes * 1.6f);
            for (int i = 0; i < stripes; i++)
            {
                float z = Mathf.Lerp(-crosswalkDepth * 0.5f, crosswalkDepth * 0.5f, stripes == 1 ? 0.5f : i / (float)(stripes - 1));
                var st = GameObject.CreatePrimitive(PrimitiveType.Cube);
                st.name = $"Stripe_{i:00}";
                st.transform.SetParent(crosswalk.transform, false);
                st.transform.localPosition = new Vector3(0f, 0.02f, z);
                st.transform.localScale    = new Vector3(roadWidth * 0.95f, 0.04f, stripeLen);
                SetMat(st, matWhite);
                Object.DestroyImmediate(st.GetComponent<Collider>());
            }

            // 5. Semaforo: poste + caixa + 2 esferas, na calcada (lateral +).
            float poleSide = roadWidth * 0.5f + 0.8f;
            var lightGO = new GameObject("PedestrianTrafficLight");
            lightGO.transform.SetParent(root.transform, false);
            lightGO.transform.localPosition = new Vector3(poleSide, 0f, 0f);

            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "Pole";
            pole.transform.SetParent(lightGO.transform, false);
            pole.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            pole.transform.localScale    = new Vector3(0.12f, 1.4f, 0.12f);
            SetMat(pole, matBlack);
            Object.DestroyImmediate(pole.GetComponent<Collider>());

            var housing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            housing.name = "Housing";
            housing.transform.SetParent(lightGO.transform, false);
            housing.transform.localPosition = new Vector3(0f, 2.85f, 0f);
            housing.transform.localScale    = new Vector3(0.45f, 0.95f, 0.3f);
            SetMat(housing, matBlack);
            Object.DestroyImmediate(housing.GetComponent<Collider>());

            var redS = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            redS.name = "RedLight";
            redS.transform.SetParent(lightGO.transform, false);
            redS.transform.localPosition = new Vector3(0f, 3.1f, -0.16f);
            redS.transform.localScale    = Vector3.one * 0.3f;
            SetMat(redS, matRed);
            Object.DestroyImmediate(redS.GetComponent<Collider>());

            var greenS = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            greenS.name = "GreenLight";
            greenS.transform.SetParent(lightGO.transform, false);
            greenS.transform.localPosition = new Vector3(0f, 2.6f, -0.16f);
            greenS.transform.localScale    = Vector3.one * 0.3f;
            SetMat(greenS, matGreen);
            Object.DestroyImmediate(greenS.GetComponent<Collider>());

            // Linha de retencao no centro da rua.
            var stopLine = new GameObject("StopLine");
            stopLine.transform.SetParent(root.transform, false);
            stopLine.transform.localPosition = Vector3.zero;

            var light = lightGO.AddComponent<PedestrianTrafficLight>();
            light.redLight   = redS.GetComponent<Renderer>();
            light.greenLight = greenS.GetComponent<Renderer>();
            light.stopLine   = stopLine.transform;
            light.switchDelay = 3f;

            // 6. Canvas de aviso (world-space, escondido).
            var warning = BuildWarningCanvas(root.transform);

            // 7. Zona de travessia.
            var zoneGO = new GameObject("CrossingZone");
            zoneGO.transform.SetParent(root.transform, false);
            zoneGO.transform.localPosition = Vector3.zero;
            var zone = zoneGO.AddComponent<PedestrianCrossingZone>();
            zone.trafficLight = light;
            zone.warningUI    = warning;
            zone.zoneSize     = new Vector3(roadWidth, 4f, crosswalkDepth);
            zone.player       = FindPlayerHead();

            // 8. Botao poke.
            var button = BuildPokeButton(root.transform, light,
                localPos: new Vector3(poleSide + 0.4f, 1.15f, -0.6f));

            // 9. Religa todos os spawners ao semaforo.
            foreach (var s in spawners)
            {
                s.trafficLight = light;
                EditorUtility.SetDirty(s);
            }

            var head = FindPlayerHead();

            // 10. StartPoint na calcada de partida (+X), virado para a travessia (-lateral).
            var startGO = new GameObject("StartPoint");
            startGO.transform.SetParent(root.transform, false);
            startGO.transform.localPosition = new Vector3(poleSide + 1.4f, 0f, 0f);
            startGO.transform.rotation = Quaternion.LookRotation(-lateral, Vector3.up);

            // 11. Move o OVRCameraRig para o StartPoint (a sessao comeca no inicio).
            GameObject rig = null;
            foreach (var go in scene.GetRootGameObjects())
                foreach (var c in go.GetComponentsInChildren<Component>(true))
                    if (c != null && c.GetType().Name == "OVRCameraRig") { rig = c.gameObject; break; }
            if (rig != null)
            {
                rig.transform.SetPositionAndRotation(
                    startGO.transform.position,
                    Quaternion.Euler(0f, startGO.transform.eulerAngles.y, 0f));
            }

            // 12. Zona de chegada na calcada oposta (-X).
            var goalGO = new GameObject("GoalZone");
            goalGO.transform.SetParent(root.transform, false);
            goalGO.transform.localPosition = new Vector3(-(roadWidth * 0.5f + 1.6f), 0f, 0f);
            var goalZone = goalGO.AddComponent<CrossingGoalZone>();
            goalZone.player   = head;
            goalZone.zoneSize = new Vector3(4f, 4f, Mathf.Max(roadWidth * 1.5f, 6f));

            // 13. Painel de sucesso (parabens + botao de reset poke), escondido.
            var successPanel = new GameObject("SuccessPanel");
            successPanel.transform.SetParent(root.transform, false);
            successPanel.transform.localPosition = Vector3.zero;

            BuildSuccessCanvas(successPanel.transform,
                localPos: new Vector3(-(roadWidth * 0.5f + 1.4f), 1.7f, 0f),
                faceLateral: lateral); // texto virado para quem chega (+lateral -> -X arrival)

            var resetBtnGO = InstantiatePoke(successPanel.transform, "ResetButton",
                new Vector3(-(roadWidth * 0.5f + 1.2f), 1.1f, 0f), "RECOMEÇAR");
            ResetButton resetBtn = null;
            if (resetBtnGO != null)
            {
                resetBtn = resetBtnGO.AddComponent<ResetButton>();
                resetBtn.goalZone     = goalZone;
                resetBtn.trafficLight = light;
            }
            goalZone.successPanel = successPanel;
            successPanel.SetActive(false);

            // 14. Sistemas de jogo: ScreenFader + PlayerRespawner + RunOverDetector.
            var systems = new GameObject("GameSystems");
            systems.transform.SetParent(root.transform, false);
            systems.transform.localPosition = Vector3.zero;

            var fader = systems.AddComponent<ScreenFader>();
            var headCam = head != null ? head.GetComponent<Camera>() : null;
            if (headCam == null) headCam = Camera.main;
            fader.playerCamera = headCam;

            var respawner = systems.AddComponent<PlayerRespawner>();
            respawner.playerRig    = rig != null ? rig.transform : null;
            respawner.playerHead   = head;   // ESSENCIAL para teleporte VR correto
            respawner.startPoint   = startGO.transform;
            respawner.screenFader  = fader;
            respawner.messageUI    = warning; // reusa o canvas de aviso p/ "Voce foi atropelado"

            var runOver = systems.AddComponent<RunOverDetector>();
            runOver.playerHead = head;
            runOver.respawner  = respawner;

            if (resetBtn != null) resetBtn.respawner = respawner;

            // 15. Reaplica os ajustes manuais do usuario por cima dos defaults.
            //     (Posicao/rotacao/escala dos filhos do PedestrianCrossing.)
            int applied = 0;
            if (overrides != null)
                applied = ApplyChildTransforms(root.transform, overrides);

            // 16. Reposiciona o rig conforme o StartPoint FINAL (que pode ter sido
            //     ajustado pelo usuario em runs anteriores).
            if (rig != null)
                rig.transform.SetPositionAndRotation(
                    startGO.transform.position,
                    Quaternion.Euler(0f, startGO.transform.eulerAngles.y, 0f));

            if (applied > 0)
                Debug.Log($"[PedestrianCrossing] {applied} ajustes manuais reaplicados (de {overrides.Count} capturados).");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            EditorUtility.DisplayDialog("Pedestrian Crossing",
                "Travessia + desafio criados e conectados:\n" +
                "• Semaforo (vermelho inicial) + faixa\n" +
                (button != null ? "• Botao poke ATRAVESSAR ligado ao semaforo\n" : "• [!] Botao ATRAVESSAR NAO criado — Console\n") +
                "• Zona de aviso (cruzar no vermelho) — dica educativa\n" +
                "• RunOverDetector: veiculo encostou -> 'Voce foi atropelado' -> fade -> volta ao inicio\n" +
                "• GoalZone: chegou do outro lado -> painel PARABENS + botao RECOMECAR\n" +
                "• OVRCameraRig movido para o StartPoint\n" +
                $"• {spawners.Length} spawner(s) religado(s) (+ anti-empilhamento no spawn)\n" +
                (applied > 0 ? $"• {applied} ajustes manuais preservados (pos/rot/escala dos filhos)\n" : "") +
                "\nSeus ajustes finos no Scene View sao preservados ao re-rodar este menu " +
                "(sao capturados antes da reconstrucao e reaplicados depois pelo caminho do GameObject).",
                "OK");
        }

        // ----------------------------------------------------------------
        // Preservacao de ajustes manuais entre re-runs do setup
        // ----------------------------------------------------------------

        private struct TransformSnapshot
        {
            public Vector3    localPosition;
            public Quaternion localRotation;
            public Vector3    localScale;
        }

        /// <summary>Captura pos/rot/escala locais de todos os descendentes, indexados pelo path relativo ao root.</summary>
        private static Dictionary<string, TransformSnapshot> CaptureChildTransforms(Transform root)
        {
            var map = new Dictionary<string, TransformSnapshot>();
            var stack = new Stack<Transform>();
            foreach (Transform child in root) stack.Push(child);
            while (stack.Count > 0)
            {
                var t = stack.Pop();
                string path = GetRelativePath(root, t);
                map[path] = new TransformSnapshot
                {
                    localPosition = t.localPosition,
                    localRotation = t.localRotation,
                    localScale    = t.localScale,
                };
                foreach (Transform c in t) stack.Push(c);
            }
            return map;
        }

        /// <summary>Reaplica os snapshots aos descendentes cujo path bate. Retorna quantos foram aplicados.</summary>
        private static int ApplyChildTransforms(Transform root, Dictionary<string, TransformSnapshot> map)
        {
            int n = 0;
            var stack = new Stack<Transform>();
            foreach (Transform child in root) stack.Push(child);
            while (stack.Count > 0)
            {
                var t = stack.Pop();
                string path = GetRelativePath(root, t);
                if (map.TryGetValue(path, out var snap))
                {
                    t.localPosition = snap.localPosition;
                    t.localRotation = snap.localRotation;
                    t.localScale    = snap.localScale;
                    n++;
                }
                foreach (Transform c in t) stack.Push(c);
            }
            return n;
        }

        private static string GetRelativePath(Transform root, Transform t)
        {
            var sb = new System.Text.StringBuilder(t.name);
            var cur = t.parent;
            while (cur != null && cur != root)
            {
                sb.Insert(0, '/');
                sb.Insert(0, cur.name);
                cur = cur.parent;
            }
            return sb.ToString();
        }

        private static void BuildSuccessCanvas(Transform parent, Vector3 localPos, Vector3 faceLateral)
        {
            var canvasGO = new GameObject("SuccessCanvas",
                typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasGO.transform.SetParent(parent, false);
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = canvasGO.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1000f, 320f);
            canvasGO.transform.localPosition = localPos;
            canvasGO.transform.localScale = Vector3.one * 0.0016f;
            // Vira o texto para quem chega (player vindo do +X olhando -X -> texto encara +lateral).
            canvasGO.transform.rotation = Quaternion.LookRotation(faceLateral, Vector3.up);

            var panel = new GameObject("Bg", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            panel.transform.SetParent(canvasGO.transform, false);
            var prt = panel.GetComponent<RectTransform>();
            prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one;
            prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
            panel.GetComponent<UnityEngine.UI.Image>().color = new Color(0.06f, 0.4f, 0.12f, 0.92f);

            var txtGO = new GameObject("Message", typeof(RectTransform));
            txtGO.transform.SetParent(panel.transform, false);
            var trt = txtGO.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(40f, 40f); trt.offsetMax = new Vector2(-40f, -40f);
            var tmp = txtGO.AddComponent<TextMeshProUGUI>();
            tmp.text = "Parabéns! Você atravessou a rua com segurança.";
            tmp.fontSize = 52;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.textWrappingMode = TextWrappingModes.Normal;
        }

        // ----------------------------------------------------------------

        private static CrossingWarningUI BuildWarningCanvas(Transform parent)
        {
            var canvasGO = new GameObject("WarningCanvas",
                typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasGO.transform.SetParent(parent, false);
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = canvasGO.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1000f, 360f);
            // 1000px -> ~1.4m no mundo.
            canvasGO.transform.localScale = Vector3.one * 0.0014f;
            canvasGO.transform.localPosition = new Vector3(0f, 1.6f, 0f);

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            panel.transform.SetParent(canvasGO.transform, false);
            var prt = panel.GetComponent<RectTransform>();
            prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one;
            prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
            panel.GetComponent<UnityEngine.UI.Image>().color = new Color(0.6f, 0.05f, 0.05f, 0.92f);

            var txtGO = new GameObject("Message", typeof(RectTransform));
            txtGO.transform.SetParent(panel.transform, false);
            var trt = txtGO.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(40f, 40f); trt.offsetMax = new Vector2(-40f, -40f);
            var tmp = txtGO.AddComponent<TextMeshProUGUI>();
            tmp.text = "Você perdeu: Espere o sinal ficar verde antes de atravessar a rua";
            tmp.fontSize = 54;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.textWrappingMode = TextWrappingModes.Normal;

            var ui = canvasGO.AddComponent<CrossingWarningUI>();
            ui.panel = panel;
            ui.messageText = tmp;
            ui.viewer = FindPlayerHead();
            panel.SetActive(false);
            return ui;
        }

        /// <summary>Instancia o prefab de poke button da Meta, renomeia e ajusta texto/posicao.</summary>
        private static GameObject InstantiatePoke(Transform parent, string name, Vector3 localPos, string label)
        {
            string path = FindPrefabPath(PokeButtonPrefabName);
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogError($"[PedestrianCrossing] Prefab '{PokeButtonPrefabName}' nao encontrado " +
                               "(pacote com.meta.xr.sdk.interaction).");
                return null;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var btnGO = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(btnGO, "Create Poke Button");
            btnGO.name = name;
            btnGO.transform.localPosition = localPos;
            btnGO.transform.localRotation = Quaternion.identity;

            // O poke da Meta exige escala de mundo ~1. Compensa qualquer escala do
            // pai (ex: o usuario escalou o root PedestrianCrossing) para que o
            // botao nasca em escala de mundo 1. (O componente tambem reforca isso
            // em runtime via lockWorldScale.)
            Vector3 pls = parent != null ? parent.lossyScale : Vector3.one;
            btnGO.transform.localScale = new Vector3(
                1f / Mathf.Max(1e-5f, pls.x),
                1f / Mathf.Max(1e-5f, pls.y),
                1f / Mathf.Max(1e-5f, pls.z));

            foreach (var t in btnGO.GetComponentsInChildren<TMP_Text>(true))
                t.text = label;

            return btnGO;
        }

        private static TrafficLightButton BuildPokeButton(Transform parent, PedestrianTrafficLight light, Vector3 localPos)
        {
            var btnGO = InstantiatePoke(parent, "CrossButton", localPos, "ATRAVESSAR");
            if (btnGO == null) return null;

            // Wiring do evento de poke eh feito EM RUNTIME pelo proprio
            // TrafficLightButton.OnEnable() (UnityEvent em prefab nao persiste).
            var bridge = btnGO.AddComponent<TrafficLightButton>();
            bridge.trafficLight = light;
            return bridge;
        }

        // ----------------------------------------------------------------

        private static Transform FindPlayerHead()
        {
            // Procura o CenterEyeAnchor do OVRCameraRig; cai para Camera.main.
            foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "CenterEyeAnchor") return t;
                }
            }
            return Camera.main != null ? Camera.main.transform : null;
        }

        private static string FindPrefabPath(string prefabName)
        {
            foreach (var guid in AssetDatabase.FindAssets($"{prefabName} t:Prefab"))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(p) == prefabName) return p;
            }
            return null;
        }

        private static Material MakeMat(string name, Color color, bool emissive = false)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader) { name = name };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color"))     m.SetColor("_Color", color);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", color * 2f);
            }
            return m;
        }

        private static void SetMat(GameObject go, Material m)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = m;
        }
    }
}
