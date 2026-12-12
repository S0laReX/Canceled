using UnityEngine;

namespace CancelBrawl.Beta
{
    public enum SpecialStyle { Plate, TagBurst, Dash, BounceToken, Emitter, Probation, Card, Note, Restricted, Decoy, Restore, Coin }
    public enum SuperStyle { Fan, Zone, GroundWave, Bubble, SafeSweep, TwoBursts, DoubleWave, Ring, Corridor, Flashes, Thrust, Contracts }

    /// <summary>Data that turns an archetype into a fighting kit (GDD §7–8). New fighters add an entry here.</summary>
    public sealed class BrawlKit
    {
        public string Name, Role, Strength, Weakness, HeavyName, SpecialName, RecoveryName, SuperName;
        public Color Accent;
        /// <summary>Divides received knockback. Below 1 means lighter (easier to launch).</summary>
        public float Resistance = 1;
        public float BasicRange = 2.1f, BasicCone = .25f;
        public float HeavyDamageOffset, HeavyPushScale = 1, HeavyWindup = .28f, HeavyRange = 2.8f;
        public SpecialStyle Special;
        public float SpecialDamageOffset, SpecialWindup = .23f, SpecialActive = .12f, SpecialRecovery = .31f;
        public float SpecialPush = 7.5f, SpecialLift = 5.5f, SpecialRange = 3;
        public Vector2 SpecialPreferredRange = new Vector2(3, 9);
        public float LungeSpeed;
        public SuperStyle Super;
        public float SuperDamageOffset, SuperWindup = .85f, SuperActive = .16f, SuperRange = 6, SuperHeight = 2.5f;
        public float SuperPush = 13, SuperLift = 9;
        public float RecoveryHorizontal = 4, RecoveryVertical = 1, RecoveryAirControl = 1, RecoveryHover;
        /// <summary>Model folder in Art/Characters (one model per character; empty = provisional primitive figure).</summary>
        public string[] Skins = new string[0];
        /// <summary>Own neutral combo: number of hits, damage per hit, start-up, and the finisher's extra damage and launch.</summary>
        public int JabHits = 3;
        public float JabDamage = 5, JabWindup = .08f, JabRecovery = .16f, JabFinisherBonus = 2, JabFinisherPush = 6, JabFinisherLift = 5;
        /// <summary>Weight class used by the jab links: light hits push this much (lower = rival stays closer for the next hit).</summary>
        public float JabPush = 3.6f, JabLift = 3.4f;
        /// <summary>Pitch multiplier for this fighter's swings and impacts, so every character sounds different.</summary>
        public float SoundPitch = 1;
        /// <summary>Painted icon of the special (BrawlPowerSprites id) for bursts and markers.</summary>
        public string SpecialIcon = "Flash";
    }

    public static class BrawlRoster
    {
        public static readonly BrawlKit[] Kits =
        {
            new BrawlKit
            {
                Name = "Don Decreto", Skins = new[] { "Smirking_Tycoon" }, JabHits = 3, JabDamage = 5.5f, JabWindup = .09f, JabFinisherBonus = 3, JabFinisherPush = 7, JabFinisherLift = 4, SoundPitch = .88f, SpecialIcon = "Decreto",
                Role = "Control frontal", Accent = new Color(.22f, .93f, .93f),
                Strength = "Interrumpe rutas y disputa pasarelas.", Weakness = "Sus fuertes fallidos dejan exposición.",
                HeavyName = "Sellazo", SpecialName = "Decreto exprés", RecoveryName = "Subida en las encuestas", SuperName = "Mayoría absoluta",
                Resistance = 1.04f, BasicRange = 2.1f,
                HeavyDamageOffset = 1, HeavyPushScale = 1.05f, HeavyWindup = .34f, HeavyRange = 2.9f,
                Special = SpecialStyle.Plate, SpecialDamageOffset = 0,
                Super = SuperStyle.Fan, SuperDamageOffset = 0, SuperWindup = .85f, SuperActive = .16f, SuperRange = 6.5f, SuperHeight = 2.5f,
                RecoveryHorizontal = 4, RecoveryVertical = 1, RecoveryAirControl = .55f
            },
            new BrawlKit
            {
                Name = "Lola Loop", Skins = new[] { "Pink_Pop_Princess" }, JabHits = 4, JabDamage = 3.5f, JabWindup = .06f, JabRecovery = .12f, JabFinisherBonus = 2.5f, JabFinisherPush = 5, JabFinisherLift = 6.5f, JabPush = 2.8f, SoundPitch = 1.22f, SpecialIcon = "Etiqueta",
                Role = "Movilidad y presión aérea", Accent = new Color(1f, .33f, .65f),
                Strength = "Cambia ángulos y persigue lanzamientos.", Weakness = "Menor resistencia al empuje.",
                HeavyName = "Barrido frontal", SpecialName = "Ola de hate", RecoveryName = "Tendencia ascendente", SuperName = "Viralización masiva",
                Resistance = .93f, BasicRange = 1.95f,
                HeavyDamageOffset = -2, HeavyPushScale = .9f, HeavyWindup = .22f, HeavyRange = 3f,
                Special = SpecialStyle.TagBurst, SpecialDamageOffset = -2, SpecialWindup = .2f, SpecialActive = .1f, SpecialRecovery = .28f,
                SpecialPush = 6, SpecialLift = 5,
                Super = SuperStyle.Zone, SuperDamageOffset = -2, SuperWindup = .7f, SuperActive = .12f, SuperRange = 3.2f, SuperHeight = 2.5f,
                SuperPush = 12, SuperLift = 10,
                RecoveryHorizontal = 9, RecoveryVertical = .85f, RecoveryAirControl = 1.15f
            },
            new BrawlKit
            {
                Name = "Coach Tóxico", Skins = new[] { "Turbo_Max" }, JabHits = 3, JabDamage = 6, JabWindup = .1f, JabRecovery = .18f, JabFinisherBonus = 4, JabFinisherPush = 8.5f, JabFinisherLift = 5.5f, SoundPitch = .8f, SpecialIcon = "Pesa",
                Role = "Pelea cercana", Accent = new Color(1f, .62f, .18f),
                Strength = "Golpes de área corta y gran lanzamiento.", Weakness = "Necesita acercarse y comprometer su posición.",
                HeavyName = "Repetición cargada", SpecialName = "Serie al fallo", RecoveryName = "Día de pierna", SuperName = "Preentreno nuclear",
                Resistance = 1.12f, BasicRange = 1.75f,
                HeavyDamageOffset = 2, HeavyPushScale = 1.24f, HeavyWindup = .42f, HeavyRange = 2.5f,
                Special = SpecialStyle.Dash, SpecialDamageOffset = 2, SpecialWindup = .14f, SpecialActive = .24f, SpecialRecovery = .42f,
                SpecialPush = 10, SpecialLift = 6.5f, SpecialRange = 1.7f, LungeSpeed = 14, SpecialPreferredRange = new Vector2(1.5f, 4.2f),
                Super = SuperStyle.GroundWave, SuperDamageOffset = 2, SuperWindup = .7f, SuperActive = .55f, SuperRange = 7.5f, SuperHeight = .8f,
                SuperPush = 14, SuperLift = 10.5f,
                RecoveryHorizontal = 2.2f, RecoveryVertical = 1.18f, RecoveryAirControl = .35f
            },
            new BrawlKit
            {
                Name = "Cripto King", Skins = new[] { "Don_Monopolio" }, JabHits = 2, JabDamage = 4.7f, JabWindup = .08f, JabFinisherBonus = 3, JabFinisherPush = 6.5f, JabFinisherLift = 6, SoundPitch = 1.05f, SpecialIcon = "Token",
                Role = "Proyectiles y zonas", Accent = new Color(1f, .82f, .25f),
                Strength = "Obliga a cambiar de ruta y controla accesos.", Weakness = "Responde peor a la presión cercana.",
                HeavyName = "Flecha de mercado", SpecialName = "Token rebote", RecoveryName = "A la luna", SuperName = "Burbuja especulativa",
                Resistance = .94f, BasicRange = 1.9f,
                HeavyDamageOffset = 0, HeavyPushScale = 1.05f, HeavyWindup = .26f, HeavyRange = 3.1f,
                Special = SpecialStyle.BounceToken, SpecialDamageOffset = -1, SpecialWindup = .26f, SpecialActive = .1f, SpecialRecovery = .3f,
                SpecialPush = 7, SpecialLift = 5, SpecialPreferredRange = new Vector2(3, 11),
                Super = SuperStyle.Bubble, SuperDamageOffset = 0, SuperWindup = 1.2f, SuperActive = .15f, SuperRange = 3.6f, SuperHeight = 3.6f,
                SuperPush = 13, SuperLift = 11,
                RecoveryHorizontal = 7.5f, RecoveryVertical = .95f, RecoveryAirControl = .3f
            },
            new BrawlKit
            {
                Name = "Tío Antena", Skins = new[] { "Tin_Foil_Fred" }, JabHits = 3, JabDamage = 4.5f, JabWindup = .1f, JabFinisherBonus = 2, JabFinisherPush = 4, JabFinisherLift = 8, SoundPitch = 1.12f, SpecialIcon = "Senal",
                Role = "Trampas y desvíos", Accent = new Color(.55f, 1f, .45f),
                Strength = "Prepara rutas incómodas y ataques angulados.", Weakness = "Sus dispositivos son visibles y requieren preparación.",
                HeavyName = "Antena dirigida", SpecialName = "Interferencia", RecoveryName = "Me están llevando", SuperName = "La señal definitiva",
                Resistance = 1.03f, BasicRange = 2.35f, BasicCone = .05f,
                HeavyDamageOffset = 0, HeavyPushScale = 1f, HeavyWindup = .33f, HeavyRange = 3.2f,
                Special = SpecialStyle.Emitter, SpecialDamageOffset = -1, SpecialWindup = .3f, SpecialActive = .05f, SpecialRecovery = .3f,
                SpecialPush = 2.5f, SpecialLift = 15, SpecialPreferredRange = new Vector2(1.5f, 5),
                Super = SuperStyle.SafeSweep, SuperDamageOffset = -1, SuperWindup = .9f, SuperActive = .2f, SuperRange = 7, SuperHeight = 2.2f,
                SuperPush = 12.5f, SuperLift = 9,
                RecoveryHorizontal = 5, RecoveryVertical = .75f, RecoveryAirControl = 1, RecoveryHover = .55f
            },
            // GDD 2.0 §8.2 (D05): future kits. Each uploaded model is its own character (no alternative outfits).
            new BrawlKit
            {
                Name = "Vera Cláusula", Skins = new[] { "Victoria_Vexley" }, JabHits = 3, JabDamage = 5, JabWindup = .09f, JabFinisherBonus = 3, JabFinisherPush = 7.5f, JabFinisherLift = 3.5f, SoundPitch = 1.15f, SpecialIcon = "Formularios",
                Role = "Castigo y control de espacio", Accent = new Color(.72f, .5f, 1f),
                Strength = "Ocupa pasos estrechos y castiga entradas predecibles.", Weakness = "Reacciona poco en el aire y pierde presión lejos de su marca.",
                HeavyName = "Reestructuración", SpecialName = "Periodo de prueba", RecoveryName = "Promoción horizontal", SuperName = "Salida por acuerdo",
                Resistance = 1.02f, BasicRange = 2f,
                HeavyDamageOffset = 1, HeavyPushScale = 1.05f, HeavyWindup = .33f, HeavyRange = 3.2f,
                Special = SpecialStyle.Probation, SpecialDamageOffset = -1, SpecialWindup = .28f, SpecialActive = .05f, SpecialRecovery = .32f,
                SpecialPush = 8, SpecialLift = 6, SpecialPreferredRange = new Vector2(2, 4.5f),
                Super = SuperStyle.TwoBursts, SuperDamageOffset = 0, SuperWindup = .8f, SuperActive = .7f, SuperRange = 5.5f, SuperHeight = 3.2f,
                SuperPush = 12.5f, SuperLift = 9.5f,
                RecoveryHorizontal = 7.5f, RecoveryVertical = .85f, RecoveryAirControl = .5f
            },
            new BrawlKit
            {
                Name = "Rolo Directo", Skins = new[] { "Rolo_Directo" }, JabHits = 2, JabDamage = 5.5f, JabWindup = .08f, JabFinisherBonus = 2, JabFinisherPush = 7, JabFinisherLift = 4, SoundPitch = .92f, SpecialIcon = "Tarjeta",
                Role = "Zoning lineal", Accent = new Color(.35f, .55f, 1f),
                Strength = "Controla pasarelas y castiga aproximaciones rectas.", Weakness = "Muy lateral: el rodeo y la altura lo superan.",
                HeavyName = "Corte publicitario", SpecialName = "Última hora", RecoveryName = "Conexión en directo", SuperName = "Debate amañado",
                Resistance = .96f, BasicRange = 1.95f,
                HeavyDamageOffset = 0, HeavyPushScale = 1.05f, HeavyWindup = .3f, HeavyRange = 2.7f,
                Special = SpecialStyle.Card, SpecialDamageOffset = -3, SpecialWindup = .22f, SpecialActive = .08f, SpecialRecovery = .26f,
                SpecialPush = 5.5f, SpecialLift = 4, SpecialPreferredRange = new Vector2(3, 9),
                Super = SuperStyle.DoubleWave, SuperDamageOffset = 0, SuperWindup = .8f, SuperActive = .75f, SuperRange = 7f, SuperHeight = 2.4f,
                SuperPush = 12.5f, SuperLift = 9,
                RecoveryHorizontal = 6, RecoveryVertical = .95f, RecoveryAirControl = .3f
            },
            new BrawlKit
            {
                Name = "Gloria Bis", Skins = new[] { "Ruby_Starlight" }, JabHits = 3, JabDamage = 4.5f, JabWindup = .09f, JabRecovery = .16f, JabFinisherBonus = 3.5f, JabFinisherPush = 6.5f, JabFinisherLift = 6.5f, SoundPitch = 1.3f, SpecialIcon = "Nota",
                Role = "Alcance y ritmo", Accent = new Color(1f, .42f, .32f),
                Strength = "Disuade agrupaciones y castiga acercamientos frontales.", Weakness = "Anticipación larga y espalda descubierta.",
                HeavyName = "Gira de despedida", SpecialName = "Nota sostenida", RecoveryName = "Último bis", SuperName = "Ovación obligatoria",
                Resistance = 1.05f, BasicRange = 2.3f, BasicCone = .1f,
                HeavyDamageOffset = 2, HeavyPushScale = 1.1f, HeavyWindup = .34f, HeavyRange = 3.1f,
                Special = SpecialStyle.Note, SpecialDamageOffset = -2, SpecialWindup = .24f, SpecialActive = .32f, SpecialRecovery = .34f,
                SpecialPush = 8, SpecialLift = 4.5f, SpecialRange = 3.4f, SpecialPreferredRange = new Vector2(1.5f, 3.6f),
                Super = SuperStyle.Ring, SuperDamageOffset = -1, SuperWindup = .85f, SuperActive = .45f, SuperRange = 7f, SuperHeight = 1.1f,
                SuperPush = 13, SuperLift = 9.5f,
                RecoveryHorizontal = 2.5f, RecoveryVertical = 1.12f, RecoveryAirControl = .4f
            },
            new BrawlKit
            {
                Name = "El Moderador", Skins = new[] { "Commander_Vex" }, JabHits = 2, JabDamage = 6, JabWindup = .1f, JabRecovery = .17f, JabFinisherBonus = 4, JabFinisherPush = 8, JabFinisherLift = 3.5f, SoundPitch = .75f, SpecialIcon = "Prohibido",
                Role = "Negación de rutas", Accent = new Color(.95f, .22f, .26f),
                Strength = "Obliga a elegir ruta y castiga la indecisión.", Weakness = "Lento y torpe ante cambios rápidos de altura.",
                HeavyName = "Fuera de contexto", SpecialName = "Área restringida", RecoveryName = "Revisión superior", SuperName = "Archivo definitivo",
                Resistance = 1.1f, BasicRange = 2.1f,
                HeavyDamageOffset = 2, HeavyPushScale = 1.2f, HeavyWindup = .4f, HeavyRange = 3f,
                Special = SpecialStyle.Restricted, SpecialDamageOffset = 0, SpecialWindup = .3f, SpecialActive = .05f, SpecialRecovery = .3f,
                SpecialPush = 9, SpecialLift = 7, SpecialRange = 1.4f, SpecialPreferredRange = new Vector2(2, 5.5f),
                Super = SuperStyle.Corridor, SuperDamageOffset = 1, SuperWindup = .95f, SuperActive = .2f, SuperRange = 8f, SuperHeight = 1.9f,
                SuperPush = 13.5f, SuperLift = 9,
                RecoveryHorizontal = 3, RecoveryVertical = 1f, RecoveryAirControl = .45f
            },
            new BrawlKit
            {
                Name = "Gala Causa", Skins = new[] { "Neon_Rebel" }, JabHits = 4, JabDamage = 3.5f, JabWindup = .06f, JabRecovery = .13f, JabFinisherBonus = 2, JabFinisherPush = 5.5f, JabFinisherLift = 5.5f, JabPush = 2.8f, SoundPitch = 1.18f, SpecialIcon = "Foto",
                Role = "Movilidad y señuelos", Accent = new Color(.3f, .9f, .78f),
                Strength = "Provoca fallos y cambia de ángulo mientras prepara espacio.", Weakness = "Peso bajo y poco cierre directo.",
                HeavyName = "Comunicado definitivo", SpecialName = "Foto de archivo", RecoveryName = "Elevación del discurso", SuperName = "Presencia total",
                Resistance = .96f, BasicRange = 2f,
                HeavyDamageOffset = 0, HeavyPushScale = 1f, HeavyWindup = .3f, HeavyRange = 3f,
                Special = SpecialStyle.Decoy, SpecialDamageOffset = -3, SpecialWindup = .2f, SpecialActive = .05f, SpecialRecovery = .26f,
                SpecialPush = 6, SpecialLift = 7.5f, SpecialPreferredRange = new Vector2(1.5f, 4),
                Super = SuperStyle.Flashes, SuperDamageOffset = -1, SuperWindup = .7f, SuperActive = .8f, SuperRange = 6.6f, SuperHeight = 2.4f,
                SuperPush = 12, SuperLift = 10,
                RecoveryHorizontal = 7, RecoveryVertical = .9f, RecoveryAirControl = 1.05f
            },
            new BrawlKit
            {
                Name = "Don Íñigo del Ayer", Skins = new[] { "The_Regal_Duelist" }, JabHits = 3, JabDamage = 4.5f, JabWindup = .07f, JabRecovery = .14f, JabFinisherBonus = 3.5f, JabFinisherPush = 7.5f, JabFinisherLift = 4.5f, SoundPitch = .96f, SpecialIcon = "Estocada",
                Role = "Espaciado con arma", Accent = new Color(.88f, .62f, .22f),
                Strength = "Controla un ángulo y castiga ataques fuera de rango.", Weakness = "Sufre a quien lo rodea y se recupera mal en horizontal.",
                HeavyName = "Exijo satisfacción", SpecialName = "Paso de salón", RecoveryName = "Linaje ascendente", SuperName = "Cuestión de linaje",
                Resistance = .98f, BasicRange = 2.6f, BasicCone = .45f,
                HeavyDamageOffset = 2, HeavyPushScale = 1.25f, HeavyWindup = .36f, HeavyRange = 3.8f,
                Special = SpecialStyle.Dash, SpecialDamageOffset = 1, SpecialWindup = .16f, SpecialActive = .3f, SpecialRecovery = .36f,
                SpecialPush = 9, SpecialLift = 5.5f, SpecialRange = 2.3f, LungeSpeed = 11, SpecialPreferredRange = new Vector2(2, 5),
                Super = SuperStyle.Thrust, SuperDamageOffset = 2, SuperWindup = .9f, SuperActive = .2f, SuperRange = 9.5f, SuperHeight = 1.3f,
                SuperPush = 15, SuperLift = 8,
                RecoveryHorizontal = 1.6f, RecoveryVertical = 1.15f, RecoveryAirControl = .3f
            },
            new BrawlKit
            {
                Name = "Null", Skins = new[] { "Neon_Mischief" }, JabHits = 4, JabDamage = 3.5f, JabWindup = .05f, JabRecovery = .11f, JabFinisherBonus = 2, JabFinisherPush = 5, JabFinisherLift = 6, JabPush = 2.6f, SoundPitch = 1.4f, SpecialIcon = "Restaurar",
                Role = "Reposicionamiento técnico", Accent = new Color(.78f, 1f, .18f),
                Strength = "Rutas preparadas y engaño posicional.", Weakness = "Peso bajo y poco poder directo.",
                HeavyName = "Error fatal", SpecialName = "Punto de restauración", RecoveryName = "Escalada de privilegios", SuperName = "Reinicio del relato",
                Resistance = .93f, BasicRange = 1.85f,
                HeavyDamageOffset = 1, HeavyPushScale = 1.15f, HeavyWindup = .34f, HeavyRange = 2.6f,
                Special = SpecialStyle.Restore, SpecialDamageOffset = 0, SpecialWindup = .12f, SpecialActive = .05f, SpecialRecovery = .2f,
                SpecialPush = 0, SpecialLift = 0, SpecialPreferredRange = new Vector2(99, 99),
                Super = SuperStyle.Bubble, SuperDamageOffset = 1, SuperWindup = 1f, SuperActive = .15f, SuperRange = 2.4f, SuperHeight = 2.4f,
                SuperPush = 13.5f, SuperLift = 11,
                RecoveryHorizontal = 9, RecoveryVertical = .8f, RecoveryAirControl = .7f
            },
            new BrawlKit
            {
                Name = "Don Monopolio", Skins = new[] { "The_Dapper_Tycoon" }, JabHits = 2, JabDamage = 6.5f, JabWindup = .12f, JabRecovery = .22f, JabFinisherBonus = 4.5f, JabFinisherPush = 9, JabFinisherLift = 4, JabPush = 4, SoundPitch = .7f, SpecialIcon = "Moneda",
                Role = "Peso pesado lento", Accent = new Color(.25f, .7f, .35f),
                Strength = "Resiste mucho y castiga la mala distancia.", Weakness = "Grande, lento en vertical y con recuperación expuesta.",
                HeavyName = "Adquisición hostil", SpecialName = "Oferta irrechazable", RecoveryName = "Rescate privado", SuperName = "Compra del entorno",
                Resistance = 1.18f, BasicRange = 2.2f,
                HeavyDamageOffset = 3, HeavyPushScale = 1.28f, HeavyWindup = .46f, HeavyRange = 3.1f,
                Special = SpecialStyle.Coin, SpecialDamageOffset = 3, SpecialWindup = .3f, SpecialActive = .05f, SpecialRecovery = .38f,
                SpecialPush = 9.5f, SpecialLift = 6, SpecialPreferredRange = new Vector2(3, 7),
                Super = SuperStyle.Contracts, SuperDamageOffset = 3, SuperWindup = 1.2f, SuperActive = .2f, SuperRange = 7.5f, SuperHeight = 3.4f,
                SuperPush = 15, SuperLift = 9.5f,
                RecoveryHorizontal = 2.2f, RecoveryVertical = .82f, RecoveryAirControl = .5f, RecoveryHover = .8f
            }
        };

        /// <summary>Order of the character select grid: GDD design IDs (CH01…CH13).</summary>
        public static readonly int[] SelectOrder = { 0, 1, 3, 5, 7, 8, 4, 2, 9, 12, 6, 10, 11 };

        public static int Count => Kits.Length;
        /// <summary>Position of a character in <see cref="SelectOrder"/> (characters missing from it go at the end).</summary>
        public static int OrderOf(int character)
        {
            int at = System.Array.IndexOf(SelectOrder, character);
            return at >= 0 ? at : SelectOrder.Length + character;
        }
        /// <summary>The character <paramref name="steps"/> places away in the select order, wrapping around.</summary>
        public static int Step(int character, int steps)
        {
            int n = SelectOrder.Length, at = System.Array.IndexOf(SelectOrder, character);
            if (at < 0) at = 0;
            return SelectOrder[(((at + steps) % n) + n) % n];
        }
        public static BrawlKit Get(int index) => Kits[((index % Kits.Length) + Kits.Length) % Kits.Length];
        public static int SkinCount(int character) => Mathf.Max(1, Get(character).Skins.Length);
        public static int WrapSkin(int character, int skin) { int n = SkinCount(character); return ((skin % n) + n) % n; }
        /// <summary>Readable look name, e.g. "The Dapper Tycoon"; "Provisional" when the kit has no model.</summary>
        public static string SkinName(int character, int skin)
        {
            BrawlKit kit = Get(character);
            return kit.Skins.Length == 0 ? "Provisional" : kit.Skins[WrapSkin(character, skin)].Replace('_', ' ');
        }
    }
}
