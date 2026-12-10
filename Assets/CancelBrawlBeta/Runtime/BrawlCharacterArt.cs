using System;
using UnityEngine;

namespace CancelBrawl.Beta
{
    /// <summary>Catalog of imported character models (Art/Characters). Filled by the editor builder; read at runtime.</summary>
    [CreateAssetMenu(menuName = "Cancel Brawl/Character art")]
    public sealed class BrawlCharacterArt : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            [Tooltip("Folder name in Art/Characters, referenced from BrawlKit.Skins.")]
            public string id;
            [Tooltip("Imported FBX (static mesh, Read/Write enabled). The rig is generated at runtime.")]
            public GameObject model;
            public Texture2D albedo;
            [Tooltip("Optional humanoid rig (Art/Rigs/<id>/<id>_Rig.fbx, D01: Mixamo + Blender). When set with at least the " +
                     "'reposo' clip, the fighter plays clips instead of the runtime auto-rig.")]
            public GameObject rig;
            [Tooltip("Optional albedo for the rig (Art/Rigs/<id>/<id>_Albedo.png), when its mesh has its own UV layout " +
                     "(e.g. rigged in Meshy from a different remesh). Without it the rig uses 'albedo'.")]
            public Texture2D rigAlbedo;
            public NamedClip[] clips = new NamedClip[0];

            public AnimationClip Clip(string name)
            {
                if (clips == null) return null;
                foreach (NamedClip named in clips)
                    if (named != null && named.name == name && named.clip != null) return named.clip;
                return null;
            }

            public bool HasClipRig => rig != null && Clip(BrawlFighterVisual.IdleClip) != null;
        }

        /// <summary>One animation of a rig, keyed by the state it represents (file "XX_key.fbx" in Art/Rigs/&lt;id&gt;/Clips).</summary>
        [Serializable]
        public sealed class NamedClip
        {
            public string name;
            public AnimationClip clip;
        }

        public Entry[] entries = new Entry[0];

        public Entry Find(string id)
        {
            if (string.IsNullOrEmpty(id) || entries == null) return null;
            foreach (Entry entry in entries)
                if (entry != null && entry.id == id && entry.model != null) return entry;
            return null;
        }
    }
}
