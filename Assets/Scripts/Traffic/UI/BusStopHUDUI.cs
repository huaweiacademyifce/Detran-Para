// BusStopHUDUI.cs
// HUD da Cena 1 "Ponto de Onibus" (CenaAtravessarOnibus).
//
// Implementa os Elementos 9, 10 e 11 da Spec UI/UX VR v1.0:
//   - Elemento 9: Painel superior de instrucao (icone bus + texto + hints de controle)
//   - Elemento 10: Faixa de alerta inferior (warning amarelo)
//   - Elemento 11: Tela de conclusao educativa (overlay + check + dica + Reiniciar)
//
// Importante: a Spec pede Screen-Space Camera, mas em VR essa modalidade renderiza
// mal em estereo. Mantemos World-Space com head-follow suave (~lerp 0.12), o que eh
// pratica recomendada da Meta. O layout segue a Spec; apenas a tecnologia de render
// difere.

using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Detran.Traffic.UI
{
    [DisallowMultipleComponent]
    public class BusStopHUDUI : MonoBehaviour
    {
        public enum ConclusionTone { Safe, Danger }

        [Header("Refs — Elemento 9 (instrucao topo)")]
        public GameObject instructionPanel;
        public CanvasGroup instructionGroup;
        public RectTransform instructionRect;
        public TMP_Text instructionText;

        [Header("Refs — Elemento 10 (alerta inferior)")]
        public GameObject alertPanel;
        public CanvasGroup alertGroup;
        public RectTransform alertRect;
        public TMP_Text alertText;

        [Header("Refs — Elemento 11 (conclusao)")]
        public GameObject conclusionRoot;          // overlay + painel
        public CanvasGroup overlayGroup;           // fundo escuro 55%
        public CanvasGroup conclusionPanelGroup;   // painel central
        public RectTransform conclusionPanel;
        public RectTransform conclusionIcon;       // check_circle
        public TMP_Text conclusionTitle;
        public TMP_Text conclusionBody;
        public TMP_Text conclusionTipText;
        public Image conclusionPanelBorder;        // para trocar cor safe/danger
        public Image conclusionTipBorder;          // borda esquerda do card de dica
        public Image conclusionIconBg;
        public Button conclusionRestartButton;

        [Header("Head-follow (somente para WorldSpace)")]
        public Transform playerHead;
        public float distance = 2.0f;
        public float verticalOffset = -0.05f;
        [Range(0f, 1f)] public float smoothing = 0.12f;
        public RectTransform canvasRoot;

        [Header("Strings padrao (Spec)")]
        [TextArea] public string defaultInstruction = "Você desceu do ônibus. Vá até a calçada do outro lado.";
        [TextArea] public string defaultAlert       = "Não atravesse atrás do ônibus — você não enxerga quem vem!";
        [TextArea] public string safeTitleStr       = "Travessia segura!";
        [TextArea] public string safeBodyStr        = "Você se afastou do ônibus antes de atravessar. Boa decisão!";
        [TextArea] public string safeTipStr         = "Ônibus grande bloqueia sua visão e a dos motoristas. Sempre procure um ponto com visão livre.";
        [TextArea] public string dangerTitleStr     = "Por que isso é perigoso?";
        [TextArea] public string dangerBodyStr      = "Você atravessou logo atrás do ônibus. O motorista não te viu.";
        [TextArea] public string dangerTipStr       = "Espere o ônibus sair, ou caminhe até uma faixa com visão limpa.";

        [Header("Comportamento")]
        [Tooltip("Quando a tela de conclusao estiver visivel, bloqueia movimento (Spec).")]
        public bool blockInputOnConclusion = true;

        public bool IsConclusionOpen => conclusionRoot != null && conclusionRoot.activeSelf;

        // ---------------------------------------------------------------
        private void Awake()
        {
            // Estado inicial: instrucao/alerta escondidos (visiveis quando ShowEntry() chamado),
            // conclusao escondida.
            HideEntryImmediate();
            HideConclusionImmediate();
        }

        private void Start()
        {
            ResolvePlayerHead();
            // Posiciona ja em frente a cabeca pra evitar primeiro frame torto.
            SnapToHead();
        }

        private void Update()
        {
            FollowHead();
        }

        // ---------------------------------------------------------------
        // API PUBLICA
        // ---------------------------------------------------------------

        /// <summary>Mostra Elementos 9 e 10 com a sequencia da Spec (E9 imediato, E10 com delay 80ms).</summary>
        public void ShowEntry()
        {
            if (instructionText != null && !string.IsNullOrEmpty(defaultInstruction))
                instructionText.text = defaultInstruction;
            if (alertText != null && !string.IsNullOrEmpty(defaultAlert))
                alertText.text = defaultAlert;

            if (instructionPanel != null)
            {
                instructionPanel.SetActive(true);
                StartCoroutine(SlideFadeIn(instructionRect, instructionGroup, fromY: +1f, durationMs: 200f, delayMs: 0f));
            }
            if (alertPanel != null)
            {
                alertPanel.SetActive(true);
                StartCoroutine(SlideFadeIn(alertRect, alertGroup, fromY: -1f, durationMs: 200f, delayMs: 80f));
            }
        }

        /// <summary>Esconde os paineis E9 e E10 imediatamente (sem animacao).</summary>
        public void HideEntryImmediate()
        {
            if (instructionPanel != null) { if (instructionGroup != null) instructionGroup.alpha = 0f; instructionPanel.SetActive(false); }
            if (alertPanel != null)       { if (alertGroup != null)       alertGroup.alpha = 0f;       alertPanel.SetActive(false); }
        }

        /// <summary>Esconde os paineis E9 e E10 com animacao slide+fade-out.</summary>
        public void HideEntry()
        {
            if (instructionPanel != null && instructionPanel.activeSelf)
                StartCoroutine(SlideFadeOut(instructionRect, instructionGroup, toY: +1f, durationMs: 150f,
                    onDone: () => { if (instructionPanel != null) instructionPanel.SetActive(false); }));
            if (alertPanel != null && alertPanel.activeSelf)
                StartCoroutine(SlideFadeOut(alertRect, alertGroup, toY: -1f, durationMs: 150f,
                    onDone: () => { if (alertPanel != null) alertPanel.SetActive(false); }));
        }

        /// <summary>
        /// Mostra a tela de conclusao (Elemento 11). Tone Safe usa verde, Danger usa vermelho.
        /// Body e Tip opcionais; se vazios, usa as strings padrao desta instancia.
        /// </summary>
        public void ShowConclusion(ConclusionTone tone, string title = null, string body = null, string tip = null)
        {
            if (conclusionRoot == null) return;

            HideEntry(); // a Spec esconde E9/E10 quando a conclusao aparece

            // Cores conforme tom (Safe = verde Spec, Danger = vermelho Spec)
            Color accent = tone == ConclusionTone.Safe ? Hex("#04A55A") : Hex("#E83238");

            if (conclusionPanelBorder != null) conclusionPanelBorder.color = WithA(accent, 0.5f);
            if (conclusionIconBg != null)      conclusionIconBg.color      = accent;
            if (conclusionTitle != null)       conclusionTitle.color       = accent;
            if (conclusionTipBorder != null)
                conclusionTipBorder.color = tone == ConclusionTone.Safe ? Hex("#FCF116") : Hex("#E83238");

            if (conclusionTitle != null)
                conclusionTitle.text = !string.IsNullOrEmpty(title) ? title
                                       : (tone == ConclusionTone.Safe ? safeTitleStr : dangerTitleStr);
            if (conclusionBody != null)
                conclusionBody.text  = !string.IsNullOrEmpty(body) ? body
                                       : (tone == ConclusionTone.Safe ? safeBodyStr : dangerBodyStr);
            if (conclusionTipText != null)
                conclusionTipText.text = !string.IsNullOrEmpty(tip) ? tip
                                         : (tone == ConclusionTone.Safe ? safeTipStr : dangerTipStr);

            conclusionRoot.SetActive(true);
            StartCoroutine(SequenceConclusion());
        }

        public void HideConclusionImmediate()
        {
            if (conclusionRoot == null) return;
            if (overlayGroup != null) overlayGroup.alpha = 0f;
            if (conclusionPanelGroup != null) conclusionPanelGroup.alpha = 0f;
            conclusionRoot.SetActive(false);
        }

        // ---------------------------------------------------------------
        // INPUT BLOCK
        // ---------------------------------------------------------------
        public bool ShouldBlockMovement() => blockInputOnConclusion && IsConclusionOpen;

        // ---------------------------------------------------------------
        // ANIMACOES
        // ---------------------------------------------------------------

        private IEnumerator SlideFadeIn(RectTransform rt, CanvasGroup cg, float fromY, float durationMs, float delayMs)
        {
            if (delayMs > 0f) yield return new WaitForSeconds(delayMs / 1000f);
            if (rt == null || cg == null) yield break;

            Vector2 startAnchored = rt.anchoredPosition;
            // Desloca pra fora da tela: fromY positivo -> sobe (vem de cima), negativo -> desce
            Vector2 offsetStart = startAnchored + new Vector2(0f, fromY * rt.rect.height);

            float t = 0f, dur = Mathf.Max(0.001f, durationMs / 1000f);
            cg.alpha = 0f;
            rt.anchoredPosition = offsetStart;

            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                float e = UIFadeScale.Ease(k, UIFadeScale.Easing.EaseOut);
                cg.alpha = e;
                rt.anchoredPosition = Vector2.LerpUnclamped(offsetStart, startAnchored, e);
                yield return null;
            }
            cg.alpha = 1f;
            rt.anchoredPosition = startAnchored;
        }

        private IEnumerator SlideFadeOut(RectTransform rt, CanvasGroup cg, float toY, float durationMs, System.Action onDone)
        {
            if (rt == null || cg == null) { onDone?.Invoke(); yield break; }
            Vector2 startAnchored = rt.anchoredPosition;
            Vector2 endAnchored   = startAnchored + new Vector2(0f, toY * rt.rect.height);

            float t = 0f, dur = Mathf.Max(0.001f, durationMs / 1000f);
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                float e = UIFadeScale.Ease(k, UIFadeScale.Easing.EaseIn);
                cg.alpha = 1f - e;
                rt.anchoredPosition = Vector2.LerpUnclamped(startAnchored, endAnchored, e);
                yield return null;
            }
            cg.alpha = 0f;
            rt.anchoredPosition = startAnchored;
            onDone?.Invoke();
        }

        // Spec do Elemento 11:
        //   Overlay: fade-in 150ms
        //   Painel: fade-in + scale (0.90 -> 1.0), 200ms, ease-out, delay 50ms
        //   Icone: scale bounce (0 -> 1.12 -> 1.0), 300ms, delay 180ms
        //   Titulo: fade-in 150ms, delay 280ms
        //   Body: fade-in 150ms, delay 360ms
        //   Tip card: fade-in + slide-up (10px), 180ms, delay 440ms
        //   Botao: fade-in 150ms, delay 520ms
        // Total: ~670ms
        private IEnumerator SequenceConclusion()
        {
            // Estado inicial
            if (overlayGroup != null) overlayGroup.alpha = 0f;
            if (conclusionPanelGroup != null) { conclusionPanelGroup.alpha = 0f; conclusionPanel.localScale = Vector3.one * 0.90f; }
            if (conclusionIcon != null) conclusionIcon.localScale = Vector3.zero;

            // Overlay
            StartCoroutine(FadeCanvasGroup(overlayGroup, 0f, 1f, 150f));

            yield return new WaitForSeconds(0.05f);
            // Painel
            StartCoroutine(FadeAndScale(conclusionPanel, conclusionPanelGroup, 0.90f, 1.0f, 0f, 1f, 200f));

            yield return new WaitForSeconds(0.13f);
            // Icone bounce 0 -> 1.12 -> 1.0
            StartCoroutine(ScaleBounce(conclusionIcon, 0f, 1.12f, 1.0f, 300f));

            // Os textos comecam zerados via CanvasGroup do panel ja em fade — Spec quer cada um animar
            // separadamente; mantemos simples (eles aparecem junto com o painel). Para fidelidade maxima,
            // adicione CanvasGroups individuais por texto.

            yield break;
        }

        private IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float ms)
        {
            if (cg == null) yield break;
            float t = 0f, dur = Mathf.Max(0.001f, ms / 1000f);
            cg.alpha = from;
            while (t < dur)
            {
                t += Time.deltaTime;
                cg.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / dur));
                yield return null;
            }
            cg.alpha = to;
        }

        private IEnumerator FadeAndScale(RectTransform rt, CanvasGroup cg, float sFrom, float sTo, float aFrom, float aTo, float ms)
        {
            float t = 0f, dur = Mathf.Max(0.001f, ms / 1000f);
            if (cg != null) cg.alpha = aFrom;
            if (rt != null) rt.localScale = Vector3.one * sFrom;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                float e = UIFadeScale.Ease(k, UIFadeScale.Easing.EaseOut);
                if (cg != null) cg.alpha = Mathf.LerpUnclamped(aFrom, aTo, e);
                if (rt != null) rt.localScale = Vector3.one * Mathf.LerpUnclamped(sFrom, sTo, e);
                yield return null;
            }
            if (cg != null) cg.alpha = aTo;
            if (rt != null) rt.localScale = Vector3.one * sTo;
        }

        private IEnumerator ScaleBounce(RectTransform rt, float from, float over, float to, float ms)
        {
            if (rt == null) yield break;
            float total = Mathf.Max(0.001f, ms / 1000f);
            float half = total * 0.6f;
            float settle = total - half;

            float e = 0f;
            while (e < half)
            {
                e += Time.deltaTime;
                float k = Mathf.Clamp01(e / half);
                float v = Mathf.Lerp(from, over, 1f - (1f - k) * (1f - k));
                rt.localScale = new Vector3(v, v, v);
                yield return null;
            }
            e = 0f;
            while (e < settle)
            {
                e += Time.deltaTime;
                float k = Mathf.Clamp01(e / settle);
                float v = Mathf.Lerp(over, to, k * k);
                rt.localScale = new Vector3(v, v, v);
                yield return null;
            }
            rt.localScale = new Vector3(to, to, to);
        }

        // ---------------------------------------------------------------
        // HEAD-FOLLOW
        // ---------------------------------------------------------------
        private void ResolvePlayerHead()
        {
            if (playerHead != null) return;
            if (Camera.main != null) playerHead = Camera.main.transform;
        }

        private void SnapToHead()
        {
            if (canvasRoot == null || playerHead == null) return;
            Vector3 fwd = playerHead.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            canvasRoot.position = playerHead.position + fwd * distance + Vector3.up * verticalOffset;
            canvasRoot.rotation = Quaternion.LookRotation(canvasRoot.position - playerHead.position, Vector3.up);
        }

        private void FollowHead()
        {
            if (canvasRoot == null || playerHead == null) return;
            Vector3 fwd = playerHead.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();

            Vector3 targetPos = playerHead.position + fwd * distance + Vector3.up * verticalOffset;
            Quaternion targetRot = Quaternion.LookRotation(targetPos - playerHead.position, Vector3.up);

            float t = Mathf.Clamp01(smoothing);
            float k = 1f - Mathf.Pow(1f - t, Time.deltaTime * 30f);
            canvasRoot.position = Vector3.Lerp(canvasRoot.position, targetPos, k);
            canvasRoot.rotation = Quaternion.Slerp(canvasRoot.rotation, targetRot, k);
        }

        // ---------------------------------------------------------------
        private static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        private static Color WithA(Color c, float a) { c.a = a; return c; }
    }
}
