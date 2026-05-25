// PlayerRespawner.cs
// Teleporta o rig do player de volta ao ponto de partida, opcionalmente com
// uma mensagem + fade de tela (usado quando o player eh atropelado, ou pelo
// botao de reset apos vencer).

using System;
using System.Collections;
using UnityEngine;

namespace Detran.Traffic
{
    public class PlayerRespawner : MonoBehaviour
    {
        [Header("Referencias")]
        [Tooltip("Raiz do rig do player a ser teleportada (OVRCameraRig).")]
        public Transform playerRig;

        [Tooltip("Cabeca do player (CenterEyeAnchor). ESSENCIAL para o teleporte " +
                 "funcionar em VR — movemos o rig de modo que a CABECA volte ao inicio.")]
        public Transform playerHead;

        [Tooltip("Ponto de partida opcional. Se vazio, usa a pose da cabeca capturada " +
                 "no inicio da aplicacao (recomendado — volta exatamente para onde comecou).")]
        public Transform startPoint;

        [Tooltip("Fader de tela para escurecer antes do teleporte (opcional).")]
        public ScreenFader screenFader;

        [Tooltip("Painel de mensagem reaproveitado (CrossingWarningUI).")]
        public CrossingWarningUI messageUI;

        [Header("Tempos")]
        [Tooltip("Duracao do fade para preto antes do teleporte.")]
        public float fadeOutTime = 1f;

        [Tooltip("Duracao do fade de volta (clarear) apos o teleporte.")]
        public float fadeInTime = 1f;

        public bool IsBusy { get; private set; }

        // Pose-alvo capturada no inicio da aplicacao (onde a cabeca do player estava).
        private Vector3 _initialHeadPos;
        private float   _initialHeadYaw;
        private bool    _captured;

        private void Start()
        {
            CaptureInitialPose();
        }

        /// <summary>Captura a pose atual da cabeca como destino do respawn.</summary>
        public void CaptureInitialPose()
        {
            if (playerHead == null && Camera.main != null) playerHead = Camera.main.transform;
            if (playerHead == null)
            {
                Debug.LogWarning("[PlayerRespawner] playerHead nao definido — usando startPoint como fallback.");
                _captured = false;
                return;
            }

            _initialHeadPos = playerHead.position;
            _initialHeadYaw = playerHead.eulerAngles.y;
            _captured = true;
            Debug.Log($"[PlayerRespawner] Pose inicial capturada: pos={_initialHeadPos} yaw={_initialHeadYaw:F1}°");
        }

        /// <summary>Teleporta imediatamente (sem fade/mensagem). Usado pelo botao de reset.</summary>
        public void RespawnImmediate()
        {
            Teleport();
            if (messageUI != null) messageUI.Hide();
        }

        /// <summary>
        /// Sequencia: mostra 'message', escurece, espera 'holdSeconds' (total),
        /// teleporta no escuro, clareia. Ignora chamadas reentrantes.
        /// </summary>
        public void RunOverSequence(string message, float holdSeconds, Action onComplete = null)
        {
            if (IsBusy) return;
            StartCoroutine(Sequence(message, holdSeconds, onComplete));
        }

        private IEnumerator Sequence(string message, float holdSeconds, Action onComplete)
        {
            IsBusy = true;

            if (messageUI != null)
                messageUI.ShowMessage(message, 0f); // 0 = nao some sozinho

            // Espera um pouco com a mensagem visivel antes de escurecer.
            float preFade = Mathf.Max(0f, holdSeconds - fadeOutTime);
            if (preFade > 0f) yield return new WaitForSeconds(preFade);

            if (screenFader != null)
                yield return screenFader.FadeOut(fadeOutTime);
            else
                yield return new WaitForSeconds(fadeOutTime);

            // Teleporta no escuro.
            Teleport();
            if (messageUI != null) messageUI.Hide();

            // Pequena pausa no preto e depois clareia.
            yield return new WaitForSeconds(0.2f);
            if (screenFader != null)
                yield return screenFader.FadeIn(fadeInTime);

            IsBusy = false;
            onComplete?.Invoke();
        }

        /// <summary>
        /// Teleporte head-relative: move o rig de forma que a CABECA do player
        /// (CenterEyeAnchor) caia no destino capturado/configurado. Em VR, mover
        /// so o root do rig nao traz a cabeca de volta se o jogador 'andou' com
        /// a cabeca (room-scale / locomocao do simulador).
        /// </summary>
        private void Teleport()
        {
            if (playerRig == null)
            {
                Debug.LogWarning("[PlayerRespawner] playerRig nao atribuido.");
                return;
            }

            // Define o destino (pos + yaw em mundo).
            Vector3 targetHeadPos;
            float   targetYaw;

            if (_captured)
            {
                targetHeadPos = _initialHeadPos;
                targetYaw     = _initialHeadYaw;
            }
            else if (startPoint != null)
            {
                targetHeadPos = startPoint.position;
                targetYaw     = startPoint.eulerAngles.y;
            }
            else
            {
                Debug.LogWarning("[PlayerRespawner] Sem pose-alvo (sem playerHead nem startPoint).");
                return;
            }

            // Se nao temos a cabeca, cai no metodo simples (move so o rig root).
            if (playerHead == null)
            {
                playerRig.SetPositionAndRotation(targetHeadPos, Quaternion.Euler(0f, targetYaw, 0f));
                return;
            }

            // 1) Yaw: rotaciona o rig EM TORNO da cabeca para alinhar o olhar
            //    com o targetYaw. Assim a cabeca nao 'desliza' por causa do giro.
            float currentYaw = playerHead.eulerAngles.y;
            float deltaYaw   = Mathf.DeltaAngle(currentYaw, targetYaw);
            playerRig.RotateAround(playerHead.position, Vector3.up, deltaYaw);

            // 2) Posicao: depois do giro, calcula onde a cabeca ESTA e move o rig
            //    pelo delta ate colocar a cabeca exatamente no destino.
            Vector3 headNow = playerHead.position;
            Vector3 delta   = targetHeadPos - headNow;
            playerRig.position += delta;

            Debug.Log($"[PlayerRespawner] Teleporte: cabeca -> {targetHeadPos} (yaw {targetYaw:F1}°)");
        }
    }
}
