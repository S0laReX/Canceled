using System;
using UnityEngine;

namespace CancelBrawl.Beta
{
    /// <summary>Small, resolution-independent presentation layer for the local prototype.</summary>
    public sealed partial class BrawlHud : MonoBehaviour
    {
        private const float Width = 1600f;
        private const float Height = 900f;
        // SYS-071: every colour comes from the active palette (normal / high contrast × normal / colour-blind).
        private BrawlHudPalette palette = BrawlHudPalette.For(false, false);
        public BrawlHudPalette Palette => palette;
        private Color Ink => palette.Ink;
        private Color Card => palette.Card;
        private Color Paper => palette.Paper;
        private Color Muted => palette.Muted;
        private Color Cyan => palette.Accent;
        private Color Pink => palette.Warning;
        private Color Track => palette.Track;
        /// <summary>HUD colour of a fighter; follows the colour-blind option at once (world effects take it next round).</summary>
        private Color PlayerTint(BrawlFighter fighter) => BrawlHudPalette.Player(fighter.PlayerIndex, match.ColorBlindPalette);
        private BrawlMatch match;
        private Camera markerCamera;
        private bool portraitsWarmed;
        private Texture2D pixel;
        private GUIStyle title, heading, body, small, number, centered, button, markerText, tiny;
        private bool stylesReady;
        private float styleScale = -1, styleText = -1;
        private int smallButtonSize = 12;
        /// <summary>Layout of the current frame (SYS-071); also used by the camera strip and pointer checks.</summary>
        public BrawlHudLayout Layout { get; private set; } = BrawlHudLayout.Compute(1600, 900, 1, 0);

        public void Configure(BrawlMatch owner) => match = owner;

        private void OnDestroy()
        {
            if (pixel != null) Destroy(pixel);
            DestroyCombatTextures();
            DestroyArcadeTextures();
        }

        private void EnsureStyles()
        {
            if (stylesReady) return;
            pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            pixel.name = "Beta UI pixel";
            pixel.SetPixel(0, 0, Color.white);
            pixel.Apply();
            title = TextStyle(76, FontStyle.Bold);
            heading = TextStyle(28, FontStyle.Bold);
            body = TextStyle(20);
            small = TextStyle(15);
            tiny = TextStyle(13);
            number = TextStyle(49, FontStyle.Bold);
            centered = TextStyle(21, FontStyle.Bold, TextAnchor.MiddleCenter);
            markerText = TextStyle(17, FontStyle.Bold, TextAnchor.MiddleCenter);
            button = TextStyle(19, FontStyle.Bold, TextAnchor.MiddleCenter);
            button.normal.background = pixel;
            button.normal.textColor = Ink;
            button.hover.background = pixel;
            button.hover.textColor = Ink;
            button.active.background = pixel;
            button.active.textColor = Ink;
            button.padding = new RectOffset(10, 10, 4, 4);
            if (match.IsProduction) ConfigureArcadeStyles();
            stylesReady = true;
        }

        /// <summary>Applies the text option and a minimum on-screen size (in real pixels) for the dense styles.</summary>
        private void UpdateFontSizes()
        {
            float t = match.TextScale;
            if (Mathf.Approximately(styleScale, Layout.Scale) && Mathf.Approximately(styleText, t)) return;
            styleScale = Layout.Scale; styleText = t;
            body.fontSize = Layout.FontSize(20, t, 15);
            small.fontSize = Layout.FontSize(15, t, 13);
            tiny.fontSize = Layout.FontSize(13, t, 12);
            centered.fontSize = Layout.FontSize(21, t, 15);
            markerText.fontSize = Layout.FontSize(17, t, 14);
            button.fontSize = Layout.FontSize(19, t, 15, 1.25f);
            if (match.IsProduction) UpdateArcadeFontSizes(t);
            smallButtonSize = Layout.FontSize(12, t, 11, 1.25f);
            WarmGlyphs();
        }

        /// <summary>Every character the HUD can print (Spanish text, numbers, symbols of the announcements).</summary>
        private const string HudCharacters = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
                                             "áéíóúüñÁÉÍÓÚÜÑ¿¡·×–—…«»°ºª";
        /// <summary>Glyph sets requested in the font so far (tests).</summary>
        public int GlyphWarmups { get; private set; }

        /// <summary>
        /// Puts every HUD character into the dynamic font at each size the styles can use (including the shrink-to-fit
        /// range), so the first KO announcement or a new label never rebuilds the font texture in the middle of a match.
        /// </summary>
        private void WarmGlyphs()
        {
            foreach (var style in new[] { body, small, tiny, centered, markerText, button, number })
            {
                Font font = style.font ? style.font : GUI.skin.font;
                if (!font || !font.dynamic) continue;
                int floor = Mathf.Max(9, Mathf.RoundToInt(style.fontSize * .7f));
                string glyphs = match.IsProduction && style == number ? "0123456789:LAB" : HudCharacters;
                for (int size = floor; size <= style.fontSize; size++) { font.RequestCharactersInTexture(glyphs, size, style.fontStyle); GlyphWarmups++; }
            }
            foreach (var style in new[] { title, heading })
            {
                Font font = style.font ? style.font : GUI.skin.font;
                if (font && font.dynamic) { font.RequestCharactersInTexture(match.IsProduction && style == title ? "PAUSA0123¡LUCHA!" : HudCharacters, style.fontSize, style.fontStyle); GlyphWarmups++; }
            }
            Font buttons = button.font ? button.font : GUI.skin.font;
            if (buttons && buttons.dynamic) { buttons.RequestCharactersInTexture(HudCharacters, smallButtonSize, button.fontStyle); GlyphWarmups++; }
        }

        /// <summary>Real pixel height of the smallest text style at the current resolution (legibility check).</summary>
        public int BodyFontSize => stylesReady ? body.fontSize : 0;
        public float SmallestTextPixels => stylesReady ? Mathf.Min(tiny.fontSize, small.fontSize) * Layout.Scale : 0;

        /// <summary>Whether a screen point (Input System coordinates, origin bottom-left) is over the lab panel.</summary>
        public bool PointerOverTraining(Vector2 screenPoint)
        {
            var layout = BrawlHudLayout.Compute(Screen.width, Screen.height, match.HudScale, match.Fighters.Length);
            Vector2 canvas = layout.ScreenToCanvas(new Vector2(screenPoint.x, Screen.height - screenPoint.y));
            Vector2 top = new Vector2(canvas.x - layout.PadX, canvas.y);
            Vector2 local = new Vector2(Width + (top.x - Width) / layout.HudScale, top.y / layout.HudScale);
            return Tutorial.Active ? PointerOverTutorial(local) : TrainingRect.Contains(local);
        }

        private static readonly Rect TrainingRect = new Rect(1000, 106, 570, 222);

        private static GUIStyle TextStyle(int size, FontStyle weight = FontStyle.Normal,
            TextAnchor alignment = TextAnchor.UpperLeft)
        {
            return new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                fontStyle = weight,
                alignment = alignment,
                wordWrap = true,
                richText = false,
                normal = { textColor = Color.white },
                padding = new RectOffset(0, 0, 0, 0)
            };
        }

        private void OnGUI()
        {
            if (match == null) return;
            EnsureStyles();
            palette = BrawlHudPalette.For(match.HighContrast, match.ColorBlindPalette);
            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;
            int cards = match.Phase == MatchPhase.Menu || match.Fighters == null ? 0 : match.Fighters.Length;
            Layout = BrawlHudLayout.Compute(Screen.width, Screen.height, match.HudScale, cards);
            UpdateFontSizes();
            Rect screen = new Rect(0, 0, Layout.ViewWidth, Layout.ViewHeight);
            GUI.matrix = Layout.Canvas;
            // The camera reserves exactly this strip (see LateUpdate); repaint it edge to edge every frame.
            Fill(new Rect(0, Layout.ViewHeight - Layout.StripHeight, Layout.ViewWidth, Layout.StripHeight), palette.Strip);
            if (match.Phase == MatchPhase.Menu)
            {
                Fill(screen, new Color(.02f, .03f, .065f, palette.HighContrast ? .97f : .9f));
                GUI.matrix = Layout.Centre;
                if (BrawlCredits.Open)
                {
                    BrawlCredits.Draw(Layout, palette, match.TextScale, match.DisplayVersion);
                    if (Button(BrawlCredits.BackRect, "VOLVER  /  ESC · B", Cyan)) BrawlCredits.Close();
                    Nav("credits-back", BrawlCredits.BackRect, BrawlCredits.Close);
                }
                else DrawMenu();
            }
            else
            {
                GUI.matrix = Layout.Top; DrawWorldMarkers();
                DrawMatch();
                if (match.Phase != MatchPhase.Playing && match.Phase != MatchPhase.Countdown)
                { GUI.matrix = Layout.Canvas; Fill(screen, new Color(.015f, .022f, .045f, palette.HighContrast ? .97f : match.Phase == MatchPhase.Results ? .9f : .87f)); }
                GUI.matrix = Layout.Centre;
                if (match.Phase == MatchPhase.Countdown) DrawCountdown();
                else if (match.Phase == MatchPhase.Paused) DrawPause();
                else if (match.Phase == MatchPhase.Results) DrawResults();
                GUI.matrix = Layout.Canvas; BrawlSubtitles.Draw(Layout, palette, match.TextScale, match.ColorBlindPalette);
            }
            CommitNavigation();
            CommitCombatCounters();
            if (Event.current.type == EventType.Repaint) { FittedTexts = fittedThisFrame; fittedThisFrame = 0; }
            GUI.color = oldColor;
            GUI.matrix = oldMatrix;
        }

        private void DrawWorldMarkers()
        {
            if (match.Fighters == null) return;
            if (markerCamera == null) markerCamera = Camera.main;
            if (markerCamera == null) return;

            // Leave space for the header and stock cards, even when a launch leaves the view.
            Rect field = new Rect(52 - Layout.PadX, 125 * Layout.HudScale, Width - 104 + 2 * Layout.PadX,
                Layout.ViewHeight - Layout.StripHeight - 25 - 125 * Layout.HudScale);
            Matrix4x4 top = Layout.Top;
            int offscreen = 0, danger = 0;
            foreach (BrawlFighter fighter in match.Fighters)
            {
                if (fighter == null || fighter.Eliminated || fighter.IsRespawning ||
                    !fighter.gameObject.activeInHierarchy) continue;
                // SYS-039: anticipate KO limits — near one, the badge turns pink and adds "!" (also when off-camera).
                bool nearLimit = match.Arena != null && match.Arena.DistanceToKoLimit(fighter.transform.position) < KoWarningDistance;
                Vector3 screen = markerCamera.WorldToScreenPoint(fighter.transform.position + Vector3.up * 2.25f);
                Vector2 position = Layout.ScreenToCanvas(new Vector2(screen.x, Screen.height - screen.y)) - new Vector2(Layout.PadX, 0);
                if (screen.z < 0)
                    position = field.center - (position - field.center);

                bool outside = screen.z < 0 || !field.Contains(position);
                string label = "P" + (fighter.PlayerIndex + 1) + (fighter.IsBot ? "  IA" : "");
                if (outside)
                {
                    Vector2 direction = position - field.center;
                    float horizontal = Mathf.Abs(direction.x) / (field.width * .5f);
                    float vertical = Mathf.Abs(direction.y) / (field.height * .5f);
                    string arrow = horizontal > vertical ? direction.x < 0 ? "<" : ">" : direction.y < 0 ? "^" : "v";
                    label = "P" + (fighter.PlayerIndex + 1) + "  " + arrow;
                    position.x = Mathf.Clamp(position.x, field.xMin, field.xMax);
                    position.y = Mathf.Clamp(position.y, field.yMin, field.yMax);
                    offscreen++;
                }
                if (nearLimit) { label += " !"; danger++; }

                GUI.matrix = top * BrawlHudLayout.About(position, Layout.HudScale);
                Rect badge = new Rect(position.x - 50, position.y - 29, 100, 28);
                Color tint = PlayerTint(fighter);
                Fill(badge, nearLimit ? palette.DangerFill : palette.BadgeFill);
                if (nearLimit) Outline(badge, 2, Pink);
                else if (palette.HighContrast) Border(badge, 2, tint);
                Fill(new Rect(badge.x, badge.yMax - 3, badge.width, 3), tint);
                // Shape besides the number and colour (GDD 2.0 §10: edge marker with number and shape).
                Shape(new Rect(badge.x + 6, badge.y + 6, 15, 15), fighter.PlayerIndex, nearLimit ? Paper : tint);
                if (outside && Repainting) shapeMarkersThisFrame++;
                Label(new Rect(badge.x + 22, badge.y, badge.width - 24, badge.height - 3), label,
                    markerText, nearLimit ? Paper : tint);
                DrawComboNear(fighter, new Vector2(position.x, badge.yMax), outside);
            }
            GUI.matrix = top;
            if (Event.current.type == EventType.Repaint) { OffscreenMarkers = offscreen; DangerMarkers = danger; }
        }

        /// <summary>Badges warn when a fighter is closer than this to a KO limit (SYS-039).</summary>
        public const float KoWarningDistance = 3f;
        /// <summary>Fighter badges drawn at the screen edge / in KO-limit danger in the last frame (for checks).</summary>
        public int OffscreenMarkers { get; private set; }
        public int DangerMarkers { get; private set; }

        // ───────────────────────── Menu ─────────────────────────
        private void DrawMenu()
        {
            if (match.IsProduction && ShowOnline) { DrawOnline(); return; }
            if (match.IsProduction) { DrawArcadeMenu(); return; }
            if (!portraitsWarmed) { Portraits.Prewarm(); portraitsWarmed = true; }
            Fill(new Rect(80, 46, 65, 5), Cyan);
            Label(new Rect(80, 58, 800, 86), match.Title, title, Paper);
            Label(new Rect(84, 146, 820, 34), match.IsSideView ? "Combos aéreos. Golpes y poderes. Fuera de la plataforma." : "El último en pie se queda con la cancha.", heading, Muted);
            Label(new Rect(1010, 70, 510, 26), "LOCAL  /  " + match.DisplayVersion, body, Cyan, TextAnchor.UpperRight);
            Rect creditsRect = new Rect(1010, 66, 140, 30);
            if (SmallButton(creditsRect, "CRÉDITOS", Muted)) BrawlCredits.Show();
            Nav("credits", creditsRect, BrawlCredits.Show);
            Label(new Rect(1010, 102, 510, 52), "Empuja a tus rivales fuera del escenario.\n100 % de daño no elimina por sí solo.", small, Paper, TextAnchor.UpperRight);
            bool menuEnabled = GUI.enabled;
            GUI.enabled = match.CanStartTraining;
            Rect trainingRect = new Rect(1010, 158, 316, 32), tutorialRect = new Rect(1334, 158, 186, 32);
            if (match.IsProduction)
            {
                if (Button(trainingRect, "ENTRENAMIENTO / COMBAT LAB", Cyan)) match.StartTraining();
                Nav("training", trainingRect, match.StartTraining);
                // SYS-076: combo and recovery tutorial inside the lab, without a clock.
                if (Button(tutorialRect, "TUTORIAL", Cyan)) StartTutorial();
                Nav("tutorial-menu", tutorialRect, StartTutorial);
            }
            GUI.enabled = menuEnabled;

            Panel(new Rect(80, 196, 900, 606));
            // 01 · fighter: one card per character, in the order of the GDD (CH01…CH13), two rows of six.
            Label(new Rect(104, 208, 852, 28), "01  TU LUCHADOR  (P1)", body, Muted);
            Label(new Rect(560, 118, 440, 24), "Flechas / cruceta: moverse  ·  Enter / A: elegir  ·  ← →: ajustar", small, Muted);
            int columns = Mathf.Max(1, Mathf.CeilToInt(BrawlRoster.Count / 2f));
            float cardWidth = Mathf.Min(162, (852 - (columns - 1) * 6) / (float)columns);
            for (int p = 0; p < BrawlRoster.Count; p++)
            {
                int index = p < BrawlRoster.SelectOrder.Length ? BrawlRoster.SelectOrder[p] : p;
                Rect card = new Rect(104 + (p % columns) * (cardWidth + 6), 238 + (p / columns) * 96, cardWidth, 90);
                CharacterCard(card, BrawlRoster.Get(index), match.SelectedCharacter == index, index);
            }
            BrawlKit chosen = BrawlRoster.Get(match.SelectedCharacter);
            Fill(new Rect(104, 432, 852, 46), Card);
            Fill(new Rect(104, 432, 4, 46), chosen.Accent);
            Label(new Rect(116, 434, 836, 22), $"{chosen.Name.ToUpperInvariant()}  ·  {chosen.Role}   —   {chosen.Strength}  Débil: {chosen.Weakness}", tiny, Paper);
            Label(new Rect(116, 455, 836, 22),
                $"Combo {chosen.JabHits} golpes  ·  Fuerte {chosen.HeavyName}  ·  Especial {chosen.SpecialName}  ·  Recuperación {chosen.RecoveryName}  ·  Super {chosen.SuperName}", tiny, Muted);

            // 02 · court
            Label(new Rect(104, 484, 700, 26), "02  CANCHA", body, Muted);
            int arenas = match.ArenaCount;
            bool twoRows = arenas > 4; // eight arenas: two rows of four, the description of the selected one beside the heading
            if (twoRows)
                Label(new Rect(260, 486, 696, 24), BrawlArena.DescriptionOf(match.ArenaIndex, match.UsesStageArt(match.ArenaIndex) || match.IsSideView), small, Muted);
            for (int i = 0; i < arenas; i++)
            {
                Rect rect = twoRows ? new Rect(104 + (i % 4) * 214, 514 + (i / 4) * 38, 206, 34) : new Rect(104 + i * 214, 514, 206, 70);
                bool selected = match.ArenaIndex == i;
                Fill(rect, selected ? new Color(Cyan.r * .16f, Cyan.g * .16f, Cyan.b * .16f, 1f) : Card);
                Fill(new Rect(rect.x, rect.y, 4, rect.height), selected ? Cyan : Muted * .5f);
                if (selected && palette.HighContrast) Border(rect, 2, Cyan);
                int arena = i;
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) match.ArenaIndex = arena;
                Nav("arena-" + i, rect, () => match.ArenaIndex = arena);
                Label(new Rect(rect.x + 14, rect.y + (twoRows ? 5 : 10), rect.width - 22, 24), BrawlArena.NameOf(i, match.UsesStageArt(i) || match.IsSideView).ToUpperInvariant(), small, selected ? Cyan : Paper);
                if (!twoRows) Label(new Rect(rect.x + 14, rect.y + 34, rect.width - 22, 36), BrawlArena.DescriptionOf(i, match.UsesStageArt(i)), tiny, Muted);
            }

            // 03 · rivals
            Label(new Rect(104, 594, 852, 26), "03  RIVALES  ·  elegir o ← →: cambiar personaje", body, Muted);
            for (int i = 1; i <= 4; i++)
            {
                int choice = i;
                Rect countRect = new Rect(104 + (i - 1) * 56, 624, 48, 46);
                if (Button(countRect, i.ToString(), match.OpponentCount == i ? Cyan : Muted)) match.OpponentCount = choice;
                Nav("rivals-" + i, countRect, () => match.OpponentCount = choice);
            }
            int pads = match.LocalCoop ? Mathf.Min(Mathf.Max(0, match.ConnectedPads - (match.P1UsesGamepad ? 1 : 0)), 4) : 0;
            for (int slot = 1; slot <= match.OpponentCount; slot++)
            {
                Rect chip = new Rect(338 + (slot - 1) * 156, 624, 148, 46);
                int character = match.SlotCharacters[slot];
                BrawlKit kit = BrawlRoster.Get(character);
                Fill(chip, Card);
                Fill(new Rect(chip.x, chip.yMax - 3, chip.width, 3), kit.Accent);
                int chipSlot = slot;
                Event click = Event.current;
                if (click.type == EventType.MouseDown && click.button == 1 && chip.Contains(click.mousePosition))
                { match.CycleCharacter(chipSlot, -1); click.Use(); }
                if (GUI.Button(chip, GUIContent.none, GUIStyle.none)) match.CycleCharacter(chipSlot);
                Nav("rival-" + slot, chip, () => match.CycleCharacter(chipSlot), d => match.CycleCharacter(chipSlot, d));
                Label(new Rect(chip.x + 8, chip.y + 4, chip.width - 42, 20), $"P{slot + 1}  ·  {(slot <= pads ? "MANDO" : "IA")}", tiny, Muted);
                Portrait(new Rect(chip.xMax - 34, chip.y + 6, 30, 30), character, 0, kit.Accent);
                Label(new Rect(chip.x + 8, chip.y + 21, chip.width - 44, 22), match.CharacterName(character), small, Paper);
            }
            Rect coopRect = new Rect(104, 680, 852, 40), p1Rect = new Rect(104, 728, 320, 32);
            if (Button(coopRect,
                    match.LocalCoop ? "MANDOS LOCALES ACTIVOS  ·  elegir para jugar solo" :
                        "JUGAR SOLO CONTRA IA  ·  elegir para sumar mandos", new Color(.69f, .75f, .86f)))
                match.LocalCoop = !match.LocalCoop;
            Nav("coop", coopRect, () => match.LocalCoop = !match.LocalCoop);
            GUI.enabled = match.LocalCoop;
            if (Button(p1Rect, match.P1UsesGamepad ? "P1: MANDO" : "P1: TECLADO Y RATÓN", Cyan))
                match.P1UsesGamepad = !match.P1UsesGamepad;
            Nav("p1-input", p1Rect, () => match.P1UsesGamepad = !match.P1UsesGamepad);
            GUI.enabled = menuEnabled;
            string padInfo = $"Mandos: {match.ConnectedPads}.  " + (match.LocalCoop && match.P1UsesGamepad ? "Dos mandos como mínimo para versus." : "Conecta mandos antes de empezar.");
            if (match.RejectedPads > 0) padInfo += $"  {match.RejectedPads} mando(s) sobrante(s) no participan: máximo 5 jugadores.";
            Label(new Rect(438, 726, 518, 40), padInfo, small, match.RejectedPads > 0 ? Pink : Muted);
            Label(new Rect(104, 768, 852, 30), $"{match.Settings.startingStocks} vidas  ·  {Mathf.RoundToInt(match.Settings.matchSeconds / 60)} minutos  ·  mayor daño = mayor empuje  ·  partida libre sin rating", small, Muted);

            GUI.enabled = match.CanStartMatch;
            Rect startRect = new Rect(80, 818, 900, 62);
            if (Button(startRect, match.CanStartMatch ? $"ENTRAR A {BrawlArena.NameOf(match.ArenaIndex, match.UsesStageArt(match.ArenaIndex)).ToUpperInvariant()}   /   ENTER · A" : "CONECTA DOS MANDOS PARA INICIAR", Cyan)) match.StartMatch();
            Nav("start", startRect, match.StartMatch);
            GUI.enabled = menuEnabled;
            DrawControls(new Rect(1010, 196, 510, 470), true);
            DrawOptions(new Rect(1010, 682, 510, 198));
        }

        /// <summary>Select card: big portrait, name and role; the selected one glows in its colour. One model per character.</summary>
        private void CharacterCard(Rect rect, BrawlKit kit, bool selected, int index)
        {
            Color accent = kit.Accent;
            Fill(rect, selected ? new Color(accent.r * .22f, accent.g * .22f, accent.b * .22f, 1f) : Card);
            Fill(new Rect(rect.x, rect.yMax - (selected ? 5 : 3), rect.width, selected ? 5 : 3), selected ? accent : accent * .45f);
            if (selected) Border(rect, 2, accent);
            Action choose = () => match.SelectedCharacter = index;
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) choose();
            Nav("char-" + index, rect, choose);
            float size = Mathf.Min(54, rect.width - 12);
            Portrait(new Rect(rect.x + (rect.width - size) * .5f, rect.y + 5, size, size), index, 0, selected ? accent : Muted * .6f);
            Label(new Rect(rect.x + 4, rect.y + size + 6, rect.width - 8, 20), match.CharacterName(index).ToUpperInvariant(), tiny, selected ? accent : Paper, TextAnchor.UpperCenter);
            Label(new Rect(rect.x + 4, rect.y + size + 22, rect.width - 8, 18), kit.Skins.Length == 0 ? "modelo provisional" : kit.Role, tiny, Muted, TextAnchor.UpperCenter);
        }

        private void DrawOptions(Rect rect)
        {
            Panel(rect);
            float x = rect.x + 24, y = rect.y + 16;
            string[] tabNames = { "GENERAL", "MANDO", "PANTALLA", "AUDIO" }, tabIds = { "tab-general", "tab-pad", "tab-display", "tab-audio" };
            Label(new Rect(x, y, rect.width - 48 - tabNames.Length * 80 - 6, 30), "OPCIONES", heading, Paper);
            for (int i = 0; i < tabNames.Length; i++)
            {
                int page = i;
                Rect tab = new Rect(rect.xMax - 24 - (tabNames.Length - i) * 80, y + 2, 76, 26);
                if (SmallButton(tab, tabNames[i], match.OptionsPage == i ? Cyan : Muted)) match.OptionsPage = page;
                Nav(tabIds[i], tab, () => match.OptionsPage = page);
            }
            y += 40;
            if (match.OptionsPage == 1) { DrawPadOptions(x, y, rect.width - 48); return; }
            if (match.OptionsPage == 2) { DrawDisplayOptions(x, y, rect.width - 48); return; }
            if (match.OptionsPage == 3) { DrawAudioOptions(x, y, rect.width - 48); return; }
            Label(new Rect(x, y + 8, 250, 26), "Reducir destellos y temblor", small, Muted);
            Rect reducedRect = new Rect(rect.xMax - 150, y, 126, 36);
            if (Button(reducedRect, BrawlFeedback.ReducedEffects ? "SÍ" : "NO", BrawlFeedback.ReducedEffects ? Cyan : Muted))
                match.SetReducedEffects(!BrawlFeedback.ReducedEffects);
            Nav("opt-reduced", reducedRect, () => match.SetReducedEffects(!BrawlFeedback.ReducedEffects));
            y += 46;
            VolumeRow("opt-sfx", new Rect(x, y, rect.width - 48, 36), "Efectos", BrawlFeedback.SfxVolume, v => match.SetVolumes(v, BrawlFeedback.MusicVolume));
            y += 46;
            VolumeRow("opt-music", new Rect(x, y, rect.width - 48, 36), "Música", BrawlFeedback.MusicVolume, v => match.SetVolumes(BrawlFeedback.SfxVolume, v));
        }

        /// <summary>AUDIO-428 to 434: one row per bus; Master scales the other four, 0 % silences a bus.</summary>
        private void DrawAudioOptions(float x, float y, float width)
        {
            string[] ids = { "audio-master", "audio-music", "audio-sfx", "audio-voice", "audio-ui" };
            for (int i = 0; i < BrawlAudio.BusCount; i++)
            {
                var bus = (BrawlAudioBus)i;
                float value = BrawlAudio.Volume(bus);
                StepRow(ids[i], new Rect(x, y, width, 25), BrawlAudio.BusNames[i], value <= 0 ? "silencio" : $"{Mathf.RoundToInt(value * 100)} %",
                    value, d => match.SetBusVolume(bus, Mathf.Round((value + d * .1f) * 10) / 10));
                y += 28;
            }
        }

        /// <summary>SYS-071: text and HUD size. Text never renders below a legible pixel size, whatever the resolution.</summary>
        private void DrawDisplayOptions(float x, float y, float width)
        {
            const float row = 34;
            StepRow("display-text", new Rect(x, y, width, row - 4), "Tamaño de texto", $"{Mathf.RoundToInt(match.TextScale * 100)} %",
                Mathf.InverseLerp(BrawlHudLayout.MinScaleOption, BrawlHudLayout.MaxScaleOption, match.TextScale),
                d => match.SetDisplayScale(match.TextScale + d * .15f, match.HudScale));
            y += row;
            StepRow("display-hud", new Rect(x, y, width, row - 4), "Tamaño del HUD", $"{Mathf.RoundToInt(match.HudScale * 100)} %",
                Mathf.InverseLerp(BrawlHudLayout.MinScaleOption, BrawlHudLayout.MaxScaleOption, match.HudScale),
                d => match.SetDisplayScale(match.TextScale, match.HudScale + d * .15f));
            y += row;
            // SYS-071: high contrast and colour-blind palette, one toggle each on a shared row.
            float half = (width - 16) / 3f;
            Rect contrastRect = new Rect(x, y, half, row - 4), colourRect = new Rect(x + half + 8, y, half, row - 4), subtitleRect = new Rect(x + 2 * (half + 8), y, half, row - 4);
            if (SmallButton(subtitleRect, "SUBTÍTULOS: " + (match.Subtitles ? "SÍ" : "NO"), match.Subtitles ? Cyan : Muted)) match.SetSubtitles(!match.Subtitles);
            Nav("display-subtitles", subtitleRect, () => match.SetSubtitles(!match.Subtitles));
            if (SmallButton(contrastRect, "ALTO CONTRASTE: " + (match.HighContrast ? "SÍ" : "NO"), match.HighContrast ? Cyan : Muted))
                match.SetAccessibility(!match.HighContrast, match.ColorBlindPalette);
            Nav("display-contrast", contrastRect, () => match.SetAccessibility(!match.HighContrast, match.ColorBlindPalette));
            if (SmallButton(colourRect, "DALTONISMO: " + (match.ColorBlindPalette ? "SÍ" : "NO"), match.ColorBlindPalette ? Cyan : Muted))
                match.SetAccessibility(match.HighContrast, !match.ColorBlindPalette);
            Nav("display-colorblind", colourRect, () => match.SetAccessibility(match.HighContrast, !match.ColorBlindPalette));
            y += row;
            // Fullscreen toggle (also F11 and Alt+Enter); Unity remembers the mode between runs.
            Rect fullscreenRect = new Rect(x, y, half, row - 4);
            if (SmallButton(fullscreenRect, "PANTALLA COMPLETA: " + (match.Fullscreen ? "SÍ" : "NO"), match.Fullscreen ? Cyan : Muted)) match.ToggleFullscreen();
            Nav("display-fullscreen", fullscreenRect, match.ToggleFullscreen);
            // The panel is 198 px tall: the info line shares this last row instead of adding one.
            Label(new Rect(x + half + 8, y, width - half - 8, row - 4),
                $"{Screen.width}×{Screen.height} · texto mín. {Mathf.RoundToInt(SmallestTextPixels)} px · también F11 o Alt+Enter", tiny, Muted);
        }

        /// <summary>SYS-026: stick deadzones, response curve and vibration; the d-pad stays a digital alternative.</summary>
        private void DrawPadOptions(float x, float y, float width)
        {
            const float row = 34;
            StepRow("pad-move", new Rect(x, y, width, row - 4), "Zona muerta mover", $"{Mathf.RoundToInt(match.MoveDeadzone * 100)} %",
                Mathf.InverseLerp(BrawlInputTuning.MinDeadzone, BrawlInputTuning.MaxDeadzone, match.MoveDeadzone),
                d => match.SetStickTuning(match.MoveDeadzone + d * .05f, match.AimDeadzone, match.StickResponse));
            y += row;
            StepRow("pad-aim", new Rect(x, y, width, row - 4), "Zona muerta orientar", $"{Mathf.RoundToInt(match.AimDeadzone * 100)} %",
                Mathf.InverseLerp(BrawlInputTuning.MinDeadzone, BrawlInputTuning.MaxDeadzone, match.AimDeadzone),
                d => match.SetStickTuning(match.MoveDeadzone, match.AimDeadzone + d * .05f, match.StickResponse));
            y += row;
            string response = match.StickResponse > 1.01f ? "rápida" : match.StickResponse < .99f ? "fina" : "lineal";
            StepRow("pad-response", new Rect(x, y, width, row - 4), "Respuesta palanca", $"{match.StickResponse:0.00} {response}",
                Mathf.InverseLerp(BrawlInputTuning.MinResponse, BrawlInputTuning.MaxResponse, match.StickResponse),
                d => match.SetStickTuning(match.MoveDeadzone, match.AimDeadzone, match.StickResponse + d * .25f));
            y += row;
            StepRow("pad-vibration", new Rect(x, y, width, row - 4), "Vibración", match.VibrationStrength <= 0 ? "apagada" : $"{Mathf.RoundToInt(match.VibrationStrength * 100)} %",
                match.VibrationStrength, d => match.SetVibration(match.VibrationStrength + d * .25f));
        }

        /// <summary>Label · value · [–] bar [+] row; <paramref name="step"/> receives -1 or +1.</summary>
        private void StepRow(string id, Rect rect, string name, string value, float fraction, Action<int> step)
        {
            Nav(id, new Rect(rect.xMax - 200, rect.y, 200, rect.height), null, step);
            Label(new Rect(rect.x, rect.y + 6, 170, 24), name, small, Muted);
            Label(new Rect(rect.x + 168, rect.y + 6, 92, 24), value, tiny, Paper);
            if (Button(new Rect(rect.xMax - 200, rect.y, 38, rect.height), "–", Muted)) step(-1);
            Fill(new Rect(rect.xMax - 154, rect.y + rect.height * .5f - 4, 108, 8), Track);
            Fill(new Rect(rect.xMax - 154, rect.y + rect.height * .5f - 4, 108 * Mathf.Clamp01(fraction), 8), Cyan);
            if (Button(new Rect(rect.xMax - 38, rect.y, 38, rect.height), "+", Muted)) step(1);
        }

        private void VolumeRow(string id, Rect rect, string name, float value, Action<float> apply)
        {
            Nav(id, new Rect(rect.xMax - 236, rect.y, 236, rect.height), null, d => apply(Mathf.Round((value + d * .1f) * 10) / 10));
            Label(new Rect(rect.x, rect.y + 8, 140, 26), name, small, Muted);
            if (Button(new Rect(rect.xMax - 236, rect.y, 44, rect.height), "–", Muted)) apply(Mathf.Round((value - .1f) * 10) / 10);
            Fill(new Rect(rect.xMax - 184, rect.y + 14, 132, 8), Track);
            Fill(new Rect(rect.xMax - 184, rect.y + 14, 132 * value, 8), Cyan);
            if (Button(new Rect(rect.xMax - 44, rect.y, 44, rect.height), "+", Muted)) apply(Mathf.Round((value + .1f) * 10) / 10);
        }

        // ───────────────────────── Match ─────────────────────────
        private void DrawMatch()
        {
            if (match.IsProduction) DrawArcadeMatchHeader();
            else
            {
            GUI.matrix = Layout.TopScaled(Vector2.zero);
            Panel(new Rect(25, 22, 360, 68));
            Label(new Rect(42, 31, 330, 28), match.Title, body, Paper);
            Label(new Rect(42, 63, 330, 20), (match.IsSideView ? "2.5D  ·  " : "BETA LOCAL  ·  ") + match.Arena.DisplayName.ToUpperInvariant(), small, Cyan);
            GUI.matrix = Layout.TopScaled(new Vector2(Width * .5f, 0));
            Panel(new Rect(710, 18, 180, 72));
            int seconds = Mathf.CeilToInt(Mathf.Max(0, match.RemainingTime));
            Label(new Rect(710, 18, 180, 72), match.IsTraining ? "LAB" : $"{seconds / 60:00}:{seconds % 60:00}", number,
                seconds <= 30 ? Pink : Paper, TextAnchor.MiddleCenter);
            GUI.matrix = Layout.TopScaled(new Vector2(Width, 0));
            Label(new Rect(1190, 30, 380, 34), "ESC · START  /  PAUSA", small, Muted, TextAnchor.UpperRight);
            }
            if (match.IsTraining && Tutorial.Active) DrawTutorial();
            else if (match.IsTraining) DrawTraining();
            if (!string.IsNullOrEmpty(match.Announcement) && match.Phase == MatchPhase.Playing)
            {
                GUI.matrix = Layout.TopScaled(new Vector2(Width * .5f, 112));
                Panel(new Rect(440, 112, 720, 47));
                Label(new Rect(450, 114, 700, 43), match.Announcement, body, Paper, TextAnchor.MiddleCenter);
            }

            BrawlFighter[] fighters = match.Fighters;
            GUI.matrix = Layout.Bottom;
            if (fighters != null && fighters.Length > 0)
            {
                float cardWidth = BrawlHudLayout.CardWidth(fighters.Length);
                float start = (Width - (cardWidth * fighters.Length + 12 * (fighters.Length - 1))) * .5f;
                for (int i = 0; i < fighters.Length; i++)
                {
                    if (fighters[i] != null) DrawFighter(new Rect(start + i * (cardWidth + 12), 738, cardWidth, 124), fighters[i]);
                }
            }
            GUI.matrix = Layout.Hint;
            Label(new Rect(25, 876, BrawlHudLayout.HintWidth, 22),
                match.IsSideView
                    ? $"{KeyLabel(BrawlAction.MoveLeft)}/{KeyLabel(BrawlAction.MoveRight)} mover · {KeyLabel(BrawlAction.MoveUp)}/{KeyLabel(BrawlAction.MoveDown)} + golpe: arriba/abajo · {KeyLabel(BrawlAction.Jump)} doble salto · " +
                      $"{KeyLabel(BrawlAction.MoveDown)}+{KeyLabel(BrawlAction.Jump)} bajar · {KeyLabel(BrawlAction.Basic)}/{KeyLabel(BrawlAction.Heavy)} básico/fuerte · {KeyLabel(BrawlAction.Special)} poder · " +
                      $"{KeyLabel(BrawlAction.Recovery)} recuperar · {KeyLabel(BrawlAction.Dodge)} esquiva (quieto o rodando) · borde: se agarra solo · {KeyLabel(BrawlAction.Super)} super"
                    : $"{MoveLabel()} mover   ·   RATÓN orientar   ·   {KeyLabel(BrawlAction.Jump)} doble salto   ·   {KeyLabel(BrawlAction.Basic)} / {KeyLabel(BrawlAction.Heavy)} básico / fuerte   ·   " +
                      $"{KeyLabel(BrawlAction.Special)} especial   ·   {KeyLabel(BrawlAction.Recovery)} recuperar   ·   {KeyLabel(BrawlAction.Dodge)} esquiva   ·   {KeyLabel(BrawlAction.Super)} super   ·   {KeyLabel(BrawlAction.FastFall)} caer",
                small, Paper, TextAnchor.MiddleCenter);
            GUI.matrix = Layout.Top;
        }

        private void DrawTraining()
        {
            Panel(TrainingRect);
            Label(new Rect(1016, 114, 540, 26), "ENTRENAMIENTO  ·  objetivo sin entradas", body, Cyan);
            Label(new Rect(1016, 148, 245, 24), $"Daño inicial: {match.TrainingDamage:0}%", small, Paper);
            bool oldEnabled = GUI.enabled;
            GUI.enabled = match.Phase == MatchPhase.Playing;
            if (Button(new Rect(1260, 146, 62, 32), "−25", Muted)) match.SetTrainingDamage(match.TrainingDamage - 25);
            if (Button(new Rect(1330, 146, 62, 32), "+25", Muted)) match.SetTrainingDamage(match.TrainingDamage + 25);
            if (Button(new Rect(1400, 146, 150, 32), "REINICIAR", Cyan)) match.ResetTraining();
            if (Button(new Rect(1016, 190, 258, 34), match.ShowCombatVolumes ? "VOLÚMENES: SÍ" : "VOLÚMENES: NO", Muted))
                match.ShowCombatVolumes = !match.ShowCombatVolumes;
            if (Button(new Rect(1286, 190, 264, 34), "SUPER LISTO", Pink)) match.FillTrainingMeter();
            Rect tutorialRect = new Rect(1016, 234, 534, 34);
            if (Button(tutorialRect, Tutorial.Active ? "TUTORIAL: SALIR" : "TUTORIAL DE COMBO Y RECUPERACIÓN", Cyan)) ToggleTutorial();
            GUI.enabled = oldEnabled;
            Label(new Rect(1016, 278, 530, 42), "Amarillo: aún no golpea · rojo: activo. Melee, proyectiles, zonas,\nemisor y onda; paredes bloquean. Cruz baja: raíz · alta: pecho.", small, Muted);
        }

        private void DrawCountdown()
        {
            if (match.IsProduction) { DrawArcadeCountdown(); return; }
            int count = Mathf.CeilToInt(match.CountdownRemaining);
            string value = count > 0 ? count.ToString() : "¡LUCHA!";
            Panel(new Rect(645, 304, 310, 163));
            Label(new Rect(645, 310, 310, 135), value, title, Cyan, TextAnchor.MiddleCenter);
            Label(new Rect(470, 485, 660, 52), "Sobrevive. El borde es el verdadero rival.", centered, Paper);
        }

        private void DrawPause()
        {
            Panel(new Rect(130, 180, 530, 420));
            Label(new Rect(166, 210, 458, 70), "PAUSA", title, Paper);
            string pauseText = match.DevicePause
                ? match.MissingDeviceMask != 0 ? "Falta mando: " + match.MissingDeviceNames + ". Reconéctalo o pulsa Start en uno nuevo para ocupar el puesto libre."
                    : "Mandos recuperados. Pulsa Continuar o Start para reanudar."
                : "Toma aire. La cancha puede esperar.";
            Label(new Rect(170, 300, 420, 90), pauseText, body, Muted);
            bool previous = GUI.enabled;
            GUI.enabled = match.MissingDeviceMask == 0;
            Rect continueRect = new Rect(170, 400, 450, 62), assignRect = new Rect(170, 470, 450, 40), menuRect = new Rect(170, 526, 450, 58);
            if (Button(continueRect, "CONTINUAR  /  ESC · B", Cyan)) match.TogglePause();
            Nav("continue", continueRect, match.TogglePause);
            GUI.enabled = previous;
            if (match.DevicePause && match.MissingDeviceMask != 0)
            {
                if (Button(assignRect, "ASIGNAR MANDOS DISPONIBLES", Cyan)) match.ReassignMissingDevices();
                Nav("assign", assignRect, match.ReassignMissingDevices);
            }
            else if (match.IsTraining)
            {
                if (Button(assignRect, Tutorial.Active ? "SALIR DEL TUTORIAL" : "TUTORIAL DE COMBO Y RECUPERACIÓN", Cyan)) ToggleTutorial();
                Nav("tutorial", assignRect, ToggleTutorial);
            }
            if (Button(menuRect, "VOLVER AL MENÚ", Muted)) match.ReturnToMenu();
            Nav("menu", menuRect, match.ReturnToMenu);
            DrawOptions(new Rect(130, 616, 530, 198));
            DrawControls(new Rect(720, 180, 750, 470), false);
        }

        private void DrawResults()
        {
            if (match.IsProduction) { DrawArcadeResults(); return; }
            Panel(new Rect(260, 70, 1080, 760));
            Label(new Rect(300, 98, 1000, 42), match.Arena.DisplayName.ToUpperInvariant() + " TIENE UN VEREDICTO", heading, Cyan);
            Label(new Rect(300, 146, 1000, 92), "RESULTADOS", title, Paper);
            Label(new Rect(870, 252, 430, 20), "VIDAS · DAÑO     KO · CAÍDAS PROPIAS · DAÑO INFLIGIDO", tiny, Muted, TextAnchor.UpperRight);
            BrawlFighter[] fighters = match.Fighters == null ? Array.Empty<BrawlFighter>() :
                (BrawlFighter[])match.Fighters.Clone();
            Array.Sort(fighters, (a, b) => (a == null ? 99 : a.Place).CompareTo(b == null ? 99 : b.Place));
            // Winner spotlight: big portrait in the winner's colour and their victory line.
            if (fighters.Length > 0 && fighters[0] != null)
            {
                BrawlFighter winner = fighters[0];
                Color tint = PlayerTint(winner);
                Rect spot = new Rect(1150, 92, 150, 150);
                Fill(new Rect(spot.x - 6, spot.y - 6, spot.width + 12, spot.height + 12), new Color(tint.r * .3f, tint.g * .3f, tint.b * .3f, 1));
                Portrait(spot, winner.CharacterIndex, winner.SkinIndex, tint);
                Label(new Rect(700, 146, 440, 40), "GANA " + match.CharacterName(winner.CharacterIndex).ToUpperInvariant(), heading, tint, TextAnchor.UpperRight);
                Label(new Rect(700, 190, 440, 40), "«" + BrawlVoices.Text(VoiceLine.Win, winner.CharacterIndex) + "»", small, Paper, TextAnchor.UpperRight);
            }
            float y = 280;
            foreach (BrawlFighter fighter in fighters)
            {
                if (fighter == null) continue;
                Color accent = fighter.Place == 1 ? Cyan : Muted;
                Fill(new Rect(300, y, 1000, 72), Card);
                Fill(new Rect(300, y, 5, 72), PlayerTint(fighter));
                Label(new Rect(320, y + 14, 82, 44), $"#{fighter.Place}", heading, accent);
                Portrait(new Rect(400, y + 8, 56, 56), fighter.CharacterIndex, fighter.SkinIndex, PlayerTint(fighter));
                Label(new Rect(470, y + 10, 400, 30), $"P{fighter.PlayerIndex + 1}  {match.CharacterName(fighter.CharacterIndex)}", heading, PlayerTint(fighter));
                Label(new Rect(474, y + 44, 400, 20), fighter.IsBot ? "RIVAL IA" : "JUGADOR LOCAL", small, Muted);
                Label(new Rect(850, y + 10, 430, 28), $"{fighter.Stocks} vidas  ·  {Mathf.RoundToInt(fighter.Damage)}%", body, Paper, TextAnchor.MiddleRight);
                Label(new Rect(850, y + 42, 430, 22),
                    $"{fighter.KOs} KO  ·  {fighter.SelfDestructs} caídas propias  ·  {Mathf.RoundToInt(fighter.TotalDamageDealt)} daño", small, Muted, TextAnchor.MiddleRight);
                y += 82;
            }
            Rect rematchRect = new Rect(300, 712, 490, 58), backRect = new Rect(810, 712, 490, 58);
            if (Button(rematchRect, "REVANCHA  /  ENTER · A", Cyan)) match.StartMatch();
            Nav("rematch", rematchRect, match.StartMatch);
            if (Button(backRect, "CAMBIAR LUCHADOR O CANCHA", Muted)) match.ReturnToMenu();
            Nav("results-menu", backRect, match.ReturnToMenu);
            Label(new Rect(300, 782, 1000, 40), "Partida libre local · sin puntuación competitiva. KO y daño son estadísticas: el puesto lo decide la supervivencia.", small, Muted, TextAnchor.MiddleCenter);
        }

        /// <summary>
        /// Controls table drawn from <see cref="BrawlMatch.Bindings"/> — the same data gameplay reads — with the
        /// real names of the connected keyboard layout and gamepad family. Clicking a cell starts a remap.
        /// </summary>
        private void DrawControls(Rect rect, bool includeIntro)
        {
            Panel(rect);
            BrawlBindings bindings = match.Bindings;
            UnityEngine.InputSystem.Gamepad pad = match.LabelPad;
            float x = rect.x + 22, inner = rect.width - 44;
            float y = rect.y + 14;
            Label(new Rect(x, y, 214, 32), "CONTROLES", heading, Paper);
            Label(new Rect(x + 214, y, inner - 214, 48),
                "Elige un control para cambiarlo.\nEsc / Start: pausa (reservados).\n" +
                (match.IsSideView ? "Arriba/abajo + golpe: dirección · abajo + salto: bajar." : "Orientar: ratón / palanca der."), tiny, Muted);
            bool previous = GUI.enabled;
            GUI.enabled = previous && match.CanRemap && !match.RemapListening;
            y += 48;
            float actionWidth = inner * .36f, cellWidth = (inner - actionWidth - 8) * .5f;
            Label(new Rect(x + actionWidth, y, cellWidth, 20), "TECLADO Y RATÓN", tiny, Cyan);
            Label(new Rect(x + actionWidth + cellWidth + 8, y, cellWidth, 20), BrawlBindings.PadFamily(pad), tiny, Cyan);
            y += 22;
            float row = Mathf.Floor((rect.yMax - 76 - y) / BrawlBindings.KeyboardActions.Length);
            foreach (BrawlAction action in BrawlBindings.KeyboardActions)
            {
                Label(new Rect(x, y + 3, actionWidth - 6, row), BrawlBindings.ActionName(action, match.IsSideView), small, Muted);
                BindingCell(new Rect(x + actionWidth, y, cellWidth, row - 3), BindingScheme.Keyboard, action, bindings.Label(BindingScheme.Keyboard, action));
                Rect padCell = new Rect(x + actionWidth + cellWidth + 8, y, cellWidth, row - 3);
                if (Array.IndexOf(BrawlBindings.GamepadActions, action) >= 0)
                    BindingCell(padCell, BindingScheme.Gamepad, action, bindings.Label(BindingScheme.Gamepad, action, pad));
                else if (action == BrawlAction.MoveUp)
                    Label(new Rect(padCell.x + 8, padCell.y + 3, padCell.width, row), "Palanca izq. / cruceta", small, Muted);
                y += row;
            }
            // Priority: remap feedback, then how the options file was recovered, then the conflict rule.
            string message = match.RemapMessage;
            bool optionsNotice = string.IsNullOrEmpty(message) && !string.IsNullOrEmpty(match.OptionsStatusText);
            if (optionsNotice) message = match.OptionsStatusText;
            Label(new Rect(x, rect.yMax - 72, inner, 34), string.IsNullOrEmpty(message) ? "Un control repetido se intercambia con la acción que lo tenía." : message,
                tiny, match.RemapListening ? Cyan : match.RemapMessageIsWarning || optionsNotice ? Pink : Muted);
            Rect resetKeys = new Rect(x, rect.yMax - 36, 168, 26), resetPad = new Rect(x + 176, rect.yMax - 36, 168, 26);
            if (SmallButton(resetKeys, "RESTAURAR TECLADO", Muted)) bindings.ResetDefaults(BindingScheme.Keyboard);
            Nav("reset-keys", resetKeys, () => bindings.ResetDefaults(BindingScheme.Keyboard));
            if (SmallButton(resetPad, "RESTAURAR MANDO", Muted)) bindings.ResetDefaults(BindingScheme.Gamepad);
            Nav("reset-pad", resetPad, () => bindings.ResetDefaults(BindingScheme.Gamepad));
            GUI.enabled = previous;
        }

        private void BindingCell(Rect rect, BindingScheme scheme, BrawlAction action, string text)
        {
            bool listening = match.RemapListening && match.RemapScheme == scheme && match.RemapAction == action;
            Fill(rect, listening ? new Color(Pink.r * .3f, Pink.g * .3f, Pink.b * .3f, 1f) : Card);
            Fill(new Rect(rect.x, rect.y, 3, rect.height), listening ? Pink : Muted * .5f);
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) match.BeginRemap(scheme, action);
            Nav((scheme == BindingScheme.Keyboard ? "kb-" : "pad-") + action, rect, () => match.BeginRemap(scheme, action));
            Label(new Rect(rect.x + 10, rect.y + 2, rect.width - 14, rect.height - 2), listening ? "pulsa…" : text, small, listening ? Pink : Paper);
        }

        /// <summary>Movement keys as one label: "WASD" when all four are single characters.</summary>
        private string MoveLabel()
        {
            BrawlBindings b = match.Bindings;
            string up = b.Label(BindingScheme.Keyboard, BrawlAction.MoveUp), left = b.Label(BindingScheme.Keyboard, BrawlAction.MoveLeft);
            string down = b.Label(BindingScheme.Keyboard, BrawlAction.MoveDown), right = b.Label(BindingScheme.Keyboard, BrawlAction.MoveRight);
            return up.Length == 1 && left.Length == 1 && down.Length == 1 && right.Length == 1 ? up + left + down + right : $"{up}/{left}/{down}/{right}";
        }

        private string KeyLabel(BrawlAction action) => match.Bindings.Label(BindingScheme.Keyboard, action).ToUpperInvariant();

        private void Panel(Rect rect)
        {
            Fill(rect, Ink);
            if (palette.HighContrast) Border(rect, 1.5f, palette.Muted);
        }

        /// <summary>Border drawn on the rect's own edge (Outline draws outside it, for the focus).</summary>
        private void Border(Rect rect, float thickness, Color color)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.y, thickness, rect.height), color);
            Fill(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        private void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, pixel);
            GUI.color = previous;
        }

        private void Label(Rect rect, string text, GUIStyle style, Color color,
            TextAnchor? alignment = null)
        {
            Color previous = GUI.color;
            TextAnchor previousAlignment = style.alignment;
            GUI.color = color;
            if (alignment.HasValue) style.alignment = alignment.Value;
            int size = style.fontSize;
            FitText(style, text, rect);
            GUI.Label(rect, text, style);
            style.fontSize = size;
            style.alignment = previousAlignment;
            GUI.color = previous;
        }

        private static readonly GUIContent fitContent = new GUIContent();
        /// <summary>Number of labels/buttons that had to shrink this frame (larger text in a tight spot).</summary>
        public int FittedTexts { get; private set; }
        private int fittedThisFrame;

        /// <summary>
        /// SYS-071: larger text grows where there is room and shrinks back where the rect is tight, never below 70 %
        /// of its size (or 9 units), so nothing is clipped or wraps into a neighbour.
        /// </summary>
        private void FitText(GUIStyle style, string text, Rect rect)
        {
            if (string.IsNullOrEmpty(text) || rect.width <= 0) return;
            fitContent.text = text;
            int floor = Mathf.Max(9, Mathf.RoundToInt(style.fontSize * .7f));
            bool shrunk = false;
            while (style.fontSize > floor && (style.CalcHeight(fitContent, rect.width) > rect.height + 1 ||
                (!style.wordWrap && style.CalcSize(fitContent).x > rect.width + 1))) { style.fontSize--; shrunk = true; }
            if (shrunk) fittedThisFrame++;
        }

        private bool SmallButton(Rect rect, string text, Color color)
        {
            int size = button.fontSize; button.fontSize = smallButtonSize;
            bool clicked = Button(rect, text, color);
            button.fontSize = size;
            return clicked;
        }

        private bool Button(Rect rect, string text, Color color)
        {
            if (match.IsProduction) return ArcadeButton(rect, text, color);
            Color previous = GUI.backgroundColor;
            GUI.backgroundColor = color;
            int size = button.fontSize;
            FitText(button, text, rect);
            bool clicked = GUI.Button(rect, text, button);
            button.fontSize = size;
            GUI.backgroundColor = previous;
            return clicked;
        }
    }
}
