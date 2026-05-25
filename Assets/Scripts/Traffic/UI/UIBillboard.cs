// UIBillboard.cs
// Faz o transform encarar a camera com lerp suave. Usado em paineis World-Space
// que precisam acompanhar o olhar do jogador sem tremor (lerp speed 4-5).

using UnityEngine;

namespace Detran.Traffic.UI
{
    [DisallowMultipleComponent]
    public class UIBillboard : MonoBehaviour
    {
        [Tooltip("Camera/cabeca alvo. Se vazio, usa Camera.main em runtime.")]
        public Transform target;

        [Tooltip("Velocidade do lerp da rotacao. Spec: 4-5 (sem tremor).")]
        public float lerpSpeed = 5f;

        [Tooltip("Trava o eixo vertical para o painel nunca inclinar pra cima/baixo.")]
        public bool lockYAxis = true;

        [Tooltip("Se true, captura a rotacao do primeiro frame e congela (snapshot billboard).")]
        public bool snapshotOnSpawn = false;

        private Transform _resolved;
        private bool _snapshotTaken;

        private void OnEnable()
        {
            _resolved = target;
            _snapshotTaken = false;
        }

        private void LateUpdate()
        {
            if (_resolved == null)
            {
                if (target != null) _resolved = target;
                else if (Camera.main != null) _resolved = Camera.main.transform;
                if (_resolved == null) return;
            }

            if (snapshotOnSpawn && _snapshotTaken) return;

            Vector3 dir = transform.position - _resolved.position;
            if (lockYAxis) dir.y = 0f;
            if (dir.sqrMagnitude < 1e-6f) return;

            Quaternion lookRot = Quaternion.LookRotation(dir.normalized, Vector3.up);

            if (snapshotOnSpawn)
            {
                transform.rotation = lookRot;
                _snapshotTaken = true;
            }
            else
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, lookRot,
                    1f - Mathf.Exp(-lerpSpeed * Time.deltaTime));
            }

        }
    }
}
