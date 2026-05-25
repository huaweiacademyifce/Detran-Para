using UnityEngine;
using UnityEngine.SceneManagement;

namespace PedestreSeguro
{
    // Núcleo lógico da fase: pontuação, regras de travessia e fim de fase.
    // Atua como singleton simples para ser facilmente acessado pelos TriggerZones.
    public class MissionManager : MonoBehaviour
    {
        public static MissionManager Instance { get; private set; }

        [Header("Pontuação")]
        [SerializeField] private int currentScore = 0;
        [SerializeField] private int crossOnGreenBonus = 20;
        [SerializeField] private int crossOnCrosswalkBonus = 20;
        [SerializeField] private int reachDestinationBonus = 20;
        [SerializeField] private int crossOnRedPenalty = 20;
        [SerializeField] private int crossOutsideCrosswalkPenalty = 20;

        [Header("Referências")]
        [SerializeField] private TrafficLightManager trafficLight;
        [SerializeField] private UIManager uiManager;

        [Header("Textos")]
        [TextArea] [SerializeField] private string missionText =
            "Aguarde o sinal verde para pedestres e atravesse pela faixa.";
        [TextArea] [SerializeField] private string feedbackEnteredOnRed =
            "Atenção! Espere o sinal verde para pedestres antes de atravessar.";
        [TextArea] [SerializeField] private string feedbackOutsideCrosswalk =
            "Atenção! Use a faixa de pedestres para atravessar com segurança.";
        [TextArea] [SerializeField] private string feedbackSuccess =
            "Parabéns! Você atravessou com segurança.";
        [TextArea] [SerializeField] private string feedbackPartialSuccess =
            "Você chegou ao outro lado, mas precisa respeitar melhor as regras de travessia.";

        // Estado da tentativa atual.
        private bool isInRoad;
        private bool isInCrosswalk;
        private bool penaltyOnRedApplied;
        private bool penaltyOutsideCrosswalkApplied;
        private bool enteredOnGreen;
        private bool enteredOnCrosswalk;
        private bool madeAnyMistake;
        private bool levelCompleted;

        public int Score => currentScore;
        public bool LevelCompleted => levelCompleted;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            if (uiManager != null)
            {
                uiManager.SetMission(missionText);
                uiManager.SetScore(currentScore);
                uiManager.ClearFeedback();
                uiManager.HideRestartButton();
            }
        }

        public void OnZoneEntered(ZoneType zone)
        {
            if (levelCompleted) return;

            switch (zone)
            {
                case ZoneType.Road:
                    HandleRoadEntered();
                    break;
                case ZoneType.Crosswalk:
                    isInCrosswalk = true;
                    break;
                case ZoneType.Destination:
                    HandleDestinationReached();
                    break;
            }
        }

        public void OnZoneExited(ZoneType zone)
        {
            if (zone == ZoneType.Road) isInRoad = false;
            else if (zone == ZoneType.Crosswalk) isInCrosswalk = false;
        }

        private void HandleRoadEntered()
        {
            // Evita tratar reentradas como uma nova tentativa.
            if (isInRoad) return;
            isInRoad = true;

            bool greenForPedestrian = trafficLight != null && trafficLight.CanCross;
            bool onCrosswalk = isInCrosswalk;

            // Memoriza o estado da PRIMEIRA entrada na rua para liberar bônus ao chegar ao destino.
            if (!penaltyOnRedApplied && !penaltyOutsideCrosswalkApplied
                && !enteredOnGreen && !enteredOnCrosswalk)
            {
                enteredOnGreen = greenForPedestrian;
                enteredOnCrosswalk = onCrosswalk;
            }

            // Penalidade por entrar com sinal vermelho — aplicada apenas uma vez.
            if (!greenForPedestrian && !penaltyOnRedApplied)
            {
                AddScore(-crossOnRedPenalty);
                ShowFeedback(feedbackEnteredOnRed);
                penaltyOnRedApplied = true;
                madeAnyMistake = true;
            }

            // Penalidade por atravessar fora da faixa — aplicada apenas uma vez.
            if (!onCrosswalk && !penaltyOutsideCrosswalkApplied)
            {
                AddScore(-crossOutsideCrosswalkPenalty);
                ShowFeedback(feedbackOutsideCrosswalk);
                penaltyOutsideCrosswalkApplied = true;
                madeAnyMistake = true;
            }
        }

        private void HandleDestinationReached()
        {
            if (levelCompleted) return;
            levelCompleted = true;

            if (enteredOnGreen) AddScore(crossOnGreenBonus);
            if (enteredOnCrosswalk) AddScore(crossOnCrosswalkBonus);
            AddScore(reachDestinationBonus);

            ShowFeedback(madeAnyMistake ? feedbackPartialSuccess : feedbackSuccess);
            if (uiManager != null) uiManager.ShowRestartButton();
        }

        private void AddScore(int delta)
        {
            currentScore += delta;
            if (uiManager != null) uiManager.SetScore(currentScore);
        }

        private void ShowFeedback(string message)
        {
            if (uiManager != null) uiManager.SetFeedback(message);
        }

        // Chamado pelo botão de reiniciar — recarrega a fase atual.
        public void RestartLevel()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
