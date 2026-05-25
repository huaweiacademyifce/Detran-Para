// BusStopHUDBuilder.cs
// Editor menu que monta os Elementos 9, 10 e 11 da Spec Visual VR
// (CENA 1 — Ponto de Onibus) dentro da cena ativa.
//
// Menu: Detran/Cena Onibus/Build HUD (Elementos 9, 10, 11)
//
// Cria um Canvas world-space com tres paineis (instrucao topo, alerta inferior,
// conclusao central+overlay) e adiciona o componente BusStopHUDUI ja com todas
// as referencias preenchidas. O componente faz head-follow.

using Detran.Traffic.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Detran.Traffic.UI.EditorTools
{
    public static class BusStopHUDBuilder
    {
        // Paleta Spec
        static readonly Color CBg            = Hex("#0A0A0A");
        static readonly Color CBgPanel       = Hex("#1A1A1A");
        static readonly Color CCardDark      = Hex("#2D2D2D");
        static readonly Color CTextWhite     = Hex("#FFFFFF");
        static readonly Color CTextSecondary = Hex("#D4D4D4");
        static readonly Color CGreen         = Hex("#04A55A");
        static readonly Color CYellow        = Hex("#FCF116");
        static readonly Color CRed           = Hex("#E83238");
        static readonly Color CBorderSubtle  = Hex("#6B6B6B");
        static readonly Color CBlueAction    = Hex("#1A3A5C");
        static readonly Color CBlueHover     = Hex("#265485");
        static readonly Color CBluePressed   = Hex("#132B44");

        // Canvas world-space: 1600x900 reference, escala 0.0015 = "fica a ~2m do player"
        const float CanvasW = 1600f;
        const float CanvasH = 900f;
        const float WorldScale = 0.0015f;

        [MenuItem("Detran/Cena Onibus/Build HUD (Elementos 9, 10, 11)")]
        public static void Build()
        {
            var root = new GameObject("BusStop_HUD");
            var hud = root.AddComponent<BusStopHUDUI>();

            // -------------------- CANVAS RAIZ (WorldSpace, head-follow) --------------------
            var canvasGO = NewChild(root.transform, "Canvas");
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 100;
            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();

            var canvasRT = canvas.GetComponent<RectTransform>();
            canvasRT.sizeDelta = new Vector2(CanvasW, CanvasH);
            canvasRT.localScale = Vector3.one * WorldScale;
            hud.canvasRoot = canvasRT;

            // -------------------- ELEMENTO 9: INSTRUCAO TOPO --------------------
            BuildInstructionPanel(canvasRT, hud);

            // -------------------- ELEMENTO 10: ALERTA INFERIOR --------------------
            BuildAlertPanel(canvasRT, hud);

            // -------------------- ELEMENTO 11: CONCLUSAO --------------------
            BuildConclusionPanel(canvasRT, hud);

            Selection.activeObject = root;
            Undo.RegisterCreatedObjectUndo(root, "Build BusStop HUD");

            EditorUtility.DisplayDialog(
                "Cena Onibus — HUD",
                "Criado: BusStop_HUD com Canvas + Elementos 9, 10 e 11.\n\n" +
                "Atribua no Inspector do BusStopHUDUI:\n" +
                "  • playerHead = CenterEyeAnchor\n\n" +
                "Depois, no PedestrianExperience da cena, atribua o campo 'hud' " +
                "(que vou criar agora) para o orquestrador usar esta UI no lugar da inline antiga.",
                "OK");
        }

        // ============================================================================
        // ELEMENTO 9 — Painel superior de instrucao
        // ============================================================================
        static void BuildInstructionPanel(RectTransform canvas, BusStopHUDUI hud)
        {
            // Tamanho: 80% largura x 10% altura
            float w = CanvasW * 0.80f;
            float h = CanvasH * 0.10f;

            var panel = NewChild(canvas, "Panel_Instruction");
            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -CanvasH * 0.03f); // margin-top 3%
            rt.sizeDelta = new Vector2(w, h);

            var cg = panel.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            // Fundo #0A0A0A 82%, bordas arredondadas SO no rodape (16px)
            // Usamos um sprite arredondado 16px - o canto top vai ficar arredondado tambem,
            // mas como ele encosta no topo da tela, fica mascarado visualmente.
            var bg = panel.AddComponent<Image>();
            bg.sprite = RoundedSprite.Get(16f, 0f, null);
            bg.type = Image.Type.Sliced;
            bg.color = WithA(CBg, 0.82f);

            // Borda inferior 2px #6B6B6B 40%
            var border = NewChild(panel.transform, "BorderBottom", typeof(Image));
            var bdImg = border.GetComponent<Image>();
            bdImg.color = WithA(CBorderSubtle, 0.40f);
            var bdRT = border.GetComponent<RectTransform>();
            bdRT.anchorMin = new Vector2(0f, 0f);
            bdRT.anchorMax = new Vector2(1f, 0f);
            bdRT.pivot = new Vector2(0.5f, 0f);
            bdRT.sizeDelta = new Vector2(0f, 2f);
            bdRT.anchoredPosition = Vector2.zero;

            // Icone bus amarelo (placeholder circulo)
            var icon = NewChild(panel.transform, "Icon_Bus", typeof(Image));
            var iconImg = icon.GetComponent<Image>();
            iconImg.sprite = RoundedSprite.Get(20f, 0f, null);
            iconImg.color = CYellow;
            var iconRT = icon.GetComponent<RectTransform>();
            iconRT.anchorMin = iconRT.anchorMax = new Vector2(0f, 0.5f);
            iconRT.pivot = new Vector2(0f, 0.5f);
            iconRT.anchoredPosition = new Vector2(24f, 0f);
            iconRT.sizeDelta = new Vector2(40f, 40f);

            // Texto principal
            var textGO = NewChild(panel.transform, "Text", typeof(RectTransform));
            var tRT = textGO.GetComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 0f);
            tRT.anchorMax = new Vector2(0.66f, 1f);
            tRT.offsetMin = new Vector2(24f + 40f + 12f, 0f);
            tRT.offsetMax = new Vector2(-12f, 0f);
            var tmp = textGO.AddComponent<TextMeshProUGUI>();
            tmp.text = "Você desceu do ônibus. Vá até a calçada do outro lado.";
            tmp.fontSize = 30;
            tmp.color = CTextSecondary;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.textWrappingMode = TextWrappingModes.Normal;

            // Grupo de controles (direita)
            BuildControlHints(panel.transform);

            hud.instructionPanel = panel;
            hud.instructionGroup = cg;
            hud.instructionRect = rt;
            hud.instructionText = tmp;
        }

        static void BuildControlHints(Transform parent)
        {
            var group = NewChild(parent, "Controls");
            var gRT = group.GetComponent<RectTransform>();
            gRT.anchorMin = new Vector2(0.66f, 0f);
            gRT.anchorMax = new Vector2(1f, 1f);
            gRT.offsetMin = new Vector2(0f, 0f);
            gRT.offsetMax = new Vector2(-24f, 0f);

            // Grupo "Mover" (esquerda dentro do bloco controles)
            var mover = NewChild(group.transform, "Group_Mover");
            var mvRT = mover.GetComponent<RectTransform>();
            mvRT.anchorMin = new Vector2(0f, 0.5f);
            mvRT.anchorMax = new Vector2(0f, 0.5f);
            mvRT.pivot = new Vector2(0f, 0.5f);
            mvRT.sizeDelta = new Vector2(80f, 80f);
            mvRT.anchoredPosition = new Vector2(0f, 0f);

            // Thumbstick placeholder: circulo branco
            var stick = NewChild(mover.transform, "Stick", typeof(Image));
            var stickImg = stick.GetComponent<Image>();
            stickImg.sprite = RoundedSprite.Get(18f, 0f, null);
            stickImg.color = WithA(CTextWhite, 0.90f);
            var stickRT = stick.GetComponent<RectTransform>();
            stickRT.anchorMin = new Vector2(0.5f, 1f);
            stickRT.anchorMax = new Vector2(0.5f, 1f);
            stickRT.pivot = new Vector2(0.5f, 1f);
            stickRT.sizeDelta = new Vector2(36f, 36f);
            stickRT.anchoredPosition = Vector2.zero;

            var mvLabel = NewChild(mover.transform, "Label").AddComponent<TextMeshProUGUI>();
            var mvLabRT = (RectTransform)mvLabel.transform;
            mvLabRT.anchorMin = new Vector2(0f, 0f);
            mvLabRT.anchorMax = new Vector2(1f, 0f);
            mvLabRT.sizeDelta = new Vector2(0f, 28f);
            mvLabRT.anchoredPosition = new Vector2(0f, 4f);
            mvLabel.text = "mover";
            mvLabel.fontSize = 20;
            mvLabel.color = CTextSecondary;
            mvLabel.alignment = TextAlignmentOptions.Center;

            // Separador 1px
            var sep = NewChild(group.transform, "Separator", typeof(Image));
            var sepImg = sep.GetComponent<Image>();
            sepImg.color = WithA(CBorderSubtle, 0.50f);
            var sepRT = sep.GetComponent<RectTransform>();
            sepRT.anchorMin = sepRT.anchorMax = new Vector2(0f, 0.5f);
            sepRT.pivot = new Vector2(0f, 0.5f);
            sepRT.sizeDelta = new Vector2(1f, 40f);
            sepRT.anchoredPosition = new Vector2(96f, 0f); // depois do bloco mover (80) + gap 16

            // Grupo "Reiniciar"
            var reset = NewChild(group.transform, "Group_Reset");
            var rsRT = reset.GetComponent<RectTransform>();
            rsRT.anchorMin = rsRT.anchorMax = new Vector2(0f, 0.5f);
            rsRT.pivot = new Vector2(0f, 0.5f);
            rsRT.sizeDelta = new Vector2(80f, 80f);
            rsRT.anchoredPosition = new Vector2(120f, 0f); // depois do separador + gap

            var aBtn = NewChild(reset.transform, "A_Button", typeof(Image));
            var aImg = aBtn.GetComponent<Image>();
            aImg.sprite = RoundedSprite.Get(18f, 0f, null);
            aImg.color = WithA(CGreen, 0.90f);
            var aRT = aBtn.GetComponent<RectTransform>();
            aRT.anchorMin = aRT.anchorMax = new Vector2(0.5f, 1f);
            aRT.pivot = new Vector2(0.5f, 1f);
            aRT.sizeDelta = new Vector2(36f, 36f);
            aRT.anchoredPosition = Vector2.zero;

            // Letra "A" centralizada
            var aLetter = NewChild(aBtn.transform, "A").AddComponent<TextMeshProUGUI>();
            var aLetRT = (RectTransform)aLetter.transform;
            aLetRT.anchorMin = Vector2.zero; aLetRT.anchorMax = Vector2.one;
            aLetRT.offsetMin = Vector2.zero; aLetRT.offsetMax = Vector2.zero;
            aLetter.text = "A";
            aLetter.fontSize = 22;
            aLetter.fontStyle = FontStyles.Bold;
            aLetter.color = CTextWhite;
            aLetter.alignment = TextAlignmentOptions.Center;

            var rsLabel = NewChild(reset.transform, "Label").AddComponent<TextMeshProUGUI>();
            var rsLabRT = (RectTransform)rsLabel.transform;
            rsLabRT.anchorMin = new Vector2(0f, 0f);
            rsLabRT.anchorMax = new Vector2(1f, 0f);
            rsLabRT.sizeDelta = new Vector2(0f, 28f);
            rsLabRT.anchoredPosition = new Vector2(0f, 4f);
            rsLabel.text = "reiniciar";
            rsLabel.fontSize = 20;
            rsLabel.color = CTextSecondary;
            rsLabel.alignment = TextAlignmentOptions.Center;
        }

        // ============================================================================
        // ELEMENTO 10 — Faixa de alerta inferior
        // ============================================================================
        static void BuildAlertPanel(RectTransform canvas, BusStopHUDUI hud)
        {
            float w = CanvasW * 1.0f;
            float h = CanvasH * 0.08f;

            var panel = NewChild(canvas, "Panel_Alert");
            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 0f); // encostado no rodape
            rt.sizeDelta = new Vector2(w, h);

            var cg = panel.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            // Fundo #0A0A0A 85%, sem border-radius
            var bg = panel.AddComponent<Image>();
            bg.color = WithA(CBg, 0.85f);

            // Borda superior 2px #FCF116 70%
            var border = NewChild(panel.transform, "BorderTop", typeof(Image));
            var bdImg = border.GetComponent<Image>();
            bdImg.color = WithA(CYellow, 0.70f);
            var bdRT = border.GetComponent<RectTransform>();
            bdRT.anchorMin = new Vector2(0f, 1f);
            bdRT.anchorMax = new Vector2(1f, 1f);
            bdRT.pivot = new Vector2(0.5f, 1f);
            bdRT.sizeDelta = new Vector2(0f, 2f);
            bdRT.anchoredPosition = Vector2.zero;

            // Icone warning amarelo (placeholder triangulo via circulo amarelo)
            var icon = NewChild(panel.transform, "Icon_Warning", typeof(Image));
            var iconImg = icon.GetComponent<Image>();
            iconImg.sprite = RoundedSprite.Get(18f, 0f, null);
            iconImg.color = CYellow;
            var iconRT = icon.GetComponent<RectTransform>();
            iconRT.anchorMin = iconRT.anchorMax = new Vector2(0f, 0.5f);
            iconRT.pivot = new Vector2(0f, 0.5f);
            iconRT.anchoredPosition = new Vector2(28f, 0f);
            iconRT.sizeDelta = new Vector2(36f, 36f);

            // Texto amarelo
            var textGO = NewChild(panel.transform, "Text", typeof(RectTransform));
            var tRT = textGO.GetComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 0f);
            tRT.anchorMax = new Vector2(1f, 1f);
            tRT.offsetMin = new Vector2(28f + 36f + 12f, 12f);
            tRT.offsetMax = new Vector2(-28f, -12f);
            var tmp = textGO.AddComponent<TextMeshProUGUI>();
            tmp.text = "Não atravesse atrás do ônibus — você não enxerga quem vem!";
            tmp.fontSize = 28;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = CYellow;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.textWrappingMode = TextWrappingModes.Normal;

            hud.alertPanel = panel;
            hud.alertGroup = cg;
            hud.alertRect = rt;
            hud.alertText = tmp;
        }

        // ============================================================================
        // ELEMENTO 11 — Tela de conclusao educativa
        // ============================================================================
        static void BuildConclusionPanel(RectTransform canvas, BusStopHUDUI hud)
        {
            var root = NewChild(canvas, "Conclusion_Root");
            var rRT = root.GetComponent<RectTransform>();
            rRT.anchorMin = Vector2.zero; rRT.anchorMax = Vector2.one;
            rRT.offsetMin = Vector2.zero; rRT.offsetMax = Vector2.zero;

            // Overlay 55%
            var overlay = NewChild(root.transform, "Overlay", typeof(Image), typeof(CanvasGroup));
            var ovImg = overlay.GetComponent<Image>();
            ovImg.color = WithA(CBg, 0.55f);
            var ovRT = overlay.GetComponent<RectTransform>();
            ovRT.anchorMin = Vector2.zero; ovRT.anchorMax = Vector2.one;
            ovRT.offsetMin = Vector2.zero; ovRT.offsetMax = Vector2.zero;
            var ovCG = overlay.GetComponent<CanvasGroup>();
            ovCG.alpha = 0f;

            // Painel central 70% x 78%
            float pW = CanvasW * 0.70f;
            float pH = CanvasH * 0.78f;
            var panel = NewChild(root.transform, "Panel", typeof(Image), typeof(CanvasGroup));
            var pRT = panel.GetComponent<RectTransform>();
            pRT.anchorMin = pRT.anchorMax = new Vector2(0.5f, 0.5f);
            pRT.pivot = new Vector2(0.5f, 0.5f);
            pRT.sizeDelta = new Vector2(pW, pH);
            pRT.anchoredPosition = Vector2.zero;

            var pImg = panel.GetComponent<Image>();
            pImg.sprite = RoundedSprite.Get(28f, 0f, null);
            pImg.type = Image.Type.Sliced;
            pImg.color = WithA(CBgPanel, 0.92f);

            var pCG = panel.GetComponent<CanvasGroup>();
            pCG.alpha = 0f;

            // Borda 2px verde 50% (Image filha 9-sliced anel)
            var border = NewChild(panel.transform, "Border", typeof(Image));
            var bdImg = border.GetComponent<Image>();
            bdImg.sprite = RoundedSprite.Get(28f, 2f, Color.white);
            bdImg.type = Image.Type.Sliced;
            bdImg.color = WithA(CGreen, 0.50f);
            FillParent(border);

            // Icone check_circle 96pt verde
            var iconBg = NewChild(panel.transform, "Icon", typeof(Image));
            var icnImg = iconBg.GetComponent<Image>();
            icnImg.sprite = RoundedSprite.Get(48f, 0f, null);
            icnImg.color = CGreen;
            var icnRT = iconBg.GetComponent<RectTransform>();
            icnRT.anchorMin = icnRT.anchorMax = new Vector2(0.5f, 1f);
            icnRT.pivot = new Vector2(0.5f, 1f);
            icnRT.anchoredPosition = new Vector2(0f, -40f);
            icnRT.sizeDelta = new Vector2(96f, 96f);

            // Titulo
            var title = NewChild(panel.transform, "Title").AddComponent<TextMeshProUGUI>();
            var titRT = (RectTransform)title.transform;
            titRT.anchorMin = new Vector2(0f, 1f);
            titRT.anchorMax = new Vector2(1f, 1f);
            titRT.pivot = new Vector2(0.5f, 1f);
            titRT.sizeDelta = new Vector2(-88f, 80f);
            titRT.anchoredPosition = new Vector2(0f, -150f);
            title.text = "Travessia segura!";
            title.fontSize = 56;
            title.fontStyle = FontStyles.Bold;
            title.color = CGreen;
            title.alignment = TextAlignmentOptions.Center;

            // Body
            var body = NewChild(panel.transform, "Body").AddComponent<TextMeshProUGUI>();
            var bdyRT = (RectTransform)body.transform;
            bdyRT.anchorMin = new Vector2(0f, 1f);
            bdyRT.anchorMax = new Vector2(1f, 1f);
            bdyRT.pivot = new Vector2(0.5f, 1f);
            bdyRT.sizeDelta = new Vector2(-88f, 120f);
            bdyRT.anchoredPosition = new Vector2(0f, -250f);
            body.text = "Você se afastou do ônibus antes de atravessar. Boa decisão!";
            body.fontSize = 30;
            body.color = CTextSecondary;
            body.alignment = TextAlignmentOptions.Center;
            body.textWrappingMode = TextWrappingModes.Normal;

            // Card de dica
            var tip = NewChild(panel.transform, "TipCard", typeof(Image));
            var tipImg = tip.GetComponent<Image>();
            tipImg.sprite = RoundedSprite.Get(16f, 0f, null);
            tipImg.type = Image.Type.Sliced;
            tipImg.color = CCardDark;
            var tipRT = tip.GetComponent<RectTransform>();
            tipRT.anchorMin = new Vector2(0f, 1f);
            tipRT.anchorMax = new Vector2(1f, 1f);
            tipRT.pivot = new Vector2(0.5f, 1f);
            tipRT.sizeDelta = new Vector2(-88f, 140f);
            tipRT.anchoredPosition = new Vector2(0f, -400f);

            // Borda esquerda do card (4px amarelo)
            var tipBorder = NewChild(tip.transform, "LeftBorder", typeof(Image));
            var tbImg = tipBorder.GetComponent<Image>();
            tbImg.color = CYellow;
            var tbRT = tipBorder.GetComponent<RectTransform>();
            tbRT.anchorMin = new Vector2(0f, 0f); tbRT.anchorMax = new Vector2(0f, 1f);
            tbRT.pivot = new Vector2(0f, 0.5f);
            tbRT.sizeDelta = new Vector2(4f, 0f);
            tbRT.anchoredPosition = Vector2.zero;

            // Icone warning no card
            var tipIcon = NewChild(tip.transform, "Icon", typeof(Image));
            var tipIconImg = tipIcon.GetComponent<Image>();
            tipIconImg.sprite = RoundedSprite.Get(14f, 0f, null);
            tipIconImg.color = CYellow;
            var tipIconRT = tipIcon.GetComponent<RectTransform>();
            tipIconRT.anchorMin = new Vector2(0f, 0.5f); tipIconRT.anchorMax = new Vector2(0f, 0.5f);
            tipIconRT.pivot = new Vector2(0f, 0.5f);
            tipIconRT.anchoredPosition = new Vector2(20f, 0f);
            tipIconRT.sizeDelta = new Vector2(28f, 28f);

            var tipText = NewChild(tip.transform, "Text").AddComponent<TextMeshProUGUI>();
            var tipTxtRT = (RectTransform)tipText.transform;
            tipTxtRT.anchorMin = Vector2.zero; tipTxtRT.anchorMax = Vector2.one;
            tipTxtRT.offsetMin = new Vector2(20 + 28 + 10, 18f);
            tipTxtRT.offsetMax = new Vector2(-20f, -18f);
            tipText.text = "Ônibus grande bloqueia sua visão e a dos motoristas. Sempre procure um ponto com visão livre.";
            tipText.fontSize = 26;
            tipText.color = CTextSecondary;
            tipText.alignment = TextAlignmentOptions.MidlineLeft;
            tipText.textWrappingMode = TextWrappingModes.Normal;

            // Botao "Reiniciar" largura total
            var btnGO = NewChild(panel.transform, "Button_Restart", typeof(Image), typeof(Button));
            var btnImg = btnGO.GetComponent<Image>();
            btnImg.sprite = RoundedSprite.Get(20f, 0f, null);
            btnImg.type = Image.Type.Sliced;
            btnImg.color = CBlueAction;
            var btnRT = btnGO.GetComponent<RectTransform>();
            btnRT.anchorMin = new Vector2(0f, 0f);
            btnRT.anchorMax = new Vector2(1f, 0f);
            btnRT.pivot = new Vector2(0.5f, 0f);
            btnRT.sizeDelta = new Vector2(-88f, 90f);
            btnRT.anchoredPosition = new Vector2(0f, 36f);

            var btn = btnGO.GetComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = CBlueAction;
            colors.highlightedColor = CBlueHover;
            colors.pressedColor = CBluePressed;
            colors.selectedColor = CBlueHover;
            colors.fadeDuration = 0.12f;
            btn.colors = colors;
            btn.targetGraphic = btnImg;

            var btnContent = NewChild(btnGO.transform, "Content");
            var bcRT = btnContent.GetComponent<RectTransform>();
            bcRT.anchorMin = Vector2.zero; bcRT.anchorMax = Vector2.one;
            bcRT.offsetMin = new Vector2(36f, 0f); bcRT.offsetMax = new Vector2(-36f, 0f);

            // Sprite do A button no inicio (circulo verde com letra A)
            var aBtnIcon = NewChild(btnContent.transform, "A", typeof(Image));
            var abImg = aBtnIcon.GetComponent<Image>();
            abImg.sprite = RoundedSprite.Get(18f, 0f, null);
            abImg.color = CGreen;
            var abRT = aBtnIcon.GetComponent<RectTransform>();
            abRT.anchorMin = abRT.anchorMax = new Vector2(0f, 0.5f);
            abRT.pivot = new Vector2(0f, 0.5f);
            abRT.sizeDelta = new Vector2(36f, 36f);
            abRT.anchoredPosition = Vector2.zero;
            var aLet = NewChild(aBtnIcon.transform, "Letter").AddComponent<TextMeshProUGUI>();
            var aLetRT = (RectTransform)aLet.transform;
            aLetRT.anchorMin = Vector2.zero; aLetRT.anchorMax = Vector2.one;
            aLetRT.offsetMin = Vector2.zero; aLetRT.offsetMax = Vector2.zero;
            aLet.text = "A";
            aLet.fontSize = 22;
            aLet.fontStyle = FontStyles.Bold;
            aLet.color = CTextWhite;
            aLet.alignment = TextAlignmentOptions.Center;

            var btnLabel = NewChild(btnContent.transform, "Label").AddComponent<TextMeshProUGUI>();
            var blRT = (RectTransform)btnLabel.transform;
            blRT.anchorMin = Vector2.zero; blRT.anchorMax = Vector2.one;
            blRT.offsetMin = new Vector2(48f, 0f); blRT.offsetMax = Vector2.zero;
            btnLabel.text = "Reiniciar";
            btnLabel.fontSize = 30;
            btnLabel.fontStyle = FontStyles.Bold;
            btnLabel.color = CTextWhite;
            btnLabel.alignment = TextAlignmentOptions.Center;

            // Wire refs
            hud.conclusionRoot = root;
            hud.overlayGroup = ovCG;
            hud.conclusionPanelGroup = pCG;
            hud.conclusionPanel = pRT;
            hud.conclusionIcon = icnRT;
            hud.conclusionTitle = title;
            hud.conclusionBody = body;
            hud.conclusionTipText = tipText;
            hud.conclusionPanelBorder = bdImg;
            hud.conclusionTipBorder = tbImg;
            hud.conclusionIconBg = icnImg;
            hud.conclusionRestartButton = btn;

            // Comeca oculto
            root.SetActive(false);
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
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static Color WithA(Color c, float a) { c.a = a; return c; }
    }
}
