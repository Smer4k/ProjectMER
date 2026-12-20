using HarmonyLib;
using Interactables.Interobjects;
using ProjectMER.Features.Elevators;

namespace ProjectMER.Patches;

[HarmonyPatch(typeof(ElevatorChamber), nameof(ElevatorChamber.UpdateSequence))]
internal static class SchematicElevatorMovementPatch
{
    private static void Postfix(ElevatorChamber __instance) => ElevatorMovement.Update(__instance);
}