// WorldScaler.cs
// Reduz o mundo (cenario + sistema de trafego + prefabs de veiculo) para 0.5,
// mantendo tudo alinhado.
//
// Estrategia:
//   - Cria um root "Environment" na origem e coloca CEN 3 + TrafficSystem dentro.
//     Escalar esse root por 0.5 encolhe geometria E pontos de spawn/despawn JUNTOS,
//     ao redor do mesmo pivo (origem) -> trafego continua alinhado com a rua.
//   - Escala os prefabs de veiculo em Assets/Prefabs/Vehicles por 0.5, para que os
//     veiculos spawnados (instanciados na raiz da cena) fiquem do mesmo tamanho.
//   - O OVRCameraRig (player) NAO eh tocado — fica relativamente maior.
//
// Idempotente: se "Environment" ja existe em ~0.5, aborta sem reescalar.
//
// Menu: Tools > Detran > Scale World to 0.5

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Detran.EditorTools
{
    public static class WorldScaler
    {
        private const string MenuPath      = "Tools/Detran/Scale World to 0.5";
        private const string EnvRootName   = "Environment";
        private const string PrefabFolder  = "Assets/Prefabs/Vehicles";
        private const float  TargetScale   = 0.5f;

        private static readonly string[] ScenarioRoots = { "CEN 3", "TrafficSystem" };

        [MenuItem(MenuPath)]
        public static void ScaleWorld()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                EditorUtility.DisplayDialog("Scale World", "Nenhuma cena valida carregada.", "OK");
                return;
            }

            // 1. Guard de idempotencia.
            var existingEnv = GameObject.Find(EnvRootName);
            if (existingEnv != null &&
                Mathf.Abs(existingEnv.transform.localScale.x - TargetScale) < 0.01f)
            {
                EditorUtility.DisplayDialog("Scale World",
                    $"'{EnvRootName}' ja esta em {TargetScale}. Nada a fazer (evitando reescalar).",
                    "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Scale World to 0.5");

            // 2. Cria (ou reutiliza) o root Environment na origem, escala 1.
            var env = existingEnv;
            if (env == null)
            {
                env = new GameObject(EnvRootName);
                Undo.RegisterCreatedObjectUndo(env, "Create Environment");
            }
            env.transform.position   = Vector3.zero;
            env.transform.rotation   = Quaternion.identity;
            env.transform.localScale = Vector3.one;

            // 3. Coloca cenario + trafego dentro do Environment (preservando world transform).
            int reparented = 0;
            foreach (var rootName in ScenarioRoots)
            {
                var go = GameObject.Find(rootName);
                if (go == null)
                {
                    Debug.LogWarning($"[WorldScaler] '{rootName}' nao encontrado na cena.");
                    continue;
                }
                if (go == env) continue;
                Undo.SetTransformParent(go.transform, env.transform, "Parent to Environment");
                go.transform.SetParent(env.transform, true); // worldPositionStays
                reparented++;
            }

            // 4. Escala o Environment -> encolhe cenario e pontos de trafego juntos.
            Undo.RecordObject(env.transform, "Scale Environment");
            env.transform.localScale = Vector3.one * TargetScale;

            // 5. Escala os prefabs de veiculo (instanciados na raiz, fora do Environment).
            int scaledPrefabs = ScaleVehiclePrefabs();

            // 6. Salva.
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Undo.CollapseUndoOperations(undoGroup);

            EditorUtility.DisplayDialog("Scale World",
                $"Mundo reduzido para {TargetScale}:\n" +
                $"• '{EnvRootName}' criado com {reparented} root(s) dentro (cenario + trafego)\n" +
                $"• {scaledPrefabs} prefab(s) de veiculo reescalado(s)\n" +
                $"• OVRCameraRig (player) mantido no tamanho original\n\n" +
                "Obs: velocidade dos veiculos e distancias de car-following continuam em " +
                "unidades de mundo — se quiser manter o ritmo proporcional, posso reduzi-las pela metade tambem.",
                "OK");
        }

        private static int ScaleVehiclePrefabs()
        {
            if (!AssetDatabase.IsValidFolder(PrefabFolder))
            {
                Debug.LogWarning($"[WorldScaler] Pasta '{PrefabFolder}' nao encontrada — pulei prefabs.");
                return 0;
            }

            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder });
            int count = 0;
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var instance = PrefabUtility.LoadPrefabContents(path);
                if (instance == null) continue;
                try
                {
                    var s = instance.transform.localScale;
                    instance.transform.localScale = s * TargetScale;
                    PrefabUtility.SaveAsPrefabAsset(instance, path);
                    Debug.Log($"[WorldScaler] {System.IO.Path.GetFileNameWithoutExtension(path)}: " +
                              $"escala {s.x:F1} -> {(s.x * TargetScale):F1}");
                    count++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(instance);
                }
            }
            return count;
        }
    }
}
