// ChecklistItemPopupUI.cs
// Pop-up generico para os Elementos 4, 5, 6 e 7 da Spec (Capacete, Retrovisores,
// Farol, Placa). Mesma estrutura visual; muda titulo, corpo, cor do icone e cor
// da borda do card "Sabia que?".
//
// O componente eh montado uma vez pelo MotoChecklistHUDBuilder e reusado para
// cada item via Show(config, anchor). Ao chamar Show, o pop-up:
//   1. Posiciona-se ao lado do 'anchor' (objeto do checklist), na altura dos olhos
//   2. Aplica titulo, corpo, cor do icone e do borda do card
//   3. Roda animacao fade+scale+slide lateral (180ms ease-out)
//   4. Auto-some apos 'displayDuration' segundos (Spec: 6s)

using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MotoChecklist
{
    [System.Serializable]
    public class ChecklistItemPopupConfig
    {
        public string title         = "✔ Item";
        [TextArea] public string body  = "Texto descritivo.";
        [TextArea] public string tipLabel = "Sabia que?";
        [TextArea] public string tipBody  = "Texto do card de dica.";
        public Color iconColor      = new Color(0.015f, 0.647f, 0.353f); // #04A55A
        public Color tipBorderColor = new Color(0.988f, 0.945f, 0.086f); // #FCF116 (vermelho na Placa)
        public Color tipLabelColor  = new Color(0.988f, 0.945f, 0.086f);
        public Color tipIconColor   = new Color(0.988f, 0.945f, 0.086f);
    }

    [DisallowMultipleComponent]
    public class ChecklistItemPopupUI : MonoBehaviour
    {
        [Header("Refs visuais")]
        public CanvasGroup canvasGroup;
        public RectTransform panelRect;
        public Image iconBg;
        public TMP_Text titleText;
        public TMP_Text bodyText;

        public Image tipBorder;
        public Image tipIcon;
        public TMP_Text tipLabel;
        public TMP_Text tipBody;

        [Header("Posicionamento")]
        [Tooltip("Player VR (CenterEyeAnchor). Se vazio, usa Camera.main.")]
        public Transform playerHead;

        [Tooltip("Offset lateral do objeto onde o popup vai aparecer (Spec: ~0.25m).")]
        public float lateralOffset = 0.25f;

        [Tooltip("Distancia minima/maxima da cabeca onde o popup pode ficar (clamp).")]
        public Vector2 distanceRange = new Vector2(1.5f, 1.8f);

        [Header("Animacao")]
        [Tooltip("Duracao da entrada (ms). Spec: 180.")]
        public float inDurationMs = 180f;
        [Tooltip("Duracao da saida (ms). Spec: 140.")]
        public float outDurationMs = 140f;
        [Tooltip("Quantos segundos o popup fica visivel (Spec: 6).")]
        public float displayDuration = 6f;

        private Coroutine _hideCo;

        private void Awake()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            gameObject.SetActive(false);
        }

        /// <summary>
        /// Exibe o popup configurado, posicionado ao lado do 'anchor'.
        /// </summary>
        public void Show(ChecklistItemPopupConfig cfg, Transform anchor)
        {
            ApplyConfig(cfg);
            PositionBesideAnchor(anchor);
            gameObject.SetActive(true);
            StartCoroutine(AnimateIn());

            if (_hideCo != null) StopCoroutine(_hideCo);
            _hideCo = StartCoroutine(AutoHideAfter(displayDuration));
        }

        public void HideNow()
        {
            if (_hideCo != null) { StopCoroutine(_hideCo); _hideCo = null; }
            StopAllCoroutines();
            StartCoroutine(AnimateOut(() => gameObject.SetActive(false)));
        }

        // ---------------------------------------------------------------
        private void ApplyConfig(ChecklistItemPopupConfig cfg)
        {
            if (titleText != null) titleText.text = cfg.title;
            if (bodyText  != null) bodyText.text  = cfg.body;
            if (tipLabel  != null) { tipLabel.text = cfg.tipLabel; tipLabel.color = cfg.tipLabelColor; }
            if (tipBody   != null) tipBody.text   = cfg.tipBody;
            if (iconBg    != null) iconBg.color   = cfg.iconColor;
            if (tipBorder != null) tipBorder.color = cfg.tipBorderColor;
            if (tipIcon   != null) tipIcon.color   = cfg.tipIconColor;
        }

        private void PositionBesideAnchor(Transform anchor)
        {
            Transform head = playerHead != null ? playerHead : (Camera.main != null ? Camera.main.transform : null);
            if (anchor == null && head == null) return;

            Vector3 anchorPos = anchor != null ? anchor.position : (head.position + head.forward * 1.5f);

            // Direcao do player ao objeto, projetada no plano XZ.
            Vector3 toAnchor = anchorPos - (head != null ? head.position : anchorPos);
            toAnchor.y = 0f;
            if (toAnchor.sqrMagnitude < 1e-4f) toAnchor = head != null ? head.forward : Vector3.forward;
            toAnchor.Normalize();

            // Vetor lateral (perpendicular no plano) — usado para o offset lateral.
            Vector3 right = Vector3.Cross(Vector3.up, toAnchor);
            Vector3 target = anchorPos + right * lateralOffset;

            // Clamp da distancia ao player para nao ficar muito perto ou longe.
            if (head != null)
            {
                Vector3 fromHead = target - head.position; fromHead.y = 0f;
                float dist = fromHead.magnitude;
                float clamped = Mathf.Clamp(dist, distanceRange.x, distanceRange.y);
                if (dist > 1e-4f)
                    target = head.position + (fromHead / dist) * clamped + Vector3.up * (anchorPos.y - head.position.y);
            }

            // Mantem a altura na linha dos olhos (Spec: nao forcar olhar para cima).
            if (head != null) target.y = head.position.y;

            transform.position = target;

            // Billboard snapshot — encara o player no instante do spawn (e nao segue depois).
            if (head != null)
            {
                Vector3 toPlayer = transform.position - head.position; toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > 1e-6f)
                    transform.rotation = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
            }
        }

        // ---------------------------------------------------------------
        private IEnumerator AnimateIn()
        {
            if (canvasGroup == null || panelRect == null) yield break;

            float dur = Mathf.Max(0.001f, inDurationMs / 1000f);
            canvasGroup.alpha = 0f;
            Vector3 startScale = new Vector3(0.88f, 0.88f, 0.88f);
            Vector3 endScale = Vector3.one;

            Vector3 endPos = panelRect.localPosition;
            Vector3 startPos = endPos + new Vector3(8f, 0f, 0f); // slide lateral +8px (local-space)

            panelRect.localScale = startScale;
            panelRect.localPosition = startPos;

            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                float e = 1f - (1f - k) * (1f - k); // ease-out
                canvasGroup.alpha = e;
                panelRect.localScale = Vector3.LerpUnclamped(startScale, endScale, e);
                panelRect.localPosition = Vector3.LerpUnclamped(startPos, endPos, e);
                yield return null;
            }
            canvasGroup.alpha = 1f;
            panelRect.localScale = endScale;
            panelRect.localPosition = endPos;
        }

        private IEnumerator AnimateOut(System.Action onDone)
        {
            if (canvasGroup == null) { onDone?.Invoke(); yield break; }
            float dur = Mathf.Max(0.001f, outDurationMs / 1000f);
            float startA = canvasGroup.alpha;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                canvasGroup.alpha = Mathf.Lerp(startA, 0f, k * k);
                yield return null;
            }
            canvasGroup.alpha = 0f;
            onDone?.Invoke();
        }

        private IEnumerator AutoHideAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            HideNow();
        }
    }
}
