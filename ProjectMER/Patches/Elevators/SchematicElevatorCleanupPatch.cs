using HarmonyLib;
using Interactables.Interobjects;
using ProjectMER.Features.Elevators;

namespace ProjectMER.Patches;

[HarmonyPatch(typeof(ElevatorChamber), nameof(ElevatorChamber.OnDestroy))]
internal static class SchematicElevatorCleanupPatch
{
    private static void Postfix(ElevatorChamber __instance) => ElevatorSpawner.Cleanup(__instance);
}