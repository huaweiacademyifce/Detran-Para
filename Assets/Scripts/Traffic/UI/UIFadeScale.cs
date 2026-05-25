// UIFadeScale.cs
// Helper de animacao fade-in/out + scale. Usado por todos os paineis VR do projeto
// que entram com "fade + scale" e saem com "fade + scale" (spec UI/UX v1.0).
//
// Uso:
//   var anim = gameObject.AddComponent<UIFadeScale>();
//   anim.PlayIn();   // ou anim.PlayOut(onDone);
//
// Aceita parametros por chamada (overrides) OU usa os defaults configurados.

using System;
using System.Collections;
using UnityEngine;

namespace Detran.Traffic.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public class UIFadeScale : MonoBehaviour
    {
        [Header("Entrada (default)")]
        public float inDurationMs = 180f;
        public float inFromScale = 0.90f;
        public float inToScale = 1.0f;
        public Easing inEasing = Easing.EaseOut;

        [Header("Saida (default)")]
        public float outDurationMs = 150f;
        public float outFromScale = 1.0f;
        public float outToScale = 0.88f;
        public Easing outEasing = Easing.EaseIn;

        [Header("Comportamento")]
        [Tooltip("Toca PlayIn() automaticamente no OnEnable.")]
        public bool playInOnEnable = true;

        public enum Easing { Linear, EaseIn, EaseOut, EaseInOut, EaseOutBack }

        private CanvasGroup _cg;
        private Coroutine _routine;

        private void Awake()
        {
            _cg = GetComponent<CanvasGroup>();
        }

        private void OnEnable()
        {
            if (playInOnEnable) PlayIn();
        }

        public void PlayIn(Action onDone = null)
        {
            StartRoutine(Animate(inFromScale, inToScale, 0f, 1f, inDurationMs, inEasing, onDone));
        }

        public void PlayOut(Action onDone = null)
        {
            StartRoutine(Animate(outFromScale, outToScale, 1f, 0f, outDurationMs, outEasing, onDone));
        }

        /// <summary>Aparece com delay (ms). Espera, depois roda PlayIn.</summary>
        public void PlayInDelayed(float delayMs, Action onDone = null)
        {
            StartRoutine(DelayThenIn(delayMs, onDone));
        }

        private IEnumerator DelayThenIn(float delayMs, Action onDone)
        {
            // Mantem invisivel ate disparar
            if (_cg != null) { _cg.alpha = 0f; }
            transform.localScale = Vector3.one * inFromScale;
            yield return new WaitForSeconds(delayMs / 1000f);
            PlayIn(onDone);
        }

        private void StartRoutine(IEnumerator co)
        {
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(co);
        }

        private IEnumerator Animate(float fromScale, float toScale, float fromAlpha, float toAlpha,
                                    float durationMs, Easing easing, Action onDone)
        {
            float duration = Mathf.Max(0.001f, durationMs / 1000f);
            float t = 0f;

            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                float e = Ease(k, easing);

                float s = Mathf.LerpUnclamped(fromScale, toScale, e);
                transform.localScale = new Vector3(s, s, s);
                if (_cg != null) _cg.alpha = Mathf.LerpUnclamped(fromAlpha, toAlpha, e);
                yield return null;
            }

            transform.localScale = new Vector3(toScale, toScale, toScale);
            if (_cg != null) _cg.alpha = toAlpha;
            _routine = null;
            onDone?.Invoke();
        }

        public static float Ease(float x, Easing mode)
        {
            switch (mode)
            {
                case Easing.Linear:     return x;
                case Easing.EaseIn:     return x * x;
                case Easing.EaseOut:    return 1f - (1f - x) * (1f - x);
                case Easing.EaseInOut:  return x < 0.5f ? 2f * x * x : 1f - Mathf.Pow(-2f * x + 2f, 2f) * 0.5f;
                case Easing.EaseOutBack:
                    const float c1 = 1.70158f;
                    const float c3 = c1 + 1f;
                    return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
                default: return x;
            }
        }
    }
}
