using HarmonyLib;
using Interactables.Interobjects;
using ProjectMER.Features.Elevators;

namespace ProjectMER.Patches;

[HarmonyPatch(typeof(ElevatorChamber), nameof(ElevatorChamber.OnStartClient))]
internal static class SchematicElevatorClientWaypointPatch
{
    private static void Prefix(ElevatorChamber __instance) => ElevatorWaypointSetup.InitializeClient(__instance);
}