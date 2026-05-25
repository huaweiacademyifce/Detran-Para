using UnityEngine;

namespace PedestreSeguro
{
    // Move um carro em linha reta entre dois pontos.
    // Quando o pedestre tem sinal verde, o carro pode parar (configurável).
    public class CarMover : MonoBehaviour
    {
        [Header("Trajeto")]
        [SerializeField] private Transform startPoint;
        [SerializeField] private Transform endPoint;

        [Header("Movimento")]
        [SerializeField] private float speed = 8f;
        [SerializeField] private float resetThreshold = 0.1f;

        [Header("Comportamento com semáforo")]
        [SerializeField] private bool stopWhenPedestrianCanCross = true;
        [SerializeField] private TrafficLightManager trafficLight;

        void Start()
        {
            if (startPoint != null)
            {
                transform.position = startPoint.position;
                if (endPoint != null)
                {
                    Vector3 dir = (endPoint.position - startPoint.position).normalized;
                    if (dir.sqrMagnitude > 0.0001f)
                        transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
                }
            }
        }

        void Update()
        {
            if (startPoint == null || endPoint == null) return;
            if (stopWhenPedestrianCanCross && trafficLight != null && trafficLight.CanCross)
                return;

            transform.position = Vector3.MoveTowards(
                transform.position,
                endPoint.position,
                speed * Time.deltaTime);

            if (Vector3.Distance(transform.position, endPoint.position) < resetThreshold)
                transform.position = startPoint.position;
        }
    }
}
