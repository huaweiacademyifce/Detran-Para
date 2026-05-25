// VRPedestrianLocomotion.cs
// Locomocao continua para o pedestre em VR usando o Meta XR SDK (OVRInput) +
// um CharacterController na raiz do OVRCameraRig. Funciona com o rig padrao
// do Building Block "[BuildingBlock] Camera Rig".
//
// Como usar:
//   1) Anexe este componente NA RAIZ do OVRCameraRig (a mesma GameObject que
//      possui o componente OVRCameraRig).
//   2) Atribua "head" ao filho CenterEyeAnchor (auto-detectado se vazio).
//   3) O componente garante um CharacterController na raiz e cuida do
//      alinhamento (centro = posicao da cabeca; altura ~ altura do player).
//   4) Locomocao: stick esquerdo anda na direcao do olhar (yaw).
//      Stick direito: snap turn (padrao) ou rotacao suave.
//
// Observacoes:
//   - Movemos o RIG, nao a cabeca — assim o tracking continua intacto.
//   - Aplicamos gravidade pelo CharacterController para que paredes/calçadas
//     colidam (basta ter colliders no cenario).
//   - Snap turn evita enjoo. Rotacao suave eh opcional.

using UnityEngine;

namespace PedestreSeguro
{
    [DisallowMultipleComponent]
    public class VRPedestrianLocomotion : MonoBehaviour
    {
        [Header("Referencias")]
        [Tooltip("CenterEyeAnchor do OVRCameraRig. Se vazio, busca por nome.")]
        public Transform head;

        [Header("Movimento")]
        [Tooltip("Velocidade de caminhada em m/s.")]
        public float walkSpeed = 2.2f;

        [Tooltip("Multiplicador de velocidade ao apertar o gatilho dianteiro (correr levemente).")]
        public float runMultiplier = 1.6f;

        [Tooltip("Deadzone do thumbstick (0..1).")]
        [Range(0f, 0.5f)] public float stickDeadzone = 0.15f;

        [Tooltip("Gravidade aplicada ao rig (m/s^2).")]
        public float gravity = -9.81f;

        [Header("Rotacao")]
        [Tooltip("Usar snap turn (true) ou rotacao suave (false). Snap reduz enjoo.")]
        public bool useSnapTurn = true;

        [Tooltip("Angulo de cada snap em graus.")]
        public float snapAngle = 30f;

        [Tooltip("Velocidade da rotacao suave em graus/s (se snap desligado).")]
        public float smoothTurnSpeed = 90f;

        [Tooltip("Limite (0..1) para disparar/encerrar um snap no stick direito.")]
        [Range(0.2f, 0.95f)] public float snapThreshold = 0.7f;

        [Header("CharacterController")]
        [Tooltip("Altura do player em metros. Use a altura aproximada de quem joga.")]
        public float playerHeight = 1.7f;

        [Tooltip("Raio do collider do player em metros.")]
        public float playerRadius = 0.25f;

        // Internos
        private CharacterController _cc;
        private Vector3 _velocity;       // velocidade acumulada (y para gravidade)
        private bool   _snapArmed = true; // snap so dispara uma vez por flick

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (_cc == null) _cc = gameObject.AddComponent<CharacterController>();

            _cc.height = playerHeight;
            _cc.radius = playerRadius;
            _cc.center = new Vector3(0f, playerHeight * 0.5f, 0f);
            _cc.slopeLimit = 50f;
            _cc.stepOffset = 0.3f;
            _cc.skinWidth = 0.02f;
            _cc.minMoveDistance = 0f;

            if (head == null)
                head = FindHead(transform);
        }

        private static Transform FindHead(Transform root)
        {
            // Procura CenterEyeAnchor em qualquer profundidade.
            var stack = new System.Collections.Generic.Stack<Transform>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var t = stack.Pop();
                if (t.name == "CenterEyeAnchor") return t;
                for (int i = 0; i < t.childCount; i++) stack.Push(t.GetChild(i));
            }
            return Camera.main != null ? Camera.main.transform : null;
        }

        private void Update()
        {
            // Mantem o collider centrado na cabeca em XZ (para que room-scale
            // tambem colida com paredes).
            AlignColliderToHead();

            HandleTurn();
            HandleMove();
        }

        private void AlignColliderToHead()
        {
            if (head == null || _cc == null) return;

            // Offset da cabeca em relacao a raiz, em coords locais do rig.
            Vector3 headLocal = transform.InverseTransformPoint(head.position);
            // Mantem o centro do CC sob a cabeca, com base no chao (y partindo de 0).
            _cc.center = new Vector3(headLocal.x, playerHeight * 0.5f, headLocal.z);
        }

        private void HandleMove()
        {
            Vector2 stick = ReadStick(true);

            // Direcao no plano horizontal usando o yaw da cabeca.
            float yaw = head != null ? head.eulerAngles.y : transform.eulerAngles.y;
            Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 forward = yawRot * Vector3.forward;
            Vector3 right   = yawRot * Vector3.right;

            float speed = walkSpeed;
            try
            {
                // Apertar IndexTrigger direito acelera levemente (correr).
                float trig = SafeGetTrigger();
                if (trig > 0.6f) speed *= runMultiplier;
            }
            catch { /* SDK ausente — segue na velocidade base */ }

            Vector3 horizontal = (forward * stick.y + right * stick.x) * speed;

            // Gravidade
            if (_cc.isGrounded && _velocity.y < 0f) _velocity.y = -2f;
            _velocity.y += gravity * Time.deltaTime;

            Vector3 motion = horizontal + new Vector3(0f, _velocity.y, 0f);
            _cc.Move(motion * Time.deltaTime);
        }

        private void HandleTurn()
        {
            Vector2 stick = ReadStick(false);

            if (useSnapTurn)
            {
                if (Mathf.Abs(stick.x) >= snapThreshold)
                {
                    if (_snapArmed)
                    {
                        float dir = Mathf.Sign(stick.x);
                        RotateRigAroundHead(dir * snapAngle);
                        _snapArmed = false;
                    }
                }
                else if (Mathf.Abs(stick.x) < snapThreshold * 0.5f)
                {
                    _snapArmed = true;
                }
            }
            else
            {
                if (Mathf.Abs(stick.x) > stickDeadzone)
                {
                    float angle = stick.x * smoothTurnSpeed * Time.deltaTime;
                    RotateRigAroundHead(angle);
                }
            }
        }

        /// <summary>
        /// Gira o rig em torno do eixo vertical PASSANDO PELA CABECA — assim a
        /// cabeca nao "desliza" lateralmente quando o jogador vira.
        /// </summary>
        private void RotateRigAroundHead(float deltaYawDeg)
        {
            if (head == null)
            {
                transform.Rotate(0f, deltaYawDeg, 0f, Space.World);
                return;
            }
            transform.RotateAround(head.position, Vector3.up, deltaYawDeg);
        }

        // ─── OVRInput wrappers (com fallback) ─────────────────────────

        private Vector2 ReadStick(bool left)
        {
            Vector2 raw = Vector2.zero;
            try
            {
                raw = left
                    ? OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick)    // esquerdo
                    : OVRInput.Get(OVRInput.Axis2D.SecondaryThumbstick); // direito
            }
            catch { return Vector2.zero; }

            // Deadzone circular.
            float mag = raw.magnitude;
            if (mag < stickDeadzone) return Vector2.zero;
            float adj = (mag - stickDeadzone) / (1f - stickDeadzone);
            return raw.normalized * Mathf.Clamp01(adj);
        }

        private float SafeGetTrigger()
        {
            try
            {
                return OVRInput.Get(OVRInput.Axis1D.SecondaryIndexTrigger); // gatilho direito
            }
            catch { return 0f; }
        }
    }
}
