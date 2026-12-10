using System;
using UnityEngine;

namespace CancelBrawl.Beta
{
    /// <summary>Transport behind the online menu. Photon Fusion 2 provides it when FUNADOS_ONLINE is defined.</summary>
    public interface IBrawlOnlineBackend
    {
        void Create(BrawlMatch match, string code);
        void Join(BrawlMatch match, string code);
        void Leave();
        void ChooseCharacter(int character, int skin);
        void SetArena(int arena);
        void SetBots(int bots);
        void StartMatch();
        void BackToLobby();
    }

    public enum OnlineStatus { Off, Connecting, Lobby, InMatch, Failed }

    /// <summary>
    /// Online room as the menu sees it: create a room (a five-letter code) or join one, pick a fighter, and the host starts.
    /// 1–4 people per room; the host may fill the rest with AI rivals (up to five fighters, like local play).
    /// </summary>
    public static class BrawlOnline
    {
        public static IBrawlOnlineBackend Backend;
        public static bool Available => Backend != null;
        public static OnlineStatus Status { get; private set; }
        public static string Message { get; private set; } = "";
        public static string Code { get; private set; } = "";
        public static bool IsHost { get; private set; }
        public static int LocalSlot { get; private set; }
        public static bool PanelOpen;
        public static string JoinCode = "";
        public static bool InRoom => Status == OnlineStatus.Connecting || Status == OnlineStatus.Lobby || Status == OnlineStatus.InMatch;

        // Room as last replicated by the host.
        public static int Humans { get; private set; }
        public static int Bots { get; private set; }
        public static int Arena { get; private set; }
        public static readonly NetSlotKind[] Kinds = new NetSlotKind[BrawlMatch.MaxPlayers];
        public static readonly int[] Characters = new int[BrawlMatch.MaxPlayers];
        public static readonly int[] Skins = new int[BrawlMatch.MaxPlayers];

        private const string CodeAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789"; // no I, L, O, 0, 1
        public const int CodeLength = 5;

        public static string NewCode()
        {
            var random = new System.Random(Guid.NewGuid().GetHashCode());
            var chars = new char[CodeLength];
            for (int i = 0; i < CodeLength; i++) chars[i] = CodeAlphabet[random.Next(CodeAlphabet.Length)];
            return new string(chars);
        }

        /// <summary>Upper-case, alphabet-only, at most five characters (what the join field accepts).</summary>
        public static string CleanCode(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var result = new System.Text.StringBuilder();
            foreach (char c in text.ToUpperInvariant())
            {
                if (CodeAlphabet.IndexOf(c) >= 0 && result.Length < CodeLength) result.Append(c);
            }
            return result.ToString();
        }

        public static void Create(BrawlMatch match) => CreateWithCode(match, NewCode());

        public static void CreateWithCode(BrawlMatch match, string code)
        {
            if (!Available) { Fail("Falta el SDK de Photon Fusion 2 en esta build."); return; }
            Code = CleanCode(code); IsHost = true; LocalSlot = 0;
            SetStatus(OnlineStatus.Connecting, "Creando la sala " + Code + "…");
            Backend.Create(match, Code);
        }

        public static void Join(BrawlMatch match, string code)
        {
            code = CleanCode(code);
            if (!Available) { Fail("Falta el SDK de Photon Fusion 2 en esta build."); return; }
            if (code.Length != CodeLength) { Fail("El código tiene " + CodeLength + " letras o números."); return; }
            Code = code; IsHost = false; LocalSlot = -1;
            SetStatus(OnlineStatus.Connecting, "Uniéndote a la sala " + Code + "…");
            Backend.Join(match, code);
        }

        public static void Leave(string message = "")
        {
            if (Available && InRoom) Backend.Leave();
            Closed(message);
        }

        public static void RequestStart() { if (Available && IsHost && (Status == OnlineStatus.Lobby || Status == OnlineStatus.InMatch)) Backend.StartMatch(); }
        public static void BackToLobby() { if (Available && IsHost) Backend.BackToLobby(); }
        public static void ChooseCharacter(int character, int skin) { if (Available && InRoom) Backend.ChooseCharacter(character, skin); }
        public static void SetArena(int arena) { if (Available && IsHost) Backend.SetArena(arena); }
        public static void SetBots(int bots) { if (Available && IsHost) Backend.SetBots(bots); }

        // ───── Called by the backend ─────
        public static void SetStatus(OnlineStatus status, string message)
        {
            if (status != Status || message != Message) Debug.Log("FUNADOS_ONLINE " + status + " " + message);
            Status = status; Message = message ?? "";
        }

        public static void Fail(string message) => SetStatus(OnlineStatus.Failed, message);

        public static void Closed(string message)
        {
            Status = string.IsNullOrEmpty(message) ? OnlineStatus.Off : OnlineStatus.Failed;
            Message = message ?? ""; IsHost = false; LocalSlot = 0; Humans = Bots = 0;
            Array.Clear(Kinds, 0, Kinds.Length);
            var match = UnityEngine.Object.FindAnyObjectByType<BrawlMatch>();
            if (match) match.LeaveOnline();
            if (!string.IsNullOrEmpty(message)) Debug.Log("FUNADOS_ONLINE cerrada: " + message);
        }

        public static void UpdateRoom(int localSlot, int arena, NetSlotKind[] kinds, int[] characters, int[] skins)
        {
            LocalSlot = localSlot; Arena = arena; Humans = Bots = 0;
            for (int i = 0; i < BrawlMatch.MaxPlayers; i++)
            {
                Kinds[i] = kinds[i]; Characters[i] = characters[i]; Skins[i] = skins[i];
                if (kinds[i] == NetSlotKind.Human) Humans++; else if (kinds[i] == NetSlotKind.Bot) Bots++;
            }
        }
    }
}
