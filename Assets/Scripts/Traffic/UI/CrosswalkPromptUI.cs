// CrosswalkPromptUI.cs
// Elemento 1 — Botao flutuante "Atravesse aqui".
//
// World-Space canvas posicionado sobre a faixa de pedestres. Aparece quando o
// player entra em um raio de proximidade (default 2.5m) e desaparece quando o
// player inicia a travessia (entra na zona da rua) ou quando o sinal fica verde.
//
// Estritamente visual/instrucional: nao depende de poke nem do
// IInteractableView — a "interacao" eh o proprio ato do jogador caminhar para
// dentro da faixa. (A ativacao do semaforo continua sendo feita pelo botao
// poke fisico via TrafficLightButton.)

using UnityEngine;

namespace Detran.Traffic.UI
{
    [DisallowMultipleComponent]
    public class CrosswalkPromptUI : MonoBehaviour
    {
        [Header("Referencias")]
        [Tooltip("GameObject raiz do canvas que sera ativado/desativado.")]
        public GameObject panel;

        [Tooltip("Componente de animacao fade+scale do canvas.")]
        public UIFadeScale fadeScale;

        [Tooltip("Cabeca do player (CenterEyeAnchor). Se vazio, usa Camera.main.")]
        public Transform player;

        [Tooltip("Semaforo (opcional) — esconde o prompt automaticamente quando o sinal fica verde.")]
        public PedestrianTrafficLight trafficLight;

        [Tooltip("Zona da rua (opcional) — esconde o prompt quando o player entra na rua.")]
        public PedestrianCrossingZone crossingZone;

        [Header("Comportamento")]
        [Tooltip("Distancia em metros para acionar o prompt (Spec: 2.5m).")]
        public float showRadius = 2.5f;

        [Tooltip("Histerese: distancia adicional para esconder de novo (evita flicker na borda).")]
        public float hideHysteresis = 0.6f;

        [Tooltip("Plano XZ apenas (ignora altura entre cabeca do player e o prompt).")]
        public bool ignoreVertical = true;

        private Transform _resolved;
        private bool _visible;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
            if (fadeScale == null && panel != null) fadeScale = panel.GetComponent<UIFadeScale>();
        }

        private void Update()
        {
            if (_resolved == null)
            {
                if (player != null) _resolved = player;
                else if (Camera.main != null) _resolved = Camera.main.transform;
                if (_resolved == null) return;
            }

            // Sai cedo se o sinal verde ja foi dado — o prompt nao tem mais utilidade.
            if (trafficLight != null && trafficLight.PedestrianCanCross && _visible)
            {
                Hide();
                return;
            }

            // Esconde se o player ja entrou na rua (iniciou a travessia).
            if (crossingZone != null && _visible && IsInsideStreet())
            {
                Hide();
                return;
            }

            float dist = HorizontalDistanceTo(_resolved.position);

            if (!_visible && dist <= showRadius)
                Show();
            else if (_visible && dist > showRadius + hideHysteresis)
                Hide();
        }

        public void Show()
        {
            if (_visible || panel == null) return;
            _visible = true;
            panel.SetActive(true);
            // O UIFadeScale roda PlayIn automaticamente no OnEnable do panel.
        }

        public void Hide()
        {
            if (!_visible || panel == null) return;
            _visible = false;
            if (fadeScale != null)
                fadeScale.PlayOut(() => { if (panel != null) panel.SetActive(false); });
            else
                panel.SetActive(false);
        }

        private float HorizontalDistanceTo(Vector3 worldPos)
        {
            Vector3 a = transform.position;
            Vector3 b = worldPos;
            if (ignoreVertical) { a.y = 0f; b.y = 0f; }
            return Vector3.Distance(a, b);
        }

        private bool IsInsideStreet()
        {
            // Reusa a checagem da PedestrianCrossingZone se atribuida.
            // Como o metodo IsInsideZone eh privado, usamos um teste equivalente
            // em local-space do collider exposto pelo zoneSize.
            var z = crossingZone;
            if (z == null) return false;
            Vector3 local = z.transform.InverseTransformPoint(_resolved.position);
            Vector3 half = z.zoneSize * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.z) <= half.z;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.015f, 0.647f, 0.353f, 0.4f);
            Vector3 p = transform.position;
            if (ignoreVertical) p.y = 0f;
            const int seg = 48;
            Vector3 prev = p + new Vector3(showRadius, 0f, 0f);
            for (int i = 1; i <= seg; i++)
            {
                float a = (i / (float)seg) * Mathf.PI * 2f;
                Vector3 cur = p + new Vector3(Mathf.Cos(a) * showRadius, 0f, Mathf.Sin(a) * showRadius);
                Gizmos.DrawLine(prev, cur);
                prev = cur;
            }
        }
    }
}
