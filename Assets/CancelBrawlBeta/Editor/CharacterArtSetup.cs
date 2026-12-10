using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CancelBrawl.Beta.Editor
{
    /// <summary>
    /// Imports every model folder in Art/Characters (FBX + "_Albedo" texture) and lists it in the character catalog.
    /// To add a look: drop "Name/Name.fbx" and "Name/Name_Albedo.png" in Art/Characters and add "Name" to a kit's Skins.
    /// </summary>
    public static class CharacterArtSetup
    {
        public const string Root = "Assets/CancelBrawlBeta/Art/Characters";
        public const string CatalogPath = "Assets/CancelBrawlBeta/Data/CharacterArt.asset";

        [MenuItem("Cancel Brawl/Actualizar modelos de personaje")]
        public static void RefreshMenu()
        {
            var settings = AssetDatabase.LoadAssetAtPath<BrawlSettings>("Assets/CancelBrawlBeta/Data/BetaBalance.asset");
            Ensure(settings);
        }

        public static BrawlCharacterArt Ensure(BrawlSettings settings)
        {
            var entries = new List<BrawlCharacterArt.Entry>();
            if (Directory.Exists(Root))
                foreach (string dir in Directory.GetDirectories(Root))
                {
                    string id = Path.GetFileName(dir);
                    string modelPath = $"{Root}/{id}/{id}.fbx", texturePath = $"{Root}/{id}/{id}_Albedo.png";
                    if (!File.Exists(modelPath)) { Debug.LogWarning("CHARACTER_ART sin FBX: " + id); continue; }
                    ConfigureModel(modelPath);
                    if (File.Exists(texturePath)) ConfigureTexture(texturePath);
                    var entry = new BrawlCharacterArt.Entry
                    {
                        id = id,
                        model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath),
                        albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath)
                    };
                    AttachRig(entry);
                    entries.Add(entry);
                }

            var catalog = AssetDatabase.LoadAssetAtPath<BrawlCharacterArt>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<BrawlCharacterArt>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.entries = entries.ToArray();
            EditorUtility.SetDirty(catalog);
            if (settings != null && settings.characterArt != catalog)
            {
                settings.characterArt = catalog;
                EditorUtility.SetDirty(settings);
            }
            foreach (BrawlKit kit in BrawlRoster.Kits)
                foreach (string skin in kit.Skins)
                    if (catalog.Find(skin) == null) Debug.LogWarning($"CHARACTER_ART falta el modelo '{skin}' de {kit.Name}");
            AssetDatabase.SaveAssets();
            Debug.Log("CHARACTER_ART_READY " + entries.Count);
            return catalog;
        }

        private static void ConfigureModel(string path)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer == null) return;
            bool changed = !importer.isReadable || importer.materialImportMode != ModelImporterMaterialImportMode.None
                || importer.importAnimation || importer.animationType != ModelImporterAnimationType.None
                || importer.importCameras || importer.importLights;
            if (!changed) return;
            importer.isReadable = true; // the runtime auto-rig reads the vertices
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false; importer.importLights = false;
            importer.SaveAndReimport();
        }

        public const string RigRoot = "Assets/CancelBrawlBeta/Art/Rigs";
        /// <summary>Look whose Mixamo clips every other humanoid rig reuses when it has no Clips folder of its own (D01).</summary>
        public const string SharedClipsId = "The_Dapper_Tycoon";
        /// <summary>Clips that loop; every other clip plays once or follows a combat clock.</summary>
        private static readonly string[] LoopClips = { "reposo", "correr", "caer" };
        /// <summary>Clips played in the air: their height stays out of the pose because the simulation moves the fighter.</summary>
        private static readonly string[] AirClips = { "saltar", "caer", "aereo", "lanzado" };

        /// <summary>
        /// D01 (Mixamo + Blender): if Art/Rigs/&lt;id&gt;/&lt;id&gt;_Rig.fbx exists, import it as Humanoid and attach the clips in
        /// Art/Rigs/&lt;id&gt;/Clips ("XX_key.fbx" → key). The static model and its GUID stay as they are.
        /// </summary>
        private static void AttachRig(BrawlCharacterArt.Entry entry)
        {
            string folder = $"{RigRoot}/{entry.id}", rigPath = $"{folder}/{entry.id}_Rig.fbx";
            entry.rig = null; entry.rigAlbedo = null; entry.clips = new BrawlCharacterArt.NamedClip[0];
            if (!File.Exists(rigPath)) return;
            ConfigureHumanoid(rigPath, false, null);
            entry.rig = AssetDatabase.LoadAssetAtPath<GameObject>(rigPath);
            // A rig with its own UV layout brings its own texture next to it.
            string rigTexture = $"{folder}/{entry.id}_Albedo.png";
            if (File.Exists(rigTexture))
            {
                ConfigureTexture(rigTexture);
                entry.rigAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(rigTexture);
            }
            var clips = new List<BrawlCharacterArt.NamedClip>();
            // Humanoid clips retarget to any humanoid rig: a look without its own Clips folder borrows the shared set.
            string clipFolder = Directory.Exists(folder + "/Clips") ? folder + "/Clips" : $"{RigRoot}/{SharedClipsId}/Clips";
            if (Directory.Exists(clipFolder))
                foreach (string file in Directory.GetFiles(clipFolder, "*.fbx"))
                {
                    string path = file.Replace('\\', '/'), stem = Path.GetFileNameWithoutExtension(path);
                    string key = stem.Substring(stem.IndexOf('_') + 1).ToLowerInvariant();
                    ConfigureHumanoid(path, true, key);
                    AnimationClip clip = null;
                    foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                        if (asset is AnimationClip candidate && !candidate.name.StartsWith("__preview__")) clip = candidate;
                    if (clip == null) { Debug.LogWarning("CHARACTER_ART clip sin animación: " + path); continue; }
                    clips.Add(new BrawlCharacterArt.NamedClip { name = key, clip = clip });
                }
            entry.clips = clips.ToArray();
            Debug.Log($"CHARACTER_ART_RIG {entry.id}: {clips.Count} clips{(clipFolder.Contains(entry.id) ? "" : " compartidos de " + SharedClipsId)} ({string.Join(", ", clips.ConvertAll(c => c.name))})" +
                      (entry.HasClipRig ? "" : " — falta 'reposo', se usa el auto-rig"));
        }

        private static void ConfigureHumanoid(string path, bool animation, string clipName)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer == null) return;
            bool clipReady = !animation || importer.clipAnimations.Length == 1 && importer.clipAnimations[0].name == clipName;
            if (importer.animationType == ModelImporterAnimationType.Human && importer.importAnimation == animation && clipReady
                && importer.materialImportMode == ModelImporterMaterialImportMode.None) return;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = animation;
            importer.isReadable = false;
            importer.importCameras = false; importer.importLights = false; importer.importBlendShapes = false;
            importer.SaveAndReimport();
            if (!animation) return;
            ModelImporterClipAnimation[] defaults = importer.defaultClipAnimations;
            if (defaults.Length == 0) { Debug.LogWarning("CHARACTER_ART sin toma de animación: " + path); return; }
            ModelImporterClipAnimation clip = defaults[0];
            bool loop = System.Array.IndexOf(LoopClips, clipName) >= 0, air = System.Array.IndexOf(AirClips, clipName) >= 0;
            clip.name = clipName;
            clip.loopTime = loop; clip.loopPose = loop;
            // Root motion is extracted and never applied (Animator.applyRootMotion = false): the simulation moves the
            // fighter, so horizontal travel always leaves the pose. Orientation stays in the pose except for the turn,
            // whose 180° the visual already plays on the whole body. Height stays in the pose on the ground only.
            clip.lockRootPositionXZ = false; clip.keepOriginalPositionXZ = false;
            clip.lockRootRotation = clipName != "girar"; clip.keepOriginalOrientation = true;
            clip.lockRootHeightY = !air; clip.keepOriginalPositionY = true;
            importer.clipAnimations = new[] { clip };
            importer.SaveAndReimport();
        }

        private static void ConfigureTexture(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            // Sharper fighters (10/12/2026): high-quality compression (BC7), trilinear and anisotropic filtering.
            if (importer == null || importer.maxTextureSize == 2048 && importer.sRGBTexture && importer.mipmapEnabled
                && importer.textureCompression == TextureImporterCompression.CompressedHQ && importer.filterMode == FilterMode.Trilinear
                && importer.anisoLevel >= 8) return;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true; importer.mipmapEnabled = true;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.filterMode = FilterMode.Trilinear; importer.anisoLevel = 8;
            importer.SaveAndReimport();
        }
    }
}
