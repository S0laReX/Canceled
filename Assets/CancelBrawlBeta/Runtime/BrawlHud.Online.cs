using UnityEngine;

namespace CancelBrawl.Beta
{
    /// <summary>Online menu (0.9.0): create or join a room by code, pick a fighter, and the host starts.</summary>
    public sealed partial class BrawlHud
    {
        private GUIStyle codeField;

        private bool ShowOnline => BrawlOnline.PanelOpen || BrawlOnline.InRoom;

        private void OpenOnline() { BrawlOnline.PanelOpen = true; if (!BrawlOnline.InRoom && BrawlOnline.Status == OnlineStatus.Failed) BrawlOnline.SetStatus(OnlineStatus.Off, ""); }

        private void DrawOnline()
        {
            if (!portraitsWarmed) { Portraits.Prewarm(); portraitsWarmed = true; }
            Fill(new Rect(0, 0, Width, Height), palette.HighContrast ? ArcadeBlack : new Color(.025f, .19f, .46f));
            Fill(new Rect(0, 0, Width, 150), ArcadeCream);
            Slant(new Rect(930, -20, 760, 190), ArcadeYellow);
            Label(new Rect(72, 13, 670, 115), "EN LÍNEA", arcadeLogo, ArcadeBlack);
            Label(new Rect(82, 121, 870, 23), "CREA UNA SALA Y COMPARTE EL CÓDIGO, O ÚNETE CON EL DE UN AMIGO.", small, ArcadeBlack);
            Label(new Rect(1090, 27, 420, 26), "HASTA 4 JUGADORES  /  " + match.DisplayVersion, body, ArcadeBlack, TextAnchor.UpperRight);

            switch (BrawlOnline.Status)
            {
                case OnlineStatus.Lobby: DrawOnlineRoom(); break;
                case OnlineStatus.Connecting: DrawOnlineConnecting(); break;
                case OnlineStatus.InMatch: DrawOnlineConnecting(); break;
                default: DrawOnlineStart(); break;
            }
        }

        private void DrawOnlineStart()
        {
            Label(new Rect(80, 176, 900, 32), "01 / CREAR SALA", arcadeHeading, Paper);
            Label(new Rect(84, 214, 900, 26), "Eres el anfitrión: tu equipo simula la partida y eliges cancha y rivales IA.", small, Paper);
            Rect create = new Rect(80, 250, 520, 60);
            if (Button(create, "CREAR SALA", ArcadeYellow)) BrawlOnline.Create(match);
            Nav("online-create", create, () => BrawlOnline.Create(match));

            Label(new Rect(80, 350, 900, 32), "02 / UNIRSE CON CÓDIGO", arcadeHeading, Paper);
            if (codeField == null)
            {
                codeField = new GUIStyle(GUI.skin.textField) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                codeField.normal.textColor = codeField.focused.textColor = Color.black;
                codeField.normal.background = codeField.focused.background = Texture2D.whiteTexture;
            }
            codeField.fontSize = Mathf.RoundToInt(34 * match.TextScale);
            Rect field = new Rect(80, 392, 300, 60), join = new Rect(396, 392, 204, 60);
            GUI.SetNextControlName("online-code");
            BrawlOnline.JoinCode = BrawlOnline.CleanCode(GUI.TextField(field, BrawlOnline.JoinCode, BrawlOnline.CodeLength, codeField));
            bool enabled = GUI.enabled;
            GUI.enabled = BrawlOnline.JoinCode.Length == BrawlOnline.CodeLength;
            bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter) && GUI.enabled;
            if (Button(join, "UNIRSE", Cyan) || enter) BrawlOnline.Join(match, BrawlOnline.JoinCode);
            GUI.enabled = enabled;
            Label(new Rect(84, 462, 900, 26), "El código tiene 5 caracteres (sin I, L, O, 0 ni 1).", tiny, Paper);

            if (!string.IsNullOrEmpty(BrawlOnline.Message))
                Label(new Rect(80, 520, 920, 60), BrawlOnline.Message, small, BrawlOnline.Status == OnlineStatus.Failed ? ArcadeRed : Paper);
            if (!BrawlOnline.Available)
                Label(new Rect(80, 590, 920, 60), "Esta build no incluye Photon Fusion 2. Instala el SDK y define FUNADOS_ONLINE.", small, ArcadeRed);
            Label(new Rect(80, 650, 920, 80), "Necesita Internet. Juega cada uno con su teclado y ratón o su mando; sin pausa: pulsa Esc dos veces para salir.", tiny, Paper);

            Rect back = new Rect(80, 800, 420, 60);
            if (Button(back, "VOLVER  /  ESC · B", Paper)) BrawlOnline.PanelOpen = false;
            Nav("online-back", back, () => BrawlOnline.PanelOpen = false);
        }

        private void DrawOnlineConnecting()
        {
            Label(new Rect(80, 220, 1400, 60), BrawlOnline.Message, arcadeHeading, Paper);
            Rect cancel = new Rect(80, 800, 420, 60);
            if (Button(cancel, "CANCELAR", Paper)) BrawlOnline.Leave();
            Nav("online-cancel", cancel, () => BrawlOnline.Leave());
        }

        private void DrawOnlineRoom()
        {
            bool host = BrawlOnline.IsHost;
            Label(new Rect(80, 170, 900, 50), "SALA  " + BrawlOnline.Code, arcadeHeading, ArcadeYellow);
            Label(new Rect(84, 220, 900, 26), host ? "Comparte este código. Tú eliges la cancha y los rivales IA." : "Elige tu luchador. El anfitrión empieza la partida.", small, Paper);
            float y = 262;
            for (int i = 0; i < BrawlMatch.MaxPlayers; i++)
            {
                var kind = BrawlOnline.Kinds[i];
                Rect row = new Rect(80, y, 900, 76);
                Color color = BrawlHudPalette.Player(i, match.ColorBlindPalette);
                Fill(row, Card); Fill(new Rect(row.x, row.y, 6, row.height), kind == NetSlotKind.Empty ? Muted : color);
                if (kind == NetSlotKind.Empty) Label(new Rect(110, y + 22, 600, 30), $"P{i + 1} / LIBRE", small, Muted);
                else
                {
                    int character = BrawlOnline.Characters[i];
                    Portrait(new Rect(98, y + 6, 64, 64), character, BrawlOnline.Skins[i], color);
                    string who = i == BrawlOnline.LocalSlot ? "TÚ" : kind == NetSlotKind.Bot ? "RIVAL IA" : i == 0 ? "ANFITRIÓN" : "JUGADOR";
                    Label(new Rect(176, y + 6, 420, 28), $"P{i + 1} / {who}", small, color);
                    Label(new Rect(176, y + 34, 420, 36), match.CharacterName(character).ToUpperInvariant(), arcadeHeading, Paper);
                    bool mine = i == BrawlOnline.LocalSlot || (host && kind == NetSlotKind.Bot);
                    if (mine)
                    {
                        int slot = i;
                        Rect prev = new Rect(620, y + 14, 60, 48), next = new Rect(688, y + 14, 60, 48), skin = new Rect(756, y + 14, 210, 48);
                        if (Button(prev, "◀", Paper)) StepOnlineCharacter(slot, -1);
                        if (Button(next, "▶", Paper)) StepOnlineCharacter(slot, 1);
                        if (SmallButton(skin, "ASPECTO", Cyan)) BrawlOnline.ChooseCharacter(SlotCode(slot, BrawlOnline.Characters[slot]), BrawlRoster.WrapSkin(BrawlOnline.Characters[slot], BrawlOnline.Skins[slot] + 1));
                        Nav("online-char-" + i, next, () => StepOnlineCharacter(slot, 1), d => StepOnlineCharacter(slot, d));
                    }
                }
                y += 84;
            }

            Label(new Rect(1010, 176, 510, 32), "CANCHA", arcadeHeading, Paper);
            int arena = Mathf.Clamp(BrawlOnline.Arena, 0, match.ArenaCount - 1);
            Label(new Rect(1010, 214, 510, 36), BrawlArena.NameOf(arena, match.UsesStageArt(arena) || match.IsSideView).ToUpperInvariant(), small, ArcadeYellow);
            bool enabled = GUI.enabled;
            GUI.enabled = host;
            Rect arenaPrev = new Rect(1010, 256, 120, 44), arenaNext = new Rect(1140, 256, 120, 44);
            if (Button(arenaPrev, "◀", Paper)) BrawlOnline.SetArena((arena + match.ArenaCount - 1) % match.ArenaCount);
            if (Button(arenaNext, "▶", Paper)) BrawlOnline.SetArena((arena + 1) % match.ArenaCount);
            Nav("online-arena", arenaNext, () => BrawlOnline.SetArena((arena + 1) % match.ArenaCount), d => BrawlOnline.SetArena((arena + match.ArenaCount + d) % match.ArenaCount));

            Label(new Rect(1010, 330, 510, 32), "RIVALES IA", arcadeHeading, Paper);
            int maxBots = BrawlMatch.MaxPlayers - BrawlOnline.Humans;
            Rect less = new Rect(1010, 372, 120, 44), more = new Rect(1140, 372, 120, 44);
            if (Button(less, "−", Paper)) BrawlOnline.SetBots(Mathf.Max(0, BrawlOnline.Bots - 1));
            if (Button(more, "+", Paper)) BrawlOnline.SetBots(Mathf.Min(maxBots, BrawlOnline.Bots + 1));
            Nav("online-bots", more, () => BrawlOnline.SetBots(Mathf.Min(maxBots, BrawlOnline.Bots + 1)), d => BrawlOnline.SetBots(Mathf.Clamp(BrawlOnline.Bots + d, 0, maxBots)));
            Label(new Rect(1276, 378, 240, 36), BrawlOnline.Bots.ToString(), arcadeHeading, ArcadeYellow);

            int fighters = BrawlOnline.Humans + BrawlOnline.Bots;
            GUI.enabled = host && fighters >= 2;
            Rect start = new Rect(1010, 700, 510, 70);
            if (Button(start, host ? (fighters >= 2 ? "¡EMPEZAR!  /  ENTER · A" : "FALTA UN RIVAL") : "ESPERANDO AL ANFITRIÓN", ArcadeYellow)) BrawlOnline.RequestStart();
            Nav("online-start", start, BrawlOnline.RequestStart);
            GUI.enabled = enabled;
            if (!string.IsNullOrEmpty(BrawlOnline.Message)) Label(new Rect(1010, 440, 510, 200), BrawlOnline.Message, tiny, Paper);

            Rect leave = new Rect(1010, 790, 510, 60);
            if (Button(leave, "SALIR DE LA SALA", Paper)) BrawlOnline.Leave();
            Nav("online-leave", leave, () => BrawlOnline.Leave());
        }

        /// <summary>Character choices are sent with the slot in the high bits (the host may also set its bots' fighters).</summary>
        private static int SlotCode(int slot, int character) => slot * 1000 + character;

        private void StepOnlineCharacter(int slot, int direction) =>
            BrawlOnline.ChooseCharacter(SlotCode(slot, BrawlRoster.Step(BrawlOnline.Characters[slot], direction)), 0);

        /// <summary>Results screen buttons in an online room: the host decides the rematch.</summary>
        private void DrawOnlineResultsButtons(Rect rematch, Rect back)
        {
            if (BrawlOnline.IsHost)
            {
                if (Button(rematch, "¡REVANCHA!  /  ENTER · A", ArcadeRed)) BrawlOnline.RequestStart();
                Nav("rematch", rematch, BrawlOnline.RequestStart);
                if (Button(back, "VOLVER A LA SALA", Paper)) BrawlOnline.BackToLobby();
                Nav("results-menu", back, BrawlOnline.BackToLobby);
            }
            else
            {
                Label(rematch, "EL ANFITRIÓN DECIDE LA REVANCHA", arcadeHeading, ArcadeBlack, TextAnchor.MiddleCenter);
                if (Button(back, "SALIR DE LA SALA", Paper)) BrawlOnline.Leave();
                Nav("results-menu", back, () => BrawlOnline.Leave());
            }
        }
    }
}
