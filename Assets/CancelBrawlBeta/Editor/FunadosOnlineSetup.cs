using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace CancelBrawl.Beta.Editor
{
    /// <summary>
    /// Online play (0.9.0): turns FUNADOS_ONLINE on once the Photon Fusion 2 SDK is in the project, and keeps the one
    /// network prefab the host spawns (Resources/Online/BrawlNetMatch). Without the SDK nothing here changes the project.
    /// </summary>
    public static class FunadosOnlineSetup
    {
        public const string Define = "FUNADOS_ONLINE";
        public const string PrefabAsset = "Assets/CancelBrawlBeta/Resources/Online/BrawlNetMatch.prefab";

        public static bool FusionInstalled =>
            AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetType("Fusion.NetworkRunner", false) != null);

        [InitializeOnLoadMethod]
        private static void AutoSetup()
        {
            if (Application.isBatchMode && Environment.GetCommandLineArgs().Contains("-no-online-setup")) return;
            EditorApplication.delayCall += () => Ensure(false);
        }

        [MenuItem("FUNADOS/En línea/Preparar Photon Fusion")]
        public static void SetupMenu() => Ensure(true);

        /// <summary>Batch entry: define on, prefab in place (run twice: the define recompiles the scripts first).</summary>
        public static void SetupBatch() => Ensure(true);

        private static void Ensure(bool verbose)
        {
            var target = NamedBuildTarget.Standalone;
            string defines = PlayerSettings.GetScriptingDefineSymbols(target);
            bool has = defines.Split(';').Contains(Define);
            if (FusionInstalled && !has)
            {
                PlayerSettings.SetScriptingDefineSymbols(target, string.IsNullOrEmpty(defines) ? Define : defines + ";" + Define);
                Debug.Log("FUNADOS_ONLINE: Photon Fusion encontrado; define " + Define + " activado (recompilando).");
                return;
            }
            if (!FusionInstalled)
            {
                if (verbose) Debug.LogWarning("FUNADOS_ONLINE: no se encuentra Photon Fusion 2 en el proyecto. Importa el SDK primero.");
                return;
            }
            EnsurePrefab(verbose);
        }

        public static void EnsurePrefab(bool verbose)
        {
#if FUNADOS_ONLINE
            if (File.Exists(PrefabAsset)) { if (verbose) Debug.Log("FUNADOS_ONLINE: prefab de red presente."); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabAsset));
            var go = new GameObject("BrawlNetMatch");
            go.AddComponent<Fusion.NetworkObject>();
            go.AddComponent<BrawlNetMatch>();
            PrefabUtility.SaveAsPrefabAsset(go, PrefabAsset);
            UnityEngine.Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("FUNADOS_ONLINE: prefab de red creado en " + PrefabAsset);
#endif
        }
    }
}
