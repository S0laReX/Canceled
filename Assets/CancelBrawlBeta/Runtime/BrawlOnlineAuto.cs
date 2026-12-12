using System;
using UnityEngine;

namespace CancelBrawl.Beta
{
    /// <summary>
    /// Launch options for checking online play with two copies of the build, without touching the menus:
    /// <c>-online-host CODE [-online-bots N] [-online-humans N]</c> creates the room and starts once N humans are in;
    /// <c>-online-join CODE</c> joins it. Both log the room, the round and the result (FUNADOS_ONLINE lines).
    /// <c>-online-autopilot</c> (client) lets the practice AI play the client's fighter through the online input path, so
    /// the prediction and its corrections get exercised; the client then logs them (FUNADOS_ONLINE prediccion).
    /// </summary>
    public sealed class BrawlOnlineAuto : MonoBehaviour
    {
        private BrawlMatch match;
        private string hostCode, joinCode;
        private int bots, humans = 2;
        private bool requested, started, reported;
        private float nextLog;

        public static void Attach(BrawlMatch owner)
        {
            string[] args = Environment.GetCommandLineArgs();
            string host = Value(args, "-online-host"), join = Value(args, "-online-join");
            if (host == null && join == null) return;
            var auto = owner.gameObject.AddComponent<BrawlOnlineAuto>();
            auto.match = owner; auto.hostCode = host; auto.joinCode = join;
            int.TryParse(Value(args, "-online-bots") ?? "0", out auto.bots);
            int.TryParse(Value(args, "-online-humans") ?? "2", out auto.humans);
            BrawlMatch.OnlineAutopilot = Array.IndexOf(args, "-online-autopilot") >= 0;
        }

        private static string Value(string[] args, string name)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        private void Update()
        {
            if (!requested && Time.realtimeSinceStartup > 2)
            {
                requested = true;
                BrawlOnline.PanelOpen = true;
                if (hostCode != null) BrawlOnline.CreateWithCode(match, hostCode);
                else BrawlOnline.Join(match, joinCode);
            }
            if (hostCode != null && !started && BrawlOnline.Status == OnlineStatus.Lobby && BrawlOnline.Humans >= humans)
            {
                started = true;
                BrawlOnline.SetBots(bots);
                Invoke(nameof(StartRound), 1.5f);
            }
            if (match.IsOnline && match.Phase == MatchPhase.Playing && Time.unscaledTime > nextLog)
            {
                nextLog = Time.unscaledTime + 5;
                string line = "FUNADOS_ONLINE estado rol=" + match.Role + " t=" + Mathf.RoundToInt(match.RemainingTime);
                foreach (var f in match.Fighters) if (f) line += $" | P{f.PlayerIndex + 1} {f.Stocks}v {Mathf.RoundToInt(f.Damage)}% x={f.transform.position.x:0.0}";
                Debug.Log(line);
                if (match.Role == NetRole.Client)
                    Debug.Log($"FUNADOS_ONLINE prediccion paso={match.PredictSeq} suaves={BrawlFighter.SoftCorrections} saltos={BrawlFighter.HardCorrections} mayor_suave={BrawlFighter.LargestSoftError:0.00} m");
            }
            if (match.IsOnline && match.Phase == MatchPhase.Results && !reported)
            {
                reported = true;
                string line = "FUNADOS_ONLINE resultado rol=" + match.Role;
                foreach (var f in match.Fighters) if (f) line += $" | P{f.PlayerIndex + 1} #{f.Place} {f.Stocks}v {f.KOs}KO";
                Debug.Log(line);
            }
            if (match.Phase != MatchPhase.Results) reported = false;
        }

        private void StartRound() => BrawlOnline.RequestStart();
    }
}
