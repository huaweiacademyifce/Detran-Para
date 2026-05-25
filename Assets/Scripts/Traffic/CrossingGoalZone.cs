// CrossingGoalZone.cs
// Detecta quando o player chega ao outro lado da rua (calcada de destino).
// Exibe o painel de sucesso (parabens + botao de reset). O botao de reset
// (ResetButton) leva o player de volta ao inicio e esconde o painel.
//
// Quando 'autoAdvanceToNextScene' = true, alem de mostrar o painel, avanca
// pra proxima cena do fluxo (GameFlow.LoadNext) apos 'autoAdvanceSeconds'.

using System.Collections;
using UnityEngine;

namespace Detran.Traffic
{
    public class CrossingGoalZone : MonoBehaviour
    {
        [Header("Referencias")]
        [Tooltip("Cabeca do player (CenterEyeAnchor). Se vazio, usa Camera.main.")]
        public Transform player;

        [Tooltip("Painel de sucesso a ser ativado (canvas com parabens + botao reset).")]
        public GameObject successPanel;

        [Header("Zona de chegada (caixa em mundo, centrada neste GameObject)")]
        public Vector3 zoneSize = new Vector3(10f, 4f, 4f);
        public bool drawGizmo = true;

        [Header("Transicao automatica")]
        [Tooltip("Se true, ao chegar a chegada, avanca para a proxima cena do GameFlow apos o delay.")]
        public bool autoAdvanceToNextScene = true;

        [Tooltip("Tempo (s) para o jogador ler o painel de parabens antes de carregar a proxima cena.")]
        public float autoAdvanceSeconds = 4f;

        private bool _reached;
        private Transform _resolved;

        private void Awake()
        {
            _resolved = player;
            if (successPanel != null) successPanel.SetActive(false);
        }

        private void Update()
        {
            if (_reached) return;

            if (_resolved == null)
            {
                if (player != null) _resolved = player;
                else if (Camera.main != null) _resolved = Camera.main.transform;
                if (_resolved == null) return;
            }

            if (IsInside(_resolved.position))
            {
                _reached = true;
                Debug.Log("[CrossingGoalZone] Player chegou ao outro lado — sucesso!");
                if (successPanel != null) successPanel.SetActive(true);

                if (autoAdvanceToNextScene)
                    StartCoroutine(AdvanceAfterDelay());
            }
        }

        private IEnumerator AdvanceAfterDelay()
        {
            yield return new WaitForSeconds(autoAdvanceSeconds);
            Detran.GameFlow.LoadNext();
        }

        /// <summary>Chamado pelo ResetButton apos teleportar o player de volta.</summary>
        public void ResetGoal()
        {
            _reached = false;
            if (successPanel != null) successPanel.SetActive(false);
        }

        private bool IsInside(Vector3 worldPos)
        {
            Vector3 local = transform.InverseTransformPoint(worldPos);
            Vector3 half = zoneSize * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.z) <= half.z;
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawGizmo) return;
            Gizmos.color = new Color(0.1f, 0.9f, 0.3f, 0.25f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(Vector3.zero, zoneSize);
            Gizmos.color = new Color(0.1f, 0.9f, 0.3f, 0.9f);
            Gizmos.DrawWireCube(Vector3.zero, zoneSize);
        }
    }
}
