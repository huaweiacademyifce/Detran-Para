using UnityEngine;
using UnityEngine.InputSystem;

namespace MotoChecklist
{
    // Câmera orbital simples para desktop:
    //   - Botão direito + arrastar → rotaciona ao redor do FocusPoint
    //   - Scroll do mouse           → zoom
    //   - WASD                       → desloca o ponto de foco
    //   - Q / E                      → zoom alternativo
    // Coloque o componente na Main Camera e arraste a moto (ou um GameObject vazio
    // posicionado no centro da garagem) no campo focusPoint.
    public class CameraController : MonoBehaviour
    {
        [Header("Alvo")]
        [SerializeField] private Transform focusPoint;
        [SerializeField] private Vector3 focusOffset = new Vector3(0f, 0.8f, 0f);

        [Header("Distância")]
        [SerializeField] private float distance = 5.5f;
        [SerializeField] private float minDistance = 2f;
        [SerializeField] private float maxDistance = 9f;

        [Header("Rotação")]
        [SerializeField] private float rotationSpeed = 0.25f;
        [SerializeField] private float minPitch = -5f;
        [SerializeField] private float maxPitch = 70f;
        [SerializeField] private float initialYaw = 200f;
        [SerializeField] private float initialPitch = 22f;

        [Header("Zoom")]
        [SerializeField] private float scrollZoomSpeed = 0.5f;
        [SerializeField] private float keyZoomSpeed = 4f;

        [Header("Deslocamento WASD")]
        [SerializeField] private float panSpeed = 3f;
        [SerializeField] private bool enableWasdPan = true;

        private float yaw;
        private float pitch;

        void Start()
        {
            yaw = initialYaw;
            pitch = initialPitch;
            UpdateTransform();
        }

        void Update()
        {
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            if (mouse == null) return;

            // Rotação com botão direito.
            if (mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * rotationSpeed;
                pitch -= delta.y * rotationSpeed;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }

            // Zoom com scroll (a magnitude do scroll varia, então normalizamos por 120).
            float scrollY = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.01f)
                distance -= (scrollY / 120f) * scrollZoomSpeed;

            // Zoom alternativo Q/E.
            if (kb != null)
            {
                float keyZoom = (kb.eKey.isPressed ? 1f : 0f) - (kb.qKey.isPressed ? 1f : 0f);
                if (Mathf.Abs(keyZoom) > 0.01f)
                    distance += keyZoom * keyZoomSpeed * Time.deltaTime;

                // Pan WASD no plano horizontal, relativo à direção da câmera.
                if (enableWasdPan && focusPoint != null)
                {
                    float h = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                    float v = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                    if (Mathf.Abs(h) > 0.001f || Mathf.Abs(v) > 0.001f)
                    {
                        Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
                        Vector3 right = transform.right; right.y = 0f; right.Normalize();
                        focusPoint.position += (fwd * v + right * h) * panSpeed * Time.deltaTime;
                    }
                }
            }

            distance = Mathf.Clamp(distance, minDistance, maxDistance);
            UpdateTransform();
        }

        private void UpdateTransform()
        {
            if (focusPoint == null) return;
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pos = focusPoint.position + focusOffset - rot * Vector3.forward * distance;
            transform.SetPositionAndRotation(pos, rot);
        }
    }
}
