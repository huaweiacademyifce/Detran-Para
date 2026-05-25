// TrafficVehicle.cs
// Move um veiculo numa direcao fixa e o destroi ao ultrapassar o ponto final.
// Inclui car-following: desacelera quando ha veiculo a frente na mesma faixa.
// Pode ser pre-configurado no prefab (recomendado) ou anexado em runtime pelo TrafficSpawner.

using System.Collections.Generic;
using UnityEngine;

namespace Detran.Traffic
{
    public class TrafficVehicle : MonoBehaviour
    {
        // -------- Movimento --------
        [Header("Movimento")]
        [Tooltip("Direcao em coordenadas de mundo. Sera normalizada.")]
        public Vector3 direction = Vector3.forward;

        [Tooltip("Velocidade-alvo em unidades/segundo (sem obstaculos).")]
        public float speed = 8f;

        [Tooltip("Aceleracao/desaceleracao maxima (u/s^2). Usado para suavizar mudancas de velocidade.")]
        public float acceleration = 10f;

        [Tooltip("Ponto onde o veiculo eh destruido ao chegar.")]
        public Vector3 despawnPosition;

        [Tooltip("Margem de tolerancia ao testar despawn.")]
        public float despawnTolerance = 0.5f;

        // -------- Orientacao --------
        [Header("Orientacao")]
        [Tooltip("Se verdadeiro, gira o veiculo para apontar na direcao do movimento em Awake.")]
        public bool alignToDirection = true;

        [Tooltip("Giro extra SOMENTE no eixo vertical (mundo Y), aplicado por cima da pose do prefab. " +
                 "Use para corrigir se o veiculo andar de re/de lado: tente 0, 90, -90 ou 180.")]
        [Range(-180f, 180f)]
        public float modelYawOffsetDegrees = 0f;

        [Tooltip("(LEGADO — nao usado) A pose correta agora vem da rotacao do ROOT do prefab. " +
                 "Mantido apenas para nao quebrar prefabs antigos.")]
        public Vector3 modelTiltEuler = Vector3.zero;

        // -------- Car-following --------
        [Header("Car-following (anti-colisao)")]
        [Tooltip("Distancia para considerar veiculo a frente como obstaculo (comeca a desacelerar).")]
        public float followDistance = 8f;

        [Tooltip("Distancia minima absoluta — abaixo disso, freia ate parar.")]
        public float minDistance = 3f;

        [Tooltip("Tolerancia lateral para considerar veiculos na mesma faixa.")]
        public float lateralTolerance = 1.8f;

        // -------- Semaforo de pedestre --------
        [Header("Semaforo de pedestre")]
        [Tooltip("Semaforo que controla este carro. Injetado pelo TrafficSpawner. " +
                 "Quando VERDE (pedestre atravessando), o carro para na linha de retencao — " +
                 "a menos que ja a tenha ultrapassado.")]
        public PedestrianTrafficLight trafficLight;

        [Tooltip("Folga (m) antes da linha de retencao onde o carro para.")]
        public float stopLineGap = 2.5f;

        // -------- Internos --------
        private Vector3    _normalizedDirection;
        private float      _currentSpeed;
        private Quaternion _restRotation = Quaternion.identity;
        private bool       _restCaptured;

        // Lista global de veiculos ativos (para car-following sem FindObjectsByType).
        private static readonly List<TrafficVehicle> _allVehicles = new List<TrafficVehicle>();
        public  static IReadOnlyList<TrafficVehicle> AllVehicles => _allVehicles;

        private void OnEnable()  { _allVehicles.Add(this); }
        private void OnDisable() { _allVehicles.Remove(this); }

        private void Awake()
        {
            // Captura a pose autorada no prefab (rotacao do root) ANTES de qualquer alinhamento.
            // Essa eh a aparencia "correta" que o usuario ajustou na mao no editor.
            CaptureRestRotation();
            _normalizedDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            _currentSpeed = speed;
            ApplyAlignment();
        }

        private void CaptureRestRotation()
        {
            if (_restCaptured) return;
            _restRotation = transform.rotation;
            _restCaptured = true;
        }

        private void Update()
        {
            // 1. Determina o obstaculo mais proximo a frente: veiculo OU linha do semaforo.
            float obstacleDistance = float.MaxValue;
            float obstacleSpeed    = 0f;

            // 1a. Veiculo a frente (car-following).
            var ahead = FindVehicleAhead(out float aheadDistance);
            if (ahead != null && aheadDistance < obstacleDistance)
            {
                obstacleDistance = aheadDistance;
                obstacleSpeed    = ahead._currentSpeed;
            }

            // 1b. Linha de retencao do semaforo (somente se o sinal exige parada E a
            //     linha ainda esta a frente — quem ja passou continua ate o fim).
            if (trafficLight != null && trafficLight.CarsMustStop)
            {
                float distToLine = Vector3.Dot(trafficLight.StopLineCenter - transform.position,
                                               _normalizedDirection) - stopLineGap;
                if (distToLine > 0f && distToLine < obstacleDistance)
                {
                    obstacleDistance = distToLine;
                    obstacleSpeed    = 0f; // a linha esta parada
                }
            }

            // 2. Curva de frenagem comum ao obstaculo escolhido.
            float targetSpeed = speed;
            if (obstacleDistance < minDistance)
            {
                targetSpeed = 0f;
            }
            else if (obstacleDistance < followDistance)
            {
                float t = Mathf.InverseLerp(minDistance, followDistance, obstacleDistance);
                targetSpeed = Mathf.Lerp(0f, obstacleSpeed, t);
                targetSpeed = Mathf.Min(targetSpeed, speed);
            }

            // 3. Aproxima _currentSpeed do alvo respeitando aceleracao.
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed, acceleration * Time.deltaTime);

            // 4. Move.
            transform.position += _normalizedDirection * (_currentSpeed * Time.deltaTime);

            // 5. Despawn quando ultrapassa o ponto final.
            float projection = Vector3.Dot(transform.position - despawnPosition, _normalizedDirection);
            if (projection > despawnTolerance)
            {
                Destroy(gameObject);
            }
        }

        // ----------------------------------------------------------------

        /// <summary>
        /// Reinicializa cache de direcao + reaplica orientacao apos alterar 'direction' em runtime.
        /// </summary>
        public void RefreshDirection()
        {
            _normalizedDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            ApplyAlignment();
        }

        private void ApplyAlignment()
        {
            if (!alignToDirection) return;
            CaptureRestRotation();

            var flat = new Vector3(_normalizedDirection.x, 0f, _normalizedDirection.z);
            if (flat.sqrMagnitude < 0.0001f) return;

            // Rotacao final = LookRotation(dir) * YawOffset(Y) * RestRotation
            //   - RestRotation  : a pose autorada no root do prefab (preserva pitch/roll/look correto)
            //   - YawOffset(Y)  : giro extra so no vertical, p/ corrigir frente/tras/lado
            //   - LookRotation  : gira a pose para apontar na direcao do movimento (yaw puro)
            // Como LookRotation e YawOffset sao rotacoes em torno de Y (mundo), a inclinacao
            // contida em RestRotation eh totalmente preservada.
            var lookYaw   = Quaternion.LookRotation(flat.normalized, Vector3.up);
            var yawOffset = Quaternion.Euler(0f, modelYawOffsetDegrees, 0f);
            transform.rotation = lookYaw * yawOffset * _restRotation;
        }

        // ----------------------------------------------------------------
        // Car-following: busca veiculo mais proximo a frente, na mesma faixa, mesma direcao.
        // ----------------------------------------------------------------

        private TrafficVehicle FindVehicleAhead(out float distance)
        {
            distance = float.MaxValue;
            TrafficVehicle best = null;

            for (int i = 0; i < _allVehicles.Count; i++)
            {
                var other = _allVehicles[i];
                if (other == this || other == null) continue;

                var delta = other.transform.position - transform.position;
                float forward = Vector3.Dot(delta, _normalizedDirection);
                if (forward <= 0f || forward > followDistance) continue;

                // Componente lateral (perpendicular a direcao) — descarta veiculos de outra faixa.
                var lateral = delta - _normalizedDirection * forward;
                lateral.y = 0f;
                if (lateral.sqrMagnitude > lateralTolerance * lateralTolerance) continue;

                // Mesma direcao (ignora veiculos vindo em contra-mao).
                if (Vector3.Dot(other._normalizedDirection, _normalizedDirection) < 0.7f) continue;

                if (forward < distance)
                {
                    distance = forward;
                    best = other;
                }
            }

            return best;
        }
    }
}
