// CrossingWarningUI.cs
// Mostra/esconde um canvas de aviso (world-space, para VR) com a frase de derrota.
// Em VR um canvas Screen-Space nao aparece — por isso usamos world-space e o
// posicionamos a frente da camera quando exibido.

using System.Collections;
using UnityEngine;
using TMPro;

namespace Detran.Traffic
{
    public class CrossingWarningUI : MonoBehaviour
    {
        [Header("Conteudo")]
        [Tooltip("Raiz do canvas de aviso (sera ativada/desativada).")]
        public GameObject panel;

        [Tooltip("Texto TMP da mensagem.")]
        public TMP_Text messageText;

        [TextArea]
        public string message = "Você perdeu: Espere o sinal ficar verde antes de atravessar a rua";

        [Header("Posicionamento em VR")]
        [Tooltip("Camera/cabeca do jogador. Se vazio, usa Camera.main.")]
        public Transform viewer;

        [Tooltip("Distancia a frente da camera onde o aviso aparece.")]
        public float distance = 2f;

        [Tooltip("Deslocamento vertical em relacao a linha de visao.")]
        public float verticalOffset = -0.15f;

        private Coroutine _hideRoutine;

        private void Awake()
        {
            if (messageText != null && !string.IsNullOrEmpty(message))
                messageText.text = message;
            if (panel != null)
                panel.SetActive(false);
        }

        /// <summary>Exibe o aviso padrao e o esconde apos 'duration' s (0 = nao some sozinho).</summary>
        public void Show(float duration)
        {
            ShowMessage(message, duration);
        }

        /// <summary>
        /// Exibe uma mensagem arbitraria. duration > 0 esconde automaticamente;
        /// duration &lt;= 0 deixa visivel ate alguem chamar Hide().
        /// </summary>
        public void ShowMessage(string msg, float duration)
        {
            if (panel == null) return;

            if (messageText != null)
                messageText.text = msg;

            PositionInFrontOfViewer();
            panel.SetActive(true);

            if (_hideRoutine != null) { StopCoroutine(_hideRoutine); _hideRoutine = null; }
            if (duration > 0f) _hideRoutine = StartCoroutine(HideAfter(duration));
        }

        public void Hide()
        {
            if (_hideRoutine != null) { StopCoroutine(_hideRoutine); _hideRoutine = null; }
            if (panel != null) panel.SetActive(false);
        }

        private IEnumerator HideAfter(float duration)
        {
            yield return new WaitForSeconds(duration);
            Hide();
        }

        private void PositionInFrontOfViewer()
        {
            var v = viewer;
            if (v == null && Camera.main != null) v = Camera.main.transform;
            if (v == null) return;

            Vector3 fwd = v.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;
            fwd.Normalize();

            transform.position = v.position + fwd * distance + Vector3.up * verticalOffset;
            transform.rotation = Quaternion.LookRotation(transform.position - v.position, Vector3.up);
        }
    }
}
