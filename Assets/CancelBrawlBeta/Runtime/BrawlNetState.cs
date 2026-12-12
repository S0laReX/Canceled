using UnityEngine;

namespace CancelBrawl.Beta
{
    /// <summary>
    /// Online play (0.9.0): one player's command on the wire. Sticks are quantized to sbyte; each button press flips its
    /// bit in <see cref="Toggles"/>, so a repeated or lost input packet never fires a press twice (the host compares parity).
    /// Plain blittable data: the Fusion layer (FUNADOS_ONLINE) adds INetworkStruct/INetworkInput to this same struct.
    /// </summary>
    public partial struct NetCommand
    {
        public sbyte MoveX, MoveY, AimX, AimY;
        public byte Toggles, Held;
        /// <summary>Client prediction (0.9.2): the client's simulation step this input was sent at.</summary>
        public int Seq;

        private const int JumpBit = 1, BasicBit = 2, HeavyBit = 4, SpecialBit = 8, RecoveryBit = 16, DodgeBit = 32, SuperBit = 64;

        private static sbyte Q(float v) => (sbyte)Mathf.RoundToInt(Mathf.Clamp(v, -1, 1) * 127);
        private static float D(sbyte v) => v / 127f;

        /// <summary>Packs a local command; presses flip the running <paramref name="toggles"/>.</summary>
        public static NetCommand Encode(BrawlCommand c, ref byte toggles)
        {
            int flip = (c.Jump ? JumpBit : 0) | (c.Basic ? BasicBit : 0) | (c.Heavy ? HeavyBit : 0) | (c.Special ? SpecialBit : 0) |
                       (c.Recovery ? RecoveryBit : 0) | (c.Dodge ? DodgeBit : 0) | (c.Super ? SuperBit : 0);
            toggles = (byte)(toggles ^ flip);
            return new NetCommand
            {
                MoveX = Q(c.Move.x), MoveY = Q(c.Move.y), AimX = Q(c.Aim.x), AimY = Q(c.Aim.y),
                Toggles = toggles, Held = (byte)(c.FastFall ? 1 : 0)
            };
        }

        /// <summary>Unpacks a received command; a press is a toggle bit that changed since <paramref name="previous"/>.</summary>
        public BrawlCommand Decode(ref byte previous)
        {
            int changed = Toggles ^ previous;
            previous = Toggles;
            return new BrawlCommand
            {
                Move = new Vector2(D(MoveX), D(MoveY)), Aim = new Vector2(D(AimX), D(AimY)), FastFall = (Held & 1) != 0,
                Jump = (changed & JumpBit) != 0, Basic = (changed & BasicBit) != 0, Heavy = (changed & HeavyBit) != 0,
                Special = (changed & SpecialBit) != 0, Recovery = (changed & RecoveryBit) != 0, Dodge = (changed & DodgeBit) != 0,
                Super = (changed & SuperBit) != 0
            };
        }

        /// <summary>Held part only (sticks, fast fall): what a client mirror feeds its local copy of a fighter.</summary>
        public BrawlCommand HeldOnly() => new BrawlCommand
        {
            Move = new Vector2(D(MoveX), D(MoveY)), Aim = new Vector2(D(AimX), D(AimY)), FastFall = (Held & 1) != 0
        };
    }

    /// <summary>
    /// Host-authoritative state of one fighter after a simulation step. Clients run a local mirror of the match and snap
    /// every fighter to this each time a newer step arrives; discrete events (attacks, KOs) are inferred from changes.
    /// No bool fields: the network layer needs blittable data, so flags are packed in <see cref="Flags"/>.
    /// </summary>
    public partial struct NetFighterState
    {
        public float PX, PY, PZ, VX, VY, VZ, FX, FZ;
        public float Damage, Meter, Stun, Protection, HitPause, Dodge, LandLag, RecoveryTimer, HoverTimer, AttackTime, Respawn, Dealt, LedgeX, LedgeSign;
        public int Stocks, Place, KOs, SelfDestructs, Jumps, Combo, AttackSerial, AttackKind, AttackVertical, SideMove, Flags, LastAttacker;
        /// <summary>Client prediction (0.9.2): <see cref="NetCommand.Seq"/> of the newest input of this fighter's owner the host has simulated.</summary>
        public int AckSeq;
        /// <summary>Seconds of low-drag launch carry left (0.9.3).</summary>
        public float LaunchCarry;

        public const int Grounded = 1, Hanging = 2, Helpless = 4, RecoveryUsed = 8, AirDodgeUsed = 16, Attacking = 32,
            Respawning = 64, AirAttack = 128, Connected = 256, Tumbles = 512, Active = 1024;
        public bool Has(int flag) => (Flags & flag) != 0;
    }

    /// <summary>Who plays each slot of an online room.</summary>
    public enum NetSlotKind { Empty = 0, Human = 1, Bot = 2 }
}
