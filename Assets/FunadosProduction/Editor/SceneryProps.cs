using System;
using CancelBrawl.Beta;
using UnityEditor;
using UnityEngine;

namespace Funados.Production.Environments
{
    /// <summary>
    /// Background pieces (Meshy) of the four catalogue courts that are still built at runtime by BrawlArena:
    /// one 1 m prefab per piece, registered in BrawlSettings.sceneryProps in court order, four per court.
    /// </summary>
    public static class SceneryProps
    {
        private const string BalancePath = "Assets/CancelBrawlBeta/Data/BetaBalance.asset";

        // Same order as BrawlArena.StageNames 4..7 and the slots used in BrawlArena.SideScenery.
        private static readonly (string stage, string prefix, string[] keys)[] Courts =
        {
            ("MallDelEgo", "ME", new[] { "Storefront", "Escalator", "Mannequin", "ShoppingBags" }),
            ("CumbreLiquidez", "CL", new[] { "Rocket", "CoinTower", "Lectern", "MoonBalloon" }),
            ("PalacioPrivilegio", "PP", new[] { "Clock", "Throne", "Tapestry", "Bust" }),
            ("CentroCumplimiento", "CC", new[] { "ServiceWindow", "Folders", "TicketMachine", "Stamp" }),
        };

        [MenuItem("FUNADOS/Escenarios/Armar objetos de fondo de las canchas 5-8")]
        public static void Assign()
        {
            AssetDatabase.Refresh();
            var settings = AssetDatabase.LoadAssetAtPath<BrawlSettings>(BalancePath);
            if (!settings) throw new InvalidOperationException("Falta " + BalancePath);
            var props = new GameObject[Courts.Length * BrawlArena.PropsPerCourt];
            for (int court = 0; court < Courts.Length; court++)
            {
                var kit = new StageKit(Courts[court].stage, Courts[court].prefix);
                for (int slot = 0; slot < BrawlArena.PropsPerCourt; slot++)
                    props[court * BrawlArena.PropsPerCourt + slot] = kit.PropPrefab(Courts[court].keys[slot]);
            }
            settings.sceneryProps = props;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("FUNADOS: " + props.Length + " objetos de fondo asignados a " + BalancePath);
        }
    }
}
