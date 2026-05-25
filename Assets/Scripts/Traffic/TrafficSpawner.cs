// TrafficSpawner.cs
// Spawna prefabs de veiculos aleatorios em um ponto de origem com intervalo configuravel.
// Cada veiculo recebe um TrafficVehicle ja configurado para seguir ate o ponto de destruicao.

using System.Collections.Generic;
using UnityEngine;

namespace Detran.Traffic
{
    public class TrafficSpawner : MonoBehaviour
    {
        [Tooltip("Lista de prefabs disponiveis. Um eh sorteado a cada spawn.")]
        public List<GameObject> vehiclePrefabs = new List<GameObject>();

        [Tooltip("Posicao onde o veiculo nasce.")]
        public Transform spawnPoint;

        [Tooltip("Posicao onde o veiculo eh destruido.")]
        public Transform despawnPoint;

        [Header("Intervalo entre spawns (segundos)")]
        public float minInterval = 2f;
        public float maxInterval = 5f;

        [Header("Velocidade")]
        [Tooltip("Velocidade base aplicada ao veiculo.")]
        public float speed = 8f;

        [Tooltip("Variacao aleatoria da velocidade (ex: 1.5 = +- 1.5).")]
        public float speedJitter = 1.5f;

        [Header("Semaforo de pedestre")]
        [Tooltip("Semaforo injetado em cada veiculo spawnado. Quando verde, os carros " +
                 "param na linha de retencao. Opcional — deixe vazio se nao houver semaforo.")]
        public PedestrianTrafficLight trafficLight;

        [Header("Anti-empilhamento")]
        [Tooltip("Se houver qualquer veiculo a esta distancia (m) do ponto de spawn, " +
                 "o spawn eh adiado ate liberar (evita nascer em cima de carro parado na fila).")]
        public float minSpawnClearance = 6f;

        [Tooltip("Intervalo (s) entre novas tentativas enquanto o spawn esta bloqueado.")]
        public float blockedRetryInterval = 0.5f;

        [Header("Inicializacao")]
        [Tooltip("Se verdadeiro, gera o primeiro veiculo imediatamente ao iniciar.")]
        public bool spawnOnStart = true;

        private float _nextSpawnTime;

        private void Start()
        {
            _nextSpawnTime = spawnOnStart ? Time.time : Time.time + Random.Range(minInterval, maxInterval);
        }

        private void Update()
        {
            if (Time.time < _nextSpawnTime) return;

            // Se o ponto de spawn esta ocupado, adia (nao gasta o intervalo normal).
            if (IsSpawnBlocked())
            {
                _nextSpawnTime = Time.time + blockedRetryInterval;
                return;
            }

            Spawn();
            _nextSpawnTime = Time.time + Random.Range(minInterval, maxInterval);
        }

        /// <summary>True se ha algum veiculo dentro de 'minSpawnClearance' do spawnPoint.</summary>
        private bool IsSpawnBlocked()
        {
            if (spawnPoint == null || minSpawnClearance <= 0f) return false;

            float sqrClear = minSpawnClearance * minSpawnClearance;
            var all = TrafficVehicle.AllVehicles;
            for (int i = 0; i < all.Count; i++)
            {
                var v = all[i];
                if (v == null) continue;
                Vector3 d = v.transform.position - spawnPoint.position;
                d.y = 0f; // distancia no plano
                if (d.sqrMagnitude < sqrClear) return true;
            }
            return false;
        }

        private void Spawn()
        {
            if (vehiclePrefabs == null || vehiclePrefabs.Count == 0)
            {
                Debug.LogWarning($"[TrafficSpawner '{name}'] Nenhum prefab configurado.");
                return;
            }
            if (spawnPoint == null || despawnPoint == null)
            {
                Debug.LogWarning($"[TrafficSpawner '{name}'] spawnPoint ou despawnPoint nao definido.");
                return;
            }

            // Sorteia um prefab valido (filtra nulls).
            GameObject prefab = null;
            for (int tries = 0; tries < 5; tries++)
            {
                var candidate = vehiclePrefabs[Random.Range(0, vehiclePrefabs.Count)];
                if (candidate != null) { prefab = candidate; break; }
            }
            if (prefab == null)
            {
                Debug.LogWarning($"[TrafficSpawner '{name}'] Todos os prefabs sao nulos.");
                return;
            }

            // Instancia preservando a rotacao autorada no prefab (a pose "correta" que o
            // usuario ajustou). O TrafficVehicle captura essa pose e so adiciona o yaw
            // necessario para apontar na direcao do movimento.
            var instance = Instantiate(prefab, spawnPoint.position, prefab.transform.rotation);
            var mover = instance.GetComponent<TrafficVehicle>();
            if (mover == null) mover = instance.AddComponent<TrafficVehicle>();

            // Sobrescreve apenas o que depende do spawner.
            // O 'modelYawOffsetDegrees' fica preservado do prefab — cada FBX pode precisar de um offset diferente.
            mover.direction = (despawnPoint.position - spawnPoint.position).normalized;
            mover.speed = Mathf.Max(0.1f, speed + Random.Range(-speedJitter, speedJitter));
            mover.despawnPosition = despawnPoint.position;
            mover.trafficLight = trafficLight; // injeta o semaforo (pode ser null)
            mover.RefreshDirection();
        }

        private void OnDrawGizmos()
        {
            if (spawnPoint != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawSphere(spawnPoint.position, 0.6f);
            }
            if (despawnPoint != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawSphere(despawnPoint.position, 0.6f);
            }
            if (spawnPoint != null && despawnPoint != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(spawnPoint.position, despawnPoint.position);
            }
        }
    }
}
