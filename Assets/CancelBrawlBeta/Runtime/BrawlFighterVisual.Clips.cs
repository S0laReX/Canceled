using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace CancelBrawl.Beta
{
    /// <summary>
    /// D01 (Mixamo + Blender): a humanoid rig driven by animation clips. The combat state (<see cref="BrawlPose"/>) picks
    /// the clip; attacks follow <see cref="BrawlPose.AttackProgress"/>, so the data still decide when a hit lands and the
    /// animation only shows it. Whole-body turns, flips, tumbles and the respawn entry stay in <c>ApplyBody</c>.
    /// Clips that are missing fall back to a close one; looks without a rig keep the runtime auto-rig.
    /// </summary>
    public sealed partial class BrawlFighterVisual
    {
        public const string IdleClip = "reposo";

        private enum ClipTiming { Loop, Once, Clock }

        /// <summary>Clip keys in mixer order, each with the key used when that clip is missing.</summary>
        private static readonly string[] ClipKeys =
            { IdleClip, "correr", "frenar", "girar", "saltar", "caer", "aterrizar", "golpe", "ascendente", "fuerte", "aereo", "esquiva", "recibir", "lanzado" };
        private static readonly string[] ClipFallbacks =
            { null, IdleClip, IdleClip, IdleClip, "caer", IdleClip, IdleClip, IdleClip, "golpe", "golpe", "golpe", IdleClip, "lanzado", "recibir" };

        /// <summary>Auto-rig bone index → humanoid bone, so tests and previews read the same joints on both rigs.</summary>
        private static readonly HumanBodyBones[] HumanBones =
        {
            HumanBodyBones.Hips, HumanBodyBones.Chest, HumanBodyBones.Head,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg
        };

        private Animator clipAnimator;
        private PlayableGraph clipGraph;
        private AnimationMixerPlayable clipMixer;
        private AnimationClipPlayable[] clipPlayables;
        private int[] clipSlot;
        private float[] clipWeights, clipTimes;
        private int clipCurrent = -1;
        private float clipStateTime, clipLandTimer;
        private bool clipWasGrounded = true;

        /// <summary>True when this fighter plays clips on a real rig (D01) instead of the runtime auto-rig.</summary>
        public bool UsesClips => clipAnimator != null;
        /// <summary>Key of the clip playing now (null without a clip rig). Read by tests and previews.</summary>
        internal string CurrentClip => clipCurrent >= 0 ? ClipKeys[clipCurrent] : null;

        private bool BuildClipRig(BrawlCharacterArt.Entry entry)
        {
            if (entry == null || !entry.HasClipRig) return false;
            model = Pivot("Model", transform, Vector3.zero);
            GameObject instance = Instantiate(entry.rig, model, false);
            instance.name = "Rig " + SkinName;
            clipAnimator = instance.GetComponent<Animator>();
            if (clipAnimator == null) clipAnimator = instance.AddComponent<Animator>();
            if (clipAnimator.avatar == null || !clipAnimator.avatar.isHuman)
            {
                Debug.LogWarning("BrawlFighterVisual: el rig de " + entry.id + " no tiene avatar Humanoid; se usa el auto-rig");
                clipAnimator = null;
                DisposeObject(model.gameObject); model = null;
                return false;
            }
            clipAnimator.applyRootMotion = false;
            clipAnimator.runtimeAnimatorController = null;
            clipAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Same toon material as the auto-rig path (GDD §11), on every skinned part of the rig.
            Shader shader = ToonShader;
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            foreach (SkinnedMeshRenderer part in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var material = new Material(shader) { name = "Fighter " + SkinName, color = Color.white };
                Texture2D albedo = entry.rigAlbedo != null ? entry.rigAlbedo : entry.albedo;
                if (albedo != null)
                {
                    if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", albedo);
                    material.mainTexture = albedo;
                }
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .28f);
                if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
                materials.Add(material); originalColors.Add(Color.white);
                var shared = new Material[Mathf.Max(1, part.sharedMaterials.Length)];
                for (int i = 0; i < shared.Length; i++) shared[i] = material;
                part.sharedMaterials = shared;
                part.updateWhenOffscreen = false;
                Bounds bounds = part.localBounds; bounds.Expand(1.4f); part.localBounds = bounds; // raised arms and lunges
                renderers.Add(part);
            }

            // One mixer input per available clip; missing keys point at their fallback's input.
            clipGraph = PlayableGraph.Create("Clips " + SkinName);
            clipGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(clipGraph, "Pose", clipAnimator);
            var available = new System.Collections.Generic.List<AnimationClip>();
            clipSlot = new int[ClipKeys.Length];
            for (int k = 0; k < ClipKeys.Length; k++)
            {
                AnimationClip clip = entry.Clip(ClipKeys[k]);
                clipSlot[k] = clip != null ? available.Count : -1;
                if (clip != null) available.Add(clip);
            }
            for (int k = 0; k < ClipKeys.Length; k++)
                for (int guard = 0, key = k; clipSlot[k] < 0 && guard < ClipKeys.Length; guard++)
                {
                    key = System.Array.IndexOf(ClipKeys, ClipFallbacks[key] ?? IdleClip);
                    clipSlot[k] = clipSlot[key];
                }
            clipMixer = AnimationMixerPlayable.Create(clipGraph, available.Count);
            clipPlayables = new AnimationClipPlayable[available.Count];
            clipWeights = new float[available.Count];
            clipTimes = new float[available.Count];
            for (int i = 0; i < available.Count; i++)
            {
                clipPlayables[i] = AnimationClipPlayable.Create(clipGraph, available[i]);
                clipPlayables[i].SetApplyFootIK(true);
                clipGraph.Connect(clipPlayables[i], 0, clipMixer, i);
            }
            output.SetSourcePlayable(clipMixer);
            clipCurrent = -1; clipStateTime = 0; clipLandTimer = 0; clipWasGrounded = true;
            clipWeights[clipSlot[0]] = 1;
            clipMixer.SetInputWeight(clipSlot[0], 1);
            clipGraph.Evaluate(0);
            return true;
        }

        private void AnimateClips(BrawlPose p, bool instant)
        {
            float dt = instant ? 0 : Mathf.Min(Time.deltaTime, .05f);
            if (p.Grounded && !clipWasGrounded) clipLandTimer = .3f;
            clipWasGrounded = p.Grounded;
            clipLandTimer = Mathf.Max(0, clipLandTimer - dt);

            string key = SelectClip(p, clipLandTimer > 0, out ClipTiming timing, out float speed, out float clock);
            int index = System.Array.IndexOf(ClipKeys, key);
            if (index != clipCurrent) { clipCurrent = index; clipStateTime = 0; }
            else clipStateTime += dt;

            int slot = clipSlot[index];
            float length = Mathf.Max(.01f, clipPlayables[slot].GetAnimationClip().length);
            float time = timing == ClipTiming.Clock ? Mathf.Clamp01(clock) * length
                : timing == ClipTiming.Loop ? Mathf.Repeat(clipStateTime * speed, length)
                : Mathf.Min(clipStateTime * speed, length);
            clipTimes[slot] = time;

            // Short cross-fades: snappy for hits and attacks, softer for locomotion.
            float fade = p.Attacking || p.Hurt || p.Dodging ? .05f : .12f;
            for (int i = 0; i < clipWeights.Length; i++)
            {
                float target = i == slot ? 1 : 0;
                clipWeights[i] = instant ? target : Mathf.MoveTowards(clipWeights[i], target, dt / fade);
                clipMixer.SetInputWeight(i, clipWeights[i]);
                clipPlayables[i].SetTime(clipTimes[i]);
            }
            clipGraph.Evaluate(0);
            OverrideClipArms(p);
            model.localScale = Vector3.one;
            Tint(p.Hurt, p.Protected);
        }

        /// <summary>Combat state → clip. Priority: attack, hurt, dodge, recovery, air, landing, braking, turn, run, idle.</summary>
        private static string SelectClip(BrawlPose p, bool landing, out ClipTiming timing, out float speed, out float clock)
        {
            timing = ClipTiming.Once; speed = 1; clock = 0;
            if (p.Attacking)
            {
                timing = ClipTiming.Clock; clock = p.AttackProgress;
                switch (p.Attack)
                {
                    case AttackKind.Basic:
                        if (p.AirAttack) return "aereo";
                        if (p.VerticalAttack > 0) return "ascendente";
                        return p.VerticalAttack < 0 || p.Combo == 2 ? "fuerte" : "golpe";
                    case AttackKind.Heavy:
                        return p.AirAttack ? "aereo" : p.VerticalAttack > 0 ? "ascendente" : "fuerte";
                    case AttackKind.Special:
                        return SpecialClip(p.Special, p.AirAttack);
                    case AttackKind.Super:
                        return SuperClip(p.Super);
                    default:
                        return "fuerte";
                }
            }
            if (p.Hanging) { timing = ClipTiming.Loop; speed = .5f; return "caer"; }
            if (p.Helpless && !p.Grounded) { timing = ClipTiming.Loop; speed = .45f; return "lanzado"; }
            if (p.Hurt) { speed = 1.4f; return p.Tumble != 0 ? "lanzado" : "recibir"; }
            if (p.Dodging) { speed = 2f; return "esquiva"; }
            if (p.Recovering) { speed = 1.2f; return "saltar"; }
            if (!p.Grounded)
            {
                if (p.Flip > 0) { timing = ClipTiming.Clock; clock = 1 - p.Flip; return "saltar"; }
                if (p.VerticalSpeed > .5f) return "saltar";
                timing = ClipTiming.Loop; return "caer";
            }
            if (landing) { speed = 1.5f; return "aterrizar"; }
            if (p.Braking > 0) { timing = ClipTiming.Clock; clock = 1 - p.Braking; return "frenar"; }
            if (p.Turn != 0) { timing = ClipTiming.Clock; clock = 1 - Mathf.Abs(p.Turn); return "girar"; }
            float run = new Vector2(p.LocalVelocity.x, p.LocalVelocity.z).magnitude;
            if (run > .4f) { timing = ClipTiming.Loop; speed = Mathf.Lerp(.7f, 1.3f, Mathf.Clamp01(run / 7f)); return "correr"; }
            timing = ClipTiming.Loop;
            return IdleClip;
        }

        /// <summary>Each special reads as what it does: lunges strike, throws snap, placed objects crouch.</summary>
        private static string SpecialClip(SpecialStyle style, bool air)
        {
            if (air && style != SpecialStyle.Dash) return "aereo";
            switch (style)
            {
                case SpecialStyle.Dash: return "fuerte";
                case SpecialStyle.Emitter: case SpecialStyle.Decoy: case SpecialStyle.Restricted: case SpecialStyle.Probation: return "aterrizar";
                case SpecialStyle.Restore: return "girar";
                case SpecialStyle.Note: case SpecialStyle.TagBurst: return "ascendente";
                default: return "golpe"; // Plate, BounceToken, Card, Coin: a throw
            }
        }

        /// <summary>Supers: wide or rising effects raise the arms, frontal strikes use the heavy blow.</summary>
        private static string SuperClip(SuperStyle style)
        {
            switch (style)
            {
                case SuperStyle.Thrust: case SuperStyle.Corridor: case SuperStyle.Flashes: case SuperStyle.SafeSweep: case SuperStyle.Contracts: return "fuerte";
                case SuperStyle.GroundWave: case SuperStyle.DoubleWave: return "aterrizar";
                default: return "ascendente"; // Fan, Zone, Bubble, TwoBursts, Ring
            }
        }

        /// <summary>After the clip pose: while hanging, both arms point straight up to the edge.</summary>
        private void OverrideClipArms(BrawlPose p)
        {
            if (!p.Hanging || clipAnimator == null) return;
            ReachUp(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm);
            ReachUp(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm);
            ReachUp(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
            ReachUp(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
        }

        private void ReachUp(HumanBodyBones boneId, HumanBodyBones childId)
        {
            Transform bone = clipAnimator.GetBoneTransform(boneId), child = clipAnimator.GetBoneTransform(childId);
            if (bone == null || child == null) return;
            Vector3 dir = child.position - bone.position;
            if (dir.sqrMagnitude < 1e-6f) return;
            bone.rotation = Quaternion.FromToRotation(dir, Vector3.up) * bone.rotation;
        }

        private Quaternion ClipBoneRotation(int bone)
        {
            Transform t = clipAnimator != null && bone >= 0 && bone < HumanBones.Length ? clipAnimator.GetBoneTransform(HumanBones[bone]) : null;
            if (t == null && bone == BrawlAutoRig.Chest && clipAnimator != null) t = clipAnimator.GetBoneTransform(HumanBodyBones.Spine);
            return t != null ? t.localRotation : Quaternion.identity;
        }

        private void ClearClipRig()
        {
            if (clipGraph.IsValid()) clipGraph.Destroy();
            clipAnimator = null; clipPlayables = null; clipWeights = null; clipTimes = null; clipSlot = null; clipCurrent = -1;
        }
    }
}
