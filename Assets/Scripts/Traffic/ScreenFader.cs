// ScreenFader.cs
// Fade de tela para VR usando o OVRScreenFade do Meta Core (renderiza overlay
// preto na camera dos dois olhos). Este componente so localiza/garante o
// OVRScreenFade na camera do player e expoe FadeOut/FadeIn como corrotinas.

using System.Collections;
using UnityEngine;

namespace Detran.Traffic
{
    public class ScreenFader : MonoBehaviour
    {
        [Tooltip("Camera do player (CenterEyeAnchor). Se vazio, usa Camera.main.")]
        public Camera playerCamera;

        [Tooltip("Duracao padrao do fade (s).")]
        public float defaultFadeTime = 1.2f;

        private OVRScreenFade _fade;

        private void Awake()
        {
            EnsureFade();
        }

        private void EnsureFade()
        {
            if (_fade != null) return;

            if (playerCamera == null) playerCamera = Camera.main;
            if (playerCamera == null) return;

            _fade = playerCamera.GetComponent<OVRScreenFade>();
            if (_fade == null)
                _fade = playerCamera.gameObject.AddComponent<OVRScreenFade>();
        }

        /// <summary>Escurece a tela ate preto total ao longo de 'time' segundos.</summary>
        public IEnumerator FadeOut(float time = -1f)
        {
            EnsureFade();
            if (_fade == null) yield break;
            time = time < 0f ? defaultFadeTime : time;
            _fade.fadeTime = time;
            _fade.FadeOut();
            yield return new WaitForSeconds(time);
        }

        /// <summary>Clareia a tela (de preto para transparente) ao longo de 'time' segundos.</summary>
        public IEnumerator FadeIn(float time = -1f)
        {
            EnsureFade();
            if (_fade == null) yield break;
            time = time < 0f ? defaultFadeTime : time;
            _fade.fadeTime = time;
            _fade.FadeIn();
            yield return new WaitForSeconds(time);
        }

        /// <summary>Define o nivel de escurecimento imediatamente (0 = claro, 1 = preto).</summary>
        public void SetBlack(float level)
        {
            EnsureFade();
            if (_fade != null) _fade.SetExplicitFade(Mathf.Clamp01(level));
        }
    }
}
