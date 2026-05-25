using UnityEngine;
using UnityEngine.InputSystem;

namespace PedestreSeguro
{
    // Câmera em terceira pessoa: segue o jogador, gira com o mouse e mantém distância fixa.
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Alvo")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.6f, 0f);

        [Header("Distância")]
        [SerializeField] private float distance = 4.5f;

        [Header("Sensibilidade do mouse")]
        [SerializeField] private float mouseSensitivity = 0.15f;
        [SerializeField] private float minPitch = -25f;
        [SerializeField] private float maxPitch = 60f;

        [Header("Suavização")]
        [Tooltip("Tempo aproximado para a câmera alcançar a posição alvo.")]
        [SerializeField] private float followSmoothing = 0.08f;

        private float yaw;
        private float pitch = 15f;
        private Vector3 followVelocity;

        void Start()
        {
            if (target != null)
                yaw = target.eulerAngles.y;
        }

        void LateUpdate()
        {
            if (target == null) return;

            // Só rotaciona quando o cursor está travado (em jogo) — evita giros indesejados em menus.
            var mouse = Mouse.current;
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
                yaw += delta.x;
                pitch -= delta.y;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desiredPos = target.position + targetOffset - rotation * Vector3.forward * distance;

            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref followVelocity, followSmoothing);
            transform.rotation = rotation;
        }
    }
}
