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

        /// <summary>
        /// The define lives in Assets/csc.rsp, which git ignores like the SDK itself (public repository): a checkout
        /// without Fusion never gets it and builds offline-only. Never in PlayerSettings, which is committed.
        /// </summary>
        public const string ResponseFile = "Assets/csc.rsp";
        private const string ResponseLine = "-define:" + Define;

        private static bool ResponseHasDefine => File.Exists(ResponseFile) && File.ReadAllLines(ResponseFile).Any(l => l.Trim() == ResponseLine);

        private static void Ensure(bool verbose)
        {
            // Older 0.9.0 work kept the define in PlayerSettings; move it out of the committed settings.
            var target = NamedBuildTarget.Standalone;
            var defines = PlayerSettings.GetScriptingDefineSymbols(target).Split(';').Where(d => d.Length > 0).ToList();
            if (defines.Remove(Define)) PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", defines));
            if (FusionInstalled && !ResponseHasDefine)
            {
                File.AppendAllText(ResponseFile, (File.Exists(ResponseFile) && File.ReadAllText(ResponseFile).Length > 0 ? "\n" : "") + ResponseLine + "\n");
                AssetDatabase.ImportAsset(ResponseFile);
                UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
                Debug.Log("FUNADOS_ONLINE: Photon Fusion encontrado; " + Define + " activado en " + ResponseFile + " (recompilando).");
                return;
            }
            if (!FusionInstalled)
            {
                if (ResponseHasDefine)
                {
                    File.WriteAllLines(ResponseFile, File.ReadAllLines(ResponseFile).Where(l => l.Trim() != ResponseLine));
                    AssetDatabase.ImportAsset(ResponseFile);
                    UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
                }
                if (verbose) Debug.LogWarning("FUNADOS_ONLINE: no se encuentra Photon Fusion 2 en el proyecto. Importa el SDK primero.");
                return;
            }
            EnsurePrefab(verbose);
        }

        public static void EnsurePrefab(bool verbose)
        {
#if FUNADOS_ONLINE
            if (File.Exists(PrefabAsset))
            {
                // Fusion bakes the prefab on import; one created before the weaved scripts existed keeps an empty bake.
                var existing = AssetDatabase.LoadAssetAtPath<Fusion.NetworkObject>(PrefabAsset);
                if (existing && (existing.NetworkedBehaviours == null || existing.NetworkedBehaviours.Length == 0))
                {
                    AssetDatabase.ImportAsset(PrefabAsset, ImportAssetOptions.ForceUpdate);
                    existing = AssetDatabase.LoadAssetAtPath<Fusion.NetworkObject>(PrefabAsset);
                    Debug.Log("FUNADOS_ONLINE: prefab de red horneado de nuevo; comportamientos=" + (existing ? existing.NetworkedBehaviours.Length : -1));
                }
                else if (verbose) Debug.Log("FUNADOS_ONLINE: prefab de red presente y horneado.");
                return;
            }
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
