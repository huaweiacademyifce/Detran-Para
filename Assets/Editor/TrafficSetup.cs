// TrafficSetup.cs
// Editor utility para criar o sistema de trafego automaticamente na cena ativa.
//
// O que faz:
//   1. Coleta todos os veiculos da cena (prefixo "veh_carro", "VEH_ONIBUS", "VEH_CAMINH").
//   2. Infere o eixo principal da rua (X ou Z) pela maior dispersao das posicoes.
//   3. Separa em 2 faixas usando a mediana lateral (Lane A vs Lane B).
//   4. Cria prefabs (1 por nome unico) em Assets/Prefabs/Vehicles/.
//   5. Remove os veiculos antigos (desempacotando o prefab CEN 3 se necessario).
//   6. Cria um TrafficSystem na raiz com 2 spawners + pontos de spawn/despawn.
//   7. Configura os spawners com os prefabs e direcoes opostas.
//
// Use via menu: Tools > Detran > Setup Traffic

using System.Collections.Generic;
using System.Linq;
using Detran.Traffic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Detran.EditorTools
{
    public static class TrafficSetup
    {
        private const string MenuPath = "Tools/Detran/Setup Traffic";
        private const string PrefabFolderParent = "Assets/Prefabs";
        private const string PrefabFolder       = "Assets/Prefabs/Vehicles";

        // Detecta veiculos pelo prefixo do nome (case-insensitive).
        private static readonly string[] VehiclePrefixes =
        {
            "veh_carro", "VEH_ONIBUS", "VEH_CAMINH"
        };

        [MenuItem(MenuPath)]
        public static void Setup()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                EditorUtility.DisplayDialog("Setup Traffic", "Nenhuma cena valida carregada.", "OK");
                return;
            }

            // 1. Localizar todos os veiculos.
            var vehicles = new List<GameObject>();
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (IsVehicleName(t.name)) vehicles.Add(t.gameObject);
                }
            }

            if (vehicles.Count == 0)
            {
                EditorUtility.DisplayDialog("Setup Traffic",
                    "Nenhum veiculo encontrado na cena (procurei por prefixos veh_carro / VEH_ONIBUS / VEH_CAMINH).\n\n" +
                    "Coloque os veiculos na cena antes de rodar este setup — eles servem como template para os prefabs " +
                    "e ajudam a inferir a posicao da rua.", "OK");
                return;
            }

            Debug.Log($"[TrafficSetup] {vehicles.Count} veiculos encontrados.");

            // 2. Inferir geometria da rua.
            var positions = vehicles.Select(v => v.transform.position).ToList();
            float minX = positions.Min(p => p.x), maxX = positions.Max(p => p.x);
            float minZ = positions.Min(p => p.z), maxZ = positions.Max(p => p.z);
            float spanX = maxX - minX;
            float spanZ = maxZ - minZ;
            bool  roadAlongX = spanX >= spanZ;

            // Margem extra para que os spawn/despawn fiquem fora do range atual dos carros,
            // garantindo entrada/saida natural na rua.
            float spanMain   = roadAlongX ? spanX : spanZ;
            float margin     = Mathf.Max(spanMain * 0.3f, 10f);
            float roadMin    = (roadAlongX ? minX : minZ) - margin;
            float roadMax    = (roadAlongX ? maxX : maxZ) + margin;

            // 3. Separar em 2 faixas por mediana lateral.
            var laterals = positions
                .Select(p => roadAlongX ? p.z : p.x)
                .OrderBy(v => v)
                .ToList();
            float medianLateral = laterals[laterals.Count / 2];

            var laneA = vehicles
                .Where(v => (roadAlongX ? v.transform.position.z : v.transform.position.x) <  medianLateral)
                .ToList();
            var laneB = vehicles
                .Where(v => (roadAlongX ? v.transform.position.z : v.transform.position.x) >= medianLateral)
                .ToList();

            float laneALateral = laneA.Count > 0
                ? laneA.Average(v => roadAlongX ? v.transform.position.z : v.transform.position.x)
                : medianLateral - 2f;
            float laneBLateral = laneB.Count > 0
                ? laneB.Average(v => roadAlongX ? v.transform.position.z : v.transform.position.x)
                : medianLateral + 2f;

            // Y medio para todos os spawn/despawn.
            float roadY = positions.Average(p => p.y);

            Debug.Log($"[TrafficSetup] Rua ao longo de {(roadAlongX ? "X" : "Z")} | range=[{roadMin:F1},{roadMax:F1}] | laneA={laneALateral:F1} | laneB={laneBLateral:F1} | y={roadY:F2}");

            // 4. Garantir pasta de prefabs.
            EnsureFolder(PrefabFolderParent);
            EnsureFolder(PrefabFolder);

            // 5. Criar prefabs (1 por nome base unico, ex: "veh_carro preto", "VEH_ONIBUS").
            var prefabs = new List<GameObject>();
            var seen    = new HashSet<string>();
            foreach (var v in vehicles)
            {
                string baseName = StripNumericSuffix(v.name);
                if (seen.Contains(baseName)) continue;
                seen.Add(baseName);

                string safeName  = SanitizeFileName(baseName);
                string assetPath = $"{PrefabFolder}/{safeName}.prefab";

                // Clona o veiculo na cena, leva pra origem, salva como prefab e descarta a copia.
                var copy = Object.Instantiate(v);
                copy.name = baseName;
                copy.transform.position = Vector3.zero;
                copy.transform.rotation = Quaternion.identity;
                // Remove qualquer TrafficVehicle herdado por algum motivo.
                var leftover = copy.GetComponent<TrafficVehicle>();
                if (leftover != null) Object.DestroyImmediate(leftover);

                var prefab = PrefabUtility.SaveAsPrefabAsset(copy, assetPath);
                Object.DestroyImmediate(copy);

                if (prefab != null)
                {
                    prefabs.Add(prefab);
                    // Ja aplica auto-deteccao de orientacao no prefab recem-criado.
                    ApplyOrientationFix(assetPath);
                    Debug.Log($"[TrafficSetup] Prefab criado: {assetPath}");
                }
                else
                {
                    Debug.LogError($"[TrafficSetup] Falha ao salvar prefab em {assetPath}");
                }
            }

            if (prefabs.Count == 0)
            {
                EditorUtility.DisplayDialog("Setup Traffic", "Nenhum prefab foi criado. Abortando.", "OK");
                return;
            }

            // 6. Remover veiculos antigos. Se estiverem dentro de prefab instances (ex: CEN 3),
            //    desempacotar o root antes para poder destruir filhos sem corromper o prefab.
            var rootsToUnpack = new HashSet<GameObject>();
            foreach (var v in vehicles)
            {
                if (v == null) continue;
                var prefabRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(v);
                if (prefabRoot != null) rootsToUnpack.Add(prefabRoot);
            }
            foreach (var r in rootsToUnpack)
            {
                Debug.Log($"[TrafficSetup] Desempacotando prefab instance '{r.name}' para permitir remocao de veiculos.");
                PrefabUtility.UnpackPrefabInstance(r, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }
            int removed = 0;
            foreach (var v in vehicles)
            {
                if (v == null) continue;
                Undo.DestroyObjectImmediate(v);
                removed++;
            }
            Debug.Log($"[TrafficSetup] {removed} veiculos removidos da cena.");

            // 7. Limpar TrafficSystem antigo (idempotente).
            var existingSystem = GameObject.Find("TrafficSystem");
            if (existingSystem != null) Object.DestroyImmediate(existingSystem);

            // 8. Criar TrafficSystem + 2 spawners.
            var system = new GameObject("TrafficSystem");
            Undo.RegisterCreatedObjectUndo(system, "Create TrafficSystem");

            Vector3 laneAStart = roadAlongX
                ? new Vector3(roadMin, roadY, laneALateral)
                : new Vector3(laneALateral, roadY, roadMin);
            Vector3 laneAEnd = roadAlongX
                ? new Vector3(roadMax, roadY, laneALateral)
                : new Vector3(laneALateral, roadY, roadMax);

            // Lane B vai na direcao oposta.
            Vector3 laneBStart = roadAlongX
                ? new Vector3(roadMax, roadY, laneBLateral)
                : new Vector3(laneBLateral, roadY, roadMax);
            Vector3 laneBEnd = roadAlongX
                ? new Vector3(roadMin, roadY, laneBLateral)
                : new Vector3(laneBLateral, roadY, roadMin);

            CreateSpawner(system.transform, "Spawner_LaneA", laneAStart, laneAEnd, prefabs);
            CreateSpawner(system.transform, "Spawner_LaneB", laneBStart, laneBEnd, prefabs);

            // 9. Salvar.
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            EditorUtility.DisplayDialog("Setup Traffic",
                $"Tráfego configurado:\n" +
                $"• {prefabs.Count} prefab(s) criado(s) em {PrefabFolder}/\n" +
                $"• 2 spawners (LaneA e LaneB, direções opostas)\n" +
                $"• {removed} veículo(s) antigo(s) removido(s)\n\n" +
                $"Pressione Play para ver o tráfego rolando.\n" +
                $"Os pontos SpawnPoint/DespawnPoint podem ser ajustados no Inspector se a rua não estiver bem alinhada.",
                "OK");
        }

        // ----------------------------------------------------------------

        private static void CreateSpawner(Transform parent, string name, Vector3 spawnPos, Vector3 despawnPos, List<GameObject> prefabs)
        {
            var spawnerGO = new GameObject(name);
            spawnerGO.transform.SetParent(parent);
            spawnerGO.transform.position = spawnPos;

            // SpawnPoint
            var spawnGO = new GameObject("SpawnPoint");
            spawnGO.transform.SetParent(spawnerGO.transform);
            spawnGO.transform.position = spawnPos;
            var dir = despawnPos - spawnPos;
            if (dir.sqrMagnitude > 0.0001f)
                spawnGO.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);

            // DespawnPoint
            var despawnGO = new GameObject("DespawnPoint");
            despawnGO.transform.SetParent(spawnerGO.transform);
            despawnGO.transform.position = despawnPos;

            // Componente TrafficSpawner
            var spawner = spawnerGO.AddComponent<TrafficSpawner>();
            spawner.spawnPoint     = spawnGO.transform;
            spawner.despawnPoint   = despawnGO.transform;
            spawner.vehiclePrefabs = new List<GameObject>(prefabs);
            spawner.speed          = 8f;
            spawner.speedJitter    = 2f;
            spawner.minInterval    = 2f;
            spawner.maxInterval    = 5f;
            spawner.spawnOnStart   = true;

            // Garante que o Editor "veja" a alteracao.
            EditorUtility.SetDirty(spawner);
        }

        // ----------------------------------------------------------------

        // ----------------------------------------------------------------
        // Fix orientation (menu separado) — opera nos prefabs ja existentes
        // ----------------------------------------------------------------

        [MenuItem("Tools/Detran/Fix Vehicle Orientation")]
        public static void FixVehicleOrientation()
        {
            if (!AssetDatabase.IsValidFolder(PrefabFolder))
            {
                EditorUtility.DisplayDialog("Fix Vehicle Orientation",
                    $"Pasta '{PrefabFolder}' nao encontrada. Rode 'Setup Traffic' antes.", "OK");
                return;
            }

            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder });
            if (guids.Length == 0)
            {
                EditorUtility.DisplayDialog("Fix Vehicle Orientation",
                    $"Nenhum prefab encontrado em {PrefabFolder}.", "OK");
                return;
            }

            var report = new System.Text.StringBuilder();
            int updated = 0;
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                float? offset = ApplyOrientationFix(path);
                if (offset.HasValue)
                {
                    updated++;
                    report.AppendLine($"• {System.IO.Path.GetFileNameWithoutExtension(path)}: modelYawOffset = {offset.Value}°");
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("Fix Vehicle Orientation",
                $"{updated} prefab(s) atualizado(s):\n\n{report}\n" +
                "Se algum carro estiver virado de costas no Play, abra o prefab e troque o " +
                "'Model Yaw Offset Degrees' do TrafficVehicle de -90 para 90 (ou de 0 para 180).",
                "OK");
        }

        /// <summary>
        /// Garante que o prefab tenha TrafficVehicle e calibra:
        ///   1. modelTiltEuler — testa 6 orientacoes 90° e escolhe a que deixa o veiculo mais
        ///      "achatado" (menor extensao em Y, sinal de carro em pe).
        ///   2. modelYawOffsetDegrees — usa o eixo longo das bounds (apos o tilt) para alinhar
        ///      a frente do modelo com Z+.
        /// Retorna o yaw offset aplicado, ou null se nao foi possivel.
        /// </summary>
        private static float? ApplyOrientationFix(string prefabPath)
        {
            var instance = PrefabUtility.LoadPrefabContents(prefabPath);
            if (instance == null) return null;

            try
            {
                var tv = instance.GetComponent<TrafficVehicle>();
                if (tv == null) tv = instance.AddComponent<TrafficVehicle>();

                var renderers = instance.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                    return tv.modelYawOffsetDegrees;
                }

                // ETAPA 1 — detectar tilt: testa 6 rotacoes 90° e pega a mais "horizontal"
                // (menor extensao em Y, e Y nao deve ser o eixo dominante).
                Vector3[] candidates =
                {
                    Vector3.zero,
                    new Vector3( 90f, 0f, 0f),
                    new Vector3(-90f, 0f, 0f),
                    new Vector3(180f, 0f, 0f),
                    new Vector3(0f, 0f,  90f),
                    new Vector3(0f, 0f, -90f),
                };

                Vector3 bestTilt = Vector3.zero;
                float   bestScore = float.MaxValue;
                Bounds  bestBounds = default;

                foreach (var euler in candidates)
                {
                    instance.transform.rotation = Quaternion.Euler(euler);
                    Bounds b = ComputeRendererBounds(renderers);

                    // Score: queremos Y pequeno relativo a max(X,Z) (carro "deitado no chao").
                    float horizMax = Mathf.Max(b.size.x, b.size.z);
                    if (horizMax < 0.001f) continue;
                    float score = b.size.y / horizMax;

                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestTilt = euler;
                        bestBounds = b;
                    }
                }

                instance.transform.rotation = Quaternion.identity;

                tv.modelTiltEuler = bestTilt;

                // ETAPA 2 — detectar yaw offset com base nas bounds da orientacao escolhida.
                float sx = bestBounds.size.x, sz = bestBounds.size.z;
                if (sx > sz * 1.1f) tv.modelYawOffsetDegrees = -90f;
                else if (sz > sx * 1.1f) tv.modelYawOffsetDegrees = 0f;
                // else: bbox quadrada — deixa o valor atual

                EditorUtility.SetDirty(tv);
                PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                Debug.Log($"[TrafficSetup] {System.IO.Path.GetFileNameWithoutExtension(prefabPath)}: " +
                          $"tilt={bestTilt}, yawOffset={tv.modelYawOffsetDegrees}°");
                return tv.modelYawOffsetDegrees;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(instance);
            }
        }

        private static Bounds ComputeRendererBounds(Renderer[] renderers)
        {
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        // ----------------------------------------------------------------

        private static bool IsVehicleName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            foreach (var prefix in VehiclePrefixes)
                if (name.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static string StripNumericSuffix(string name)
        {
            // Remove sufixos ".001", ".002" etc — sempre que apos o ultimo '.' houver apenas digitos.
            int idx = name.LastIndexOf('.');
            if (idx > 0 && idx < name.Length - 1)
            {
                string suffix = name.Substring(idx + 1);
                bool allDigits = true;
                foreach (var c in suffix)
                {
                    if (!char.IsDigit(c)) { allDigits = false; break; }
                }
                if (allDigits) return name.Substring(0, idx);
            }
            return name;
        }

        private static string SanitizeFileName(string s)
        {
            foreach (var c in System.IO.Path.GetInvalidFileNameChars())
                s = s.Replace(c, '_');
            return s.Replace(' ', '_');
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = System.IO.Path.GetDirectoryName(folder)?.Replace('\\', '/');
            string leaf   = System.IO.Path.GetFileName(folder);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
