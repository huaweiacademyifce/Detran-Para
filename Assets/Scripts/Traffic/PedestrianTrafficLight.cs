// PedestrianTrafficLight.cs
// Semaforo de pedestre simples: duas luzes (vermelha e verde).
//   - VERMELHO: pedestre PARA, carros ANDAM (estado inicial).
//   - VERDE:    pedestre ANDA, carros PARAM (na linha de retencao).
//
// Fluxo: RequestGreen() -> aguarda 'switchDelay' segundos -> fica VERDE.
// ResetToRed() volta imediatamente ao vermelho (usado pelo fail/reset da fase).

using System;
using System.Collections;
using UnityEngine;

namespace Detran.Traffic
{
    public class PedestrianTrafficLight : MonoBehaviour
    {
        public enum LightState { Red, Green }

        [Header("Renderers das luzes")]
        [Tooltip("Renderer da esfera vermelha.")]
        public Renderer redLight;
        [Tooltip("Renderer da esfera verde.")]
        public Renderer greenLight;

        [Header("Aparencia")]
        [Tooltip("Cor/intensidade de emissao quando a luz esta ACESA.")]
        public Color onEmission = new Color(1f, 1f, 1f, 1f);
        [Tooltip("Multiplicador de emissao da luz acesa.")]
        public float onIntensity = 3f;
        [Tooltip("Cor base quando a luz esta APAGADA (escura).")]
        public Color offColor = new Color(0.06f, 0.06f, 0.06f, 1f);

        [Header("Tempo")]
        [Tooltip("Atraso (s) entre apertar o botao e o sinal ficar verde.")]
        public float switchDelay = 3f;

        [Header("Linha de retencao dos carros")]
        [Tooltip("Transform que marca onde os carros devem parar quando o sinal estiver verde. " +
                 "Se vazio, usa a posicao deste GameObject.")]
        public Transform stopLine;

        public LightState State { get; private set; } = LightState.Red;

        /// <summary>Verdadeiro quando os carros precisam parar na linha (sinal verde p/ pedestre).</summary>
        public bool CarsMustStop => State == LightState.Green;

        /// <summary>Verdadeiro enquanto o pedestre pode atravessar.</summary>
        public bool PedestrianCanCross => State == LightState.Green;

        /// <summary>Centro da linha de retencao em coordenadas de mundo.</summary>
        public Vector3 StopLineCenter => stopLine != null ? stopLine.position : transform.position;

        /// <summary>Disparado sempre que o estado muda (passa o novo estado).</summary>
        public event Action<LightState> OnStateChanged;

        private static readonly int EmissionColorID = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorID     = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorID         = Shader.PropertyToID("_Color");

        private Coroutine _pending;
        private MaterialPropertyBlock _mpb;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            ApplyVisual();
        }

        // ----------------------------------------------------------------

        // TESTE: clique-direito no componente PedestrianTrafficLight (em Play)
        // -> "TEST: Request Green" para isolar a logica da luz do poke.
        [ContextMenu("TEST: Request Green")]
        private void TestRequestGreen()
        {
            bool ok = RequestGreen();
            Debug.Log($"[PedestrianTrafficLight] TEST RequestGreen -> {(ok ? "aceito (verde em " + switchDelay + "s)" : "ignorado")}");
        }

        [ContextMenu("TEST: Reset To Red")]
        private void TestResetToRed()
        {
            ResetToRed();
            Debug.Log("[PedestrianTrafficLight] TEST ResetToRed -> vermelho");
        }

        /// <summary>Pedido para virar verde. Ignora se ja esta verde ou se ja ha um pedido em curso.</summary>
        public bool RequestGreen()
        {
            if (State == LightState.Green || _pending != null) return false;
            _pending = StartCoroutine(SwitchToGreenAfterDelay());
            return true;
        }

        /// <summary>Volta imediatamente ao vermelho e cancela qualquer transicao pendente.</summary>
        public void ResetToRed()
        {
            if (_pending != null)
            {
                StopCoroutine(_pending);
                _pending = null;
            }
            SetState(LightState.Red);
        }

        private IEnumerator SwitchToGreenAfterDelay()
        {
            yield return new WaitForSeconds(switchDelay);
            _pending = null;
            SetState(LightState.Green);
        }

        private void SetState(LightState newState)
        {
            if (State == newState) { ApplyVisual(); return; }
            State = newState;
            ApplyVisual();
            OnStateChanged?.Invoke(State);
        }

        // ----------------------------------------------------------------

        private void ApplyVisual()
        {
            bool redOn   = State == LightState.Red;
            bool greenOn = State == LightState.Green;
            SetLamp(redLight,   redOn,   new Color(1f, 0.12f, 0.12f));
            SetLamp(greenLight, greenOn, new Color(0.12f, 1f, 0.25f));
        }

        private void SetLamp(Renderer r, bool on, Color hue)
        {
            if (r == null) return;
            r.GetPropertyBlock(_mpb);

            Color baseCol = on ? hue : offColor;
            Color emis    = on ? hue * onIntensity : Color.black;

            _mpb.SetColor(BaseColorID, baseCol);
            _mpb.SetColor(ColorID, baseCol);
            _mpb.SetColor(EmissionColorID, emis);
            r.SetPropertyBlock(_mpb);

            // Garante keyword de emissao ligada no material (URP/Lit).
            foreach (var m in r.sharedMaterials)
            {
                if (m == null) continue;
                if (on) m.EnableKeyword("_EMISSION");
            }
        }
    }
}
