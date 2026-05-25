using System;
using System.Collections.Generic;
using UnityEngine;

namespace MotoChecklist
{
    // Nucleo logico do level. NAO depende de Unity Input, UI ou fisica —
    // pode ser reutilizado em outros levels (ex.: Checklist do Carro).
    //
    // Versao simplificada: 4 grupos de checklist
    //   Helmet, Headlight, Mirrors, LicensePlate
    //
    // O grupo "Mirrors" completa quando QUALQUER objeto do tipo Mirror eh pego
    // (ou seja, se voce tem 2 retrovisores na cena, basta pegar um — ou pode
    // exigir os dois marcando-os com Mirror e ajustando a logica abaixo).
    public class ChecklistManager : MonoBehaviour
    {
        [Serializable]
        public class GroupConfig
        {
            public ChecklistGroup group;
            public string displayLabel = "Item";
            public int points = 25;
            [TextArea] public string checkedFeedback = "Item verificado.";
        }

        [Header("Configuracao dos grupos do checklist")]
        [SerializeField]
        private List<GroupConfig> groupConfigs = new List<GroupConfig>
        {
            new GroupConfig { group = ChecklistGroup.Helmet,       displayLabel = "Capacete colocado",       points = 30, checkedFeedback = "Capacete verificado. Ele eh essencial para proteger a cabeca em caso de queda." },
            new GroupConfig { group = ChecklistGroup.Headlight,    displayLabel = "Farol funcionando",       points = 25, checkedFeedback = "Farol verificado. Ele melhora a visibilidade — obrigatorio aceso 24h." },
            new GroupConfig { group = ChecklistGroup.Mirrors,      displayLabel = "Retrovisores ajustados",  points = 25, checkedFeedback = "Retrovisores verificados. Eles eliminam os pontos cegos." },
            new GroupConfig { group = ChecklistGroup.LicensePlate, displayLabel = "Placa em ordem",          points = 20, checkedFeedback = "Placa verificada. Placa ilegivel ou adulterada eh infracao gravissima." },
        };

        [Header("Mensagens ao finalizar")]
        [TextArea] [SerializeField] private string finishIncompleteFeedback = "Voce tentou sair sem concluir todo o checklist. Revise os itens pendentes antes de pilotar.";
        [TextArea] [SerializeField] private string finishCompleteFeedback   = "Parabens! Voce concluiu todo o checklist de seguranca antes de sair.";

        [Header("Mensagens finais no painel de resultado")]
        [TextArea] [SerializeField] private string resultPerfectMessage = "Parabens! Voce esta pronto para sair com mais seguranca.";
        [TextArea] [SerializeField] private string resultMediumMessage  = "Voce verificou alguns itens importantes, mas ainda deixou pontos de seguranca pendentes.";
        [TextArea] [SerializeField] private string resultLowMessage     = "Atencao! Sair sem verificar os itens basicos aumenta o risco de acidentes.";

        // ---------- Estado interno ----------
        private bool helmetChecked;
        private bool headlightChecked;
        private bool mirrorChecked;       // basta um retrovisor ser pego
        private bool licensePlateChecked;

        // ---------- Propriedades publicas ----------
        public bool Finished { get; private set; }

        // Eventos para a UI e demais sistemas reagirem.
        public event Action<ChecklistItemType> OnItemChecked;
        public event Action<string> OnFeedback;
        public event Action OnStateChanged;
        public event Action<ChecklistResult> OnFinished;
        public event Action OnReset;

        public int Score
        {
            get
            {
                int s = 0;
                if (helmetChecked)       s += GetPoints(ChecklistGroup.Helmet);
                if (headlightChecked)    s += GetPoints(ChecklistGroup.Headlight);
                if (mirrorChecked)       s += GetPoints(ChecklistGroup.Mirrors);
                if (licensePlateChecked) s += GetPoints(ChecklistGroup.LicensePlate);
                return s;
            }
        }

        public int MaxScore
        {
            get
            {
                int s = 0;
                foreach (var cfg in groupConfigs) s += cfg.points;
                return s;
            }
        }

        // Lista canonica dos grupos, na ordem em que devem aparecer na UI.
        public static readonly ChecklistGroup[] AllGroups =
        {
            ChecklistGroup.Helmet,
            ChecklistGroup.Headlight,
            ChecklistGroup.Mirrors,
            ChecklistGroup.LicensePlate
        };

        public int TotalGroups => AllGroups.Length;

        // ---------- API publica ----------

        // Chamado pelos ObjectMenuController/ChecklistItem.
        public void CheckItem(ChecklistItemType type)
        {
            if (Finished) return;
            bool changed = false;

            switch (type)
            {
                case ChecklistItemType.Helmet:
                    if (!helmetChecked) { helmetChecked = true; changed = true;
                        OnFeedback?.Invoke(GetFeedback(ChecklistGroup.Helmet)); }
                    break;
                case ChecklistItemType.Headlight:
                    if (!headlightChecked) { headlightChecked = true; changed = true;
                        OnFeedback?.Invoke(GetFeedback(ChecklistGroup.Headlight)); }
                    break;
                case ChecklistItemType.Mirror:
                    if (!mirrorChecked) { mirrorChecked = true; changed = true;
                        OnFeedback?.Invoke(GetFeedback(ChecklistGroup.Mirrors)); }
                    break;
                case ChecklistItemType.LicensePlate:
                    if (!licensePlateChecked) { licensePlateChecked = true; changed = true;
                        OnFeedback?.Invoke(GetFeedback(ChecklistGroup.LicensePlate)); }
                    break;
            }

            if (changed)
            {
                OnItemChecked?.Invoke(type);
                OnStateChanged?.Invoke();
            }
        }

        public void FinishChecklist()
        {
            if (Finished) return;
            var result = BuildResult();
            Finished = true;
            OnFeedback?.Invoke(result.AllCompleted ? finishCompleteFeedback : finishIncompleteFeedback);
            OnFinished?.Invoke(result);
        }

        public void ResetChecklist()
        {
            helmetChecked = false;
            headlightChecked = false;
            mirrorChecked = false;
            licensePlateChecked = false;
            Finished = false;
            OnReset?.Invoke();
            OnStateChanged?.Invoke();
        }

        // ---------- Helpers publicos para a UI ----------

        public bool IsGroupCompleted(ChecklistGroup group)
        {
            switch (group)
            {
                case ChecklistGroup.Helmet:       return helmetChecked;
                case ChecklistGroup.Headlight:    return headlightChecked;
                case ChecklistGroup.Mirrors:      return mirrorChecked;
                case ChecklistGroup.LicensePlate: return licensePlateChecked;
                default: return false;
            }
        }

        public string GetLabel(ChecklistGroup group)
        {
            var cfg = groupConfigs.Find(c => c.group == group);
            return cfg != null ? cfg.displayLabel : group.ToString();
        }

        public int GetPoints(ChecklistGroup group)
        {
            var cfg = groupConfigs.Find(c => c.group == group);
            return cfg != null ? cfg.points : 0;
        }

        public string GetFeedback(ChecklistGroup group)
        {
            var cfg = groupConfigs.Find(c => c.group == group);
            return cfg != null ? cfg.checkedFeedback : string.Empty;
        }

        private ChecklistResult BuildResult()
        {
            var completed = new List<string>();
            var pending = new List<string>();
            foreach (var g in AllGroups)
            {
                if (IsGroupCompleted(g)) completed.Add(GetLabel(g));
                else pending.Add(GetLabel(g));
            }

            string finalMsg;
            int score = Score;
            int max = MaxScore;
            if (score >= max)            finalMsg = resultPerfectMessage;
            else if (score >= max * 0.6) finalMsg = resultMediumMessage;
            else                          finalMsg = resultLowMessage;

            return new ChecklistResult
            {
                Score = score,
                MaxScore = max,
                TotalGroups = AllGroups.Length,
                CompletedLabels = completed,
                PendingLabels = pending,
                CompletedCount = completed.Count,
                PendingCount = pending.Count,
                AllCompleted = pending.Count == 0,
                FinalMessage = finalMsg
            };
        }
    }

    [Serializable]
    public class ChecklistResult
    {
        public int Score;
        public int MaxScore;
        public int TotalGroups;        // Numero total de grupos (= CompletedCount + PendingCount)
        public int CompletedCount;
        public int PendingCount;
        public List<string> CompletedLabels = new List<string>();
        public List<string> PendingLabels = new List<string>();
        public string FinalMessage = string.Empty;
        public bool AllCompleted;
    }
}
