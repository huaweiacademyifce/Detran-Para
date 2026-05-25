using UnityEngine;

namespace PedestreSeguro
{
    // Coloque este componente em um GameObject com BoxCollider (IsTrigger = true).
    // Ele identifica o tipo de zona (Road/Crosswalk/Destination) e avisa o MissionManager
    // quando o jogador entra ou sai.
    [RequireComponent(typeof(Collider))]
    public class TriggerZone : MonoBehaviour
    {
        [SerializeField] private ZoneType zoneType;
        [SerializeField] private string playerTag = "Player";

        public ZoneType ZoneType => zoneType;

        // Garante que o collider já nasça como trigger ao adicionar o componente.
        void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag(playerTag)) return;
            if (MissionManager.Instance != null)
                MissionManager.Instance.OnZoneEntered(zoneType);
        }

        void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag(playerTag)) return;
            if (MissionManager.Instance != null)
                MissionManager.Instance.OnZoneExited(zoneType);
        }
    }
}
