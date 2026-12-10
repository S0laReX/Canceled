using System.Collections.Generic;
using UnityEngine;

namespace CancelBrawl.Beta
{
    /// <summary>
    /// Announced bands that fire in order from one activation (GDD 2.0 §8.2):
    /// Vera Cláusula's "Salida por acuerdo" (both sides: floor level, then mid height) and Rolo Directo's
    /// "Debate amañado" (a rectangle in front, two waves with a visible pause). Every band and its height are shown
    /// from the start; a bar over each one counts down to it. One token: a fighter is hit at most once per activation.
    /// A band tests the fighter's feet (root), so "jump the first, land before the second" is exact.
    /// </summary>
    public sealed class BrawlWaves : BrawlHazard
    {
        public struct Band
        {
            /// <summary>Seconds after the cast; horizontal window from the caster (front, or both sides); feet window from the caster's feet.</summary>
            public float At, Near, Far, Bottom, Top;
            public bool BothSides;
            public string Name;
        }

        private Band[] bands;
        private readonly List<BrawlSideTelegraph> cues = new List<BrawlSideTelegraph>();
        private Vector3 facing;
        private float elapsed, reach;
        public int Fired { get; private set; }
        public float Elapsed => elapsed;
        public override float Radius => reach;
        public IReadOnlyList<Band> Bands => bands;

        /// <summary>Removes the waves of an activation that has not fired any band yet (its caster was interrupted).</summary>
        public static int CancelFor(BrawlAttackToken activation)
        {
            int removed = 0;
            for (int i = Active.Count - 1; i >= 0; i--)
                if (Active[i] is BrawlWaves waves && waves.token == activation && waves.Fired == 0)
                { waves.gameObject.SetActive(false); Destroy(waves.gameObject); removed++; }
            return removed;
        }

        /// <summary>Supers resolved by announced bands.</summary>
        public static bool Uses(SuperStyle style) => style == SuperStyle.TwoBursts || style == SuperStyle.DoubleWave
            || style == SuperStyle.Ring || style == SuperStyle.Corridor || style == SuperStyle.Flashes || style == SuperStyle.Thrust || style == SuperStyle.Contracts;

        public static Band[] For(BrawlKit kit, float windup, float active)
        {
            float r = kit.SuperRange, h = kit.SuperHeight;
            switch (kit.Super)
            {
                case SuperStyle.Ring:
                    // Gloria Bis: a low ring of sound that expands to both sides in three steps; height avoids it.
                    return new[]
                    {
                        new Band { At = windup, Near = .5f, Far = r * .36f, Bottom = -.4f, Top = h, BothSides = true, Name = "Ovación: primera fila" },
                        new Band { At = windup + active * .45f, Near = r * .33f, Far = r * .68f, Bottom = -.4f, Top = h, BothSides = true, Name = "Ovación: platea" },
                        new Band { At = windup + active * .9f, Near = r * .65f, Far = r, Bottom = -.4f, Top = h, BothSides = true, Name = "Ovación: gallinero" },
                    };
                case SuperStyle.Corridor:
                    // El Moderador: two panels mark a corridor in front and sweep it once.
                    return new[] { new Band { At = windup, Near = .5f, Far = r, Bottom = -.4f, Top = h, Name = "Archivo definitivo" } };
                case SuperStyle.Flashes:
                    // Gala Causa: three flash points in front, in announced order, with gaps between them.
                    return new[]
                    {
                        new Band { At = windup, Near = .9f, Far = r * .36f, Bottom = -.4f, Top = h, Name = "Flash 1" },
                        new Band { At = windup + active * .5f, Near = r * .46f, Far = r * .68f, Bottom = -.4f, Top = h, Name = "Flash 2" },
                        new Band { At = windup + active, Near = r * .78f, Far = r, Bottom = -.4f, Top = h, Name = "Flash 3" },
                    };
                case SuperStyle.Contracts:
                    // Don Monopolio: a wide sector in front, long warning, contracts rain once; behind him is safe.
                    return new[] { new Band { At = windup, Near = .7f, Far = r, Bottom = -.4f, Top = h, Name = "Compra del entorno" } };
                case SuperStyle.Thrust:
                    // Don Íñigo: one long, low thrust; jumping over it or standing behind him is safe.
                    return new[] { new Band { At = windup, Near = .5f, Far = r, Bottom = -.4f, Top = h, Name = "Cuestión de linaje" } };
            }
            if (kit.Super == SuperStyle.TwoBursts)
                return new[]
                {
                    new Band { At = windup, Near = .6f, Far = kit.SuperRange, Bottom = -.4f, Top = .5f, BothSides = true, Name = "Ráfaga a ras de suelo" },
                    new Band { At = windup + active * .85f, Near = .6f, Far = kit.SuperRange, Bottom = .6f, Top = kit.SuperHeight, BothSides = true, Name = "Ráfaga a media altura" },
                };
            return new[]
            {
                new Band { At = windup, Near = .8f, Far = kit.SuperRange, Bottom = -.4f, Top = kit.SuperHeight, Name = "Primera oleada" },
                new Band { At = windup + active * .9f, Near = .8f, Far = kit.SuperRange, Bottom = -.4f, Top = kit.SuperHeight, Name = "Segunda oleada" },
            };
        }

        public static BrawlWaves Create(BrawlMatch owner, BrawlAttackToken activation, Vector3 origin, Vector3 facing, Band[] bands)
        {
            var obj = new GameObject(activation.Source.Kit.SuperName);
            obj.transform.position = origin;
            var waves = obj.AddComponent<BrawlWaves>();
            waves.match = owner; waves.token = activation; waves.bands = bands;
            waves.facing = owner.IsSideView ? new Vector3(facing.x < 0 ? -1 : 1, 0, 0) : Vector3.ProjectOnPlane(facing, Vector3.up).normalized;
            float sign = waves.facing.x < 0 ? -1 : 1;
            foreach (var band in bands)
            {
                waves.reach = Mathf.Max(waves.reach, band.Far);
                if (owner.IsSideView)
                    waves.cues.Add(BrawlSideTelegraph.Band(owner, obj.transform, band.Near, band.Far, band.Bottom, band.Top, band.BothSides, sign, band.At, band.Name));
                else BrawlFeedback.Warning(origin, band.Far, band.Top, band.At, activation.Source.PlayerColor, band.BothSides ? Vector3.zero : waves.facing, band.BothSides ? 360 : 60);
            }
            return waves;
        }

        /// <summary>True when a fighter whose feet are at <paramref name="feet"/> is inside the band.</summary>
        public bool Inside(Band band, Vector3 feet)
        {
            Vector3 origin = transform.position;
            float dy = feet.y - origin.y;
            if (dy < band.Bottom || dy > band.Top) return false;
            Vector3 flat = Vector3.ProjectOnPlane(feet - origin, Vector3.up);
            float along = Vector3.Dot(flat, facing), across = (flat - facing * along).magnitude;
            if (!match.IsSideView && across > 1.5f) return false;
            float distance = band.BothSides ? Mathf.Abs(along) : along;
            float half = BrawlMoveData.HurtboxHalfWidth;
            return distance + half >= band.Near && distance - half <= band.Far;
        }

        private void FixedUpdate()
        {
            if (OwnerGone) { Destroy(gameObject); return; }
            if (match.Phase != MatchPhase.Playing) return;
            elapsed += Time.fixedDeltaTime;
            while (Fired < bands.Length && elapsed >= bands[Fired].At)
            {
                Fire(bands[Fired]);
                if (Fired < cues.Count && cues[Fired]) Destroy(cues[Fired].gameObject);
                Fired++;
            }
            if (Fired >= bands.Length) Destroy(gameObject);
        }

        private void Fire(Band band)
        {
            foreach (var fighter in match.Fighters)
            {
                if (!Valid(fighter, Owner) || !Inside(band, fighter.transform.position)) continue;
                Vector3 away = Vector3.ProjectOnPlane(fighter.transform.position - transform.position, Vector3.up);
                token.Hit(fighter, band.BothSides && away.sqrMagnitude > .0001f ? away.normalized : facing);
            }
            float sign = facing.x < 0 ? -1 : 1, mid = (band.Near + band.Far) * .5f, height = (band.Bottom + band.Top) * .5f + .3f;
            foreach (float side in band.BothSides ? new[] { -1f, 1f } : new[] { sign })
            {
                Vector3 point = transform.position + new Vector3(side * mid, height, 0);
                if (BrawlImpactFx.Instance) BrawlImpactFx.Instance.Impact(point, Owner.PlayerColor, ImpactTier.Super, Vector3.up);
                else BrawlFeedback.Burst(point, Owner.PlayerColor, 6);
                BrawlPowerSprites.Burst(BrawlPowerSprites.ForSuper(Owner.Kit.Super), point, 1f, Owner.PlayerColor, 3, 2.4f, .6f,
                    Owner.Kit.Super == SuperStyle.Thrust || Owner.Kit.Super == SuperStyle.Corridor ? facing * side : Vector3.up);
            }
            BrawlAudio.Play("super", Owner.CharacterIndex, Owner.PlayerIndex);
            match.Shake(.25f);
        }
    }
}
