// PedestrianCrossingZone.cs
// Detecta se o pedestre (player VR) entra na rua ANTES do sinal ficar verde.
// Se isso acontecer: mostra o aviso "Voce perdeu..." e RESETA a fase
// (semaforo volta ao vermelho; pedestre precisa apertar o botao de novo).
//
// Em VR usamos a posicao da cabeca (camera) projetada no plano XZ — nao depende
// de colliders/rigidbody no rig.

using UnityEngine;

namespace Detran.Traffic
{
    public class PedestrianCrossingZone : MonoBehaviour
    {
        [Header("Referencias")]
        [Tooltip("Semaforo de pedestre que controla a travessia.")]
        public PedestrianTrafficLight trafficLight;

        [Tooltip("UI de aviso a ser exibida ao perder.")]
        public CrossingWarningUI warningUI;

        [Tooltip("Transform que representa o pedestre (cabeca/camera VR). " +
                 "Se vazio, usa Camera.main em runtime.")]
        public Transform player;

        [Header("Zona de perigo (caixa em mundo, centrada neste GameObject)")]
        [Tooltip("Tamanho XZ da zona da rua. Y eh ignorado (checagem so no plano).")]
        public Vector3 zoneSize = new Vector3(10f, 4f, 4f);

        [Tooltip("Desenha a zona no Scene View.")]
        public bool drawGizmo = true;

        [Header("Comportamento")]
        [Tooltip("Tempo (s) que o aviso fica visivel antes de sumir.")]
        public float warningDuration = 4f;

        private bool _failed;          // ja perdeu nessa tentativa?
        private Transform _resolvedPlayer;

        private void Awake()
        {
            _resolvedPlayer = player;
        }

        private void Update()
        {
            if (trafficLight == null) return;

            // Resolve a referencia do player (camera) em runtime, se necessario.
            if (_resolvedPlayer == null)
            {
                var cam = Camera.main;
                if (cam != null) _resolvedPlayer = cam.transform;
                if (_resolvedPlayer == null) return;
            }

            // Re-arma quando o sinal fica verde (pode atravessar) — ou quando o
            // pedestre sai da zona, permitindo nova tentativa apos o reset.
            bool inside = IsInsideZone(_resolvedPlayer.position);

            if (trafficLight.PedestrianCanCross)
            {
                _failed = false; // travessia legal, nada a punir
                return;
            }

            if (!inside)
            {
                _failed = false; // saiu da rua, re-arma
                return;
            }

            // Aqui: sinal NAO esta verde e o pedestre esta na rua -> perdeu.
            if (!_failed)
            {
                _failed = true;
                TriggerFail();
            }
        }

        private void TriggerFail()
        {
            Debug.Log("[PedestrianCrossingZone] Pedestre atravessou no vermelho — fase resetada.");

            if (warningUI != null)
                warningUI.Show(warningDuration);

            // Reseta a fase: sinal volta ao vermelho, carros voltam ao fluxo normal,
            // pedestre precisa apertar o botao de novo.
            trafficLight.ResetToRed();
        }

        private bool IsInsideZone(Vector3 worldPos)
        {
            Vector3 local = transform.InverseTransformPoint(worldPos);
            Vector3 half = zoneSize * 0.5f;
            // Ignora Y (altura) — so importa onde o pedestre esta no plano da rua.
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.z) <= half.z;
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawGizmo) return;
            Gizmos.color = new Color(1f, 0.3f, 0.1f, 0.25f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(Vector3.zero, zoneSize);
            Gizmos.color = new Color(1f, 0.3f, 0.1f, 0.9f);
            Gizmos.DrawWireCube(Vector3.zero, zoneSize);
        }
    }
}
