using UnityEngine;
using UnityEngine.Events;

namespace MotoChecklist
{
    // Componente "marca" colocado em todo objeto clicável.
    // O PointerRaycaster encontra esse componente via raycast e dispara seus eventos.
    // A ligação entre o clique e a ação (ChecklistItem.Trigger, HighlightOnHover.OnHoverEnter etc.)
    // é feita pelo Inspector via UnityEvent, ou via UnityEventTools no SceneBuilder.
    [RequireComponent(typeof(Collider))]
    public class DesktopInteractableObject : MonoBehaviour
    {
        [Header("Eventos")]
        [SerializeField] private UnityEvent onClicked;
        [SerializeField] private UnityEvent onHoverEnter;
        [SerializeField] private UnityEvent onHoverExit;

        [Header("Estado")]
        [SerializeField] private bool interactable = true;
        [SerializeField] private string tooltip = "";

        // Getters públicos: úteis para wiring programático (UnityEventTools) sem expor o campo.
        public UnityEvent OnClickedEvent => onClicked;
        public UnityEvent OnHoverEnterEvent => onHoverEnter;
        public UnityEvent OnHoverExitEvent => onHoverExit;

        public string Tooltip => tooltip;

        public bool Interactable
        {
            get => interactable;
            set
            {
                if (interactable == value) return;
                interactable = value;
                // Se ficar não-interagível enquanto o cursor está sobre o objeto,
                // dispara hover-exit para limpar destaque.
                if (!interactable) onHoverExit?.Invoke();
            }
        }

        // Chamados pelo PointerRaycaster.
        public void NotifyClick()
        {
            if (!interactable) return;
            onClicked?.Invoke();
        }

        public void NotifyHoverEnter()
        {
            if (!interactable) return;
            onHoverEnter?.Invoke();
        }

        public void NotifyHoverExit()
        {
            onHoverExit?.Invoke();
        }
    }
}
