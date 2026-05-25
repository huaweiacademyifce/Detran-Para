// GameFlow.cs
// Mecanica central de transicao entre as 3 cenas do projeto.
//
// Ordem oficial do fluxo:
//   1. CenaTravessia       (introducao — atravessar a rua na faixa)
//   2. ChecklistMoto       (checklist de seguranca da moto)
//   3. CenaAtravessarOnibus (atravessar atras de onibus parado)
//
// Use:
//   GameFlow.LoadNext();                // pula pra proxima cena do fluxo
//   GameFlow.LoadFirst();               // volta pra primeira (CenaTravessia)
//   GameFlow.LoadScene("ChecklistMoto"); // carrega cena por nome
//
// Importante: as 3 cenas precisam estar em File > Build Settings.

using UnityEngine;
using UnityEngine.SceneManagement;

namespace Detran
{
    public static class GameFlow
    {
        /// <summary>Ordem oficial das cenas. Editar aqui para mudar o fluxo.</summary>
        public static readonly string[] SceneOrder =
        {
            "CenaTravessia",
            "ChecklistMoto",
            "CenaAtravessarOnibus"
        };

        /// <summary>Carrega a proxima cena do fluxo. Se ja estiver na ultima, volta pra primeira.</summary>
        public static void LoadNext()
        {
            string current = SceneManager.GetActiveScene().name;
            int idx = System.Array.IndexOf(SceneOrder, current);

            if (idx < 0)
            {
                Debug.LogWarning($"[GameFlow] Cena atual '{current}' nao esta em SceneOrder. " +
                                 $"Carregando a primeira: '{SceneOrder[0]}'.");
                LoadScene(SceneOrder[0]);
                return;
            }

            int nextIdx = (idx + 1) % SceneOrder.Length;
            LoadScene(SceneOrder[nextIdx]);
        }

        /// <summary>Carrega a cena anterior. Se ja estiver na primeira, vai pra ultima.</summary>
        public static void LoadPrevious()
        {
            string current = SceneManager.GetActiveScene().name;
            int idx = System.Array.IndexOf(SceneOrder, current);
            if (idx < 0) { LoadScene(SceneOrder[0]); return; }

            int prevIdx = (idx - 1 + SceneOrder.Length) % SceneOrder.Length;
            LoadScene(SceneOrder[prevIdx]);
        }

        /// <summary>Carrega a primeira cena do fluxo (CenaTravessia).</summary>
        public static void LoadFirst() => LoadScene(SceneOrder[0]);

        /// <summary>Recarrega a cena atual.</summary>
        public static void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>Carrega uma cena especifica por nome. Cena precisa estar em Build Settings.</summary>
        public static void LoadScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogError("[GameFlow] LoadScene chamado com nome vazio.");
                return;
            }
            Debug.Log($"[GameFlow] Carregando cena: {sceneName}");
            SceneManager.LoadScene(sceneName);
        }
    }
}
