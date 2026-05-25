using UnityEngine;
using UnityEngine.InputSystem;

namespace PedestreSeguro
{
    // Controla o pedestre usando CharacterController.
    // Movimento WASD relativo à câmera, Shift para correr levemente, Esc trava/destrava o cursor.
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movimento")]
        [SerializeField] private float walkSpeed = 3f;
        [SerializeField] private float runSpeed = 5f;
        [SerializeField] private float rotationSpeed = 12f;
        [SerializeField] private float gravity = -9.81f;

        [Header("Câmera de referência")]
        [Tooltip("Transform da câmera usado para alinhar o movimento. Se vazio, usa Camera.main.")]
        [SerializeField] private Transform cameraTransform;

        private CharacterController controller;
        private Vector3 verticalVelocity;
        private bool cursorLocked = true;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;

            SetCursorLocked(true);
        }

        void Update()
        {
            HandleCursorToggle();
            HandleMovement();
        }

        private void HandleMovement()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            // Leitura WASD via novo Input System.
            float h = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
            float v = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
            bool running = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

            Vector3 input = new Vector3(h, 0f, v);
            if (input.sqrMagnitude > 1f) input.Normalize();

            // Direção relativa à câmera (ignora pitch para não andar inclinado).
            Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            Vector3 right = cameraTransform != null ? cameraTransform.right : Vector3.right;
            forward.y = 0f; right.y = 0f;
            forward.Normalize(); right.Normalize();

            Vector3 move = forward * input.z + right * input.x;
            float speed = running ? runSpeed : walkSpeed;

            // Rotaciona o personagem na direção do movimento.
            if (move.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(move, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }

            // Gravidade simples — mantém o personagem no chão.
            if (controller.isGrounded && verticalVelocity.y < 0f)
                verticalVelocity.y = -2f;
            verticalVelocity.y += gravity * Time.deltaTime;

            Vector3 finalMove = move * speed + new Vector3(0f, verticalVelocity.y, 0f);
            controller.Move(finalMove * Time.deltaTime);
        }

        private void HandleCursorToggle()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                cursorLocked = !cursorLocked;
                SetCursorLocked(cursorLocked);
            }
        }

        private void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
