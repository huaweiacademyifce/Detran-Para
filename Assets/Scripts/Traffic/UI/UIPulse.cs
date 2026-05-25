// UIPulse.cs
// Anima escala + opacidade em loop infinito (pulse). Usado no ponto luminoso verde
// do canto superior direito do botao "Atravesse aqui": scale 1.0 -> 1.5 -> 1.0,
// opacity 1.0 -> 0.3 -> 1.0, 1200ms, ease-in-out.

using UnityEngine;
using UnityEngine.UI;

namespace Detran.Traffic.UI
{
    [DisallowMultipleComponent]
    public class UIPulse : MonoBehaviour
    {
        [Tooltip("Duracao do ciclo completo (ms). Spec: 1200.")]
        public float durationMs = 1200f;

        [Tooltip("Escala minima e maxima do pulse.")]
        public float scaleMin = 1.0f;
        public float scaleMax = 1.5f;

        [Tooltip("Opacidade minima e maxima do pulse.")]
        public float alphaMin = 0.3f;
        public float alphaMax = 1.0f;

        [Tooltip("Graphic (Image/Text) cujo alpha sera animado. Se vazio, busca no proprio GameObject.")]
        public Graphic targetGraphic;

        private RectTransform _rt;
        private float _time;
        private Color _baseColor;

        private void Awake()
        {
            _rt = transform as RectTransform;
            if (targetGraphic == null) targetGraphic = GetComponent<Graphic>();
            if (targetGraphic != null) _baseColor = targetGraphic.color;
        }

        private void OnEnable()
        {
            _time = 0f;
        }

        private void Update()
        {
            if (durationMs <= 0f) return;
            _time += Time.deltaTime * 1000f;
            float t = (_time % durationMs) / durationMs;       // 0..1
            float wave = EaseInOut(Mathf.Sin(t * Mathf.PI * 2f) * 0.5f + 0.5f);

            float s = Mathf.Lerp(scaleMin, scaleMax, wave);
            if (_rt != null) _rt.localScale = new Vector3(s, s, s);

            if (targetGraphic != null)
            {
                var c = _baseColor;
                c.a = Mathf.Lerp(alphaMin, alphaMax, wave);
                targetGraphic.color = c;
            }
        }

        // Ease-in-out cubico (suaviza extremos do seno).
        private static float EaseInOut(float x)
        {
            return x < 0.5f
                ? 4f * x * x * x
                : 1f - Mathf.Pow(-2f * x + 2f, 3f) * 0.5f;
        }
    }
}
