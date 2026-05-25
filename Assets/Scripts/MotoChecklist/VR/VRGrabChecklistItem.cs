using UnityEngine;

namespace MotoChecklist
{
    /// <summary>
    /// Componente colocado em cada objeto do checklist que deve ser "pego" pelo controle VR.
    /// Quando o collider-trigger do controle entra no collider deste objeto,
    /// ele dispara o ChecklistItem.Trigger() e mostra o painel de checklist.
    ///
    /// Requisitos no objeto:
    ///   - Collider (já existe nos objetos da cena)
    ///   - ChecklistItem (já existe)
    ///
    /// Requisitos no controle VR:
    ///   - Um collider marcado como Trigger (ex.: SphereCollider isTrigger)
    ///   - Rigidbody (isKinematic = true) para que OnTriggerEnter funcione
    ///   - A tag configurada em controllerTag (padrão: "GameController")
    /// </summary>
    [RequireComponent(typeof(ChecklistItem))]
    public class VRGrabChecklistItem : MonoBehaviour
    {
        [Header("Configuracao VR")]
        [Tooltip("Tag do GameObject do controle VR. O controle precisa ter um collider trigger + Rigidbody kinematic.")]
        [SerializeField] private string controllerTag = "GameController";

        [Tooltip("Se verdadeiro, o objeto se prende temporariamente ao controle ao ser pego.")]
        [SerializeField] private bool attachToController = true;

        [Tooltip("Tempo (segundos) que o objeto fica preso ao controle antes de voltar.")]
        [SerializeField] private float attachDuration = 1.5f;

        [Header("Feedback visual")]
        [Tooltip("Escala aplicada ao objeto quando o controle se aproxima (hover).")]
        [SerializeField] private float hoverScaleMultiplier = 1.15f;

        [Tooltip("Cor de emissao ao fazer hover com o controle.")]
        [SerializeField] private Color hoverEmissionColor = new Color(0.3f, 0.6f, 1f, 1f);

        [SerializeField] private float hoverEmissionIntensity = 1.2f;

        private ChecklistItem checklistItem;
        private VRChecklistWorldPanel worldPanel;

        // Estado de hover
        private Vector3 originalScale;
        private bool isHovering;

        // Estado de attach
        private bool isAttached;
        private Transform originalParent;
        private Vector3 originalLocalPos;
        private Quaternion originalLocalRot;
        private float attachTimer;

        // Feedback visual
        private Renderer targetRenderer;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock propBlock;

        void Awake()
        {
            checklistItem = GetComponent<ChecklistItem>();
            targetRenderer = GetComponentInChildren<Renderer>();
            originalScale = transform.localScale;
            propBlock = new MaterialPropertyBlock();

            // Busca o painel de checklist na cena
            worldPanel = FindFirstObjectByType<VRChecklistWorldPanel>();
        }

        void Update()
        {
            if (!isAttached) return;

            attachTimer -= Time.deltaTime;
            if (attachTimer <= 0f)
            {
                DetachFromController();
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag(controllerTag)) return;
            if (checklistItem == null || checklistItem.AlreadyChecked) return;

            // Hover visual
            if (!isHovering)
            {
                isHovering = true;
                transform.localScale = originalScale * hoverScaleMultiplier;
                ApplyHoverEmission(true);
            }
        }

        void OnTriggerStay(Collider other)
        {
            // Se o jogador mantém o controle dentro do collider e aperta o grip/trigger,
            // o grab eh detectado via Input do Meta XR.
            // Para simplificar e funcionar sem dependencia direta do OVR Input,
            // o grab acontece automaticamente ao entrar no trigger (OnTriggerEnter ja fez o check).
            // Se quiser exigir botao, descomente o bloco abaixo e use OVRInput.
        }

        void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag(controllerTag)) return;

            if (isHovering && !isAttached)
            {
                isHovering = false;
                transform.localScale = originalScale;
                ApplyHoverEmission(false);
            }
        }

        /// <summary>
        /// Chamado externamente (ou pelo OnTriggerEnter) para confirmar o grab.
        /// Pode ser invocado pelo sistema de grab do Meta XR via UnityEvent tambem.
        /// </summary>
        public void OnGrabbed(Transform controllerTransform = null)
        {
            if (checklistItem == null || checklistItem.AlreadyChecked) return;

            // Dispara o item do checklist
            checklistItem.Trigger();

            // Attach visual ao controle
            if (attachToController && controllerTransform != null)
            {
                AttachToController(controllerTransform);
            }

            // Mostra/atualiza o painel
            if (worldPanel != null)
            {
                worldPanel.ShowPanel();
            }

            // Limpa hover
            isHovering = false;
            ApplyHoverEmission(false);
        }

        /// <summary>
        /// Versao simplificada: grab automatico ao tocar com o controle.
        /// Para usar com botao, chame OnGrabbed() de um script externo.
        /// </summary>
        public void AutoGrabOnTouch(Collider controllerCollider)
        {
            OnGrabbed(controllerCollider.transform);
        }

        private void AttachToController(Transform controller)
        {
            if (isAttached) return;

            isAttached = true;
            originalParent = transform.parent;
            originalLocalPos = transform.localPosition;
            originalLocalRot = transform.localRotation;

            transform.SetParent(controller, true);
            transform.localScale = originalScale;
            attachTimer = attachDuration;
        }

        private void DetachFromController()
        {
            if (!isAttached) return;

            isAttached = false;
            transform.SetParent(originalParent, true);
            transform.localPosition = originalLocalPos;
            transform.localRotation = originalLocalRot;
            transform.localScale = originalScale;
        }

        private void ApplyHoverEmission(bool enable)
        {
            if (targetRenderer == null) return;
            targetRenderer.GetPropertyBlock(propBlock);

            if (enable)
            {
                propBlock.SetColor(EmissionColorId, hoverEmissionColor * hoverEmissionIntensity);
            }
            else
            {
                propBlock.SetColor(EmissionColorId, Color.black);
            }

            targetRenderer.SetPropertyBlock(propBlock);
        }

        // Reset quando o checklist eh reiniciado
        void OnEnable()
        {
            var manager = checklistItem != null
                ? checklistItem.GetType().GetField("manager",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    ?.GetValue(checklistItem) as ChecklistManager
                : null;

            if (manager != null)
                manager.OnReset += HandleReset;
        }

        void OnDisable()
        {
            // Cleanup - busca o manager via reflection para desinscrever
            if (checklistItem == null) return;
            var manager = checklistItem.GetType().GetField("manager",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    ?.GetValue(checklistItem) as ChecklistManager;

            if (manager != null)
                manager.OnReset -= HandleReset;
        }

        private void HandleReset()
        {
            if (isAttached) DetachFromController();
            transform.localScale = originalScale;
            isHovering = false;
            ApplyHoverEmission(false);
        }
    }
}
