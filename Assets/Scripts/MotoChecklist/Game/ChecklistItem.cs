using UnityEngine;

namespace MotoChecklist
{
    // Componente que vive em cada um dos 8 objetos clicáveis da moto/capacete.
    // O DesktopInteractableObject chama Trigger() (via UnityEvent) quando o objeto é clicado.
    public class ChecklistItem : MonoBehaviour
    {
        [Header("Configuração")]
        [SerializeField] private ChecklistItemType itemType;
        [SerializeField] private ChecklistManager manager;

        [Header("Visual ao verificar")]
        [SerializeField] private Renderer targetRenderer;
        [Tooltip("Cor aplicada via MaterialPropertyBlock quando o item é verificado.")]
        [SerializeField] private Color checkedColor = new Color(0.3f, 0.85f, 0.3f);

        [Header("Áudio (opcional)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip checkSound;

        private bool alreadyChecked;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public ChecklistItemType ItemType => itemType;
        public bool AlreadyChecked => alreadyChecked;

        void Awake()
        {
            if (targetRenderer == null) targetRenderer = GetComponentInChildren<Renderer>();
        }

        void OnEnable()
        {
            if (manager != null) manager.OnReset += HandleManagerReset;
        }

        void OnDisable()
        {
            if (manager != null) manager.OnReset -= HandleManagerReset;
        }

        // Método público chamado pelo UnityEvent do DesktopInteractableObject.onClicked.
        public void Trigger()
        {
            if (alreadyChecked) return;
            if (manager != null && manager.Finished) return;

            alreadyChecked = true;
            ApplyCheckedVisual();
            PlayCheckSound();

            if (manager != null) manager.CheckItem(itemType);
        }

        // Restaura visual e marca como disponível novamente.
        public void ResetItem()
        {
            alreadyChecked = false;
            RestoreVisual();
        }

        private void HandleManagerReset()
        {
            ResetItem();
        }

        private void ApplyCheckedVisual()
        {
            if (targetRenderer == null) return;
            var block = new MaterialPropertyBlock();
            targetRenderer.GetPropertyBlock(block);
            block.SetColor(BaseColorId, checkedColor);
            block.SetColor(ColorId, checkedColor);
            targetRenderer.SetPropertyBlock(block);
        }

        private void RestoreVisual()
        {
            if (targetRenderer == null) return;
            // Limpa o property block → volta às cores originais do material.
            targetRenderer.SetPropertyBlock(null);
        }

        private void PlayCheckSound()
        {
            if (audioSource != null && checkSound != null)
                audioSource.PlayOneShot(checkSound);
        }
    }
}
