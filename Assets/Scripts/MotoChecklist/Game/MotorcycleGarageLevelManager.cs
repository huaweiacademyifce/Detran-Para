using System.Collections.Generic;
using UnityEngine;

namespace MotoChecklist
{
    // Orquestra a fase: bloqueia interações ao terminar e libera ao resetar.
    // Pensado para ser uma "base" que outros levels (Checklist do Carro, da Caminhonete...)
    // possam herdar ou substituir mantendo a mesma estrutura.
    public class MotorcycleGarageLevelManager : MonoBehaviour
    {
        [SerializeField] private ChecklistManager checklistManager;

        [Tooltip("Todos os objetos clicáveis da fase. Travados ao concluir o checklist.")]
        [SerializeField] private List<DesktopInteractableObject> interactables = new List<DesktopInteractableObject>();

        [Tooltip("Os 8 itens do checklist na cena. Têm o visual resetado quando o usuário refaz a checklist.")]
        [SerializeField] private List<ChecklistItem> items = new List<ChecklistItem>();

        void OnEnable()
        {
            if (checklistManager != null)
            {
                checklistManager.OnFinished += HandleFinished;
                checklistManager.OnReset += HandleReset;
            }
        }

        void OnDisable()
        {
            if (checklistManager != null)
            {
                checklistManager.OnFinished -= HandleFinished;
                checklistManager.OnReset -= HandleReset;
            }
        }

        private void HandleFinished(ChecklistResult _)
        {
            SetInteractablesEnabled(false);
        }

        private void HandleReset()
        {
            SetInteractablesEnabled(true);
        }

        private void SetInteractablesEnabled(bool enabled)
        {
            foreach (var i in interactables)
                if (i != null) i.Interactable = enabled;
        }

        // Atalho público para usar em outros lugares (debug, próximos níveis...).
        public void ResetLevel()
        {
            if (checklistManager != null) checklistManager.ResetChecklist();
        }
    }
}
