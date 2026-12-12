using System;
using UnityEngine;

namespace CancelBrawl.Beta
{
    public enum NetRole { Offline, Host, Client }

    /// <summary>
    /// Online play (0.9.0, Photon Fusion 2 in Host mode). The host runs this same match exactly as offline and feeds the
    /// remote players' commands into their slots. A client runs a mirror of the match: it never decides hits, KOs or the
    /// result; every new host step snaps its fighters to the host's state, and only its local copy of swings, projectiles
    /// and zones keeps the effects playing in between. Offline modes never touch any of this.
    /// </summary>
    public sealed partial class BrawlMatch
    {
        public NetRole Role { get; private set; }
        public bool IsOnline => Role != NetRole.Offline;
        /// <summary>Slot this machine plays (host: 0).</summary>
        public int LocalSlot { get; private set; }
        public const int MaxOnlineHumans = 4;

        private readonly bool[] remoteSlots = new bool[MaxPlayers], onlineBots = new bool[MaxPlayers];
        private readonly BrawlCommand[] remoteInput = new BrawlCommand[MaxPlayers];
        private BrawlCommand localOnline;
        private float leaveArmed = -10;

        // Client mirror: newest host step received and not yet applied.
        private readonly NetFighterState[] hostStates = new NetFighterState[MaxPlayers];
        private readonly NetCommand[] hostCommands = new NetCommand[MaxPlayers];
        private int hostStep = -1, appliedStep = -1, hostFighters;
        private MatchPhase hostPhase;
        private float hostRemaining, hostCountdown;

        // Client prediction (0.9.2). The client runs its own fighter on its own input at once and numbers every simulation
        // step (PredictSeq); each input carries that number. The host reports, per fighter, the number of the newest input
        // it has simulated (AckSeq), and the client compares the host's position with the one it predicted for that same
        // input: small differences are blended in, large ones snap. Hits, KOs and the result stay with the host.
        private readonly int[] remoteSeq = new int[MaxPlayers], submittedSeq = new int[MaxPlayers], ackSeq = new int[MaxPlayers];
        private bool hasLocalFighter;
        /// <summary>Client: number of the latest simulation step of the local fighter (sent with every input).</summary>
        public int PredictSeq { get; private set; }
        /// <summary>Test option (-online-autopilot): the practice AI plays the client's own fighter through the network path.</summary>
        public static bool OnlineAutopilot;
        /// <summary>Client: the fighter this machine predicts (its own, while the round is being played).</summary>
        public BrawlFighter PredictedFighter =>
            Role == NetRole.Client && hasLocalFighter && Phase == MatchPhase.Playing && LocalSlot < Fighters.Length ? Fighters[LocalSlot] : null;

        /// <summary>Starts a round of an online room with the room's slots. Slots are contiguous: humans, then bots.</summary>
        public void BeginOnlineRound(NetRole role, int localSlot, int count, int arena, int[] characters, int[] skins, NetSlotKind[] kinds)
        {
            Role = role; LocalSlot = Mathf.Clamp(localSlot, 0, MaxPlayers - 1); hasLocalFighter = localSlot >= 0;
            count = Mathf.Clamp(count, 2, MaxPlayers);
            PredictSeq = 0;
            Array.Clear(remoteSeq, 0, MaxPlayers); Array.Clear(submittedSeq, 0, MaxPlayers); Array.Clear(ackSeq, 0, MaxPlayers);
            for (int i = 0; i < MaxPlayers; i++)
            {
                SlotCharacters[i] = ((characters[i] % BrawlRoster.Count) + BrawlRoster.Count) % BrawlRoster.Count; SlotSkins[i] = skins[i];
                remoteSlots[i] = role == NetRole.Host && i != 0 && kinds[i] == NetSlotKind.Human;
                onlineBots[i] = role == NetRole.Host && kinds[i] != NetSlotKind.Human;
                remoteInput[i] = default;
            }
            OpponentCount = count - 1; ArenaIndex = arena;
            localOnline = default; hostStep = appliedStep = -1;
            IsTraining = false;
            BeginRound();
            foreach (var fighter in Fighters) if (fighter) fighter.ResetPrediction();
            Debug.Log("FUNADOS_ONLINE ronda rol=" + role + " slot=" + LocalSlot + " luchadores=" + count + " arena=" + arena);
        }

        /// <summary>Joined a room or left a round for its lobby: the menu shows the online room.</summary>
        public void EnterOnlineRoom(NetRole role, int localSlot)
        {
            Role = role; LocalSlot = localSlot;
            if (Phase != MatchPhase.Menu) ReturnToMenu();
        }

        /// <summary>Back to offline play (room left, host gone, connection lost).</summary>
        public void LeaveOnline()
        {
            bool wasOnline = IsOnline;
            Role = NetRole.Offline; LocalSlot = 0;
            Array.Clear(remoteSlots, 0, MaxPlayers); Array.Clear(onlineBots, 0, MaxPlayers);
            if (wasOnline && Phase != MatchPhase.Menu) ReturnToMenu();
        }

        private bool SlotIsBot(int i) => Role == NetRole.Host ? onlineBots[i] : Role == NetRole.Client ? false : !IsTraining && !Devices.IsHuman(i);

        /// <summary>Host: a remote player's decoded command. Presses add up until the next simulation step consumes them.</summary>
        public void PushRemoteInput(int slot, BrawlCommand command, int seq = 0)
        {
            if (slot <= 0 || slot >= MaxPlayers) return;
            remoteSeq[slot] = seq;
            var held = remoteInput[slot];
            command.Jump |= held.Jump; command.Basic |= held.Basic; command.Heavy |= held.Heavy; command.Special |= held.Special;
            command.Recovery |= held.Recovery; command.Dodge |= held.Dodge; command.Super |= held.Super;
            remoteInput[slot] = command;
        }

        /// <summary>Host: a remote player left mid-round; the AI takes over the fighter.</summary>
        public void MakeSlotBot(int slot)
        {
            if (slot <= 0 || slot >= MaxPlayers) return;
            remoteSlots[slot] = false; onlineBots[slot] = true;
            if (slot < Fighters.Length && Fighters[slot]) { Fighters[slot].MakeBotForTest(); Announce("P" + (slot + 1) + " SE DESCONECTA  ·  LA IA TOMA EL MANDO", 2.5f); }
        }

        /// <summary>Local player's command since the last network input (presses are kept until taken).</summary>
        public BrawlCommand TakeLocalOnlineCommand()
        {
            var command = localOnline;
            localOnline.Jump = localOnline.Basic = localOnline.Heavy = localOnline.Special = localOnline.Recovery = localOnline.Dodge = localOnline.Super = false;
            return command;
        }

        /// <summary>Host: state of every fighter after the latest simulation step, plus the held part of its command.</summary>
        public int CaptureHostStep(NetFighterState[] states, NetCommand[] commands)
        {
            byte none = 0;
            for (int i = 0; i < Fighters.Length && i < states.Length; i++)
            {
                if (!Fighters[i]) continue;
                states[i] = Fighters[i].CaptureNet();
                states[i].AckSeq = ackSeq[i];
                commands[i] = NetCommand.Encode(Fighters[i].HeldCommand, ref none);
            }
            return Fighters.Length;
        }

        /// <summary>Client: newest host step; applied at the start of the next fixed step.</summary>
        public void ReceiveHostStep(int step, MatchPhase phase, float remaining, float countdown, int fighters, NetFighterState[] states, NetCommand[] commands)
        {
            if (Role != NetRole.Client || step <= hostStep) return;
            hostStep = step; hostPhase = phase; hostRemaining = remaining; hostCountdown = countdown; hostFighters = fighters;
            Array.Copy(states, hostStates, Mathf.Min(states.Length, MaxPlayers));
            Array.Copy(commands, hostCommands, Mathf.Min(commands.Length, MaxPlayers));
        }

        /// <summary>Update hook: input for online play. Returns true when it handled the frame.</summary>
        private bool UpdateOnline()
        {
            if (!IsOnline) return false;
            var keys = UnityEngine.InputSystem.Keyboard.current;
            bool escape = keys != null && keys.escapeKey.wasPressedThisFrame;
            if (escape && Phase != MatchPhase.Menu)
            {
                // No pause online: a second Esc within two seconds leaves the room.
                if (Time.unscaledTime - leaveArmed < 2) { BrawlOnline.Leave("Has salido de la sala."); return true; }
                leaveArmed = Time.unscaledTime; Announce("PULSA ESC OTRA VEZ PARA SALIR DE LA SALA", 2);
            }
            if (Phase != MatchPhase.Playing && Phase != MatchPhase.Countdown) return true;
            if (Fighters.Length == 0) return true;
            int slot = Mathf.Clamp(LocalSlot, 0, Fighters.Length - 1);
            var fighter = Fighters[slot];
            BrawlCommand input = default;
            if (fighter && !fighter.Eliminated)
            {
                input = ReadKeyboard(fighter);
                var pad = Devices.Pad(0);
                if (BrawlDeviceSlots.Available(pad)) input = Combine(input, ReadGamepad(pad, IsSideView), IsSideView);
                if (OnlineAutopilot && Role == NetRole.Client && hasLocalFighter && Phase == MatchPhase.Playing) input = fighter.AutopilotCommand(Time.deltaTime);
            }
            if (Role == NetRole.Client)
            {
                // Prediction: the local fighter takes the input now; the host gets the same input through the network.
                var own = PredictedFighter;
                if (own && !own.Eliminated && !own.IsRespawning) own.Submit(input);
                bool jump = localOnline.Jump | input.Jump, basic = localOnline.Basic | input.Basic, heavy = localOnline.Heavy | input.Heavy,
                     special = localOnline.Special | input.Special, recovery = localOnline.Recovery | input.Recovery,
                     dodge = localOnline.Dodge | input.Dodge, super = localOnline.Super | input.Super;
                localOnline = input;
                localOnline.Jump = jump; localOnline.Basic = basic; localOnline.Heavy = heavy; localOnline.Special = special;
                localOnline.Recovery = recovery; localOnline.Dodge = dodge; localOnline.Super = super;
                return true;
            }
            // Host: own fighter from local devices, remote slots from the network, bots on their own.
            if (Phase != MatchPhase.Playing) return true;
            for (int i = 0; i < Fighters.Length; i++)
            {
                var f = Fighters[i];
                if (!f || f.IsBot || f.Eliminated || f.IsRespawning) continue;
                if (i == 0) f.Submit(input);
                else if (remoteSlots[i])
                {
                    f.Submit(remoteInput[i]); submittedSeq[i] = remoteSeq[i];
                    remoteInput[i].Jump = remoteInput[i].Basic = remoteInput[i].Heavy = remoteInput[i].Special =
                        remoteInput[i].Recovery = remoteInput[i].Dodge = remoteInput[i].Super = false;
                }
            }
            return true;
        }

        /// <summary>FixedUpdate hook for a client: mirror the host's step, then advance the local copy.</summary>
        private void ClientStep()
        {
            if (hostStep > appliedStep && hostFighters == Fighters.Length) ApplyHostStep();
            if (Phase == MatchPhase.Countdown) { CountdownRemaining = Mathf.Max(0, CountdownRemaining - Time.fixedDeltaTime); return; }
            if (Phase != MatchPhase.Playing) return;
            float dt = Time.fixedDeltaTime;
            SimTime += dt;
            RemainingTime = Mathf.Max(0, RemainingTime - dt);
            announcementTime -= dt;
            OpenHitWindow();
            foreach (var fighter in Fighters) fighter.Tick(dt);
            var own = PredictedFighter;
            if (own && !own.Eliminated) own.StepPrediction(++PredictSeq);
            // Ring-outs and the result come from the host (ApplyHostStep).
        }

        /// <summary>Host, after a simulation step: the remote inputs just simulated are the ones each state now reflects.</summary>
        private void AfterHostTick()
        {
            if (Role == NetRole.Host) Array.Copy(submittedSeq, ackSeq, MaxPlayers);
        }

        /// <summary>Client: a hit from the local copy of the match never lands on the predicted fighter; the host decides.</summary>
        internal bool HostDecidesHitsOn(BrawlFighter target) => Role == NetRole.Client && target != null && target == PredictedFighter;

        private void ApplyHostStep()
        {
            appliedStep = hostStep;
            RemainingTime = hostRemaining; CountdownRemaining = hostCountdown;
            if (Phase == MatchPhase.Countdown && hostPhase == MatchPhase.Playing) { Phase = MatchPhase.Playing; Announce(Arena.StartCall, 1.5f); }
            // KOs: a lost stock replays the expulsion locally, credited to whoever gained a KO this step.
            for (int i = 0; i < Fighters.Length; i++)
            {
                var fighter = Fighters[i];
                if (!fighter || fighter.Eliminated || hostStates[i].Stocks >= fighter.Stocks) continue;
                BrawlFighter credited = null;
                for (int j = 0; j < Fighters.Length; j++) if (j != i && Fighters[j] && hostStates[j].KOs > Fighters[j].KOs) credited = Fighters[j];
                fighter.LoseStock();
                AnnounceKo(fighter, credited);
                Shake(.45f);
            }
            var own = PredictedFighter;
            for (int i = 0; i < Fighters.Length; i++)
            {
                if (!Fighters[i]) continue;
                if (Fighters[i] == own) { own.ApplyNetPredicted(hostStates[i]); own.Place = hostStates[i].Place; continue; }
                Fighters[i].ApplyNet(hostStates[i]);
                Fighters[i].Place = hostStates[i].Place;
                if (Phase == MatchPhase.Playing && !Fighters[i].Eliminated && !Fighters[i].IsRespawning)
                { Fighters[i].ClearInput(); Fighters[i].Submit(hostCommands[i].HeldOnly()); }
            }
            if (hostPhase == MatchPhase.Results && Phase != MatchPhase.Results)
            {
                Phase = MatchPhase.Results; ClearInputs(); SayWinner(); BrawlAudio.PlayMusic(BrawlMusic.ResultsTrack);
            }
        }

        private void AnnounceKo(BrawlFighter fighter, BrawlFighter credited)
        {
            string who = "P" + (fighter.PlayerIndex + 1);
            string by = credited != null ? "P" + (credited.PlayerIndex + 1) + " EXPULSA A " + who : who + " CAE SOLO";
            Announce(by + (fighter.Eliminated ? "  ·  FUERA DE LA PARTIDA" : "  ·  PIERDE UNA VIDA"), 2);
        }
    }
}
