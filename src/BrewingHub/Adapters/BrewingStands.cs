using System;
using System.Reflection;
using BrewingHub.Core;

namespace BrewingHub.Adapters;

/// <summary>
/// The limits of Brewing Expanded's stands, found by name so Brewing Hub runs without that mod. The list is bottles,
/// time percent, High-Proof, named drinks and leftovers, the last three as 0 or 1. Null means the furniture is not one
/// of its stands.
/// </summary>
internal static class BrewingStands
{
    private static readonly Lazy<Func<int, int[]?>?> Reader = new(Find);

    public static StandLimits? LimitsOf(int furnitureId) =>
        Reader.Value?.Invoke(furnitureId) is { Length: >= 5 } limits ? new StandLimits(limits[0], limits[1], limits[2] != 0, limits[3] != 0, limits[4] != 0) : null;

    private static Func<int, int[]?>? Find()
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var method = assembly.GetType("BrewingExpanded.StandInfo", false)?.GetMethod("Limits", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(int) }, null);

            if (method != null && method.ReturnType == typeof(int[])) return (Func<int, int[]?>)Delegate.CreateDelegate(typeof(Func<int, int[]?>), method);
        }

        return null;
    }
}
