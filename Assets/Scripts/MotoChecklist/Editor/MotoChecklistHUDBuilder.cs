// MotoChecklistHUDBuilder.cs
// Editor menu que monta os Elementos 3, 4-7 e 8 da Spec Visual VR
// (CENA 2 — Pre-partida do Motociclista) dentro da cena ativa.
//
// Menu: Detran/Cena Moto/Build HUD (Elementos 3-8)
//
// Cria 3 GameObjects independentes na cena:
//   - MotoChecklist_Element3   (Antes de sair) — visivel no inicio
//   - MotoChecklist_Popup      (template generico reusado para Elementos 4-7)
//   - MotoChecklist_Element8   (conclusao + medalha) — visivel ao terminar
//
// Tudo agrupado sob 'MotoChecklist_HUD' com o componente MotoChecklistHUDUI
// ja com todas as refs preenchidas.

using Detran.Traffic.UI.EditorTools; // reusa RoundedSprite
using MotoChecklist;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MotoChecklist.EditorTools
{
    public static class MotoChecklistHUDBuilder
    {
        // Paleta Spec
        static readonly Color CBgDark      = Hex("#1A1A1A");
        static readonly Color CCardDark    = Hex("#2D2D2D");
        static readonly Color CGreen       = Hex("#04A55A");
        static readonly Color CGreenDark   = Hex("#038045");
        static readonly Color CYellow      = Hex("#FCF116");
        static readonly Color CRed         = Hex("#E83238");
        static readonly Color CBlueAction  = Hex("#1A3A5C");
        static readonly Color CBlueHover   = Hex("#265485");
        static readonly Color CBluePressed = Hex("#132B44");
        static readonly Color CTextWhite   = Hex("#FFFFFF");
        static readonly Color CTextSec     = Hex("#D4D4D4");
        static readonly Color CTextSubtle  = Hex("#6B6B6B");
        static readonly Color CBorderSubtle = Hex("#2D2D2D");

        // 1m = 1000 unidades de canvas (igual ao CrosswalkUIBuilder)
        const float PPM = 1000f;

        [MenuItem("Detran/Cena Moto/Build HUD (Elementos 3-8)")]
        public static void Build()
        {
            var root = new GameObject("MotoChecklist_HUD");
            var hud = root.AddComponent<MotoChecklistHUDUI>();
            hud.EnsureDefaultPopupBindings();

            var e3 = BuildElement3(root.transform, hud);
            var popupTemplate = BuildItemPopup(root.transform, hud);
            var e8 = BuildElement8(root.transform, hud);

            Selection.activeObject = root;
            Undo.RegisterCreatedObjectUndo(root, "Build MotoChecklist HUD");

            EditorUtility.DisplayDialog(
                "Cena Moto — HUD",
                "Criado: MotoChecklist_HUD com Elementos 3, 4-7 (template), 8.\n\n" +
                "Atribua no MotoChecklistHUDUI:\n" +
                "  • manager = ChecklistManager da cena\n" +
                "  • itemAnchors = lista de 4 entradas (um Transform por tipo: Helmet, Mirror, Headlight, LicensePlate)\n" +
                "    OBS: o anchor pode ser o proprio GameObject do objeto agarravel.\n\n" +
                "Posicionamento manual:\n" +
                "  • Element3 e Element8: flutuando 0.30m acima do banco da moto.\n" +
                "  • Popup template: pode deixar em (0,0,0); o script reposiciona dinamicamente.\n\n" +
                "O Elemento 8 aparece automaticamente quando os 4 grupos forem concluidos.",
                "OK");
        }

        // ============================================================================
        // ELEMENTO 3 — Antes de sair
        // ============================================================================
        static GameObject BuildElement3(Transform parent, MotoChecklistHUDUI hud)
        {
            var go = NewChild(parent, "Element3_BeforeLeaving");
            go.transform.localPosition = new Vector3(0f, 1.6f, 1.5f);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 10;
            go.AddComponent<CanvasScaler>();
            go.AddComponent<GraphicRaycaster>();

            var rt = canvas.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0.65f * PPM, 0.42f * PPM); // 650 x 420
            rt.localScale = Vector3.one / PPM;

            var cg = go.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            // Background #1A1A1A 88%, border-radius 28
            var bg = NewChild(go.transform, "Background", typeof(Image));
            var bgImg = bg.GetComponent<Image>();
            bgImg.sprite = RoundedSprite.Get(28f, 0f, null);
            bgImg.type = Image.Type.Sliced;
            bgImg.color = WithA(CBgDark, 0.88f);
            FillParent(bg);

            // Borda 2px cinza
            var border = NewChild(go.transform, "Border", typeof(Image));
            var bdImg = border.GetComponent<Image>();
            bdImg.sprite = RoundedSprite.Get(28f, 2f, Color.white);
            bdImg.type = Image.Type.Sliced;
            bdImg.color = CBorderSubtle;
            FillParent(border);

            // Icone checklist (placeholder branco)
            var icon = NewChild(go.transform, "Icon_Checklist", typeof(Image));
            var icnImg = icon.GetComponent<Image>();
            icnImg.sprite = RoundedSprite.Get(24f, 0f, null);
            icnImg.color = CTextWhite;
            var icnRT = icon.GetComponent<RectTransform>();
            icnRT.anchorMin = icnRT.anchorMax = new Vector2(0f, 1f);
            icnRT.pivot = new Vector2(0f, 1f);
            icnRT.anchoredPosition = new Vector2(36f, -36f);
            icnRT.sizeDelta = new Vector2(48f, 48f);

            // Titulo
            var title = NewChild(go.transform, "Title").AddComponent<TextMeshProUGUI>();
            var tRT = (RectTransform)title.transform;
            tRT.anchorMin = new Vector2(0f, 1f); tRT.anchorMax = new Vector2(1f, 1f);
            tRT.pivot = new Vector2(0.5f, 1f);
            tRT.sizeDelta = new Vector2(-100f, 80f);
            tRT.anchoredPosition = new Vector2(0f, -40f);
            title.text = "Antes de sair, vamos verificar a moto?";
            title.fontSize = 44;
            title.fontStyle = FontStyles.Bold;
            title.color = CTextWhite;
            title.alignment = TextAlignmentOptions.Center;
            title.textWrappingMode = TextWrappingModes.Normal;

            // Subtitulo
            var sub = NewChild(go.transform, "Subtitle").AddComponent<TextMeshProUGUI>();
            var sRT = (RectTransform)sub.transform;
            sRT.anchorMin = new Vector2(0f, 1f); sRT.anchorMax = new Vector2(1f, 1f);
            sRT.pivot = new Vector2(0.5f, 1f);
            sRT.sizeDelta = new Vector2(-100f, 40f);
            sRT.anchoredPosition = new Vector2(0f, -150f);
            sub.text = "Aponte para cada item e confirme.";
            sub.fontSize = 28;
            sub.color = CTextSubtle;
            sub.alignment = TextAlignmentOptions.Center;

            // Botao "Começar verificação"
            var btn = BuildBlueButton(go.transform, "Button_Start", "Começar verificação", "▶");
            var btnRT = (RectTransform)btn.transform;
            btnRT.anchorMin = new Vector2(0.5f, 0f); btnRT.anchorMax = new Vector2(0.5f, 0f);
            btnRT.pivot = new Vector2(0.5f, 0f);
            btnRT.anchoredPosition = new Vector2(0f, 40f);
            btnRT.sizeDelta = new Vector2(380f, 100f);

            hud.element3Root = go;
            hud.element3Group = cg;
            hud.element3Rect = rt;
            hud.element3StartButton = btn.GetComponent<Button>();

            go.SetActive(false);
            return go;
        }

        // ============================================================================
        // ELEMENTOS 4-7 — Pop-up generico (template reusavel)
        // ============================================================================
        static ChecklistItemPopupUI BuildItemPopup(Transform parent, MotoChecklistHUDUI hud)
        {
            var go = NewChild(parent, "Popup_ItemCheck");
            go.transform.localPosition = new Vector3(0f, 1.6f, 0f);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 11;
            go.AddComponent<CanvasScaler>();
            go.AddComponent<GraphicRaycaster>();

            var rt = canvas.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0.52f * PPM, 0.44f * PPM); // 520 x 440
            rt.localScale = Vector3.one / PPM;

            var cg = go.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            // BG #1A1A1A 88%
            var bg = NewChild(go.transform, "Background", typeof(Image));
            var bgImg = bg.GetComponent<Image>();
            bgImg.sprite = RoundedSprite.Get(24f, 0f, null);
            bgImg.type = Image.Type.Sliced;
            bgImg.color = WithA(CBgDark, 0.88f);
            FillParent(bg);

            // Borda 2px verde 70%
            var border = NewChild(go.transform, "Border", typeof(Image));
            var bdImg = border.GetComponent<Image>();
            bdImg.sprite = RoundedSprite.Get(24f, 2f, Color.white);
            bdImg.type = Image.Type.Sliced;
            bdImg.color = WithA(CGreen, 0.70f);
            FillParent(border);

            // Icone topo (cor aplicada dinamicamente por config)
            var icon = NewChild(go.transform, "Icon", typeof(Image));
            var icnImg = icon.GetComponent<Image>();
            icnImg.sprite = RoundedSprite.Get(28f, 0f, null);
            icnImg.color = CGreen;
            var icnRT = icon.GetComponent<RectTransform>();
            icnRT.anchorMin = icnRT.anchorMax = new Vector2(0.5f, 1f);
            icnRT.pivot = new Vector2(0.5f, 1f);
            icnRT.anchoredPosition = new Vector2(0f, -28f);
            icnRT.sizeDelta = new Vector2(56f, 56f);

            // Titulo
            var title = NewChild(go.transform, "Title").AddComponent<TextMeshProUGUI>();
            var tRT = (RectTransform)title.transform;
            tRT.anchorMin = new Vector2(0f, 1f); tRT.anchorMax = new Vector2(1f, 1f);
            tRT.pivot = new Vector2(0.5f, 1f);
            tRT.sizeDelta = new Vector2(-60f, 60f);
            tRT.anchoredPosition = new Vector2(0f, -100f);
            title.text = "✔ Item";
            title.fontSize = 44;
            title.fontStyle = FontStyles.Bold;
            title.color = CGreen;
            title.alignment = TextAlignmentOptions.Center;

            // Corpo
            var body = NewChild(go.transform, "Body").AddComponent<TextMeshProUGUI>();
            var bRT = (RectTransform)body.transform;
            bRT.anchorMin = new Vector2(0f, 1f); bRT.anchorMax = new Vector2(1f, 1f);
            bRT.pivot = new Vector2(0.5f, 1f);
            bRT.sizeDelta = new Vector2(-60f, 80f);
            bRT.anchoredPosition = new Vector2(0f, -174f);
            body.text = "Texto descritivo do item.";
            body.fontSize = 28;
            body.color = CTextSec;
            body.alignment = TextAlignmentOptions.Center;
            body.textWrappingMode = TextWrappingModes.Normal;

            // Card "Sabia que?"
            var tip = NewChild(go.transform, "TipCard", typeof(Image));
            var tipImg = tip.GetComponent<Image>();
            tipImg.sprite = RoundedSprite.Get(14f, 0f, null);
            tipImg.type = Image.Type.Sliced;
            tipImg.color = CCardDark;
            var tipRT = tip.GetComponent<RectTransform>();
            tipRT.anchorMin = new Vector2(0f, 0f); tipRT.anchorMax = new Vector2(1f, 0f);
            tipRT.pivot = new Vector2(0.5f, 0f);
            tipRT.sizeDelta = new Vector2(-40f, 130f);
            tipRT.anchoredPosition = new Vector2(0f, 24f);

            // Borda esquerda do card
            var tipBd = NewChild(tip.transform, "LeftBorder", typeof(Image));
            var tipBdImg = tipBd.GetComponent<Image>();
            tipBdImg.color = CYellow;
            var tipBdRT = tipBd.GetComponent<RectTransform>();
            tipBdRT.anchorMin = new Vector2(0f, 0f); tipBdRT.anchorMax = new Vector2(0f, 1f);
            tipBdRT.pivot = new Vector2(0f, 0.5f);
            tipBdRT.sizeDelta = new Vector2(3f, 0f);
            tipBdRT.anchoredPosition = Vector2.zero;

            // Icone do card (warning amarelo no default; vira gavel vermelho na Placa)
            var tipIcn = NewChild(tip.transform, "TipIcon", typeof(Image));
            var tipIcnImg = tipIcn.GetComponent<Image>();
            tipIcnImg.sprite = RoundedSprite.Get(12f, 0f, null);
            tipIcnImg.color = CYellow;
            var tipIcnRT = tipIcn.GetComponent<RectTransform>();
            tipIcnRT.anchorMin = tipIcnRT.anchorMax = new Vector2(0f, 1f);
            tipIcnRT.pivot = new Vector2(0f, 1f);
            tipIcnRT.anchoredPosition = new Vector2(16f, -14f);
            tipIcnRT.sizeDelta = new Vector2(22f, 22f);

            // Label "Sabia que?"
            var tipLbl = NewChild(tip.transform, "TipLabel").AddComponent<TextMeshProUGUI>();
            var tlRT = (RectTransform)tipLbl.transform;
            tlRT.anchorMin = new Vector2(0f, 1f); tlRT.anchorMax = new Vector2(1f, 1f);
            tlRT.pivot = new Vector2(0.5f, 1f);
            tlRT.sizeDelta = new Vector2(-50f, 30f);
            tlRT.anchoredPosition = new Vector2(0f, -10f);
            tipLbl.text = "Sabia que?";
            tipLbl.fontSize = 22;
            tipLbl.fontStyle = FontStyles.Bold;
            tipLbl.color = CYellow;
            tipLbl.alignment = TextAlignmentOptions.Left;

            // Texto do card
            var tipTxt = NewChild(tip.transform, "TipBody").AddComponent<TextMeshProUGUI>();
            var ttRT = (RectTransform)tipTxt.transform;
            ttRT.anchorMin = new Vector2(0f, 0f); ttRT.anchorMax = new Vector2(1f, 1f);
            ttRT.offsetMin = new Vector2(16f, 12f); ttRT.offsetMax = new Vector2(-16f, -44f);
            tipTxt.text = "Texto do card de dica.";
            tipTxt.fontSize = 22;
            tipTxt.color = CTextSubtle;
            tipTxt.alignment = TextAlignmentOptions.TopLeft;
            tipTxt.textWrappingMode = TextWrappingModes.Normal;

            // Componente
            var popup = go.AddComponent<ChecklistItemPopupUI>();
            popup.canvasGroup = cg;
            popup.panelRect = rt;
            popup.iconBg = icnImg;
            popup.titleText = title;
            popup.bodyText = body;
            popup.tipBorder = tipBdImg;
            popup.tipIcon = tipIcnImg;
            popup.tipLabel = tipLbl;
            popup.tipBody = tipTxt;

            hud.popupPool.Add(popup);

            go.SetActive(false);
            return popup;
        }

        // ============================================================================
        // ELEMENTO 8 — Conclusao + medalha
        // ============================================================================
        static GameObject BuildElement8(Transform parent, MotoChecklistHUDUI hud)
        {
            var go = NewChild(parent, "Element8_Conclusion");
            go.transform.localPosition = new Vector3(0f, 1.6f, 1.5f);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 12;
            go.AddComponent<CanvasScaler>();
            go.AddComponent<GraphicRaycaster>();

            var rt = canvas.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0.72f * PPM, 0.68f * PPM); // 720 x 680
            rt.localScale = Vector3.one / PPM;

            var cg = go.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            // BG #1A1A1A 88%
            var bg = NewChild(go.transform, "Background", typeof(Image));
            var bgImg = bg.GetComponent<Image>();
            bgImg.sprite = RoundedSprite.Get(32f, 0f, null);
            bgImg.type = Image.Type.Sliced;
            bgImg.color = WithA(CBgDark, 0.88f);
            FillParent(bg);

            // Borda 2px verde 60%
            var border = NewChild(go.transform, "Border", typeof(Image));
            var bdImg = border.GetComponent<Image>();
            bdImg.sprite = RoundedSprite.Get(32f, 2f, Color.white);
            bdImg.type = Image.Type.Sliced;
            bdImg.color = WithA(CGreen, 0.60f);
            FillParent(border);

            // Trofeu (placeholder circulo dourado por default; cor aplicada por tier)
            var trophy = NewChild(go.transform, "Trophy", typeof(Image));
            var trImg = trophy.GetComponent<Image>();
            trImg.sprite = RoundedSprite.Get(36f, 0f, null);
            trImg.color = Hex("#FFD700");
            var trRT = trophy.GetComponent<RectTransform>();
            trRT.anchorMin = trRT.anchorMax = new Vector2(0.5f, 1f);
            trRT.pivot = new Vector2(0.5f, 1f);
            trRT.anchoredPosition = new Vector2(0f, -36f);
            trRT.sizeDelta = new Vector2(72f, 72f);

            // Titulo "Checklist concluido!"
            var title = NewChild(go.transform, "Title").AddComponent<TextMeshProUGUI>();
            var tRT = (RectTransform)title.transform;
            tRT.anchorMin = new Vector2(0f, 1f); tRT.anchorMax = new Vector2(1f, 1f);
            tRT.pivot = new Vector2(0.5f, 1f);
            tRT.sizeDelta = new Vector2(-60f, 70f);
            tRT.anchoredPosition = new Vector2(0f, -120f);
            title.text = "Checklist concluído!";
            title.fontSize = 52;
            title.fontStyle = FontStyles.Bold;
            title.color = CGreen;
            title.alignment = TextAlignmentOptions.Center;

            // Medalha (anel + preenchimento + label)
            var medalGroup = NewChild(go.transform, "Medal");
            var mgRT = (RectTransform)medalGroup.transform;
            mgRT.anchorMin = mgRT.anchorMax = new Vector2(0.5f, 1f);
            mgRT.pivot = new Vector2(0.5f, 1f);
            mgRT.anchoredPosition = new Vector2(0f, -210f);
            mgRT.sizeDelta = new Vector2(120f, 120f);

            var medalRing = NewChild(medalGroup.transform, "Ring", typeof(Image));
            var ringImg = medalRing.GetComponent<Image>();
            ringImg.sprite = RoundedSprite.Get(40f, 3f, Color.white);
            ringImg.type = Image.Type.Sliced;
            ringImg.color = Hex("#FFD700");
            var ringRT = medalRing.GetComponent<RectTransform>();
            ringRT.anchorMin = Vector2.zero; ringRT.anchorMax = Vector2.one;
            ringRT.offsetMin = Vector2.zero; ringRT.offsetMax = Vector2.zero;

            var medalFill = NewChild(medalGroup.transform, "Fill", typeof(Image));
            var fillImg = medalFill.GetComponent<Image>();
            fillImg.sprite = RoundedSprite.Get(38f, 0f, null);
            fillImg.color = Hex("#FFA500");
            var fillRT = medalFill.GetComponent<RectTransform>();
            fillRT.anchorMin = Vector2.zero; fillRT.anchorMax = Vector2.one;
            fillRT.offsetMin = new Vector2(8f, 8f); fillRT.offsetMax = new Vector2(-8f, -8f);

            var medalLabel = NewChild(go.transform, "MedalLabel").AddComponent<TextMeshProUGUI>();
            var mlRT = (RectTransform)medalLabel.transform;
            mlRT.anchorMin = new Vector2(0f, 1f); mlRT.anchorMax = new Vector2(1f, 1f);
            mlRT.pivot = new Vector2(0.5f, 1f);
            mlRT.sizeDelta = new Vector2(-60f, 36f);
            mlRT.anchoredPosition = new Vector2(0f, -340f);
            medalLabel.text = "Ouro";
            medalLabel.fontSize = 26;
            medalLabel.fontStyle = FontStyles.Bold;
            medalLabel.color = Hex("#FFD700");
            medalLabel.alignment = TextAlignmentOptions.Center;

            // Lista de itens
            var listContainer = NewChild(go.transform, "ItemList");
            var lcRT = (RectTransform)listContainer.transform;
            lcRT.anchorMin = new Vector2(0f, 0f); lcRT.anchorMax = new Vector2(1f, 1f);
            lcRT.offsetMin = new Vector2(60f, 130f);
            lcRT.offsetMax = new Vector2(-60f, -390f);
            var vlg = listContainer.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlHeight = false;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;

            // Template de linha
            var template = NewChild(listContainer.transform, "ListItem_Template");
            var tplRT = (RectTransform)template.transform;
            tplRT.sizeDelta = new Vector2(0f, 40f);
            var tplTxt = NewChild(template.transform, "Text").AddComponent<TextMeshProUGUI>();
            var ttRT = (RectTransform)tplTxt.transform;
            ttRT.anchorMin = Vector2.zero; ttRT.anchorMax = Vector2.one;
            ttRT.offsetMin = Vector2.zero; ttRT.offsetMax = Vector2.zero;
            tplTxt.text = "✓ Item";
            tplTxt.fontSize = 28;
            tplTxt.color = CTextSec;
            tplTxt.alignment = TextAlignmentOptions.Center;
            template.SetActive(false);

            // Botao Continuar
            var btn = BuildBlueButton(go.transform, "Button_Continue", "Continuar", "▶");
            var btnRT = (RectTransform)btn.transform;
            btnRT.anchorMin = new Vector2(0.5f, 0f); btnRT.anchorMax = new Vector2(0.5f, 0f);
            btnRT.pivot = new Vector2(0.5f, 0f);
            btnRT.anchoredPosition = new Vector2(0f, 36f);
            btnRT.sizeDelta = new Vector2(400f, 100f);

            // Wire refs
            hud.element8Root = go;
            hud.element8Group = cg;
            hud.element8Rect = rt;
            hud.trophyIcon = trImg;
            hud.medalRing = ringImg;
            hud.medalFill = fillImg;
            hud.medalLabel = medalLabel;
            hud.element8Title = title;
            hud.itemListContainer = listContainer.transform;
            hud.itemListLineTemplate = template;
            hud.element8ContinueButton = btn.GetComponent<Button>();

            go.SetActive(false);
            return go;
        }

        // ============================================================================
        // Helpers
        // ============================================================================
        static GameObject BuildBlueButton(Transform parent, string name, string label, string iconGlyph)
        {
            var btnGO = NewChild(parent, name, typeof(Image), typeof(Button));
            var btnImg = btnGO.GetComponent<Image>();
            btnImg.sprite = RoundedSprite.Get(20f, 0f, null);
            btnImg.type = Image.Type.Sliced;
            btnImg.color = CBlueAction;

            var btn = btnGO.GetComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = CBlueAction;
            colors.highlightedColor = CBlueHover;
            colors.pressedColor = CBluePressed;
            colors.selectedColor = CBlueHover;
            colors.fadeDuration = 0.12f;
            btn.colors = colors;
            btn.targetGraphic = btnImg;

            // Glyph (texto unicode usado como icone, ate trocar para Material Icons)
            var glyph = NewChild(btnGO.transform, "Glyph").AddComponent<TextMeshProUGUI>();
            var gRT = (RectTransform)glyph.transform;
            gRT.anchorMin = gRT.anchorMax = new Vector2(0f, 0.5f);
            gRT.pivot = new Vector2(0f, 0.5f);
            gRT.anchoredPosition = new Vector2(20f, 0f);
            gRT.sizeDelta = new Vector2(36f, 36f);
            glyph.text = iconGlyph;
            glyph.fontSize = 26;
            glyph.color = CTextWhite;
            glyph.alignment = TextAlignmentOptions.Center;

            var lblTxt = NewChild(btnGO.transform, "Label").AddComponent<TextMeshProUGUI>();
            var lRT = (RectTransform)lblTxt.transform;
            lRT.anchorMin = Vector2.zero; lRT.anchorMax = Vector2.one;
            lRT.offsetMin = new Vector2(56f, 0f); lRT.offsetMax = new Vector2(-28f, 0f);
            lblTxt.text = label;
            lblTxt.fontSize = 30;
            lblTxt.fontStyle = FontStyles.Bold;
            lblTxt.color = CTextWhite;
            lblTxt.alignment = TextAlignmentOptions.Center;
            lblTxt.textWrappingMode = TextWrappingModes.NoWrap;

            return btnGO;
        }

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
