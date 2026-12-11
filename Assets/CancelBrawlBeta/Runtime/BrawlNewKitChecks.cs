using System;
using System.Collections;
using UnityEngine;

namespace CancelBrawl.Beta
{
    /// <summary>
    /// Counterplay of the two kits added in 0.7.8 (GDD 2.0 §8.2, CombatLab, 2.5D). Run inside <c>-power-smoke</c>.
    /// Vera Cláusula: the rectangle warns before arming, only one exists, a rival hit or projectile breaks it, and its
    /// super is dodged by jumping the floor burst and landing before the mid-height one.
    /// Rolo Directo: at most two cards, and the second wave of his super is real but can be left during the pause.
    /// </summary>
    public static class BrawlNewKitChecks
    {
        private const int Vera = 5, Rolo = 6;

        private static IEnumerator Setup(BrawlMatch match, int character, float casterX, float targetX)
        {
            // Vera's lab rival is Rolo (his card is the projectile that breaks her rectangle): pick it, the default rival changed with the roster.
            match.SelectedCharacter = character; match.ArenaIndex = 0;
            int rival = character == Vera ? Rolo : Vera;
            for (int i = 0; i < BrawlRoster.Count && match.SlotCharacters[1] != rival; i++) match.CycleCharacter(1);
            match.StartTraining(); match.ShowCombatVolumes = false;
            yield return null;
            match.Fighters[0].ResetPractice(new Vector3(casterX, .05f, 0), 0);
            match.Fighters[1].ResetPractice(new Vector3(targetX, .05f, 0), 0);
            yield return new WaitForSeconds(.25f);
        }

        private static int OwnedTraps(BrawlFighter owner)
        {
            int n = 0;
            foreach (var trap in UnityEngine.Object.FindObjectsByType<BrawlTrap>()) if (trap.Owner == owner && trap.Probation) n++;
            return n;
        }

        public static IEnumerator Run(BrawlMatch match, Action<bool, string> check)
        {
            if (BrawlRoster.Count <= Rolo || BrawlRoster.Get(Vera).Special != SpecialStyle.Probation || BrawlRoster.Get(Rolo).Special != SpecialStyle.Card)
            { check(false, "Vera Cláusula y Rolo Directo están en el roster en las posiciones 5 y 6"); yield break; }
            match.AutomatedTest = true;
            BrawlFighter caster() => match.Fighters[0];
            BrawlFighter rival() => match.Fighters[1];

            // ── Vera: Periodo de prueba ──
            yield return Setup(match, Vera, 0, -6);
            caster().Submit(new BrawlCommand { Special = true, Aim = Vector2.right });
            float t = 0; while (caster().ActiveTrap == null && t < 1) { t += Time.fixedDeltaTime; yield return new WaitForFixedUpdate(); }
            var trap = caster().ActiveTrap;
            bool warned = trap && !trap.Armed;
            yield return new WaitForSeconds(BrawlTrap.ProbationArmTime + .1f);
            check(warned && trap && trap.Armed && Mathf.Abs(trap.transform.position.x - BrawlFighter.ProbationDistance) < .3f,
                $"Vera Cláusula · Periodo de prueba: el rectángulo aparece a {BrawlFighter.ProbationDistance} m, avisa en gris y se arma a los {BrawlTrap.ProbationArmTime} s");
            caster().Submit(new BrawlCommand { Special = true, Aim = Vector2.left }); yield return new WaitForSeconds(.8f);
            check(OwnedTraps(caster()) == 1 && caster().ActiveTrap && caster().ActiveTrap.transform.position.x < 0,
                "Vera Cláusula · Periodo de prueba: solo hay un rectángulo activo; uno nuevo sustituye al anterior");

            // A rival walks in: one burst, then the trap is spent.
            yield return Setup(match, Vera, 0, -6);
            caster().Submit(new BrawlCommand { Special = true, Aim = Vector2.right }); yield return new WaitForSeconds(1f);
            rival().ResetPractice(new Vector3(BrawlFighter.ProbationDistance + .4f, .05f, 0), 0); yield return new WaitForSeconds(.3f);
            float burst = rival().Damage;
            rival().ResetPractice(new Vector3(BrawlFighter.ProbationDistance, .05f, 0), 0); yield return new WaitForSeconds(.4f);
            check(burst > 0 && rival().Damage == 0 && caster().ActiveTrap == null,
                "Vera Cláusula · Periodo de prueba: entrar en el rectángulo armado dispara una sola ráfaga y lo consume");

            // Rival melee breaks it without being hit.
            yield return Setup(match, Vera, 0, 4.6f);
            caster().Submit(new BrawlCommand { Special = true, Aim = Vector2.right }); yield return new WaitForSeconds(.9f);
            bool placed = caster().ActiveTrap != null && rival().Damage == 0;
            rival().Submit(new BrawlCommand { Basic = true, Aim = Vector2.left }); yield return new WaitForSeconds(.5f);
            rival().ClearInput();
            check(placed && caster().ActiveTrap == null && rival().Damage == 0,
                "Vera Cláusula · Periodo de prueba: un golpe del rival al borde destruye el rectángulo sin activarlo");

            // A projectile breaks it from range (the lab rival of Vera is Rolo: his card).
            yield return Setup(match, Vera, 0, 8f);
            bool roloRival = rival().Kit.Special == SpecialStyle.Card;
            caster().Submit(new BrawlCommand { Special = true, Aim = Vector2.right }); yield return new WaitForSeconds(.9f);
            rival().Submit(new BrawlCommand { Special = true, Aim = Vector2.left }); yield return new WaitForSeconds(.9f);
            rival().ClearInput();
            check(roloRival && caster().ActiveTrap == null && caster().Damage == 0,
                "Vera Cláusula · Periodo de prueba: un proyectil rival lo destruye a distancia y se gasta en él");

            // ── Vera: Salida por acuerdo ──
            var veraSuper = match.Settings.Attack(AttackKind.Super, Vera, 0);
            var bands = BrawlWaves.For(BrawlRoster.Get(Vera), veraSuper.Windup, veraSuper.Active);
            float gap = bands[1].At - bands[0].At;
            // Behind her as well: both sides are dangerous.
            yield return Setup(match, Vera, 0, -3);
            caster().SetMeterForTest(100); caster().Submit(new BrawlCommand { Super = true, Aim = Vector2.right });
            yield return new WaitForSeconds(.15f);
            var lines = UnityEngine.Object.FindObjectsByType<BrawlSideTelegraph>();
            yield return new WaitForSeconds(bands[1].At + .3f);
            check(lines.Length >= 2 && rival().Damage > 0, $"Vera Cláusula · Salida por acuerdo: las dos ráfagas se anuncian desde el inicio y golpean también detrás ({lines.Length} avisos)");

            // Jump the floor burst, land before the mid-height one.
            yield return Setup(match, Vera, 0, 3);
            caster().SetMeterForTest(100); caster().Submit(new BrawlCommand { Super = true, Aim = Vector2.right });
            yield return new WaitForSeconds(bands[0].At - .42f);
            rival().Submit(new BrawlCommand { Jump = true }); yield return new WaitForSeconds(.1f); rival().ClearInput();
            yield return new WaitForSeconds(gap + .7f);
            check(rival().Damage == 0 && rival().Grounded, $"Vera Cláusula · Salida por acuerdo: saltar la primera ráfaga y aterrizar antes de la segunda ({gap:0.00} s después) la evita");

            // Jumping late keeps the rival in the air for the second burst.
            yield return Setup(match, Vera, 0, 3);
            caster().SetMeterForTest(100); caster().Submit(new BrawlCommand { Super = true, Aim = Vector2.right });
            yield return new WaitForSeconds(bands[0].At - .08f);
            rival().Submit(new BrawlCommand { Jump = true }); yield return new WaitForSeconds(.1f); rival().ClearInput();
            yield return new WaitForSeconds(gap + .5f);
            check(rival().Damage > 0, "Vera Cláusula · Salida por acuerdo: quien sigue en el aire a media altura recibe la segunda ráfaga");

            // ── Rolo: Última hora ──
            yield return Setup(match, Rolo, -4, -9);
            int peak = 0;
            for (int cast = 0; cast < 5; cast++)
            {
                caster().Submit(new BrawlCommand { Special = true, Aim = Vector2.right });
                for (float s = 0; s < .45f; s += Time.fixedDeltaTime)
                { yield return new WaitForFixedUpdate(); peak = Mathf.Max(peak, BrawlProjectile.Of(caster(), BrawlFighter.CardLabel).Count); }
                caster().ClearInput();
            }
            yield return new WaitForSeconds(.3f);
            check(peak == BrawlFighter.MaxCards, $"Rolo Directo · Última hora: nunca hay más de {BrawlFighter.MaxCards} tarjetas a la vez (máximo medido {peak})");

            yield return Setup(match, Rolo, -4, 2);
            caster().Submit(new BrawlCommand { Special = true, Aim = Vector2.right }); yield return new WaitForSeconds(.8f);
            float cardDamage = rival().Damage;
            check(cardDamage > 0 && cardDamage < match.Settings.Attack(AttackKind.Special, 0, 0).Damage,
                $"Rolo Directo · Última hora: tarjeta recta de daño bajo ({cardDamage:0} %)");

            // ── Rolo: Debate amañado ──
            var roloSuper = match.Settings.Attack(AttackKind.Super, Rolo, 0);
            var waves = BrawlWaves.For(BrawlRoster.Get(Rolo), roloSuper.Windup, roloSuper.Active);
            // Behind him is safe.
            yield return Setup(match, Rolo, 0, -3);
            caster().SetMeterForTest(100); caster().Submit(new BrawlCommand { Super = true, Aim = Vector2.right });
            yield return new WaitForSeconds(waves[1].At + .3f);
            check(rival().Damage == 0, "Rolo Directo · Debate amañado: detrás de él no hay peligro");

            // The second wave is real and stays announced during the pause.
            yield return Setup(match, Rolo, 0, -6);
            caster().SetMeterForTest(100); caster().Submit(new BrawlCommand { Super = true, Aim = Vector2.right });
            yield return new WaitForSeconds(waves[0].At + .12f);
            bool secondShown = false;
            foreach (var cue in UnityEngine.Object.FindObjectsByType<BrawlSideTelegraph>()) secondShown |= cue.name.Contains(waves[1].Name);
            rival().ResetPractice(new Vector3(3, .05f, 0), 0);
            yield return new WaitForSeconds(waves[1].At - waves[0].At + .3f);
            check(secondShown && rival().Damage > 0, "Rolo Directo · Debate amañado: la segunda oleada sigue anunciada durante la pausa y golpea");

            // Leaving the rectangle during the pause avoids it.
            yield return Setup(match, Rolo, 0, -6);
            caster().SetMeterForTest(100); caster().Submit(new BrawlCommand { Super = true, Aim = Vector2.right });
            yield return new WaitForSeconds(waves[0].At + .08f);
            rival().ResetPractice(new Vector3(6.4f, .05f, 0), 0);
            rival().Submit(new BrawlCommand { Move = Vector2.right });
            yield return new WaitForSeconds(waves[1].At - waves[0].At + .3f);
            rival().ClearInput();
            check(rival().Damage == 0, $"Rolo Directo · Debate amañado: salir del rectángulo durante la pausa ({waves[1].At - waves[0].At:0.00} s) evita la segunda oleada");

            match.ReturnToMenu(); yield return null;
        }
    }
}
