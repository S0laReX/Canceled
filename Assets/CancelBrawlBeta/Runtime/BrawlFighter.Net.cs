using UnityEngine;

namespace CancelBrawl.Beta
{
    /// <summary>Online play (0.9.0): host snapshot of a fighter and the client-side correction toward it.</summary>
    public sealed partial class BrawlFighter
    {
        /// <summary>Counts attack starts; a client starts its copy of an attack when the host's count moves.</summary>
        public int AttackSerial { get; private set; }
        /// <summary>Held part of the command in use (sticks, fast fall): what the host shares with client mirrors.</summary>
        internal BrawlCommand HeldCommand => new BrawlCommand { Move = command.Move, Aim = command.Aim, FastFall = command.FastFall };

        internal NetFighterState CaptureNet()
        {
            Vector3 p = transform.position;
            int flags = (Grounded ? NetFighterState.Grounded : 0) | (hanging ? NetFighterState.Hanging : 0) | (helpless ? NetFighterState.Helpless : 0) |
                        (recoveryUsed ? NetFighterState.RecoveryUsed : 0) | (airDodgeUsed ? NetFighterState.AirDodgeUsed : 0) |
                        (attacking ? NetFighterState.Attacking : 0) | (IsRespawning ? NetFighterState.Respawning : 0) |
                        (AttackAirborne ? NetFighterState.AirAttack : 0) | (attackConnected ? NetFighterState.Connected : 0) |
                        (launchTumbles ? NetFighterState.Tumbles : 0) | (gameObject.activeSelf ? NetFighterState.Active : 0);
            return new NetFighterState
            {
                PX = p.x, PY = p.y, PZ = p.z, VX = velocity.x, VY = velocity.y, VZ = velocity.z, FX = Facing.x, FZ = Facing.z,
                Damage = Damage, Meter = Meter, Stun = stun, LaunchCarry = launchCarry, Protection = protection, HitPause = hitPause, Dodge = dodgeRemaining,
                LandLag = landLag, RecoveryTimer = recoveryTimer, HoverTimer = hoverTimer, AttackTime = attackTime,
                Respawn = RespawnRemaining, Dealt = TotalDamageDealt, LedgeX = ledgeX, LedgeSign = ledgeSign,
                Stocks = Stocks, Place = Place, KOs = KOs, SelfDestructs = SelfDestructs, Jumps = jumps, Combo = combo,
                AttackSerial = AttackSerial, AttackKind = (int)attack.Kind, AttackVertical = AttackVertical,
                SideMove = CurrentSideMove.HasValue ? (int)CurrentSideMove.Value : -1, Flags = flags,
                LastAttacker = LastAttacker != null ? LastAttacker.PlayerIndex : -1
            };
        }

        /// <summary>
        /// Client mirror: snap to the host's step. Hits, swings and projectiles keep coming from the local copy of the
        /// simulation (so effects play once); only what the local copy could not know is replayed here as a cue.
        /// </summary>
        internal void ApplyNet(in NetFighterState s, bool local = false)
        {
            if (Eliminated) return;
            bool hostRespawning = s.Has(NetFighterState.Respawning);
            if (IsRespawning && !hostRespawning) RespawnAt(new Vector3(s.PX, s.PY, s.PZ), s.Protection > 0);
            if (hostRespawning)
            {
                // The mirror's own respawn timer may run out first: stay hidden until the host brings the fighter back.
                if (!IsRespawning) { IsRespawning = true; visual.gameObject.SetActive(false); marker.gameObject.SetActive(false); facingLine.enabled = false; }
                RespawnRemaining = Mathf.Max(s.Respawn, Time.fixedDeltaTime * 2); Place = s.Place; return;
            }

            // Cues the mirror missed: a jump, a dodge, a recovery, a ledge grab, a hit nobody local saw.
            bool grounded = s.Has(NetFighterState.Grounded), hostHanging = s.Has(NetFighterState.Hanging);
            // The predicted fighter already played its own jumps, dodges and recoveries when the player pressed them.
            if (!local)
            {
                if (s.Jumps > jumps && !grounded && !hostHanging)
                { OwnSound(s.Jumps == 2 ? "jump-air" : "jump"); if (s.Jumps == 2) flipRemaining = BrawlFighterVisual.FlipSeconds; }
                if (s.Dodge > dodgeRemaining + .05f) { BrawlFeedback.Burst(transform.position + Vector3.up * .5f, PlayerColor, 4); OwnSound("dodge"); }
                if (s.RecoveryTimer > recoveryTimer + .05f) { BrawlFeedback.Burst(transform.position + Vector3.up * .5f, PlayerColor, 9); OwnSound("recovery"); }
                if (hostHanging && !hanging) OwnSound("dodge");
            }
            if (s.Damage > Damage + .5f)
            {
                BrawlAudio.PlayHit(ImpactTier.Light, 0, false);
                if (BrawlImpactFx.Instance) BrawlImpactFx.Instance.Impact(transform.position + Vector3.up * .9f, PlayerColor, ImpactTier.Light, new Vector3(s.VX, s.VY, 0));
            }

            Vector3 position = new Vector3(s.PX, s.PY, s.PZ);
            if ((transform.position - position).sqrMagnitude > 1e-6f) Teleport(position);
            velocity = new Vector3(s.VX, s.VY, s.VZ);
            Vector3 facing = new Vector3(s.FX, 0, s.FZ);
            if (facing.sqrMagnitude > .01f) Facing = facing.normalized;
            Damage = s.Damage; Meter = s.Meter; stun = s.Stun; launchCarry = s.LaunchCarry; protection = s.Protection; hitPause = s.HitPause; dodgeRemaining = s.Dodge;
            landLag = s.LandLag; recoveryTimer = s.RecoveryTimer; hoverTimer = s.HoverTimer; RespawnRemaining = s.Respawn;
            TotalDamageDealt = s.Dealt; ledgeX = s.LedgeX; ledgeSign = s.LedgeSign;
            Place = s.Place; KOs = s.KOs; SelfDestructs = s.SelfDestructs; jumps = s.Jumps;
            Grounded = grounded; hanging = hostHanging; helpless = s.Has(NetFighterState.Helpless);
            recoveryUsed = s.Has(NetFighterState.RecoveryUsed); airDodgeUsed = s.Has(NetFighterState.AirDodgeUsed);
            launchTumbles = s.Has(NetFighterState.Tumbles);
            LastAttacker = s.LastAttacker >= 0 && s.LastAttacker < match.Fighters.Length ? match.Fighters[s.LastAttacker] : null;

            bool hostHit = s.Stun > 0 || s.HitPause > 0;
            if (s.Has(NetFighterState.Attacking))
            {
                // The predicted fighter may already be in this same attack (it started it locally): keep it, take the timing.
                bool same = attacking && (AttackSerial == s.AttackSerial || (local && attack.Kind == (AttackKind)s.AttackKind));
                if (!same) ForceAttack(s);
                else attackTime = s.AttackTime;
                attackConnected = s.Has(NetFighterState.Connected);
            }
            else if (attacking && (!local || hostHit))
            {
                // The host's attack ended early: only a hit interrupts a super, and that also cancels its announced area.
                if (attack.Kind == AttackKind.Super && s.Stun > 0 && attackToken != null) { BrawlZone.CancelFor(attackToken); BrawlWaves.CancelFor(attackToken); }
                attacking = false;
            }
            if (!local) { AttackSerial = s.AttackSerial; combo = s.Combo; }
        }

        // ───── Client prediction (0.9.2) ─────
        // Positions this machine predicted for its own fighter, by input number. Slot = seq & (HistorySize - 1); seq 0 = empty.
        private const int HistorySize = 128, AckWindow = 4;
        private const float DeadZone = .15f, SnapDistance = 1.5f, BlendPerStep = .25f;
        private readonly int[] predictedSeq = new int[HistorySize];
        private readonly Vector3[] predictedAt = new Vector3[HistorySize];
        /// <summary>Correction still to blend in; the predicted (logical) position is the transform plus this.</summary>
        private Vector3 pendingCorrection;
        /// <summary>Counters for the online test log: blended corrections, snaps, and the largest blended error (m).</summary>
        public static int SoftCorrections, HardCorrections;
        public static float LargestSoftError;

        internal void ResetPrediction()
        {
            System.Array.Clear(predictedSeq, 0, HistorySize);
            pendingCorrection = Vector3.zero;
        }

        /// <summary>After the local fighter's simulation step: blend part of the pending correction, then record the step.</summary>
        internal void StepPrediction(int seq)
        {
            if (pendingCorrection.sqrMagnitude > 1e-8f)
            {
                Vector3 step = pendingCorrection.sqrMagnitude < .0004f ? pendingCorrection : pendingCorrection * BlendPerStep;
                Teleport(transform.position + step);
                pendingCorrection -= step;
            }
            int slot = seq & (HistorySize - 1);
            predictedSeq[slot] = seq; predictedAt[slot] = transform.position + pendingCorrection;
        }

        /// <summary>
        /// Client, own fighter: take what only the host knows (damage, meter, score) and reconcile the position against the
        /// prediction for the same input. A hit, a KO or a respawn hands the fighter to the host's state until control returns.
        /// </summary>
        internal void ApplyNetPredicted(in NetFighterState s)
        {
            if (Eliminated) return;
            bool hit = s.Stun > 0 || s.HitPause > 0 || s.Damage > Damage + .5f;
            if (hit || IsRespawning || s.Has(NetFighterState.Respawning) || !s.Has(NetFighterState.Active))
            { ApplyNet(s, true); ResetPrediction(); return; }

            Damage = s.Damage; Meter = s.Meter; protection = s.Protection; TotalDamageDealt = s.Dealt;
            Place = s.Place; KOs = s.KOs; SelfDestructs = s.SelfDestructs;
            LastAttacker = s.LastAttacker >= 0 && s.LastAttacker < match.Fighters.Length ? match.Fighters[s.LastAttacker] : null;

            // The host's state reflects inputs up to AckSeq; the network shifts that by a step or two, so take the closest
            // of the nearby predictions (a time shift alone is not an error).
            Vector3 host = new Vector3(s.PX, s.PY, s.PZ);
            float best = float.MaxValue; Vector3 predicted = host;
            for (int d = -AckWindow; d <= AckWindow; d++)
            {
                int seq = s.AckSeq + d;
                if (seq <= 0 || predictedSeq[seq & (HistorySize - 1)] != seq) continue;
                Vector3 at = predictedAt[seq & (HistorySize - 1)];
                float distance = (host - at).sqrMagnitude;
                if (distance < best) { best = distance; predicted = at; }
            }
            if (best == float.MaxValue) return; // nothing predicted for that input yet (round start, just after a hit)
            Vector3 error = host - predicted;
            if (Grounded && s.Has(NetFighterState.Grounded)) error.y = 0; // both on the floor: heights differ only by contact offset
            float size = error.magnitude;
            if (size <= DeadZone) return;
            if (size > SnapDistance)
            {
                ApplyNet(s, true); ResetPrediction(); HardCorrections++;
                return;
            }
            // Blend: the fighter slides there over a few steps, and every recorded prediction moves with it so the same
            // difference is never corrected twice.
            pendingCorrection += error;
            for (int i = 0; i < HistorySize; i++) if (predictedSeq[i] != 0) predictedAt[i] += error;
            SoftCorrections++; LargestSoftError = Mathf.Max(LargestSoftError, size);
        }

        /// <summary>Starts the host's attack on the mirror, with the host's move data and timing.</summary>
        private void ForceAttack(in NetFighterState s)
        {
            var kind = (AttackKind)s.AttackKind;
            Vector3 facing = Facing;
            BeginAttack(kind); // telegraphs, zones, waves and the super cost, exactly as on the host
            Facing = facing;
            combo = s.Combo; AttackVertical = s.AttackVertical; AttackAirborne = s.Has(NetFighterState.AirAttack);
            CurrentSideMove = s.SideMove >= 0 ? (SideMove?)(SideMove)s.SideMove : null;
            if (CurrentSideMove.HasValue)
            {
                var def = settings.SideMoveDef(CurrentSideMove.Value);
                attack = def.ToSpec(kind); sideMoveBox = def.hitbox;
            }
            else attack = settings.Attack(kind, Kit, combo);
            attackToken = new BrawlAttackToken(this, attack);
            attackTime = s.AttackTime;
            // A late snapshot still launches the projectile or trap, unless the active part is long gone.
            activeStarted = attackTime > attack.Windup + .05f;
        }
    }
}
