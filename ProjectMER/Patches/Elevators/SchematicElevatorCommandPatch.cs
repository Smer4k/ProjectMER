using CommandSystem.Commands.RemoteAdmin;
using HarmonyLib;
using Interactables.Interobjects;
using ProjectMER.Features.Elevators;

namespace ProjectMER.Patches;

[HarmonyPatch(typeof(ElevatorCommand), nameof(ElevatorCommand.TryParseGroup))]
internal static class SchematicElevatorCommandPatch
{
    private static void Postfix(string txt, ref ElevatorGroup group, ref bool __result)
    {
        if (!__result && ElevatorRegistry.TryResolveGroup(txt, out var group1))
        {
            group = group1;
            __result = true;
        }
    }
}