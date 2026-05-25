// RunOverDetector.cs
// Detecta quando um veiculo encosta no player (checagem por distancia no plano,
// sem depender de colliders no rig). Ao ser atropelado: mostra "Voce foi
// atropelado", escurece a tela e, apos o delay, teleporta o player ao inicio.

using UnityEngine;

namespace Detran.Traffic
{
    public class RunOverDetector : MonoBehaviour
    {
        [Header("Referencias")]
        [Tooltip("Cabeca do player (CenterEyeAnchor). Se vazio, usa Camera.main.")]
        public Transform playerHead;

        [Tooltip("Responsavel por teleportar o player de volta ao inicio.")]
        public PlayerRespawner respawner;

        [Header("Atropelamento")]
        [Tooltip("Raio (m) no plano XZ para considerar que um veiculo encostou no player.")]
        public float hitRadius = 1.2f;

        [Tooltip("Mensagem exibida ao ser atropelado.")]
        public string message = "Você foi atropelado";

        [Tooltip("Tempo total (s) entre o atropelamento e voltar ao inicio.")]
        public float respawnDelay = 2f;

        private Transform _head;

        private void Awake() => _head = playerHead;

        private void Update()
        {
            if (respawner == null) return;
            if (respawner.IsBusy) return; // ja em sequencia de atropelamento

            if (_head == null)
            {
                if (playerHead != null) _head = playerHead;
                else if (Camera.main != null) _head = Camera.main.transform;
                if (_head == null) return;
            }

            Vector3 p = _head.position;
            float sqrHit = hitRadius * hitRadius;

            var all = TrafficVehicle.AllVehicles;
            for (int i = 0; i < all.Count; i++)
            {
                var v = all[i];
                if (v == null) continue;
                Vector3 d = v.transform.position - p;
                d.y = 0f;
                if (d.sqrMagnitude <= sqrHit)
                {
                    Debug.Log($"[RunOverDetector] Player atropelado por '{v.name}'.");
                    respawner.RunOverSequence(message, respawnDelay);
                    return;
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            var t = playerHead != null ? playerHead : transform;
            Gizmos.color = new Color(1f, 0.2f, 0.1f, 0.6f);
            Gizmos.DrawWireSphere(t.position, hitRadius);
        }
    }
}
