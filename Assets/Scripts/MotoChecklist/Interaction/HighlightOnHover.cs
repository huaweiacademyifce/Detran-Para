using UnityEngine;

namespace MotoChecklist
{
    // Aplica um brilho de emissão quando o objeto está com hover.
    // Chamado via UnityEvent do DesktopInteractableObject:
    //   onHoverEnter -> HoverEnter()
    //   onHoverExit  -> HoverExit()
    public class HighlightOnHover : MonoBehaviour
    {
        [Header("Configuração")]
        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private Color highlightColor = new Color(0.4f, 0.7f, 1f);
        [SerializeField] private float emissionIntensity = 1.6f;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock block;
        private bool isHovering;

        void Awake()
        {
            if (targetRenderer == null) targetRenderer = GetComponentInChildren<Renderer>();
            block = new MaterialPropertyBlock();
        }

        public void HoverEnter()
        {
            if (targetRenderer == null) return;
            isHovering = true;
            targetRenderer.GetPropertyBlock(block);
            block.SetColor(EmissionColorId, highlightColor * emissionIntensity);
            targetRenderer.SetPropertyBlock(block);
        }

        public void HoverExit()
        {
            if (targetRenderer == null) return;
            isHovering = false;
            targetRenderer.GetPropertyBlock(block);
            block.SetColor(EmissionColorId, Color.black);
            targetRenderer.SetPropertyBlock(block);
        }

        void OnDisable()
        {
            if (isHovering) HoverExit();
        }
    }
}
