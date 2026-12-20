using HarmonyLib;
using Interactables.Interobjects;
using ProjectMER.Features.Elevators;

namespace ProjectMER.Patches;

[HarmonyPatch(typeof(ElevatorChamber), nameof(ElevatorChamber.ServerInteract))]
internal static class SchematicElevatorInteractionPatch
{
    private static bool Prefix(ElevatorChamber __instance, byte colliderId) =>
        ElevatorPanels.CanInteract(__instance, colliderId);
}