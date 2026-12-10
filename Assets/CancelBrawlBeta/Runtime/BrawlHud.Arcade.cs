using System;
using UnityEngine;

namespace CancelBrawl.Beta
{
    /// <summary>Production presentation: original arcade panels, bundled open fonts and portraits of the actual selected models.</summary>
    public sealed partial class BrawlHud
    {
        private static readonly Color ArcadeBlack = new Color(.035f, .04f, .065f);
        private static readonly Color ArcadeCream = new Color(1f, .985f, .94f);
        private static readonly Color ArcadeYellow = new Color(1f, .86f, .12f);
        private static readonly Color ArcadeRed = new Color(.96f, .13f, .2f);
        private Texture2D arcadeSlant;
        private GUIStyle arcadeLogo, arcadeHeading, arcadeDamage;

        private void ConfigureArcadeStyles()
        {
            Font display = Resources.Load<Font>("FunadosUI/Fonts/Bangers-Regular");
            Font condensed = Resources.Load<Font>("FunadosUI/Fonts/BarlowCondensed-BlackItalic");
            arcadeLogo = TextStyle(100);
            arcadeHeading = TextStyle(32);
            arcadeDamage = TextStyle(64);
            if (display != null) { arcadeLogo.font = display; title.font = display; title.fontStyle = FontStyle.Normal; }
            if (condensed != null)
            {
                arcadeHeading.font = arcadeDamage.font = condensed;
                heading.font = number.font = button.font = condensed;
                heading.fontStyle = number.fontStyle = button.fontStyle = FontStyle.Normal;
            }
            arcadeLogo.wordWrap = arcadeHeading.wordWrap = arcadeDamage.wordWrap = false;
            arcadeLogo.clipping = arcadeHeading.clipping = arcadeDamage.clipping = TextClipping.Clip;
        }

        private void UpdateArcadeFontSizes(float scale)
        {
            // Display words have generous fixed bounds. Warming every glyph at 30 large sizes overfills Unity's atlas.
            arcadeLogo.fontSize = 100;
            arcadeHeading.fontSize = Layout.FontSize(32, scale, 20, 1.3f);
            arcadeDamage.fontSize = Layout.FontSize(64, scale, 42, 1.2f);
            button.fontSize = Layout.FontSize(25, scale, 16, 1.25f);
            number.fontSize = Layout.FontSize(58, scale, 38, 1.2f);
            if (arcadeLogo.font != null && arcadeLogo.font.dynamic)
            { arcadeLogo.font.RequestCharactersInTexture("FUNADOS¡VICTORIA!0123LUCHA", arcadeLogo.fontSize, FontStyle.Normal); GlyphWarmups++; }
            foreach (var style in new[] { arcadeHeading, arcadeDamage })
            {
                if (style.font == null || !style.font.dynamic) continue;
                int floor = Mathf.Max(9, Mathf.RoundToInt(style.fontSize * .7f));
                for (int size = floor; size <= style.fontSize; size++)
                { style.font.RequestCharactersInTexture(style == arcadeDamage ? "0123456789%FUERA" : HudCharacters, size, style.fontStyle); GlyphWarmups++; }
            }
        }

        // One reusable mask, allocated once. No meshes, materials or textures are created during a repaint.
        private Texture2D ArcadeSlant
        {
            get
            {
                if (arcadeSlant != null) return arcadeSlant;
                const int w = 1024, h = 256;
                arcadeSlant = new Texture2D(w, h, TextureFormat.RGBA32, false)
                    { name = "FUNADOS diagonal UI", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float left = (w * .125f - 1) * y / (h - 1), right = w - 1 - w * .125f + w * .125f * y / (h - 1);
                        pixels[y * w + x] = new Color(1, 1, 1, Mathf.Clamp01(Mathf.Min(x - left, right - x)));
                    }
                arcadeSlant.SetPixels(pixels); arcadeSlant.Apply(false, true);
                return arcadeSlant;
            }
        }

        private void Slant(Rect rect, Color color, bool shadow = false)
        {
            Color previous = GUI.color;
            if (shadow)
            {
                GUI.color = ArcadeBlack;
                PaintSlant(new Rect(rect.x + 4, rect.y + 5, rect.width, rect.height));
            }
            GUI.color = color; PaintSlant(rect); GUI.color = previous;
        }

        private void PaintSlant(Rect rect)
        {
            float cut = Mathf.Min(rect.height * .32f, rect.width * .12f);
            GUI.DrawTexture(new Rect(rect.x + cut, rect.y, rect.width - cut * 2, rect.height), pixel);
            GUI.DrawTextureWithTexCoords(new Rect(rect.x, rect.y, cut, rect.height), ArcadeSlant, new Rect(0, 0, .125f, 1));
            GUI.DrawTextureWithTexCoords(new Rect(rect.xMax - cut, rect.y, cut, rect.height), ArcadeSlant, new Rect(.875f, 0, .125f, 1));
        }

        private static Color ArcadeTextOn(Color color) =>
            BrawlHudPalette.Contrast(Color.black, color, ColorVision.Normal) >
            BrawlHudPalette.Contrast(Color.white, color, ColorVision.Normal) ? Color.black : Color.white;

        private void ImpactLabel(Rect rect, string text, GUIStyle style, Color color, TextAnchor? alignment = null)
        {
            Label(new Rect(rect.x + 3, rect.y + 4, rect.width, rect.height), text, style, ArcadeBlack, alignment);
            Label(rect, text, style, color, alignment);
        }

        private bool ArcadeButton(Rect rect, string text, Color color)
        {
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            Color fill = GUI.enabled ? color : Color.Lerp(Card, Muted, .25f);
            if (hover) fill = Color.Lerp(fill, Color.white, .18f);
            if (rect.width >= 100 && rect.height >= 30) Slant(rect, fill, true);
            else Fill(rect, fill);
            Rect content = new Rect(rect.x + rect.width * .09f, rect.y + 2, rect.width * .82f, rect.height - 4);
            // The legacy button style has a background; using it for a label paints over both the panel and its text.
            int size = arcadeHeading.fontSize;
            arcadeHeading.fontSize = button.fontSize;
            Label(content, text, arcadeHeading, ArcadeTextOn(fill), TextAnchor.MiddleCenter);
            arcadeHeading.fontSize = size;
            return clicked;
        }

        private void DrawArcadeMenu()
        {
            if (!portraitsWarmed) { Portraits.Prewarm(); portraitsWarmed = true; }
            Fill(new Rect(0, 0, Width, Height), palette.HighContrast ? ArcadeBlack : new Color(.025f, .19f, .46f));
            Fill(new Rect(0, 0, Width, 150), ArcadeCream);
            Slant(new Rect(930, -20, 760, 190), ArcadeYellow);
            Label(new Rect(72, 13, 670, 115), match.Title, arcadeLogo, ArcadeBlack);
            Label(new Rect(82, 121, 870, 23), "ELIGE A TU LUCHADOR. QUE EMPIECE EL ESCÁNDALO.", small, ArcadeBlack);
            Label(new Rect(1090, 27, 420, 26), "VERSUS LOCAL  /  " + match.DisplayVersion, body, ArcadeBlack, TextAnchor.UpperRight);
            Rect credits = new Rect(1350, 77, 170, 36);
            if (SmallButton(credits, "CRÉDITOS", ArcadeCream)) BrawlCredits.Show();
            Nav("credits", credits, BrawlCredits.Show);
            Rect online = new Rect(1170, 77, 170, 36);
            if (SmallButton(online, "EN LÍNEA", Cyan)) OpenOnline();
            Nav("online", online, OpenOnline);
            Label(new Rect(80, 166, 900, 28), "01 / ELIGE TU POLÉMICA", arcadeHeading, Paper);
            bool enabled = GUI.enabled;
            GUI.enabled = match.CanStartTraining;
            Rect training = new Rect(1010, 158, 316, 38), tutorial = new Rect(1334, 158, 186, 38);
            if (Button(training, "ENTRENAMIENTO", ArcadeYellow)) match.StartTraining();
            Nav("training", training, match.StartTraining);
            if (Button(tutorial, "TUTORIAL", Cyan)) StartTutorial();
            Nav("tutorial-menu", tutorial, StartTutorial);
            GUI.enabled = enabled;

            // 13 fighters in GDD order (BrawlRoster.SelectOrder): two rows of seven and six.
            const int PerRow = 7;
            const float CardW = 123, CardH = 120, Gap = 8;
            for (int slot = 0; slot < BrawlRoster.SelectOrder.Length; slot++)
            {
                int row = slot / PerRow, col = slot % PerRow;
                ArcadeCharacterCard(new Rect(80 + col * (CardW + Gap), 207 + row * (CardH + 8), CardW, CardH), BrawlRoster.SelectOrder[slot]);
            }
            BrawlKit chosen = BrawlRoster.Get(match.SelectedCharacter);
            Label(new Rect(84, 462, 890, 26), chosen.Name.ToUpperInvariant() + " / " + chosen.Role.ToUpperInvariant() + " / " + chosen.Strength, small, Paper);
            Label(new Rect(84, 489, 890, 24), $"Combo de {chosen.JabHits} golpes · Fuerte {chosen.HeavyName} · Especial {chosen.SpecialName} · Super {chosen.SuperName}  ·  {chosen.Weakness}", tiny, Paper);
            Label(new Rect(80, 520, 900, 31), "02 / EL ESCENARIO", arcadeHeading, Paper);
            for (int i = 0; i < match.ArenaCount; i++)
            {
                int choice = i;
                int columns = 4;
                Rect rect = new Rect(80 + (i % columns) * 227, 556 + (i / columns) * 42, 219, 36);
                bool selected = match.ArenaIndex == i;
                if (SmallButton(rect, BrawlArena.NameOf(i, match.UsesStageArt(i) || match.IsSideView).ToUpperInvariant(), selected ? ArcadeYellow : Paper)) match.ArenaIndex = choice;
                Nav("arena-" + i, rect, () => match.ArenaIndex = choice);
            }

            Label(new Rect(80, 642, 900, 32), "03 / LOS RIVALES", arcadeHeading, Paper);
            for (int i = 1; i <= 4; i++)
            {
                int count = i;
                Rect rect = new Rect(80 + (i - 1) * 54, 682, 46, 48);
                if (Button(rect, i.ToString(), match.OpponentCount == i ? ArcadeYellow : Paper)) match.OpponentCount = count;
                Nav("rivals-" + i, rect, () => match.OpponentCount = count);
            }
            int pads = match.LocalCoop ? Mathf.Min(Mathf.Max(0, match.ConnectedPads - (match.P1UsesGamepad ? 1 : 0)), 4) : 0;
            for (int slot = 1; slot <= match.OpponentCount; slot++)
            {
                int player = slot, character = match.SlotCharacters[slot];
                Rect chip = new Rect(310 + (slot - 1) * 168, 678, 160, 60);
                Color color = BrawlHudPalette.Player(slot, match.ColorBlindPalette);
                Fill(chip, Card); Fill(new Rect(chip.x, chip.y, chip.width, 4), color);
                // Left click: next fighter; right click or ← →: previous / next.
                if (Event.current.type == EventType.MouseDown && Event.current.button == 1 && chip.Contains(Event.current.mousePosition))
                { match.CycleCharacter(player, -1); Event.current.Use(); }
                if (GUI.Button(chip, GUIContent.none, GUIStyle.none)) match.CycleCharacter(player);
                Nav("rival-" + slot, chip, () => match.CycleCharacter(player), d => match.CycleCharacter(player, d));
                Portrait(new Rect(chip.x + 5, chip.y + 8, 44, 44), character, 0, color);
                Label(new Rect(chip.x + 57, chip.y + 7, 98, 22), $"P{slot + 1} / {(slot <= pads ? "MANDO" : "IA")}", tiny, color);
                Label(new Rect(chip.x + 57, chip.y + 29, 98, 30), match.CharacterName(character), small, Paper);
            }
            Rect coop = new Rect(80, 748, 570, 34), input = new Rect(664, 748, 316, 34);
            if (SmallButton(coop, match.LocalCoop ? "MANDOS LOCALES ACTIVOS / CAMBIAR A SOLO" : "SOLO CONTRA IA / ACTIVAR MANDOS LOCALES", Paper)) match.LocalCoop = !match.LocalCoop;
            Nav("coop", coop, () => match.LocalCoop = !match.LocalCoop);
            GUI.enabled = match.LocalCoop;
            if (SmallButton(input, match.P1UsesGamepad ? "P1: MANDO" : "P1: TECLADO Y RATÓN", Cyan)) match.P1UsesGamepad = !match.P1UsesGamepad;
            Nav("p1-input", input, () => match.P1UsesGamepad = !match.P1UsesGamepad);
            GUI.enabled = enabled;
            Label(new Rect(84, 788, 890, 28), $"{match.Settings.startingStocks} vidas · {Mathf.RoundToInt(match.Settings.matchSeconds / 60)} min · {match.ConnectedPads} mandos conectados" +
                (match.RejectedPads > 0 ? $" · {match.RejectedPads} sobrantes" : " · rivales: clic para cambiar, clic derecho para volver"), tiny, Paper);
            Rect start = new Rect(70, 824, 920, 56);
            GUI.enabled = match.CanStartMatch;
            if (Button(start, match.CanStartMatch ? "¡LISTOS PARA EL COMBATE!  /  ENTER · A" : "CONECTA LOS MANDOS PARA EMPEZAR", ArcadeYellow)) match.StartMatch();
            Nav("start", start, match.StartMatch);
            GUI.enabled = enabled;
            DrawControls(new Rect(1010, 207, 510, 459), true);
            DrawOptions(new Rect(1010, 682, 510, 198));
        }

        private void ArcadeCharacterCard(Rect rect, int index)
        {
            bool selected = match.SelectedCharacter == index;
            Color accent = selected ? ArcadeYellow : BrawlRoster.Get(index).Accent;
            Fill(new Rect(rect.x + 4, rect.y + 6, rect.width, rect.height), ArcadeBlack);
            Portrait(new Rect(rect.x, rect.y, rect.width, rect.height - 30), index, 0, accent);
            Fill(new Rect(rect.x, rect.yMax - 30, rect.width, 30), selected ? ArcadeYellow : Card);
            Label(new Rect(rect.x + 4, rect.yMax - 28, rect.width - 8, 26), match.CharacterName(index).ToUpperInvariant(), small, selected ? ArcadeBlack : Paper, TextAnchor.MiddleCenter);
            if (selected)
            {
                Border(rect, 3, ArcadeYellow);
                Slant(new Rect(rect.x - 5, rect.y - 5, 52, 26), ArcadeRed);
                Label(new Rect(rect.x + 4, rect.y - 4, 34, 24), "P1", small, Color.white, TextAnchor.MiddleCenter);
            }
            Action choose = () => match.SelectedCharacter = index;
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) choose();
            Nav("char-" + index, rect, choose);
        }

        private void DrawArcadeFighter(Rect rect, BrawlFighter fighter)
        {
            Color accent = fighter.Eliminated ? Muted : PlayerTint(fighter);
            Slant(rect, Card, true);
            Fill(new Rect(rect.x + 8, rect.y, rect.width - 16, 5), accent);
            Rect portrait = new Rect(rect.x + 12, rect.y + 12, 74, 86);
            Portrait(portrait, fighter.CharacterIndex, fighter.SkinIndex, accent);
            if (fighter.Eliminated) Fill(portrait, new Color(0, 0, 0, .65f));
            Shape(new Rect(rect.x + 14, rect.y + 100, 15, 15), fighter.PlayerIndex, accent);
            Label(new Rect(rect.x + 35, rect.y + 98, 50, 22), "P" + (fighter.PlayerIndex + 1), small, accent);
            Label(new Rect(rect.x + 96, rect.y + 9, rect.width - 110, 27), match.CharacterName(fighter.CharacterIndex).ToUpperInvariant(), arcadeHeading, Paper);

            Rect damage = new Rect(rect.x + 94, rect.y + 30, rect.width - 158, 62);
            float pop = fighter.Eliminated ? 1 : DamagePop(fighter);
            Matrix4x4 previous = GUI.matrix;
            if (pop > 1.001f) GUI.matrix = previous * BrawlHudLayout.About(new Vector2(damage.x + 4, damage.center.y), pop);
            ImpactLabel(damage, fighter.Eliminated ? "FUERA" : Mathf.RoundToInt(fighter.Damage) + "%", fighter.Eliminated ? arcadeHeading : arcadeDamage,
                fighter.Eliminated ? Muted : HeatColor(fighter.Damage, palette));
            GUI.matrix = previous;
            int stocks = Mathf.Max(0, fighter.Stocks), icons = Mathf.Min(5, stocks);
            for (int i = 0; i < icons; i++)
            {
                Shape(new Rect(rect.x + 98 + i * 14, rect.y + 92, 12, 14), fighter.PlayerIndex, accent);
                if (Repainting) lifeIconsThisFrame++;
            }
            if (stocks > 5) Label(new Rect(rect.x + 200, rect.y + 89, 48, 22), "×" + stocks, tiny, Paper);
            bool missing = (match.MissingDeviceMask & (1 << fighter.PlayerIndex)) != 0;
            string status = missing ? "SIN MANDO" : fighter.Eliminated ? "#" + fighter.Place : fighter.IsRespawning ? "VOLVIENDO" :
                fighter.Hanging ? "EN EL BORDE" : fighter.Helpless ? "SIN RECUPERACIÓN" :
                match.IsTraining && fighter.PlayerIndex == 1 ? "OBJETIVO" : fighter.IsBot ? "IA" : "LOCAL";
            Label(new Rect(rect.xMax - 78, rect.y + 56, 64, 38), status, tiny, missing ? Pink : Muted, TextAnchor.MiddleRight);
            bool ready = fighter.Meter >= 100 && !fighter.Eliminated;
            Label(new Rect(rect.xMax - 124, rect.y + 91, 110, 20), ready ? "SUPER LISTO" : "ESCÁNDALO", tiny, ready ? Pink : Muted, TextAnchor.UpperRight);
            Fill(new Rect(rect.x + 96, rect.y + 115, rect.width - 112, 6), Track);
            Color meter = ready && !BrawlFeedback.ReducedEffects ? Color.Lerp(Pink, Color.white, (Mathf.Sin(Time.unscaledTime * 8f) + 1) * .25f) : ready ? Pink : accent;
            Fill(new Rect(rect.x + 96, rect.y + 115, (rect.width - 112) * Mathf.Clamp01(fighter.Meter / 100), 6), meter);
        }

        private void DrawArcadeCountdown()
        {
            int count = Mathf.CeilToInt(match.CountdownRemaining);
            Slant(new Rect(570, 275, 460, 210), count > 0 ? ArcadeBlack : ArcadeYellow, true);
            ImpactLabel(new Rect(590, 290, 420, 160), count > 0 ? count.ToString() : "¡LUCHA!", arcadeLogo, count > 0 ? ArcadeYellow : ArcadeBlack, TextAnchor.MiddleCenter);
            Slant(new Rect(420, 507, 760, 55), ArcadeBlack);
            Label(new Rect(450, 517, 700, 35), "SOBREVIVE. EL BORDE ES EL VERDADERO RIVAL.", arcadeHeading, Paper, TextAnchor.MiddleCenter);
        }

        private void DrawArcadeMatchHeader()
        {
            GUI.matrix = Layout.TopScaled(Vector2.zero);
            Slant(new Rect(24, 23, 420, 66), ArcadeBlack, true);
            Label(new Rect(55, 29, 355, 34), match.Arena.DisplayName.ToUpperInvariant(), arcadeHeading, Paper);
            Label(new Rect(58, 65, 350, 22), match.IsTraining ? "COMBAT LAB / SIN LÍMITE" : "VERSUS LOCAL / " + match.Settings.startingStocks + " VIDAS", tiny, ArcadeYellow);
            GUI.matrix = Layout.TopScaled(new Vector2(Width * .5f, 0));
            Slant(new Rect(694, 17, 212, 83), ArcadeBlack, true);
            int seconds = Mathf.CeilToInt(Mathf.Max(0, match.RemainingTime));
            ImpactLabel(new Rect(710, 21, 180, 76), match.IsTraining ? "LAB" : $"{seconds / 60:00}:{seconds % 60:00}", number,
                !match.IsTraining && seconds <= 30 ? Pink : Paper, TextAnchor.MiddleCenter);
            GUI.matrix = Layout.TopScaled(new Vector2(Width, 0));
            Slant(new Rect(1300, 27, 268, 47), ArcadeBlack);
            Label(new Rect(1320, 35, 220, 30), "ESC · START / PAUSA", small, Paper, TextAnchor.MiddleCenter);
        }

        private void DrawArcadeResults()
        {
            BrawlFighter[] fighters = match.Fighters == null ? Array.Empty<BrawlFighter>() : (BrawlFighter[])match.Fighters.Clone();
            Array.Sort(fighters, (a, b) => (a == null ? 99 : a.Place).CompareTo(b == null ? 99 : b.Place));
            BrawlFighter winner = fighters.Length > 0 ? fighters[0] : null;
            Fill(new Rect(0, 0, Width, Height), ArcadeYellow);
            Slant(new Rect(810, -30, 900, 1000), ArcadeRed);
            Label(new Rect(65, 24, 1050, 40), match.Arena.DisplayName.ToUpperInvariant() + " / FIN DEL SHOW", body, ArcadeBlack);
            Label(new Rect(65, 72, 1000, 128), "¡VICTORIA!", arcadeLogo, ArcadeBlack);
            if (winner != null)
            {
                Portrait(new Rect(1080, 72, 440, 470), winner.CharacterIndex, winner.SkinIndex, ArcadeBlack);
                Slant(new Rect(1040, 554, 520, 90), ArcadeBlack, true);
                Label(new Rect(1085, 562, 425, 38), $"#{winner.Place} / P{winner.PlayerIndex + 1}", arcadeHeading, ArcadeYellow);
                Label(new Rect(1085, 601, 425, 34), match.CharacterName(winner.CharacterIndex).ToUpperInvariant(), arcadeHeading, Paper);
                Label(new Rect(1040, 652, 520, 40), "«" + BrawlVoices.Text(VoiceLine.Win, winner.CharacterIndex) + "»", small, ArcadeBlack, TextAnchor.UpperCenter);
            }
            Label(new Rect(78, 209, 900, 28), "PUESTO / LUCHADOR                         VIDAS · DAÑO   /   KO · CAÍDAS · DAÑO TOTAL", tiny, ArcadeBlack);
            float y = 255;
            foreach (var fighter in fighters)
            {
                if (fighter == null) continue;
                Rect row = new Rect(62, y, 930, 75);
                Slant(row, fighter.Place == 1 ? ArcadeBlack : Card, true);
                Color accent = PlayerTint(fighter);
                Label(new Rect(95, y + 8, 70, 52), "#" + fighter.Place, arcadeHeading, fighter.Place == 1 ? ArcadeYellow : Paper);
                Portrait(new Rect(174, y + 7, 59, 59), fighter.CharacterIndex, fighter.SkinIndex, accent);
                Label(new Rect(247, y + 7, 380, 34), $"P{fighter.PlayerIndex + 1} / {match.CharacterName(fighter.CharacterIndex).ToUpperInvariant()}", arcadeHeading, Paper);
                Label(new Rect(250, y + 44, 350, 24), match.IsOnline ? (BrawlOnline.Kinds[fighter.PlayerIndex] == NetSlotKind.Bot ? "RIVAL IA" : fighter.PlayerIndex == match.LocalSlot ? "TÚ" : "JUGADOR EN LÍNEA") : fighter.IsBot ? "RIVAL IA" : "JUGADOR LOCAL", small, accent);
                Label(new Rect(635, y + 8, 302, 25), $"{fighter.Stocks} vidas · {Mathf.RoundToInt(fighter.Damage)}%", small, Paper, TextAnchor.MiddleRight);
                Label(new Rect(635, y + 40, 302, 24), $"{fighter.KOs} KO · {fighter.SelfDestructs} caídas · {Mathf.RoundToInt(fighter.TotalDamageDealt)} daño", tiny, Muted, TextAnchor.MiddleRight);
                y += 86;
            }
            Rect rematch = new Rect(64, 727, 520, 70), back = new Rect(610, 727, 420, 70);
            if (match.IsOnline) { DrawOnlineResultsButtons(rematch, back); return; }
            if (Button(rematch, "¡REVANCHA!  /  ENTER · A", ArcadeRed)) match.StartMatch();
            Nav("rematch", rematch, match.StartMatch);
            if (Button(back, "CAMBIAR LUCHADOR O CANCHA", Paper)) match.ReturnToMenu();
            Nav("results-menu", back, match.ReturnToMenu);
            Label(new Rect(80, 831, 1440, 42), "El puesto lo decide la supervivencia. Partida libre local, sin puntuación competitiva.", small, ArcadeBlack);
        }

        private void DestroyArcadeTextures()
        {
            if (arcadeSlant != null) Destroy(arcadeSlant);
        }
    }
}
