using HarmonyLib;
using NativeElevatorDoor = Interactables.Interobjects.ElevatorDoor;
using ProjectMER.Features.Elevators;

namespace ProjectMER.Patches;

[HarmonyPatch(typeof(NativeElevatorDoor), nameof(NativeElevatorDoor.OnDestroy))]
internal static class SchematicElevatorDoorCleanupPatch
{
    private static void Postfix(NativeElevatorDoor __instance) => ElevatorRegistry.RemoveEmptyGroup(__instance.Group);
}