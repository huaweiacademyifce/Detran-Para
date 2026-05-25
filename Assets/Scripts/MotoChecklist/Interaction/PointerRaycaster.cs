using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MotoChecklist
{
    // Lança um único raycast por frame para detectar o que está sob o "ponto de mira".
    //   modo ScreenCenter (padrão FPS): raycast pelo centro da tela, casa com o crosshair.
    //   modo MousePosition           : raycast pela posição do mouse (modo orbital/desktop).
    // Anexe este componente na Main Camera.
    public class PointerRaycaster : MonoBehaviour
    {
        public enum RaycastOrigin { ScreenCenter, MousePosition }

        [Header("Câmera")]
        [SerializeField] private Camera cam;

        [Header("Raycast")]
        [SerializeField] private RaycastOrigin origin = RaycastOrigin.ScreenCenter;
        [SerializeField] private float maxDistance = 50f;
        [SerializeField] private LayerMask interactableLayer = ~0;

        private DesktopInteractableObject currentHover;

        void Awake()
        {
            if (cam == null) cam = GetComponent<Camera>();
            if (cam == null) cam = Camera.main;
        }

        void Update()
        {
            if (cam == null) return;
            var mouse = Mouse.current;
            if (mouse == null) return;

            // No modo MousePosition (orbital), evita conflitar com cliques em botões da UI.
            // No modo ScreenCenter, o cursor pode estar travado — a checagem de UI não é confiável,
            // então pulamos o teste. UI de "Refazer Checklist" só aparece com cursor destravado.
            bool ignoreDueToUi = false;
            if (origin == RaycastOrigin.MousePosition)
                ignoreDueToUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            DesktopInteractableObject next = null;
            if (!ignoreDueToUi)
            {
                Ray ray = origin == RaycastOrigin.ScreenCenter
                    ? cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))
                    : cam.ScreenPointToRay(mouse.position.ReadValue());

                if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, interactableLayer, QueryTriggerInteraction.Collide))
                {
                    next = hit.collider.GetComponentInParent<DesktopInteractableObject>();
                    if (next != null && !next.Interactable) next = null;
                }
            }

            if (next != currentHover)
            {
                if (currentHover != null) currentHover.NotifyHoverExit();
                if (next != null) next.NotifyHoverEnter();
                currentHover = next;
            }

            if (currentHover != null && mouse.leftButton.wasPressedThisFrame)
                currentHover.NotifyClick();
        }

        void OnDisable()
        {
            if (currentHover != null)
            {
                currentHover.NotifyHoverExit();
                currentHover = null;
            }
        }
    }
}
