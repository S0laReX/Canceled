using System.Collections.Generic;
using UnityEngine;

namespace CancelBrawl.Beta
{
    /// <summary>Persistent attack volumes. Spawn selection avoids them (GDD §4).</summary>
    public abstract class BrawlHazard : MonoBehaviour
    {
        public static readonly List<BrawlHazard> Active = new List<BrawlHazard>();
        protected BrawlMatch match;
        protected BrawlAttackToken token;
        public BrawlFighter Owner => token?.Source;
        public abstract float Radius { get; }
        protected virtual void OnEnable() => Active.Add(this);
        protected virtual void OnDisable() => Active.Remove(this);
        protected bool OwnerGone => !match || token == null || token.Source == null || token.Source.Eliminated || token.Source.IsRespawning;

        protected static bool Valid(BrawlFighter fighter, BrawlFighter owner) =>
            fighter != null && fighter != owner && !fighter.Eliminated && !fighter.IsRespawning;
    }

    /// <summary>
    /// Announced area that resolves after a delay: Lola's "Viralización masiva" (cylinder on the floor)
    /// and Cripto King's "Burbuja especulativa" (sphere that grows, then bursts).
    /// </summary>
    public sealed class BrawlZone : BrawlHazard
    {
        private float radius, height, delay, elapsed;
        private bool sphere;
        private Transform visual;
        /// <summary>Extra reach added to the announced radius when resolving.</summary>
        public const float Tolerance = .3f;
        /// <summary>Cylinder zones also catch fighters standing this far below their base.</summary>
        public const float BelowTolerance = .6f;
        public override float Radius => radius;
        public bool IsSphere => sphere;

        /// <summary>Removes zones of an activation that has not resolved yet (its caster was interrupted).</summary>
        public static int CancelFor(BrawlAttackToken activation)
        {
            int removed = 0;
            for (int i = Active.Count - 1; i >= 0; i--)
                if (Active[i] is BrawlZone zone && zone.token == activation && zone.elapsed < zone.delay)
                { zone.gameObject.SetActive(false); Destroy(zone.gameObject); removed++; }
            return removed;
        }
        public float HitRadius => radius + Tolerance;

        /// <summary>Removes the pending zones with this name cast by one fighter (El Moderador keeps only one area).</summary>
        public static void ClearOwner(BrawlFighter owner, string name)
        {
            for (int i = Active.Count - 1; i >= 0; i--)
                if (Active[i] is BrawlZone zone && zone.Owner == owner && zone.name == name)
                { zone.gameObject.SetActive(false); Destroy(zone.gameObject); }
        }
        public float Height => height;
        public float Remaining => Mathf.Max(0, delay - elapsed);

        public static BrawlZone Create(BrawlMatch owner, BrawlAttackToken activation, Vector3 center, float radius, float height, float delay, bool sphere)
        {
            var obj = new GameObject(sphere ? "Burbuja especulativa" : "Zona viral");
            obj.transform.position = center;
            var zone = obj.AddComponent<BrawlZone>();
            zone.match = owner; zone.token = activation; zone.radius = radius; zone.height = height; zone.delay = delay; zone.sphere = sphere;
            Color color = activation.Source.PlayerColor;
            if (owner.IsSideView)
                BrawlSideTelegraph.Zone(owner,obj.transform,radius,height,delay,sphere);
            else if (sphere)
            {
                zone.visual = new GameObject("Contorno").transform; zone.visual.SetParent(obj.transform, false);
                BrawlFeedback.Circle(zone.visual, 1, color, Quaternion.identity, .05f);
                BrawlFeedback.Circle(zone.visual, 1, color, Quaternion.Euler(90, 0, 0), .05f);
                BrawlFeedback.Circle(zone.visual, 1, color, Quaternion.Euler(90, 90, 0), .05f);
                zone.visual.localScale = Vector3.one * .3f;
                // Floor footprint shows where the burst reaches even while the sphere is small.
                BrawlFeedback.Warning(BrawlFeedback.FloorBelow(center), radius, 0, delay, color, Vector3.zero, 360);
            }
            else BrawlFeedback.Warning(center, radius, height, delay, color, Vector3.zero, 360);
            return zone;
        }

        private void FixedUpdate()
        {
            if (OwnerGone) { Destroy(gameObject); return; }
            if (match.Phase != MatchPhase.Playing) return;
            elapsed += Time.fixedDeltaTime;
            if (visual) visual.localScale = Vector3.one * Mathf.Lerp(.3f, radius, Mathf.Clamp01(elapsed / delay));
            if (elapsed < delay) return;
            foreach (var fighter in match.Fighters)
            {
                if (!Valid(fighter, Owner)) continue;
                Vector3 chest = fighter.transform.position + Vector3.up * BrawlProjectile.ChestHeight;
                Vector3 flat = Vector3.ProjectOnPlane(chest - transform.position, Vector3.up);
                float dy = fighter.transform.position.y - transform.position.y;
                bool inside = sphere ? (chest - transform.position).magnitude <= HitRadius
                                     : flat.magnitude <= HitRadius && dy > -BelowTolerance && dy < height;
                if (inside) token.Hit(fighter, flat.sqrMagnitude > .01f ? flat.normalized : Owner.Facing);
            }
            if (BrawlImpactFx.Instance) BrawlImpactFx.Instance.Impact(transform.position + Vector3.up * .6f, Owner.PlayerColor, ImpactTier.Super, Vector3.up);
            bool special = name == BrawlFighter.RestrictedLabel;
            BrawlPowerSprites.Burst(special ? "Prohibido" : BrawlPowerSprites.ForSuper(Owner.Kit.Super), transform.position + Vector3.up * (sphere ? 0 : .9f),
                special ? .8f : 1.1f, Owner.PlayerColor, special ? 2 : 5, 3.2f, .65f);
            if (special) { BrawlFeedback.Sound("hit-heavy"); Destroy(gameObject); return; }
            BrawlAudio.Play("super", Owner.CharacterIndex, Owner.PlayerIndex);
            match.Shake(.35f);
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Tío Antena's "Interferencia": one active emitter that launches the first valid rival upward.
    /// Vera Cláusula's "Periodo de prueba" (GDD 2.0 §8.2): a small rectangle on the floor that, once armed, fires a
    /// single sideways burst of papers at the first rival inside it. One per owner; any rival hit or projectile breaks it.
    /// </summary>
    public sealed class BrawlTrap : BrawlHazard
    {
        public const float Lifetime = 7f, ArmTime = .35f, TriggerRadius = 1.15f;
        /// <summary>Vertical window, relative to the emitter base, in which a fighter's root triggers it.</summary>
        public const float BelowReach = .4f, AboveReach = 1.3f;
        /// <summary>Probation rectangle: half width, arming time (the warning), lifetime.</summary>
        public const float ProbationHalfWidth = 1.2f, ProbationArmTime = .45f, ProbationLifetime = 8f;
        private float age, halfWidth = ProbationHalfWidth, lifetime = ProbationLifetime, armTime = ProbationArmTime;
        /// <summary>Gala Causa's cutout: a narrow, short-lived probation-style trap.</summary>
        public const float DecoyHalfWidth = .7f, DecoyArmTime = .3f, DecoyLifetime = 4.5f;
        public bool Decoy { get; private set; }
        public float HalfWidth => halfWidth;
        private Transform pulse;
        private Renderer stack;
        private Color ownerColor;
        private bool lit;
        public bool Probation { get; private set; }
        public bool Destructible => Probation;
        public bool Broken { get; private set; }
        public override float Radius => Probation ? halfWidth : TriggerRadius;
        public bool Armed => age >= (Probation ? armTime : ArmTime);

        public static BrawlTrap CreateProbation(BrawlMatch owner, BrawlAttackToken activation, Vector3 floor)
        {
            var obj = new GameObject("Periodo de prueba");
            obj.transform.position = floor;
            var trap = obj.AddComponent<BrawlTrap>();
            trap.match = owner; trap.token = activation; trap.Probation = true;
            trap.ownerColor = activation.Source.PlayerColor;
            // A low stack of forms marks the whole width; grey while it arms, the owner's colour once armed.
            var paper = GameObject.CreatePrimitive(PrimitiveType.Cube); paper.name = "Formularios";
            Object.Destroy(paper.GetComponent<Collider>());
            paper.transform.SetParent(obj.transform, false); paper.transform.localPosition = Vector3.up * .07f;
            paper.transform.localScale = new Vector3(ProbationHalfWidth * 2, .14f, .7f);
            trap.stack = paper.GetComponent<Renderer>(); trap.stack.sharedMaterial = BrawlFeedback.Material(new Color(.55f, .56f, .6f));
            foreach (int side in new[] { -1, 1 })
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube); post.name = "Marca";
                Object.Destroy(post.GetComponent<Collider>());
                post.transform.SetParent(obj.transform, false); post.transform.localPosition = new Vector3(side * ProbationHalfWidth, .3f, 0);
                post.transform.localScale = new Vector3(.08f, .6f, .08f);
                post.GetComponent<Renderer>().sharedMaterial = BrawlFeedback.Material(trap.ownerColor);
            }
            var icon = BrawlPowerSprites.Attach(obj.transform, "Formularios", .7f, trap.ownerColor, 0, .06f);
            if (icon) icon.localPosition = new Vector3(0, .85f, -.3f);
            return trap;
        }

        /// <summary>
        /// Gala Causa's "Foto de archivo" (GDD 2.0 §8.10): a destructible cutout. A weak projectile that reaches it is
        /// stopped (and breaks it); once armed, the first rival that walks into it gets a single flash pop.
        /// </summary>
        public static BrawlTrap CreateDecoy(BrawlMatch owner, BrawlAttackToken activation, Vector3 floor)
        {
            var obj = new GameObject("Foto de archivo");
            obj.transform.position = floor;
            var trap = obj.AddComponent<BrawlTrap>();
            trap.match = owner; trap.token = activation; trap.Probation = true; trap.Decoy = true;
            trap.halfWidth = DecoyHalfWidth; trap.armTime = DecoyArmTime; trap.lifetime = DecoyLifetime;
            trap.ownerColor = activation.Source.PlayerColor;
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube); board.name = "Recorte";
            Object.Destroy(board.GetComponent<Collider>());
            board.transform.SetParent(obj.transform, false); board.transform.localPosition = Vector3.up * .85f;
            board.transform.localScale = new Vector3(DecoyHalfWidth * 1.6f, 1.6f, .06f);
            trap.stack = board.GetComponent<Renderer>(); trap.stack.sharedMaterial = BrawlFeedback.Material(new Color(.55f, .56f, .6f));
            var frame = GameObject.CreatePrimitive(PrimitiveType.Cube); frame.name = "Marco";
            Object.Destroy(frame.GetComponent<Collider>());
            frame.transform.SetParent(obj.transform, false); frame.transform.localPosition = new Vector3(0, .85f, .04f);
            frame.transform.localScale = new Vector3(DecoyHalfWidth * 1.8f, 1.8f, .03f);
            frame.GetComponent<Renderer>().sharedMaterial = BrawlFeedback.Material(new Color(.95f, .95f, .97f));
            var stand = GameObject.CreatePrimitive(PrimitiveType.Cube); stand.name = "Soporte";
            Object.Destroy(stand.GetComponent<Collider>());
            stand.transform.SetParent(obj.transform, false); stand.transform.localPosition = new Vector3(0, .05f, 0);
            stand.transform.localScale = new Vector3(DecoyHalfWidth * 2, .1f, .4f);
            stand.GetComponent<Renderer>().sharedMaterial = BrawlFeedback.Material(trap.ownerColor);
            var photo = BrawlPowerSprites.Attach(obj.transform, "Foto", 1.45f, trap.ownerColor);
            if (photo) photo.localPosition = new Vector3(0, .85f, -.12f);
            return trap;
        }

        /// <summary>A rival's hit or projectile destroys it (counterplay: break it from range).</summary>
        public void Break()
        {
            if (Broken || !Destructible) return;
            Broken = true;
            BrawlFeedback.Burst(transform.position + Vector3.up * .3f, new Color(.92f, .93f, .95f), 6);
            BrawlFeedback.Sound("bounce");
            Destroy(gameObject);
        }

        /// <summary>Breaks every rival probation trap whose stack is inside a side-view hit box.</summary>
        public static void BreakInBox(BrawlFighter attacker, MoveBox box, Vector2 root, float facingSign)
        {
            for (int i = Active.Count - 1; i >= 0; i--)
                if (Active[i] is BrawlTrap trap && trap.Destructible && trap.Owner != attacker)
                {
                    Vector2 at = new Vector2(trap.transform.position.x, trap.transform.position.y);
                    // Nearest point of the stack to the attacker, so a swing at its edge counts.
                    at.x = Mathf.Clamp(root.x, at.x - trap.halfWidth, at.x + trap.halfWidth);
                    if (BrawlMoveData.Overlaps(box, root, facingSign, at)) trap.Break();
                }
        }

        /// <summary>Breaks a rival probation trap that a projectile reaches.</summary>
        public static bool BreakNear(BrawlFighter source, Vector3 point, float reach)
        {
            for (int i = Active.Count - 1; i >= 0; i--)
                if (Active[i] is BrawlTrap trap && trap.Destructible && trap.Owner != source)
                {
                    Vector3 d = point - trap.transform.position;
                    if (Mathf.Abs(d.x) <= trap.halfWidth + reach * .5f && d.y > -.2f && d.y < (trap.Decoy ? 1.8f : 1.2f) && Mathf.Abs(d.z) < 1.5f) { trap.Break(); return true; }
                }
            return false;
        }

        public static BrawlTrap Create(BrawlMatch owner, BrawlAttackToken activation, Vector3 floor)
        {
            var obj = new GameObject("Emisor de interferencia");
            obj.transform.position = floor;
            var trap = obj.AddComponent<BrawlTrap>();
            trap.match = owner; trap.token = activation;
            Color color = activation.Source.PlayerColor;
            var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder); post.name = "Antena";
            Object.Destroy(post.GetComponent<Collider>());
            post.transform.SetParent(obj.transform, false); post.transform.localPosition = Vector3.up * .45f; post.transform.localScale = new Vector3(.12f, .45f, .12f);
            post.GetComponent<Renderer>().sharedMaterial = BrawlFeedback.Material(new Color(.75f, .78f, .82f));
            var tip = GameObject.CreatePrimitive(PrimitiveType.Sphere); tip.name = "Señal";
            Object.Destroy(tip.GetComponent<Collider>());
            tip.transform.SetParent(obj.transform, false); tip.transform.localPosition = Vector3.up * .95f; tip.transform.localScale = Vector3.one * .26f;
            tip.GetComponent<Renderer>().sharedMaterial = BrawlFeedback.Material(color);
            BrawlFeedback.Circle(obj.transform, TriggerRadius, color, Quaternion.identity, .05f, .04f);
            trap.pulse = new GameObject("Pulso").transform; trap.pulse.SetParent(obj.transform, false);
            BrawlFeedback.Circle(trap.pulse, 1, color, Quaternion.identity, .03f, .05f);
            var signal = BrawlPowerSprites.Attach(obj.transform, "Senal", .55f, color, 0, .05f);
            if (signal) signal.localPosition = new Vector3(0, 1.45f, -.2f);
            return trap;
        }

        private void FixedUpdate()
        {
            if (OwnerGone) { Destroy(gameObject); return; }
            if (match.Phase != MatchPhase.Playing) return;
            age += Time.fixedDeltaTime;
            if (pulse) pulse.localScale = Vector3.one * (TriggerRadius * Mathf.Repeat(age * 1.4f, 1f));
            if (age >= (Probation ? lifetime : Lifetime)) { Destroy(gameObject); return; }
            if (!Armed) return;
            if (Probation) { ProbationStep(); return; }
            foreach (var fighter in match.Fighters)
            {
                if (!Valid(fighter, Owner)) continue;
                Vector3 flat = Vector3.ProjectOnPlane(fighter.transform.position - transform.position, Vector3.up);
                float dy = fighter.transform.position.y - transform.position.y;
                if (flat.magnitude > TriggerRadius || dy < -BelowReach || dy > AboveReach) continue;
                if (!token.Hit(fighter, flat.sqrMagnitude > .01f ? flat.normalized : Owner.Facing)) continue;
                if (BrawlImpactFx.Instance) BrawlImpactFx.Instance.Impact(transform.position + Vector3.up, Owner.PlayerColor, ImpactTier.Strong, Vector3.up);
                Destroy(gameObject);
                return;
            }
        }

        private void ProbationStep()
        {
            if (!lit && stack) { stack.sharedMaterial = BrawlFeedback.Material(ownerColor); lit = true; }
            foreach (var fighter in match.Fighters)
            {
                if (!Valid(fighter, Owner)) continue;
                Vector3 d = fighter.transform.position - transform.position;
                bool inside = (match.IsSideView ? Mathf.Abs(d.x) - BrawlMoveData.HurtboxHalfWidth <= halfWidth
                                                : Vector3.ProjectOnPlane(d, Vector3.up).magnitude <= halfWidth + .3f)
                              && d.y > -BelowReach && d.y < AboveReach;
                if (!inside) continue;
                // The burst pushes away from the middle of the rectangle: one single burst, then the trap is spent.
                Vector3 away = Vector3.ProjectOnPlane(d, Vector3.up);
                if (!token.Hit(fighter, away.sqrMagnitude > .01f ? away.normalized : Owner.Facing)) continue;
                if (BrawlImpactFx.Instance) BrawlImpactFx.Instance.Impact(transform.position + Vector3.up * .6f, Owner.PlayerColor, ImpactTier.Strong, Vector3.up);
                else BrawlFeedback.Burst(transform.position + Vector3.up * .6f, new Color(.92f, .93f, .95f), 8);
                Destroy(gameObject);
                return;
            }
        }
    }
}
