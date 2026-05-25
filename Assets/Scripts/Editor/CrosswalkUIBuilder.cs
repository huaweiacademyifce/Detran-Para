// CrosswalkUIBuilder.cs
// Editor menu que monta os Elementos 1 e 2 da Spec Visual VR (CENA 1 — A Travessia Certa)
// dentro da cena ativa do Unity. Cria os GameObjects, RectTransforms, Images, TMPs,
// Buttons e ligacoes basicas — o usuario so precisa atribuir os campos cinzas no Inspector
// (player rig, semaforo, respawner, etc).
//
// Menu: Detran/Cena Travessia/Build Elementos 1 e 2 (Prompt + Sucesso)
//
// Observacoes de estilo:
// - Cores e tamanhos seguem a Spec UI/UX VR v1.0.
// - Fontes: usa LiberationSans SDF (default TMP) pois o projeto nao tem Inter/Sora.
//   Para trocar, atribua um TMP_FontAsset no Inspector dos textos criados.
// - Icones: sao Images com sprite branco circular gerado proceduralmente.
//   Para trocar para Material Icons, atribua o sprite/Icon no campo "icon" da Image.

using System.IO;
using Detran.Traffic;
using Detran.Traffic.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Detran.Traffic.UI.EditorTools
{
    public static class CrosswalkUIBuilder
    {
        // ---------- COLOR PALETTE (Spec) ----------
        static readonly Color CBgDark           = Hex("#1A1A1A");
        static readonly Color CCardDark         = Hex("#2D2D2D");
        static readonly Color CGreen            = Hex("#04A55A");
        static readonly Color CGreenDark        = Hex("#038045");
        static readonly Color CBlueAction       = Hex("#1A3A5C");
        static readonly Color CBlueHover        = Hex("#265485");
        static readonly Color CBluePressed      = Hex("#132B44");
        static readonly Color CTextWhite        = Hex("#FFFFFF");
        static readonly Color CTextSecondary    = Hex("#D4D4D4");
        static readonly Color CYellow           = Hex("#FCF116");

        // ---------- WORLD-SPACE SCALE ----------
        // 1 unidade UI = 1 metro. Usamos pixels grandes pra TMP/Image (Spec usa pt).
        // Convencao: pixels-per-meter = 1000. Logo 0.40m = 400 unidades de Canvas.
        const float PPM = 1000f;

        [MenuItem("Detran/Cena Travessia/Build Elementos 1 e 2 (Prompt + Sucesso)")]
        public static void BuildAll()
        {
            var promptGO  = BuildElement1_CrosswalkPrompt();
            var successGO = BuildElement2_SuccessPanel();

            Selection.objects = new Object[] { promptGO, successGO };
            EditorUtility.DisplayDialog(
                "Cena Travessia — UI",
                "Criados:\n" +
                "  • Crosswalk_Prompt (Elemento 1)\n" +
                "  • Crossing_SuccessPanel (Elemento 2)\n\n" +
                "Conecte os campos cinzas no Inspector:\n" +
                "  • CrosswalkPromptUI: player, trafficLight, crossingZone\n" +
                "  • CrossingSuccessPanelUI: player, spawnPoint, respawner, goalZone, trafficLight\n" +
                "  • CrossingGoalZone.successPanel ← Crossing_SuccessPanel\n\n" +
                "Posicione o Crosswalk_Prompt 0.20m acima da faixa de pedestres,\n" +
                "e o Crossing_SuccessPanel ou use o campo spawnPoint na calçada de chegada.",
                "OK");
        }

        // ============================================================================
        // ELEMENTO 1 — Botao flutuante "Atravesse aqui"
        // ============================================================================
        public static GameObject BuildElement1_CrosswalkPrompt()
        {
            // Root contem: WorldCanvas + CrosswalkPromptUI script + Billboard
            var root = new GameObject("Crosswalk_Prompt");
            root.transform.position = new Vector3(0f, 1.5f, 0f); // ajuste manual depois
            var promptUI = root.AddComponent<CrosswalkPromptUI>();
            var billboard = root.AddComponent<UIBillboard>();
            billboard.lerpSpeed = 5f;

            // Canvas world-space, dimensoes 0.40m x 0.12m (Spec).
            var canvasGO = NewChild(root.transform, "Canvas");
            var canvas   = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 10;
            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();

            var canvasRT = canvas.GetComponent<RectTransform>();
            canvasRT.sizeDelta = new Vector2(0.40f * PPM, 0.12f * PPM); // 400 x 120
            canvasRT.localScale = Vector3.one / PPM;
            canvasRT.localPosition = Vector3.zero;

            // CanvasGroup + UIFadeScale para animar fade+scale 0.90 -> 1.0 / 180ms ease-out
            var cg = canvasGO.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            var fade = canvasGO.AddComponent<UIFadeScale>();
            fade.inFromScale = 0.90f; fade.inToScale = 1.0f;
            fade.inDurationMs = 180f; fade.inEasing = UIFadeScale.Easing.EaseOut;
            fade.outFromScale = 1.0f; fade.outToScale = 0.88f;
            fade.outDurationMs = 150f; fade.outEasing = UIFadeScale.Easing.EaseIn;
            fade.playInOnEnable = true;

            // Background panel #1A1A1A 85%, border-radius 24px, borda 2px #04A55A 60%
            var panel = NewChild(canvasGO.transform, "Background", typeof(Image));
            var panelImg = panel.GetComponent<Image>();
            panelImg.sprite = RoundedSprite.Get(24f, 0f, null);
            panelImg.type = Image.Type.Sliced;
            panelImg.color = WithA(CBgDark, 0.85f);
            FillParent(panel);

            // Borda 2px verde 60% (Image filha 9-sliced ring)
            var border = NewChild(canvasGO.transform, "Border", typeof(Image));
            var borderImg = border.GetComponent<Image>();
            borderImg.sprite = RoundedSprite.Get(24f, 2f, Color.white);
            borderImg.type = Image.Type.Sliced;
            borderImg.color = WithA(CGreen, 0.60f);
            FillParent(border);

            // Icone "directions_walk" — placeholder Image circular 36pt (=36 px)
            // Layout: a esquerda do texto, padding-left 20, gap 10 -> centro em ~(38, 0)
            var icon = NewChild(canvasGO.transform, "Icon_DirectionsWalk", typeof(Image));
            var iconImg = icon.GetComponent<Image>();
            iconImg.sprite = RoundedSprite.Get(18f, 0f, null); // circulo cheio 36 -> raio 18
            iconImg.color = CTextWhite;
            var iconRT = icon.GetComponent<RectTransform>();
            iconRT.anchorMin = iconRT.anchorMax = new Vector2(0f, 0.5f);
            iconRT.pivot = new Vector2(0f, 0.5f);
            iconRT.anchoredPosition = new Vector2(20f, 0f);
            iconRT.sizeDelta = new Vector2(36f, 36f);

            // Texto "Atravesse aqui" — Inter SemiBold 30pt, branco
            var label = NewChild(canvasGO.transform, "Label", typeof(RectTransform));
            var labelRT = label.GetComponent<RectTransform>();
            labelRT.anchorMin = new Vector2(0f, 0f);
            labelRT.anchorMax = new Vector2(1f, 1f);
            labelRT.offsetMin = new Vector2(20f + 36f + 10f, 14f);
            labelRT.offsetMax = new Vector2(-20f, -14f);
            var tmp = label.AddComponent<TextMeshProUGUI>();
            tmp.text = "Atravesse aqui";
            tmp.fontSize = 30;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = CTextWhite;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;

            // Ponto luminoso pulsante 10px, canto superior direito offset +6 +6
            var pulse = NewChild(canvasGO.transform, "PulseDot", typeof(Image));
            var pulseImg = pulse.GetComponent<Image>();
            pulseImg.sprite = RoundedSprite.Get(5f, 0f, null); // circulo 10
            pulseImg.color = CGreen;
            var pulseRT = pulse.GetComponent<RectTransform>();
            pulseRT.anchorMin = pulseRT.anchorMax = new Vector2(1f, 1f);
            pulseRT.pivot = new Vector2(0.5f, 0.5f);
            pulseRT.anchoredPosition = new Vector2(6f, 6f); // centro do dot a +6 +6 do canto top-right
            pulseRT.sizeDelta = new Vector2(10f, 10f);
            var pulseAnim = pulse.AddComponent<UIPulse>();
            pulseAnim.durationMs = 1200f;
            pulseAnim.scaleMin = 1.0f; pulseAnim.scaleMax = 1.5f;
            pulseAnim.alphaMin = 0.3f; pulseAnim.alphaMax = 1.0f;
            pulseAnim.targetGraphic = pulseImg;

            // Wire script -> referencias
            promptUI.panel = canvasGO;
            promptUI.fadeScale = fade;
            promptUI.showRadius = 2.5f;

            canvasGO.SetActive(false); // CrosswalkPromptUI cuida do show/hide
            Undo.RegisterCreatedObjectUndo(root, "Build Crosswalk Prompt");
            return root;
        }

        // ============================================================================
        // ELEMENTO 2 — Painel de Sucesso "Voce atravessou com seguranca!"
        // ============================================================================
        public static GameObject BuildElement2_SuccessPanel()
        {
            // Dimensoes: 0.70m x 0.50m. Spawn-fixo via spawnPoint (calcada de chegada).
            var root = new GameObject("Crossing_SuccessPanel");
            root.transform.position = new Vector3(0f, 1.6f, 6f); // ajuste manual depois
            var sucUI = root.AddComponent<CrossingSuccessPanelUI>();

            var canvasGO = NewChild(root.transform, "Canvas");
            var canvas   = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 10;
            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();

            var canvasRT = canvas.GetComponent<RectTransform>();
            canvasRT.sizeDelta = new Vector2(0.70f * PPM, 0.50f * PPM); // 700 x 500
            canvasRT.localScale = Vector3.one / PPM;
            canvasRT.localPosition = Vector3.zero;

            // Painel animado fade+scale (0.88 -> 1.0, 200ms, ease-out)
            var cg = canvasGO.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            var fade = canvasGO.AddComponent<UIFadeScale>();
            fade.inFromScale = 0.88f; fade.inToScale = 1.0f;
            fade.inDurationMs = 200f; fade.inEasing = UIFadeScale.Easing.EaseOut;
            fade.outDurationMs = 150f; fade.outEasing = UIFadeScale.Easing.EaseIn;
            fade.playInOnEnable = true;

            // Background #1A1A1A 88%, border-radius 32, glow verde (sem renderer real,
            // simulado com Outline + segunda imagem de halo opcional — aqui usamos Outline simples)
            var panel = NewChild(canvasGO.transform, "Background", typeof(Image));
            var panelImg = panel.GetComponent<Image>();
            panelImg.sprite = RoundedSprite.Get(32f, 0f, null);
            panelImg.type = Image.Type.Sliced;
            panelImg.color = WithA(CBgDark, 0.88f);
            FillParent(panel);

            // Icone check_circle 80pt verde, topo centralizado, margin-bottom 20
            // Centro do card ~(0, +160) — usamos pivot top-center do card e descemos
            var iconGO = NewChild(canvasGO.transform, "Icon_CheckCircle", typeof(Image));
            var iconImg = iconGO.GetComponent<Image>();
            iconImg.sprite = RoundedSprite.Get(40f, 0f, null); // circulo 80
            iconImg.color = CGreen;
            var iconRT = iconGO.GetComponent<RectTransform>();
            iconRT.anchorMin = iconRT.anchorMax = new Vector2(0.5f, 1f);
            iconRT.pivot = new Vector2(0.5f, 1f);
            iconRT.anchoredPosition = new Vector2(0f, -36f);
            iconRT.sizeDelta = new Vector2(80f, 80f);

            // Titulo "Você atravessou com segurança!" — Sora Bold 52pt branco
            var titleGO = NewChild(canvasGO.transform, "Title_Group");
            var titleGroup = titleGO.AddComponent<CanvasGroup>();
            titleGroup.alpha = 0f;
            var titleRT = titleGO.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0f, 0f);
            titleRT.anchorMax = new Vector2(1f, 1f);
            titleRT.offsetMin = new Vector2(40f, 160f);
            titleRT.offsetMax = new Vector2(-40f, -140f);

            var titleText = NewChild(titleGO.transform, "Title").AddComponent<TextMeshProUGUI>();
            var ttRT = (RectTransform)titleText.transform;
            ttRT.anchorMin = Vector2.zero; ttRT.anchorMax = Vector2.one;
            ttRT.offsetMin = Vector2.zero; ttRT.offsetMax = Vector2.zero;
            titleText.text = "Você atravessou com segurança!";
            titleText.fontSize = 52;
            titleText.fontStyle = FontStyles.Bold;
            titleText.color = CTextWhite;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.textWrappingMode = TextWrappingModes.Normal;

            // Botao "Tentar de novo" — fundo #1A3A5C, border-radius 20, padding 18x32
            var btnGO = NewChild(canvasGO.transform, "Button_Retry", typeof(Image), typeof(Button));
            var btnImg = btnGO.GetComponent<Image>();
            btnImg.sprite = RoundedSprite.Get(20f, 0f, null);
            btnImg.type = Image.Type.Sliced;
            btnImg.color = CBlueAction;
            var btnRT = btnGO.GetComponent<RectTransform>();
            btnRT.anchorMin = new Vector2(0.5f, 0f);
            btnRT.anchorMax = new Vector2(0.5f, 0f);
            btnRT.pivot = new Vector2(0.5f, 0f);
            btnRT.anchoredPosition = new Vector2(0f, 36f);
            btnRT.sizeDelta = new Vector2(360f, 100f); // 0.36m x 0.10m minimo

            var button = btnGO.GetComponent<Button>();
            var colors = button.colors;
            colors.normalColor      = CBlueAction;
            colors.highlightedColor = CBlueHover;
            colors.pressedColor     = CBluePressed;
            colors.selectedColor    = CBlueHover;
            colors.fadeDuration     = 0.12f;
            button.colors = colors;
            button.targetGraphic = btnImg;

            // Conteudo interno do botao: icone refresh + texto "Tentar de novo"
            var btnContent = NewChild(btnGO.transform, "Content");
            var bcRT = btnContent.GetComponent<RectTransform>();
            bcRT.anchorMin = Vector2.zero; bcRT.anchorMax = Vector2.one;
            bcRT.offsetMin = new Vector2(32f, 18f); bcRT.offsetMax = new Vector2(-32f, -18f);

            var refreshIcon = NewChild(btnContent.transform, "Icon_Refresh", typeof(Image));
            var refImg = refreshIcon.GetComponent<Image>();
            refImg.sprite = RoundedSprite.Get(14f, 4f, Color.white); // anel placeholder p/ refresh
            refImg.type = Image.Type.Sliced;
            refImg.color = CTextWhite;
            var refRT = refreshIcon.GetComponent<RectTransform>();
            refRT.anchorMin = refRT.anchorMax = new Vector2(0f, 0.5f);
            refRT.pivot = new Vector2(0f, 0.5f);
            refRT.anchoredPosition = new Vector2(0f, 0f);
            refRT.sizeDelta = new Vector2(28f, 28f);

            var btnLabel = NewChild(btnContent.transform, "Label").AddComponent<TextMeshProUGUI>();
            var blRT = (RectTransform)btnLabel.transform;
            blRT.anchorMin = Vector2.zero; blRT.anchorMax = Vector2.one;
            blRT.offsetMin = new Vector2(28f + 10f, 0f); blRT.offsetMax = Vector2.zero;
            btnLabel.text = "Tentar de novo";
            btnLabel.fontSize = 30;
            btnLabel.fontStyle = FontStyles.Bold;
            btnLabel.color = CTextWhite;
            btnLabel.alignment = TextAlignmentOptions.Center;
            btnLabel.textWrappingMode = TextWrappingModes.NoWrap;

            // Wire script -> referencias
            sucUI.iconRect = iconRT;
            sucUI.titleText = titleText;
            sucUI.titleGroup = titleGroup;
            sucUI.retryButton = button;
            sucUI.panelFadeScale = fade;

            root.SetActive(false); // CrossingGoalZone vai ativar
            Undo.RegisterCreatedObjectUndo(root, "Build Crossing Success Panel");
            return root;
        }

        // ============================================================================
        // Helpers
        // ============================================================================
        static GameObject NewChild(Transform parent, string name, params System.Type[] components)
        {
            var go = components.Length > 0
                ? new GameObject(name, components)
                : new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            if (go.GetComponent<RectTransform>() == null) go.AddComponent<RectTransform>();
            return go;
        }

        static void FillParent(GameObject child)
        {
            var rt = (RectTransform)child.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h, out var c);
            return c;
        }

        static Color WithA(Color c, float a) { c.a = a; return c; }
    }

    // ============================================================================
    // Gerador de sprite 9-sliced com cantos arredondados (procedural).
    // Salva como PNG asset em Assets/Generated/RoundedSprites para persistir
    // entre sessoes do Unity e sobreviver a builds.
    // ============================================================================
    public static class RoundedSprite
    {
        const string OutDir = "Assets/Generated/RoundedSprites";

        public static Sprite Get(float radius, float borderThickness, Color? fill)
        {
            int r = Mathf.Max(1, Mathf.RoundToInt(radius));
            int b = Mathf.Max(0, Mathf.RoundToInt(borderThickness));
            string name = $"Rounded_r{r}_b{b}.png";
            string path = $"{OutDir}/{name}";

            // Ja existe? Carrega e retorna.
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            // Garante a pasta.
            if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);

            int size = (r + 1) * 2;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            var pixels = new Color[size * size];
            Color color = fill ?? Color.white;
            Color clear = new Color(0, 0, 0, 0);

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x < r ? r - x : (x >= size - r ? x - (size - r - 1) : 0);
                float dy = y < r ? r - y : (y >= size - r ? y - (size - r - 1) : 0);
                float d = Mathf.Sqrt(dx * dx + dy * dy);

                bool insideOuter = d <= r;
                bool insideInner = b > 0 && d <= (r - b);

                Color px;
                if (b > 0)
                {
                    if (insideOuter && !insideInner) px = color;
                    else px = clear;
                }
                else
                {
                    if (d <= r - 1f) px = color;
                    else if (d <= r)
                    {
                        float a = 1f - (d - (r - 1f));
                        px = new Color(color.r, color.g, color.b, color.a * a);
                    }
                    else px = clear;
                }
                pixels[y * size + x] = px;
            }
            tex.SetPixels(pixels);
            tex.Apply();

            // Salva PNG.
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            File.WriteAllBytes(path, png);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            // Configura como Sprite 9-sliced.
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            var spriteRect = new Rect(0, 0, size, size);
            var border = new Vector4(r, r, r, r);
            ti.spritesheet = new[]
            {
                new SpriteMetaData
                {
                    name = name,
                    rect = spriteRect,
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    border = border
                }
            };
            // Para sprite Single, o border vai pelo settings:
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteBorder = border;
            settings.spritePivot = new Vector2(0.5f, 0.5f);
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spritePixelsPerUnit = 100f;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(settings);
            ti.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
