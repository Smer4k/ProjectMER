using HarmonyLib;
using Interactables.Interobjects;
using ProjectMER.Features.Elevators;

namespace ProjectMER.Patches;

[HarmonyPatch(typeof(ElevatorPanel), nameof(ElevatorPanel.FindChamberRegular))]
internal static class SchematicElevatorPanelPatch
{
    private static bool Prefix(ElevatorPanel __instance) => ElevatorPanels.ShouldFindChamber(__instance);
}