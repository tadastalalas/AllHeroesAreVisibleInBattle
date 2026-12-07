using System;
using System.Collections.Generic;
using AllHeroesAreVisibleInBattle.Diagnostics;
using TaleWorlds.MountAndBlade;

namespace AllHeroesAreVisibleInBattle.Api;

// AHAVIB-FEATURE: Lets other mods hide a hero's name label while they show his name themselves (Nemesis: the speaking lord); the outline stays | gate: a registered condition returns true
// Public API: Nemesis finds AddHideCondition by name through reflection. Never rename the type or the method, never change the signature.
public static class NameLabels
{
    private static readonly List<Func<Agent, bool>> Conditions = [];

    // Same delegate (same method and target) twice -> added once.
    public static void AddHideCondition(Func<Agent, bool> condition)
    {
        if (condition == null || Conditions.Contains(condition))
            return;

        Conditions.Add(condition);
        AhavibLog.Debug("Name label hide condition added: " + condition.Method.DeclaringType?.FullName + "." + condition.Method.Name);
    }

    // Called for every label every frame: for loop, no allocation. A condition that throws is logged once and removed.
    internal static bool IsHidden(Agent agent)
    {
        for (int i = 0; i < Conditions.Count; i++)
        {
            Func<Agent, bool> condition = Conditions[i];

            try
            {
                if (condition(agent))
                    return true;
            }
            catch (Exception ex)
            {
                AhavibLog.Error("Name label hide condition " + condition.Method.DeclaringType?.FullName + "." + condition.Method.Name + " failed and was removed.", ex);
                Conditions.RemoveAt(i);
                i--;
            }
        }

        return false;
    }
}
