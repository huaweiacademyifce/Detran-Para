using UnityEngine;
using UnityEngine.InputSystem;

namespace MotoChecklist
{
    // Controle de primeira pessoa simples (WASD + mouse-look).
    // O componente vive no GameObject "Player" (que tem CharacterController).
    // A câmera DEVE ser filha do Player e ser passada em cameraPivot.
    // O yaw é aplicado no transform do Player; o pitch fica no pivot da câmera.
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Movimento")]
        [SerializeField] private float walkSpeed = 3.2f;
        [SerializeField] private float runSpeed = 5.2f;
        [SerializeField] private float gravity = -9.81f;

        [Header("Olhar")]
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private float mouseSensitivity = 0.13f;
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;
        [SerializeField] private bool invertY = false;

        [Header("Cursor")]
        [SerializeField] private bool lockCursorOnStart = true;
        [SerializeField] private bool toggleCursorWithEsc = true;

        private CharacterController controller;
        private float pitch;
        private Vector3 verticalVelocity;
        private bool cursorLocked;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraPivot == null)
            {
                // Tenta usar a câmera principal se for filha do Player.
                if (Camera.main != null && Camera.main.transform.IsChildOf(transform))
                    cameraPivot = Camera.main.transform;
            }
        }

        void Start()
        {
            if (lockCursorOnStart) SetCursorLocked(true);
        }

        void Update()
        {
            HandleCursor();
            HandleLook();
            HandleMovement();
        }

        private void HandleCursor()
        {
            if (!toggleCursorWithEsc) return;
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
                SetCursorLocked(!cursorLocked);
        }

        private void HandleLook()
        {
            if (Cursor.lockState != CursorLockMode.Locked) return;
            var mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;

            // Yaw → rotaciona o corpo do Player no eixo Y do mundo.
            transform.Rotate(0f, delta.x, 0f, Space.World);

            // Pitch → rotaciona apenas a câmera.
            pitch += (invertY ? delta.y : -delta.y);
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            if (cameraPivot != null)
                cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void HandleMovement()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            float h = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
            float v = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
            bool running = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

            Vector3 input = transform.right * h + transform.forward * v;
            if (input.sqrMagnitude > 1f) input.Normalize();
            float speed = running ? runSpeed : walkSpeed;

            if (controller.isGrounded && verticalVelocity.y < 0f)
                verticalVelocity.y = -2f;
            verticalVelocity.y += gravity * Time.deltaTime;

            controller.Move((input * speed + new Vector3(0f, verticalVelocity.y, 0f)) * Time.deltaTime);
        }

        public void SetCursorLocked(bool locked)
        {
            cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
