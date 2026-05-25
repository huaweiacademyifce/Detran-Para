// MotoChecklistHUDUI.cs
// HUD da Cena 2 "Checklist da Moto" — Elementos 3, 4-7, 8 da Spec UI/UX VR.
//
// Orquestracao:
//   - Elemento 3 (Antes de sair): aparece em Start(). Botao "Começar verificação"
//     dispara o evento OnStartChecklist.
//   - Elementos 4-7: pop-ups por item. Assina ChecklistManager.OnItemChecked e
//     mostra o popup configurado, anchorado no Transform do item correspondente.
//   - Elemento 8: completion panel. Aparece quando todos os 4 grupos estao
//     completos (callback automatico via OnStateChanged) ou via ShowResult() externo.
//     Mostra trofeu + medalha (Ouro/Prata/Bronze) + lista de itens + botao Continuar.

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MotoChecklist
{
    public enum MedalTier { Bronze, Silver, Gold }

    [System.Serializable]
    public class ItemAnchor
    {
        public ChecklistItemType type;
        [Tooltip("Transform do objeto no mundo. O popup vai aparecer ao lado deste ponto.")]
        public Transform anchor;
    }

    [System.Serializable]
    public class ItemPopupBinding
    {
        public ChecklistItemType type;
        public ChecklistItemPopupConfig config = new ChecklistItemPopupConfig();
    }

    [DisallowMultipleComponent]
    public class MotoChecklistHUDUI : MonoBehaviour
    {
        [Header("Referencia ao gerente logico")]
        public ChecklistManager manager;

        // --- Elemento 3 ---
        [Header("Elemento 3 — Antes de sair")]
        public GameObject element3Root;
        public CanvasGroup element3Group;
        public RectTransform element3Rect;
        public Button element3StartButton;

        // --- Elementos 4-7 ---
        [Header("Elementos 4-7 — Pop-ups de item")]
        [Tooltip("Inicializacao default no Inspector: 4 entradas (Helmet, Headlight, Mirror, LicensePlate).")]
        public List<ItemPopupBinding> popupBindings = new List<ItemPopupBinding>();

        [Tooltip("Transforms dos objetos no mundo, para o popup se ancorar.")]
        public List<ItemAnchor> itemAnchors = new List<ItemAnchor>();

        [Tooltip("Pool de popups instanciados (1 ou mais). O HUD usa o primeiro livre.")]
        public List<ChecklistItemPopupUI> popupPool = new List<ChecklistItemPopupUI>();

        // --- Elemento 8 ---
        [Header("Elemento 8 — Conclusao + medalha")]
        public GameObject element8Root;
        public CanvasGroup element8Group;
        public RectTransform element8Rect;
        public Image trophyIcon;
        public Image medalRing;
        public Image medalFill;
        public TMP_Text medalLabel;
        public TMP_Text element8Title;
        public Transform itemListContainer;          // pai dos itens (vertical layout)
        public GameObject itemListLineTemplate;      // GO inativo com "✔ Texto" — clonado por item
        public Button element8ContinueButton;

        [Header("Comportamento")]
        [Tooltip("Mostra Elemento 3 automaticamente em Start().")]
        public bool showElement3OnStart = true;

        [Tooltip("Dispara Elemento 8 automaticamente quando todos os grupos forem concluidos.")]
        public bool autoShowElement8OnComplete = true;

        // Eventos publicos
        public event Action OnStartChecklistClicked;
        public event Action OnContinueClicked;

        // ----------------------------------------------------------
        private void Awake()
        {
            HideElement3Immediate();
            HideElement8Immediate();
            EnsureDefaultPopupBindings();
        }

        private void Start()
        {
            if (manager != null)
            {
                manager.OnItemChecked += HandleItemChecked;
                manager.OnStateChanged += HandleStateChanged;
                manager.OnReset += HandleReset;
            }
            if (element3StartButton != null)
            {
                element3StartButton.onClick.RemoveAllListeners();
                element3StartButton.onClick.AddListener(HandleStartButton);
            }
            if (element8ContinueButton != null)
            {
                element8ContinueButton.onClick.RemoveAllListeners();
                element8ContinueButton.onClick.AddListener(HandleContinueButton);
            }
            if (showElement3OnStart) ShowElement3();
        }

        private void OnDestroy()
        {
            if (manager == null) return;
            manager.OnItemChecked -= HandleItemChecked;
            manager.OnStateChanged -= HandleStateChanged;
            manager.OnReset -= HandleReset;
        }

        // ----------------------------------------------------------
        // ELEMENTO 3
        // ----------------------------------------------------------
        public void ShowElement3()
        {
            if (element3Root == null) return;
            element3Root.SetActive(true);
            StartCoroutine(FadeScaleIn(element3Group, element3Rect, 0.90f, 1.0f, 200f));
        }

        public void HideElement3()
        {
            if (element3Root == null) return;
            StartCoroutine(FadeScaleOut(element3Group, element3Rect, 1.0f, 0.88f, 160f,
                () => { if (element3Root != null) element3Root.SetActive(false); }));
        }

        public void HideElement3Immediate()
        {
            if (element3Root == null) return;
            if (element3Group != null) element3Group.alpha = 0f;
            element3Root.SetActive(false);
        }

        private void HandleStartButton()
        {
            OnStartChecklistClicked?.Invoke();
            HideElement3();
        }

        // ----------------------------------------------------------
        // ELEMENTOS 4-7
        // ----------------------------------------------------------
        private void HandleItemChecked(ChecklistItemType type)
        {
            var cfg = FindConfig(type);
            var anchor = FindAnchor(type);
            var popup = AcquirePopup();
            if (popup == null || cfg == null) return;
            popup.Show(cfg, anchor);
        }

        private ChecklistItemPopupConfig FindConfig(ChecklistItemType type)
        {
            foreach (var b in popupBindings)
                if (b != null && b.type == type) return b.config;
            return null;
        }

        private Transform FindAnchor(ChecklistItemType type)
        {
            foreach (var a in itemAnchors)
                if (a != null && a.type == type && a.anchor != null) return a.anchor;
            return null;
        }

        private ChecklistItemPopupUI AcquirePopup()
        {
            foreach (var p in popupPool)
                if (p != null && !p.gameObject.activeSelf) return p;
            if (popupPool.Count > 0) return popupPool[0]; // reusa o primeiro mesmo ativo
            return null;
        }

        // ----------------------------------------------------------
        // ELEMENTO 8
        // ----------------------------------------------------------
        private void HandleStateChanged()
        {
            if (!autoShowElement8OnComplete || manager == null) return;
            int completed = 0;
            foreach (var g in ChecklistManager.AllGroups)
                if (manager.IsGroupCompleted(g)) completed++;
            if (completed >= ChecklistManager.AllGroups.Length)
                ShowResult(ComputeTier(completed));
        }

        public MedalTier ComputeTier(int completedCount)
        {
            // Spec: o tier eh ambiguo no documento — usamos uma regra simples
            // baseada em completude (4=Gold, 3=Silver, ≤2=Bronze). Substitua
            // por tempo/erros se quiser uma metrica diferente.
            if (completedCount >= 4) return MedalTier.Gold;
            if (completedCount >= 3) return MedalTier.Silver;
            return MedalTier.Bronze;
        }

        public void ShowResult(MedalTier tier)
        {
            if (element8Root == null) return;
            ApplyMedal(tier);
            PopulateItemList();
            element8Root.SetActive(true);
            StartCoroutine(FadeScaleIn(element8Group, element8Rect, 0.90f, 1.0f, 200f));
        }

        public void HideElement8Immediate()
        {
            if (element8Root == null) return;
            if (element8Group != null) element8Group.alpha = 0f;
            element8Root.SetActive(false);
        }

        private void HandleContinueButton()
        {
            OnContinueClicked?.Invoke();
            // Por default, esconde — o orquestrador externo decide se avanca de cena.
            if (element8Root != null) element8Root.SetActive(false);
        }

        private void HandleReset()
        {
            HideElement8Immediate();
            ShowElement3();
        }

        // ----------------------------------------------------------
        private void ApplyMedal(MedalTier tier)
        {
            Color outer, inner, glow;
            string label;
            switch (tier)
            {
                case MedalTier.Gold:
                    outer = Hex("#FFD700"); inner = Hex("#FFA500"); glow = Hex("#FFD700");
                    label = "Ouro";
                    break;
                case MedalTier.Silver:
                    outer = Hex("#C0C0C0"); inner = Hex("#808080"); glow = Hex("#C0C0C0");
                    label = "Prata";
                    break;
                default:
                    outer = Hex("#CD7F32"); inner = Hex("#8B4513"); glow = Hex("#CD7F32");
                    label = "Bronze";
                    break;
            }
            if (medalFill   != null) medalFill.color = inner;
            if (medalRing   != null) medalRing.color = outer;
            if (trophyIcon  != null) trophyIcon.color = outer;
            if (medalLabel  != null) { medalLabel.text = label; medalLabel.color = outer; }
        }

        private void PopulateItemList()
        {
            if (itemListContainer == null || itemListLineTemplate == null || manager == null) return;

            // Limpa filhos antigos (mantem o template inativo).
            for (int i = itemListContainer.childCount - 1; i >= 0; i--)
            {
                var c = itemListContainer.GetChild(i);
                if (c.gameObject == itemListLineTemplate) continue;
                Destroy(c.gameObject);
            }

            foreach (var g in ChecklistManager.AllGroups)
            {
                bool done = manager.IsGroupCompleted(g);
                var line = Instantiate(itemListLineTemplate, itemListContainer);
                line.SetActive(true);
                var txt = line.GetComponentInChildren<TMP_Text>(true);
                if (txt != null)
                {
                    string label = GetShortLabel(g);
                    txt.text = (done ? "✓ " : "○ ") + label;
                }
            }
        }

        private static string GetShortLabel(ChecklistGroup g)
        {
            switch (g)
            {
                case ChecklistGroup.Helmet:       return "Capacete";
                case ChecklistGroup.Headlight:    return "Farol";
                case ChecklistGroup.Mirrors:      return "Retrovisores";
                case ChecklistGroup.LicensePlate: return "Placa";
                default: return g.ToString();
            }
        }

        // ----------------------------------------------------------
        /// <summary>Preenche os 4 bindings (capacete/farol/retrovisor/placa) com os textos da Spec.</summary>
        public void EnsureDefaultPopupBindings()
        {
            if (popupBindings == null) popupBindings = new List<ItemPopupBinding>();
            if (popupBindings.Count > 0) return;

            popupBindings.Add(new ItemPopupBinding
            {
                type = ChecklistItemType.Helmet,
                config = new ChecklistItemPopupConfig
                {
                    title = "✔ Capacete",
                    body  = "Obrigatório para o condutor e o passageiro.\nProtege em quedas e colisões.",
                    tipLabel = "Sabia que?",
                    tipBody  = "O uso do capacete é exigido pelo CTB (Art. 244). Circular sem ele gera infração gravíssima.",
                    iconColor = Hex("#04A55A"),
                    tipBorderColor = Hex("#FCF116"),
                    tipLabelColor = Hex("#FCF116"),
                    tipIconColor = Hex("#FCF116"),
                }
            });
            popupBindings.Add(new ItemPopupBinding
            {
                type = ChecklistItemType.Mirror,
                config = new ChecklistItemPopupConfig
                {
                    title = "✔ Retrovisores",
                    body  = "Ajuste antes de sair. Eles cobrem os pontos cegos e evitam acidentes.",
                    tipLabel = "Sabia que?",
                    tipBody  = "Incline o espelho até ver a lateral traseira da moto e o que vem atrás. Ajuste com a moto parada.",
                    iconColor = Hex("#04A55A"),
                    tipBorderColor = Hex("#FCF116"),
                    tipLabelColor = Hex("#FCF116"),
                    tipIconColor = Hex("#FCF116"),
                }
            });
            popupBindings.Add(new ItemPopupBinding
            {
                type = ChecklistItemType.Headlight,
                config = new ChecklistItemPopupConfig
                {
                    title = "✔ Farol",
                    body  = "Deve ficar aceso o dia todo, mesmo com sol. É exigência do CTB.",
                    tipLabel = "Sabia que?",
                    tipBody  = "O CTB exige farol baixo ligado 24h por dia. O farol alto é reservado para estradas sem iluminação.",
                    iconColor = Hex("#FCF116"), // farol = amarelo para reforcar associacao
                    tipBorderColor = Hex("#FCF116"),
                    tipLabelColor = Hex("#FCF116"),
                    tipIconColor = Hex("#FCF116"),
                }
            });
            popupBindings.Add(new ItemPopupBinding
            {
                type = ChecklistItemType.LicensePlate,
                config = new ChecklistItemPopupConfig
                {
                    title = "✔ Placa",
                    body  = "Deve estar limpa e legível.\nPlaca encoberta é infração gravíssima.",
                    tipLabel = "Sabia que?",
                    // Spec: este card tem borda vermelha (penalidade grave)
                    tipBody  = "Placa encoberta gera 7 pontos na CNH, multa e retenção do veículo — independente de ser acidental.",
                    iconColor = Hex("#04A55A"),
                    tipBorderColor = Hex("#E83238"),
                    tipLabelColor = Hex("#E83238"),
                    tipIconColor = Hex("#E83238"),
                }
            });
        }

        // ----------------------------------------------------------
        // Animacoes pequenas (reaproveita logica do Cena 1)
        // ----------------------------------------------------------
        private System.Collections.IEnumerator FadeScaleIn(CanvasGroup cg, RectTransform rt, float fromScale, float toScale, float ms)
        {
            float dur = Mathf.Max(0.001f, ms / 1000f);
            float t = 0f;
            if (cg != null) cg.alpha = 0f;
            if (rt != null) rt.localScale = Vector3.one * fromScale;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                float e = 1f - (1f - k) * (1f - k); // ease-out
                if (cg != null) cg.alpha = e;
                if (rt != null) rt.localScale = Vector3.one * Mathf.Lerp(fromScale, toScale, e);
                yield return null;
            }
            if (cg != null) cg.alpha = 1f;
            if (rt != null) rt.localScale = Vector3.one * toScale;
        }

        private System.Collections.IEnumerator FadeScaleOut(CanvasGroup cg, RectTransform rt, float fromScale, float toScale, float ms, Action onDone)
        {
            float dur = Mathf.Max(0.001f, ms / 1000f);
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                float e = k * k; // ease-in
                if (cg != null) cg.alpha = 1f - e;
                if (rt != null) rt.localScale = Vector3.one * Mathf.Lerp(fromScale, toScale, e);
                yield return null;
            }
            if (cg != null) cg.alpha = 0f;
            onDone?.Invoke();
        }

        private static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
    }
}
