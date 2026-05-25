// ResetButton.cs
// Botao poke que reinicia o desafio: teleporta o player ao inicio, esconde o
// painel de sucesso e volta o semaforo ao vermelho.
//
// Mesma estrategia robusta do TrafficLightButton: assina o
// IInteractableView.WhenStateChanged (direto no PokeInteractable) + o
// PointableUnityEventWrapper.WhenSelect (fallback), e trava a escala de mundo.

using System.Collections.Generic;
using Oculus.Interaction;
using UnityEngine;

namespace Detran.Traffic
{
    public class ResetButton : MonoBehaviour
    {
        [Tooltip("Responsavel por teleportar o player ao inicio.")]
        public PlayerRespawner respawner;

        [Tooltip("Zona de chegada a rearmar (opcional).")]
        public CrossingGoalZone goalZone;

        [Tooltip("Semaforo a voltar para vermelho ao resetar (opcional).")]
        public PedestrianTrafficLight trafficLight;

        [Tooltip("Tempo minimo (s) entre acionamentos.")]
        public float debounce = 0.5f;

        public bool searchWholeSceneIfMissing = true;

        [Header("Escala (poke da Meta exige escala ~1)")]
        [Tooltip("Forca a escala de mundo do botao para este valor em OnEnable. 0 = nao mexe.")]
        public float lockWorldScale = 1f;

        private float _last = -999f;
        private readonly List<IInteractableView>          _views      = new List<IInteractableView>();
        private readonly List<PointableUnityEventWrapper> _pointables = new List<PointableUnityEventWrapper>();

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
                Debug.LogWarning("[ResetButton] Nenhum PokeInteractable/Wrapper encontrado.");
            else
                Debug.Log($"[ResetButton] {n} fonte(s) de poke assinada(s).");
        }

        private void OnDisable()
        {
            foreach (var v in _views)      if (v != null) v.WhenStateChanged -= OnStateChanged;
            foreach (var w in _pointables) if (w != null) w.WhenSelect.RemoveListener(OnPointableSelect);
            _views.Clear();
            _pointables.Clear();
        }

        private int Hook(System.Collections.Generic.IEnumerable<IInteractableView> views,
                         PointableUnityEventWrapper[] wrappers)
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

        private void OnStateChanged(InteractableStateChangeArgs args)
        {
            if (args.NewState == InteractableState.Select &&
                args.PreviousState == InteractableState.Hover)
                Press();
        }

        private void OnPointableSelect(PointerEvent _) => Press();

        public void Press()
        {
            if (Time.time - _last < debounce) return;
            _last = Time.time;

            if (respawner != null)   respawner.RespawnImmediate();
            if (goalZone != null)    goalZone.ResetGoal();
            if (trafficLight != null) trafficLight.ResetToRed();

            Debug.Log("[ResetButton] Desafio reiniciado — player de volta ao inicio.");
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
}
