using System;
using System.Collections;
using UnityEngine;

namespace PedestreSeguro
{
    // Alterna o semáforo de pedestres entre vermelho e verde em intervalos configuráveis.
    // Expõe CanCross para que outros sistemas (MissionManager, CarMover) saibam o estado atual.
    public class TrafficLightManager : MonoBehaviour
    {
        [Header("Tempos (segundos)")]
        [SerializeField] private float redDuration = 6f;
        [SerializeField] private float greenDuration = 6f;

        [Header("Renderers das luzes")]
        [SerializeField] private Renderer redLightRenderer;
        [SerializeField] private Renderer greenLightRenderer;

        [Header("Cores")]
        [SerializeField] private Color redOn = new Color(1f, 0.1f, 0.1f);
        [SerializeField] private Color redOff = new Color(0.3f, 0.05f, 0.05f);
        [SerializeField] private Color greenOn = new Color(0.1f, 1f, 0.2f);
        [SerializeField] private Color greenOff = new Color(0.05f, 0.3f, 0.1f);

        [Header("Início")]
        [SerializeField] private bool startOnGreen = false;

        // True quando o pedestre PODE atravessar (verde de pedestre).
        public bool CanCross { get; private set; }

        // Disparado a cada troca de estado — útil para HUDs, sons ou IA dos carros.
        public event Action<bool> OnLightChanged;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        void Start()
        {
            StartCoroutine(LoopLight());
        }

        private IEnumerator LoopLight()
        {
            // Estado inicial conforme configurado no Inspector.
            SetState(startOnGreen);
            yield return new WaitForSeconds(startOnGreen ? greenDuration : redDuration);

            while (true)
            {
                SetState(!CanCross);
                yield return new WaitForSeconds(CanCross ? greenDuration : redDuration);
            }
        }

        private void SetState(bool canCross)
        {
            CanCross = canCross;
            ApplyColor(redLightRenderer, canCross ? redOff : redOn, emissive: !canCross);
            ApplyColor(greenLightRenderer, canCross ? greenOn : greenOff, emissive: canCross);
            OnLightChanged?.Invoke(canCross);
        }

        // Usa MaterialPropertyBlock para não criar instâncias de material por luz.
        private void ApplyColor(Renderer r, Color color, bool emissive)
        {
            if (r == null) return;
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, color);
            block.SetColor(EmissionColorId, emissive ? color * 2.5f : Color.black);
            r.SetPropertyBlock(block);
        }
    }
}
