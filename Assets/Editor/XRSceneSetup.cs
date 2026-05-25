// XRSceneSetup.cs
// Editor utility para configurar o rig de XR (Meta XR SDK) na cena ativa:
//   1. Remove a Main Camera padrao.
//   2. Instancia OVRCameraRig como prefab instance.
//   3. Adiciona OVRHandPrefab nas mao esquerda e direita (hand tracking).
//   4. Adiciona OVRControllerPrefab nos anchors dos controles (controller tracking).
//   5. Configura OVRManager para suportar Controllers + Hands simultaneamente.
//
// Use via menu: Tools > Detran > Setup XR Rig (Meta)

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Detran.EditorTools
{
    public static class XRSceneSetup
    {
        private const string MenuPath = "Tools/Detran/Setup XR Rig (Meta)";

        // Nomes dos prefabs no Meta XR SDK Core (estaveis ha varias versoes).
        private const string CameraRigPrefabName       = "OVRCameraRig";
        private const string HandPrefabName            = "OVRHandPrefab";
        private const string ControllerPrefabName      = "OVRControllerPrefab";

        // Caminhos esperados dentro do rig (Meta SDK Core).
        private const string LeftHandAnchorPath        = "TrackingSpace/LeftHandAnchor";
        private const string RightHandAnchorPath       = "TrackingSpace/RightHandAnchor";
        private const string LeftControllerAnchorPath  = "TrackingSpace/LeftHandAnchor/LeftControllerAnchor";
        private const string RightControllerAnchorPath = "TrackingSpace/RightHandAnchor/RightControllerAnchor";

        [MenuItem(MenuPath)]
        public static void SetupXRRig()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                EditorUtility.DisplayDialog("Setup XR Rig",
                    "Nenhuma cena valida carregada.", "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Setup XR Rig (Meta)");

            // 1. Remove a Main Camera, se existir.
            RemoveMainCamera();

            // 2. Instancia OVRCameraRig.
            var rig = InstantiatePrefabIntoScene(CameraRigPrefabName);
            if (rig == null)
            {
                Debug.LogError($"[XRSceneSetup] Nao foi possivel encontrar o prefab '{CameraRigPrefabName}'. " +
                               "Verifique se o Meta XR SDK Core esta instalado.");
                return;
            }
            rig.name = "OVRCameraRig";
            rig.transform.position = Vector3.zero;
            rig.transform.rotation = Quaternion.identity;
            Debug.Log("[XRSceneSetup] OVRCameraRig instanciado.");

            // 3. Adiciona OVRHandPrefab nas duas maos (hand tracking).
            var leftHandAnchor  = rig.transform.Find(LeftHandAnchorPath);
            var rightHandAnchor = rig.transform.Find(RightHandAnchorPath);

            if (leftHandAnchor != null)
                AttachChildPrefab(HandPrefabName, leftHandAnchor, configureAsRight: false);
            else
                Debug.LogWarning($"[XRSceneSetup] '{LeftHandAnchorPath}' nao encontrado no rig.");

            if (rightHandAnchor != null)
                AttachChildPrefab(HandPrefabName, rightHandAnchor, configureAsRight: true);
            else
                Debug.LogWarning($"[XRSceneSetup] '{RightHandAnchorPath}' nao encontrado no rig.");

            // 4. Adiciona OVRControllerPrefab nos anchors de controle.
            var leftCtrlAnchor  = rig.transform.Find(LeftControllerAnchorPath);
            var rightCtrlAnchor = rig.transform.Find(RightControllerAnchorPath);

            if (leftCtrlAnchor != null)
                AttachChildPrefab(ControllerPrefabName, leftCtrlAnchor, configureAsRight: false);
            else
                Debug.LogWarning($"[XRSceneSetup] '{LeftControllerAnchorPath}' nao encontrado.");

            if (rightCtrlAnchor != null)
                AttachChildPrefab(ControllerPrefabName, rightCtrlAnchor, configureAsRight: true);
            else
                Debug.LogWarning($"[XRSceneSetup] '{RightControllerAnchorPath}' nao encontrado.");

            // 5. Configura OVRManager para ControllersAndHands.
            ConfigureHandTrackingSupport(rig);

            // 6. Salva a cena.
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Undo.CollapseUndoOperations(undoGroup);

            Debug.Log("[XRSceneSetup] Concluido. Verifique o rig na hierarquia da cena.");
            EditorUtility.DisplayDialog("Setup XR Rig",
                "OVRCameraRig + Hand Tracking + Controller Tracking adicionados a cena.\n\n" +
                "Lembre-se de ativar OpenXR em Project Settings > XR Plug-in Management.",
                "OK");
        }

        // -----------------------------------------------------------------

        private static void RemoveMainCamera()
        {
            // Procura por GameObject chamado "Main Camera" com tag MainCamera.
            var scene = SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "Main Camera" ||
                    (root.GetComponent<Camera>() != null && root.CompareTag("MainCamera")))
                {
                    Debug.Log($"[XRSceneSetup] Removendo '{root.name}' da cena.");
                    Undo.DestroyObjectImmediate(root);
                    return;
                }
            }
            Debug.Log("[XRSceneSetup] Main Camera nao encontrada (ja removida?).");
        }

        // -----------------------------------------------------------------

        private static GameObject InstantiatePrefabIntoScene(string prefabName)
        {
            string path = FindPrefabPath(prefabName);
            if (string.IsNullOrEmpty(path))
                return null;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogError($"[XRSceneSetup] Falha ao carregar prefab em {path}.");
                return null;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, $"Instantiate {prefabName}");
            return instance;
        }

        private static void AttachChildPrefab(string prefabName, Transform parent, bool configureAsRight)
        {
            string path = FindPrefabPath(prefabName);
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogError($"[XRSceneSetup] Prefab '{prefabName}' nao encontrado.");
                return;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(instance, $"Instantiate {prefabName}");
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale    = Vector3.one;

            // Tenta configurar lado (esquerda/direita) via SerializedObject,
            // varrendo campos comuns em OVRHand / OVRControllerHelper / OVRControllerDriver.
            ConfigureHandedness(instance, configureAsRight);
        }

        // -----------------------------------------------------------------

        /// <summary>
        /// Varre os components do prefab instanciado e ajusta o enum
        /// que define "mao/controle esquerda vs direita".
        /// Tolerante a diferentes nomes de campo entre versoes do Meta SDK.
        /// </summary>
        private static void ConfigureHandedness(GameObject instance, bool right)
        {
            // Convencoes do Meta SDK:
            //   OVRHand.HandType:       HandLeft = 0, HandRight = 1
            //   OVRSkeleton.SkeletonType: HandLeft = 0, HandRight = 1
            //   OVRMesh.MeshType:       HandLeft = 1, HandRight = 2  (NoMesh = 0)
            //   OVRInput.Controller:    LTouch = 0x00000020 (32), RTouch = 0x00000040 (64)
            //   OVRControllerHelper.m_controller: usa OVRInput.Controller.
            int leftEnum  = 0;
            int rightEnum = 1;

            foreach (var comp in instance.GetComponentsInChildren<Component>(true))
            {
                if (comp == null) continue;
                var so = new SerializedObject(comp);
                bool modified = false;

                // Campos enum comuns.
                modified |= TrySetEnum(so, "HandType",     right ? rightEnum : leftEnum);
                modified |= TrySetEnum(so, "m_HandType",   right ? rightEnum : leftEnum);
                modified |= TrySetEnum(so, "SkeletonType", right ? rightEnum : leftEnum);
                modified |= TrySetEnum(so, "m_skeletonType", right ? rightEnum : leftEnum);

                // OVRMesh usa NoMesh=0, HandLeft=1, HandRight=2.
                modified |= TrySetEnum(so, "MeshType",   right ? 2 : 1);
                modified |= TrySetEnum(so, "m_meshType", right ? 2 : 1);

                // OVRControllerHelper.m_controller: OVRInput.Controller (LTouch=32 / RTouch=64).
                modified |= TrySetEnum(so, "m_controller", right ? 64 : 32);
                modified |= TrySetEnum(so, "Controller",   right ? 64 : 32);

                if (modified)
                    so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static bool TrySetEnum(SerializedObject so, string fieldName, int value)
        {
            var prop = so.FindProperty(fieldName);
            if (prop == null) return false;
            if (prop.propertyType == SerializedPropertyType.Enum)
            {
                prop.enumValueIndex = Mathf.Clamp(value, 0, Mathf.Max(0, prop.enumNames.Length - 1));
                return true;
            }
            if (prop.propertyType == SerializedPropertyType.Integer)
            {
                prop.intValue = value;
                return true;
            }
            return false;
        }

        // -----------------------------------------------------------------

        private static void ConfigureHandTrackingSupport(GameObject rig)
        {
            // Procura OVRManager em qualquer filho.
            Component ovrManager = null;
            foreach (var comp in rig.GetComponentsInChildren<Component>(true))
            {
                if (comp == null) continue;
                if (comp.GetType().Name == "OVRManager")
                {
                    ovrManager = comp;
                    break;
                }
            }

            if (ovrManager == null)
            {
                Debug.LogWarning("[XRSceneSetup] OVRManager nao encontrado no rig — pulei configuracao de hand tracking support.");
                return;
            }

            var so = new SerializedObject(ovrManager);
            // OVRManager.HandTrackingSupport enum:
            //   ControllersOnly = 0, ControllersAndHands = 1, HandsOnly = 2
            bool set = TrySetEnum(so, "handTrackingSupport", 1) ||
                       TrySetEnum(so, "m_handTrackingSupport", 1);

            // Garante que hand tracking esta ativado (enum: Default=0, Enabled=1, Disabled=2 em algumas versoes;
            // ou bool em outras — tentamos ambos).
            TrySetEnum(so, "handTrackingFrequency", 1);     // MAX em algumas versoes
            TrySetEnum(so, "m_handTrackingVersion", 2);     // V2

            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log(set
                ? "[XRSceneSetup] OVRManager configurado para Controllers + Hands."
                : "[XRSceneSetup] OVRManager localizado, mas campo 'handTrackingSupport' nao foi encontrado (verifique manualmente).");
        }

        // -----------------------------------------------------------------
        // Add Interaction Rig (menu separado)
        // -----------------------------------------------------------------

        private const string InteractionPrefabName = "OVRInteractionComprehensive";

        [MenuItem("Tools/Detran/Add Interaction Rig")]
        public static void AddInteractionRig()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                EditorUtility.DisplayDialog("Add Interaction Rig", "Nenhuma cena valida carregada.", "OK");
                return;
            }

            // 1. Localiza o OVRCameraRig pelo componente (independe do nome do GameObject).
            GameObject rig = FindGameObjectWithComponent(scene, "OVRCameraRig");
            if (rig == null)
            {
                EditorUtility.DisplayDialog("Add Interaction Rig",
                    "OVRCameraRig nao encontrado na cena. Rode 'Setup XR Rig (Meta)' antes.", "OK");
                return;
            }

            // 2. Ja existe um OVRInteraction sob o rig?
            foreach (var t in rig.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("OVRInteraction"))
                {
                    EditorUtility.DisplayDialog("Add Interaction Rig",
                        $"O rig ja possui '{t.name}'. Nada a fazer.", "OK");
                    return;
                }
            }

            // 3. Instancia o OVRInteractionComprehensive (OVRInteraction + OVRControllers +
            //    OVRHands + OVRControllerHands, tudo num so prefab) como filho do rig.
            string path = FindPrefabPath(InteractionPrefabName);
            if (string.IsNullOrEmpty(path))
            {
                EditorUtility.DisplayDialog("Add Interaction Rig",
                    $"Prefab '{InteractionPrefabName}' nao encontrado. O pacote " +
                    "com.meta.xr.sdk.interaction.ovr esta instalado?", "OK");
                return;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var interaction = (GameObject)PrefabUtility.InstantiatePrefab(prefab, rig.transform);
            Undo.RegisterCreatedObjectUndo(interaction, "Add Interaction Rig");
            interaction.transform.localPosition = Vector3.zero;
            interaction.transform.localRotation = Quaternion.identity;
            interaction.transform.localScale    = Vector3.one;

            // 4. CRUCIAL: religa o OVRCameraRigRef ao OVRCameraRig da cena.
            //    Sem isso o TrackingToWorldTransformerOVR estoura NRE (CameraRig == null).
            int wired = WireCameraRigRefs(rig);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log($"[XRSceneSetup] '{interaction.name}' adicionado sob '{rig.name}' (de {path}). " +
                      $"{wired} OVRCameraRigRef religado(s).");
            EditorUtility.DisplayDialog("Add Interaction Rig",
                $"'{interaction.name}' adicionado como filho de '{rig.name}'.\n" +
                $"{wired} OVRCameraRigRef religado(s) ao OVRCameraRig.\n\n" +
                "Inclui interactors de controle e de mao (ray/poke/grab).",
                "OK");
        }

        // -----------------------------------------------------------------
        // Fix Interaction Rig Reference (menu separado)
        // -----------------------------------------------------------------

        [MenuItem("Tools/Detran/Fix Interaction Rig Reference")]
        public static void FixInteractionRigReference()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                EditorUtility.DisplayDialog("Fix Interaction Rig", "Nenhuma cena valida carregada.", "OK");
                return;
            }

            GameObject rig = FindGameObjectWithComponent(scene, "OVRCameraRig");
            if (rig == null)
            {
                EditorUtility.DisplayDialog("Fix Interaction Rig",
                    "OVRCameraRig nao encontrado na cena.", "OK");
                return;
            }

            int wired    = WireCameraRigRefs(rig);
            int disabled = DisableUnusedLocomotion(rig);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            EditorUtility.DisplayDialog("Fix Interaction Rig",
                $"{wired} OVRCameraRigRef religado(s) ao OVRCameraRig.\n" +
                $"{disabled} componente(s) de locomocao desativado(s) " +
                "(FirstPersonLocomotor / TunnelingEffect — nao usados neste app).\n\n" +
                "Os AssertionException de locomocao devem sumir agora.",
                "OK");
        }

        /// <summary>
        /// Desativa componentes de locomocao do OVRInteractionComprehensive que este
        /// projeto nao usa (e que exigem wiring extra so para nao lancar assert).
        /// Os interactors de poke/grab/ray NAO sao afetados.
        /// </summary>
        private static int DisableUnusedLocomotion(GameObject rig)
        {
            string[] locomotionTypes =
            {
                "FirstPersonLocomotor",
                "TunnelingEffect",
                "LocomotionTurnerInteractor",
                "TeleportInteractor",
            };

            int count = 0;
            foreach (var comp in rig.GetComponentsInChildren<Component>(true))
            {
                if (comp == null) continue;
                string n = comp.GetType().Name;
                bool isLoco = false;
                foreach (var t in locomotionTypes) if (n == t) { isLoco = true; break; }
                if (!isLoco) continue;

                if (comp is Behaviour b && b.enabled)
                {
                    b.enabled = false;
                    EditorUtility.SetDirty(b);
                    count++;
                    Debug.Log($"[XRSceneSetup] Locomocao desativada: {n} em '{comp.gameObject.name}'.");
                }
            }
            return count;
        }

        /// <summary>
        /// Encontra todos os OVRCameraRigRef sob o rig e seta o campo privado
        /// serializado '_ovrCameraRig' para o componente OVRCameraRig da cena.
        /// Retorna quantos foram religados.
        /// </summary>
        private static int WireCameraRigRefs(GameObject rig)
        {
            // Pega o componente OVRCameraRig (esta no proprio root do rig).
            Component cameraRig = null;
            foreach (var c in rig.GetComponents<Component>())
            {
                if (c != null && c.GetType().Name == "OVRCameraRig") { cameraRig = c; break; }
            }
            if (cameraRig == null)
            {
                Debug.LogWarning("[XRSceneSetup] Componente OVRCameraRig nao encontrado no root do rig.");
                return 0;
            }

            int count = 0;
            foreach (var comp in rig.GetComponentsInChildren<Component>(true))
            {
                if (comp == null || comp.GetType().Name != "OVRCameraRigRef") continue;

                var so = new SerializedObject(comp);
                var prop = so.FindProperty("_ovrCameraRig");
                if (prop == null) continue;

                if (prop.objectReferenceValue != (Object)cameraRig)
                {
                    prop.objectReferenceValue = cameraRig;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(comp);
                }
                count++;
            }

            Debug.Log($"[XRSceneSetup] WireCameraRigRefs: {count} OVRCameraRigRef processado(s).");
            return count;
        }

        private static GameObject FindGameObjectWithComponent(UnityEngine.SceneManagement.Scene scene, string componentTypeName)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var comp in root.GetComponentsInChildren<Component>(true))
                {
                    if (comp != null && comp.GetType().Name == componentTypeName)
                        return comp.gameObject;
                }
            }
            return null;
        }

        // -----------------------------------------------------------------

        private static string FindPrefabPath(string prefabName)
        {
            // Busca pelo nome exato em todo o projeto (Assets + Packages).
            string[] guids = AssetDatabase.FindAssets($"{prefabName} t:Prefab");
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == prefabName)
                    return path;
            }
            return null;
        }
    }
}
