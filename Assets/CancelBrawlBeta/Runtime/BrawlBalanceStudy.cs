using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CancelBrawl.Beta
{
    /// <summary>
    /// Balance study (-balance-study): every pair of fighters plays 1 v 1, AI against AI, once from each side, at
    /// accelerated time on the first arena. It measures win rate, damage dealt per minute, the percent at which each
    /// fighter is knocked out and self-destructs. Bot play is not human play: it points at outliers, it does not prove balance.
    /// </summary>
    public static class BrawlBalanceStudy
    {
        private const float TimeScale = 16, MatchCap = 330;

        [Serializable] private sealed class FighterRow
        {
            public string name; public int matches, wins, losses, draws, kos, falls, selfDestructs;
            public float winRate, damageDealt, damageTaken, secondsPlayed, dealtPerMinute, avgKoPercentSuffered, avgKoPercentInflicted;
            public float koPercentSufferedSum, koPercentInflictedSum; public int koSufferedCount, koInflictedCount;
        }
        [Serializable] private sealed class MatchRow { public string p1, p2, winner; public float seconds; public int p1Stocks, p2Stocks; public bool byTime; }
        [Serializable] private sealed class Report
        {
            public string version = BrawlMatch.ProductionVersion; public string arena; public float avgMatchSeconds; public int timeouts;
            public List<FighterRow> fighters = new List<FighterRow>(); public List<MatchRow> matches = new List<MatchRow>();
        }

        public static IEnumerator Run(BrawlMatch match, Action<bool, string> check, string output)
        {
            int oldArena = match.ArenaIndex, oldOpponents = match.OpponentCount, oldCharacter = match.SelectedCharacter;
            bool oldAutomated = match.AutomatedTest; float oldScale = Time.timeScale;
            var report = new Report { arena = BrawlArena.NameOf(0, match.UsesStageArt(0)) };
            var rows = new FighterRow[BrawlRoster.Count];
            for (int k = 0; k < rows.Length; k++) rows[k] = new FighterRow { name = match.CharacterName(k) };
            float totalSeconds = 0; int errors = 0, rounds = 1;
            try
            {
                // -balance-rounds N repeats the whole round robin: one round is 156 matches, ±15 points of noise per fighter.
                var args = Environment.GetCommandLineArgs(); int at = Array.IndexOf(args, "-balance-rounds");
                rounds = at >= 0 && at + 1 < args.Length && int.TryParse(args[at + 1], out int parsed) ? Mathf.Clamp(parsed, 1, 6) : 1;
                for (int round = 0; round < rounds; round++)
                for (int a = 0; a < BrawlRoster.Count; a++)
                    for (int b = 0; b < BrawlRoster.Count; b++)
                    {
                        if (a == b) continue;
                        match.AutomatedTest = true; Time.timeScale = 1;
                        match.ReturnToMenu();
                        yield return null;
                        match.ArenaIndex = 0; match.OpponentCount = 1; match.SelectedCharacter = a; match.SlotCharacters[1] = b;
                        match.StartMatch();
                        var fighters = match.Fighters;
                        if (fighters.Length != 2 || fighters[0].CharacterIndex != a || fighters[1].CharacterIndex != b)
                        { errors++; Debug.Log($"FUNADOS_BALANCE configuración inesperada {a} contra {b}"); continue; }
                        fighters[0].MakeBotForTest();
                        match.AutomatedTest = false; // both fighters are bots now; the probe isolates physical pads
                        Time.timeScale = TimeScale;
                        int[] kits = { a, b }; float[] lastDamage = new float[2]; int[] stocks = { fighters[0].Stocks, fighters[1].Stocks };
                        int[] selfDestructs = { fighters[0].SelfDestructs, fighters[1].SelfDestructs };
                        float start = match.SimTime;
                        while (match.Phase != MatchPhase.Results && match.SimTime - start < MatchCap)
                        {
                            yield return new WaitForFixedUpdate();
                            for (int i = 0; i < 2; i++)
                            {
                                var f = fighters[i]; var me = rows[kits[i]]; var other = rows[kits[1 - i]];
                                if (f.Stocks != stocks[i])
                                {
                                    // Knocked out at the damage it carried just before the stock was lost.
                                    me.falls++; me.koPercentSufferedSum += lastDamage[i]; me.koSufferedCount++;
                                    if (f.SelfDestructs != selfDestructs[i]) { me.selfDestructs++; selfDestructs[i] = f.SelfDestructs; }
                                    else { other.kos++; other.koPercentInflictedSum += lastDamage[i]; other.koInflictedCount++; }
                                    stocks[i] = f.Stocks; lastDamage[i] = 0; continue;
                                }
                                if (f.Damage > lastDamage[i]) { float d = f.Damage - lastDamage[i]; me.damageTaken += d; other.damageDealt += d; }
                                lastDamage[i] = f.Damage;
                            }
                        }
                        float seconds = match.SimTime - start; totalSeconds += seconds;
                        Time.timeScale = 1; match.AutomatedTest = true;
                        bool byTime = match.Phase != MatchPhase.Results;
                        if (byTime) report.timeouts++;
                        int winner = -1;
                        if (fighters[0].Place == 1 && fighters[1].Place != 1) winner = 0;
                        else if (fighters[1].Place == 1 && fighters[0].Place != 1) winner = 1;
                        else if (fighters[0].Stocks != fighters[1].Stocks) winner = fighters[0].Stocks > fighters[1].Stocks ? 0 : 1;
                        for (int i = 0; i < 2; i++)
                        {
                            var me = rows[kits[i]]; me.matches++; me.secondsPlayed += seconds;
                            if (winner < 0) me.draws++; else if (winner == i) me.wins++; else me.losses++;
                        }
                        report.matches.Add(new MatchRow { p1 = rows[a].name, p2 = rows[b].name, winner = winner < 0 ? "empate" : rows[kits[winner]].name,
                            seconds = seconds, p1Stocks = fighters[0].Stocks, p2Stocks = fighters[1].Stocks, byTime = byTime });
                        Debug.Log($"FUNADOS_BALANCE {rows[a].name} contra {rows[b].name}: gana {(winner < 0 ? "nadie" : rows[kits[winner]].name)} en {seconds:0} s (vidas {fighters[0].Stocks}-{fighters[1].Stocks})");
                    }
            }
            finally
            {
                Time.timeScale = oldScale; match.AutomatedTest = oldAutomated;
                match.ArenaIndex = oldArena; match.OpponentCount = oldOpponents; match.SelectedCharacter = oldCharacter;
            }
            foreach (var r in rows)
            {
                r.winRate = r.matches > 0 ? (r.wins + .5f * r.draws) / r.matches : 0;
                r.dealtPerMinute = r.secondsPlayed > 0 ? r.damageDealt / (r.secondsPlayed / 60) : 0;
                r.avgKoPercentSuffered = r.koSufferedCount > 0 ? r.koPercentSufferedSum / r.koSufferedCount : 0;
                r.avgKoPercentInflicted = r.koInflictedCount > 0 ? r.koPercentInflictedSum / r.koInflictedCount : 0;
                report.fighters.Add(r);
                Debug.Log($"FUNADOS_BALANCE_FILA {r.name}: victorias {r.winRate:P0} ({r.wins}-{r.losses}-{r.draws}), daño/min {r.dealtPerMinute:0}, KO recibido a {r.avgKoPercentSuffered:0} %, KO hecho a {r.avgKoPercentInflicted:0} %, autodestrucciones {r.selfDestructs}");
            }
            report.avgMatchSeconds = report.matches.Count > 0 ? totalSeconds / report.matches.Count : 0;
            File.WriteAllText(Path.Combine(output, "balance-study.json"), JsonUtility.ToJson(report, true));
            check(errors == 0 && report.matches.Count == rounds * BrawlRoster.Count * (BrawlRoster.Count - 1),
                $"Estudio de equilibrio: {report.matches.Count} partidas 1 contra 1 entre bots, {report.timeouts} por tiempo, media {report.avgMatchSeconds:0} s");
        }
    }
}
