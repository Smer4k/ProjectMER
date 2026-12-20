using HarmonyLib;
using Interactables.Interobjects.DoorUtils;
using ProjectMER.Features.Elevators;

namespace ProjectMER.Patches;

[HarmonyPatch(typeof(DoorVariant), nameof(DoorVariant.ServerInteract))]
internal static class ElevatorInnerPrisonDoorInteractionPatch
{
    private static bool Prefix(DoorVariant __instance) => !ElevatorInnerDoor.Contains(__instance);
}