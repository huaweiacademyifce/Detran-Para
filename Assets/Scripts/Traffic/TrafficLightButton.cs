// TrafficLightButton.cs
// Ponte entre o botao poke (Meta Interaction SDK) e o semaforo de pedestre.
//
// ROBUSTEZ:
//  - Assina DOIS caminhos em runtime: o IInteractableView.WhenStateChanged
//    (direto no PokeInteractable, caminho principal) e o
//    PointableUnityEventWrapper.WhenSelect (fallback). Assim o poke funciona
//    mesmo se o wrapper estiver com "Pointable Element" vazio.
//  - Trava a escala de mundo do botao em OnEnable: o poke da Meta NAO funciona
//    se o botao (ou um pai) estiver escalado != 1.

using System;
using System.Collections.Generic;
using Oculus.Interaction;
using UnityEngine;

namespace Detran.Traffic
{
    public class TrafficLightButton : MonoBehaviour
    {
        [Tooltip("Semaforo controlado por este botao.")]
        public PedestrianTrafficLight trafficLight;

        [Tooltip("Tempo minimo (s) entre dois acionamentos, evita poke duplo.")]
        public float debounce = 0.5f;

        [Tooltip("Se nao achar nos filhos, procura na cena inteira.")]
        public bool searchWholeSceneIfMissing = true;

        [Header("Escala (poke da Meta exige escala ~1)")]
        [Tooltip("Forca a escala de mundo do botao para este valor em OnEnable. " +
                 "0 = nao mexe. O poke quebra se o botao ficar escalado.")]
        public float lockWorldScale = 1f;

        private float _lastPress = -999f;
        private readonly List<IInteractableView>            _views      = new List<IInteractableView>();
        private readonly List<PointableUnityEventWrapper>   _pointables = new List<PointableUnityEventWrapper>();

        private void OnEnable()
        {
            NormalizeScale();

            int n = Hook(GetComponentsInChildren<IInteractableView>(true),
                         GetComponentsInChildren<PointableUnityEventWrapper>(true));

            if (n == 0 && searchWholeSceneIfMissing)
                n = Hook(
                    FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).OfType_IInteractableView(),
                    FindObjectsByType<PointableUnityEventWrapper>(FindObjectsInactive.Include, FindObjectsSortMode.None));

            if (n == 0)
                Debug.LogWarning("[TrafficLightButton] Nenhum PokeInteractable/Wrapper encontrado. " +
                                 "O poke nao vai disparar Press().");
            else
                Debug.Log($"[TrafficLightButton] {n} fonte(s) de poke assinada(s) em runtime.");
        }

        private void OnDisable()
        {
            foreach (var v in _views)      if (v != null) v.WhenStateChanged -= OnStateChanged;
            foreach (var w in _pointables) if (w != null) w.WhenSelect.RemoveListener(OnPointableSelect);
            _views.Clear();
            _pointables.Clear();
        }

        private int Hook(IEnumerable<IInteractableView> views, PointableUnityEventWrapper[] wrappers)
        {
            int c = 0;
            foreach (var v in views)
            {
                if (v == null || _views.Contains(v)) continue;
                v.WhenStateChanged += OnStateChanged;
                _views.Add(v);
                c++;
            }
            foreach (var w in wrappers)
            {
                if (w == null || _pointables.Contains(w)) continue;
                w.WhenSelect.RemoveListener(OnPointableSelect);
                w.WhenSelect.AddListener(OnPointableSelect);
                _pointables.Add(w);
                c++;
            }
            return c;
        }

        // PokeInteractable: dispara no momento que entra em Select (vindo de Hover).
        private void OnStateChanged(InteractableStateChangeArgs args)
        {
            if (args.NewState == InteractableState.Select &&
                args.PreviousState == InteractableState.Hover)
                Press();
        }

        private void OnPointableSelect(PointerEvent _) => Press();

        public void Press()
        {
            if (Time.time - _lastPress < debounce) return;
            _lastPress = Time.time;

            if (trafficLight == null)
            {
                Debug.LogWarning("[TrafficLightButton] Nenhum PedestrianTrafficLight atribuido.");
                return;
            }

            bool accepted = trafficLight.RequestGreen();
            Debug.Log(accepted
                ? "[TrafficLightButton] Pedido aceito — sinal ficara verde apos o atraso."
                : "[TrafficLightButton] Pedido ignorado (sinal ja verde ou transicao em curso).");
        }

        private void NormalizeScale()
        {
            if (lockWorldScale <= 0f) return;
            var p = transform.parent;
            Vector3 ls = p != null ? p.lossyScale : Vector3.one;
            transform.localScale = new Vector3(
                lockWorldScale / Mathf.Max(1e-5f, ls.x),
                lockWorldScale / Mathf.Max(1e-5f, ls.y),
                lockWorldScale / Mathf.Max(1e-5f, ls.z));
        }
    }

    internal static class TrafficButtonExtensions
    {
        // Filtra MonoBehaviours que implementam IInteractableView (busca de cena).
        public static IEnumerable<IInteractableView> OfType_IInteractableView(this MonoBehaviour[] mbs)
        {
            foreach (var mb in mbs)
                if (mb is IInteractableView v) yield return v;
        }
    }
}
