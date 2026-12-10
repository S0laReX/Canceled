using System.Collections.Generic;
using UnityEngine;
namespace CancelBrawl.Beta
{
    /// <summary>Straight projectile at a fixed height. Solid geometry stops it unless it still has bounces.</summary>
    public sealed class BrawlProjectile : MonoBehaviour
    {
        private const float Radius = .22f;
        /// <summary>A fighter is hit when its chest point is closer than this to the projectile centre.</summary>
        public const float HitDistance = .8f;
        public const float ChestHeight = .85f;
        private BrawlMatch match;
        private BrawlAttackToken token;
        private Vector3 direction;
        private float remaining, speed, arc;
        private Vector3 arcVelocity;
        /// <summary>Gravity applied to arcing projectiles (Don Monopolio's coin).</summary>
        public const float ArcGravity = 22f;
        public int BouncesLeft { get; private set; }
        public BrawlFighter Source => token?.Source;
        /// <summary>Live projectiles, oldest first (Rolo Directo keeps at most two cards).</summary>
        public static readonly List<BrawlProjectile> Active = new List<BrawlProjectile>();
        private void OnEnable() => Active.Add(this);
        private void OnDisable() => Active.Remove(this);

        /// <summary>Live projectiles of one fighter with a given label, oldest first.</summary>
        public static List<BrawlProjectile> Of(BrawlFighter source, string label)
        {
            var list = new List<BrawlProjectile>();
            foreach (var p in Active) if (p && p.Source == source && p.name == label) list.Add(p);
            return list;
        }

        public static BrawlProjectile Create(BrawlMatch owner, BrawlAttackToken activation, Vector3 position, Vector3 forward, Color color,
            string label, Vector3 scale, float speed = 12, float lifetime = 1.15f, int bounces = 0, float arc = 0)
        {
            var obj = GameObject.CreatePrimitive(bounces > 0 ? PrimitiveType.Cylinder : PrimitiveType.Cube); obj.name = label;
            var collider = obj.GetComponent<Collider>(); collider.enabled = false; Destroy(collider);
            obj.transform.position = position; obj.transform.rotation = Quaternion.LookRotation(forward);
            if (bounces > 0) obj.transform.rotation *= Quaternion.Euler(90, 0, 0);
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = BrawlFeedback.Material(color);
            // Painted icon instead of the bare primitive when the power has one (decree, tag, token, card).
            string icon = BrawlPowerSprites.ForLabel(label);
            if (icon != null && BrawlPowerSprites.Get(icon) != null)
            {
                Destroy(obj.GetComponent<MeshRenderer>()); Destroy(obj.GetComponent<MeshFilter>());
                obj.transform.localScale = Vector3.one;
                float size = label == "Decreto" ? .95f : label == "Etiqueta" ? .55f : label == "Moneda" ? .8f : .65f;
                float spin = label == "Token" || label == "Moneda" ? 300 : label == "Tarjeta" ? (forward.x < 0 ? 520 : -520) : 0;
                BrawlPowerSprites.Attach(obj.transform, icon, size, color, spin, label == "Decreto" ? .05f : 0);
            }
            var projectile = obj.AddComponent<BrawlProjectile>();
            projectile.match = owner; projectile.token = activation; projectile.direction = forward.normalized;
            projectile.speed = speed; projectile.remaining = lifetime; projectile.BouncesLeft = bounces;
            projectile.arc = arc; projectile.arcVelocity = forward.normalized * speed + Vector3.up * arc;
            return projectile;
        }

        // Side view: shots fly through one-way platforms, like the fighters jumping up through them.
        private bool Blocked(Collider[] overlaps)
        {
            foreach (var collider in overlaps) if (!match.IsSideView || !match.Arena.IsOneWay(collider)) return true;
            return false;
        }

        private bool FirstSolid(RaycastHit[] hits, out RaycastHit first)
        {
            first = default; bool found = false;
            foreach (var hit in hits)
            {
                if (match.IsSideView && match.Arena.IsOneWay(hit.collider)) continue;
                if (!found || hit.distance < first.distance) { first = hit; found = true; }
            }
            return found;
        }

        private void FixedUpdate()
        {
            if (!match || token.Source.Eliminated || token.Source.IsRespawning) { Destroy(gameObject); return; }
            if (match.Phase != MatchPhase.Playing) return;
            // A cast omits initial overlaps: a projectile born against a wall must still stop.
            if (Blocked(Physics.OverlapSphere(transform.position, Radius, 1, QueryTriggerInteraction.Ignore)))
            { BrawlFeedback.Burst(transform.position, token.Source.PlayerColor, 3); Destroy(gameObject); return; }
            if (arc > 0)
            {
                arcVelocity.y -= ArcGravity * Time.fixedDeltaTime;
                direction = arcVelocity.normalized; speed = arcVelocity.magnitude;
            }
            float distance = speed * Time.fixedDeltaTime;
            Vector3 next = transform.position + direction * distance;
            if (FirstSolid(Physics.SphereCastAll(transform.position, Radius, direction, distance, 1, QueryTriggerInteraction.Ignore), out RaycastHit hit))
            {
                BrawlFeedback.Burst(hit.point, token.Source.PlayerColor, 3);
                // Bounce stays at the same height so its route remains readable from the camera.
                Vector3 reflected = Vector3.Reflect(direction, hit.normal); reflected.y = 0;
                if (BouncesLeft <= 0 || reflected.sqrMagnitude < .01f) { Destroy(gameObject); return; }
                Vector3 contact = transform.position + direction * Mathf.Max(0, hit.distance - .02f);
                BouncesLeft--; direction = reflected.normalized;
                next = contact + direction * Mathf.Max(0, distance - hit.distance);
                BrawlFeedback.Sound("bounce");
            }
            transform.position = next;
            if (BrawlTrap.BreakNear(token.Source, transform.position, Radius)) { Destroy(gameObject); return; }
            foreach (var fighter in match.Fighters)
            {
                if (fighter == token.Source || fighter.Eliminated || fighter.IsRespawning) continue;
                if (Vector3.Distance(fighter.transform.position + Vector3.up * ChestHeight, transform.position) < HitDistance && token.Hit(fighter, direction))
                { Destroy(gameObject); return; }
            }
            remaining -= Time.fixedDeltaTime;
            if (remaining <= 0) Destroy(gameObject);
        }
    }
}
