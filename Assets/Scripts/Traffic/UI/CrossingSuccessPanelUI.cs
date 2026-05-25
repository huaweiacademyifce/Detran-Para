// CrossingSuccessPanelUI.cs
// Elemento 2 — Tela de sucesso da travessia simples.
//
// World-Space canvas com check verde, titulo "Voce atravessou com seguranca!"
// e botao "Tentar de novo". Spawna na calcada de chegada, faz billboard
// snapshot (encara o player no momento que aparece e depois fica fixo no
// espaco 3D, sem seguir o olhar).
//
// O "Tentar de novo" reusa o PlayerRespawner ja existente da cena +
// reseta a CrossingGoalZone e (opcional) volta o semaforo para o vermelho.

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Detran.Traffic.UI
{
    [DisallowMultipleComponent]
    public class CrossingSuccessPanelUI : MonoBehaviour
    {
        [Header("Conteudo")]
        [Tooltip("RectTransform do icone (check_circle).")]
        public RectTransform iconRect;

        [Tooltip("TMP do titulo.")]
        public TMP_Text titleText;

        [Tooltip("Botao de Tentar de novo (uGUI Button).")]
        public Button retryButton;

        [Tooltip("CanvasGroup do titulo, para animar separadamente do icone.")]
        public CanvasGroup titleGroup;

        [Tooltip("Animacao geral do painel (fade+scale).")]
        public UIFadeScale panelFadeScale;

        [Header("Posicionamento")]
        [Tooltip("Player VR (CenterEyeAnchor). Se vazio, usa Camera.main.")]
        public Transform player;

        [Tooltip("Offset acima da linha dos olhos (Spec: +0.05m).")]
        public float eyeOffsetY = 0.05f;

        [Tooltip("Distancia perceptual do player ao spawnar (Spec: 1.8m).")]
        public float spawnDistance = 1.8f;

        [Tooltip("Spawn point fixo (calçada de chegada). Se atribuído, ignora os parâmetros acima.")]
        public Transform spawnPoint;

        [Header("Acao do botao 'Tentar de novo'")]
        public PlayerRespawner respawner;
        public CrossingGoalZone goalZone;
        public PedestrianTrafficLight trafficLight;

        [Header("Texto exato (Spec)")]
        public string titleString = "Você atravessou com segurança!";

        private Coroutine _seq;

        private void Awake()
        {
            gameObject.SetActive(false); // Comeca oculto, ativado pela CrossingGoalZone.
        }

        private void OnEnable()
        {
            PositionForSpawn();
            ApplyTexts();
            WireRetryButton();
            PlaySequence();
        }

        private void OnDisable()
        {
            if (_seq != null) { StopCoroutine(_seq); _seq = null; }
            if (retryButton != null) retryButton.onClick.RemoveListener(OnRetryClicked);
        }

        // -------------------------------------------------------------------
        private void ApplyTexts()
        {
            if (titleText != null) titleText.text = titleString;
        }

        private void WireRetryButton()
        {
            if (retryButton == null) return;
            retryButton.onClick.RemoveListener(OnRetryClicked);
            retryButton.onClick.AddListener(OnRetryClicked);
        }

        private void OnRetryClicked()
        {
            if (respawner != null)    respawner.RespawnImmediate();
            if (goalZone != null)     goalZone.ResetGoal();
            if (trafficLight != null) trafficLight.ResetToRed();
            // ResetGoal() ja desativa este panel — mas garantimos:
            gameObject.SetActive(false);
        }

        // -------------------------------------------------------------------
        private void PositionForSpawn()
        {
            // 1) Spawn point fixo tem prioridade (calçada de chegada).
            if (spawnPoint != null)
            {
                transform.position = spawnPoint.position;
            }
            else
            {
                // 2) Fallback: posiciona a frente da camera, na linha dos olhos.
                Transform v = player;
                if (v == null && Camera.main != null) v = Camera.main.transform;
                if (v == null) return;

                Vector3 fwd = v.forward; fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                fwd.Normalize();

                transform.position = v.position + fwd * spawnDistance + Vector3.up * eyeOffsetY;
            }

            // Billboard snapshot: encara o player neste momento e fica fixo no espaço.
            Transform tgt = player != null ? player : (Camera.main != null ? Camera.main.transform : null);
            if (tgt != null)
            {
                Vector3 toPlayer = transform.position - tgt.position; toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > 1e-6f)
                    transform.rotation = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
            }
        }

        // -------------------------------------------------------------------
        // Spec animacao de entrada:
        //   - Painel: fade+scale (0.88 -> 1.0), 200ms, ease-out
        //   - Icone check: scale bounce (0 -> 1.12 -> 1.0), 250ms, overshoot
        //   - Titulo: fade-in 150ms com delay 100ms
        private void PlaySequence()
        {
            if (_seq != null) StopCoroutine(_seq);
            _seq = StartCoroutine(SequenceCo());
        }

        private IEnumerator SequenceCo()
        {
            // Estado inicial
            if (iconRect != null) iconRect.localScale = Vector3.zero;
            if (titleGroup != null) titleGroup.alpha = 0f;

            // Painel inteiro (PlayIn ja roda em OnEnable do UIFadeScale)

            // Icone bounce
            if (iconRect != null)
                StartCoroutine(ScaleBounceCo(iconRect, 0f, 1.12f, 1.0f, 250f));

            // Titulo aparece com delay 100ms (fade-in 150ms)
            yield return new WaitForSeconds(0.10f);
            if (titleGroup != null)
                StartCoroutine(FadeCo(titleGroup, 0f, 1f, 150f));

            _seq = null;
        }

        private static IEnumerator ScaleBounceCo(Transform t, float from, float over, float to, float ms)
        {
            float total = Mathf.Max(0.001f, ms / 1000f);
            float half = total * 0.6f;
            float settle = total - half;

            // Fase 1: from -> over (ease-out)
            float e = 0f;
            while (e < half)
            {
                e += Time.deltaTime;
                float k = Mathf.Clamp01(e / half);
                float v = Mathf.Lerp(from, over, 1f - (1f - k) * (1f - k));
                t.localScale = new Vector3(v, v, v);
                yield return null;
            }

            // Fase 2: over -> to (ease-in)
            e = 0f;
            while (e < settle)
            {
                e += Time.deltaTime;
                float k = Mathf.Clamp01(e / settle);
                float v = Mathf.Lerp(over, to, k * k);
                t.localScale = new Vector3(v, v, v);
                yield return null;
            }

            t.localScale = new Vector3(to, to, to);
        }

        private static IEnumerator FadeCo(CanvasGroup cg, float from, float to, float ms)
        {
            float total = Mathf.Max(0.001f, ms / 1000f);
            float e = 0f;
            cg.alpha = from;
            while (e < total)
            {
                e += Time.deltaTime;
                cg.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(e / total));
                yield return null;
            }
            cg.alpha = to;
        }
    }
}
