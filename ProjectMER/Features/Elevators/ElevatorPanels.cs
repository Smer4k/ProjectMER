using Interactables.Interobjects;
using NativeElevatorDoor = Interactables.Interobjects.ElevatorDoor;

namespace ProjectMER.Features.Elevators;

internal static class ElevatorPanels
{
    internal static void RefreshHeight(NativeElevatorDoor door)
    {
        if (!Interactables.InteractableCollider.AllInstances.TryGetValue(door, out var colliders))
            return;
        foreach (var panel in door.GetComponentsInChildren<ElevatorPanel>(true))
        {
            byte id = panel.GetHashFromHeight(panel.transform.position.y);
            if (panel.ColliderId == id || !colliders.TryGetValue(panel.ColliderId, out var current) || current != panel)
                continue;
            colliders.Remove(panel.ColliderId);
            panel.ColliderId = id;
            colliders[id] = panel;
        }
    }

    internal static bool ShouldFindChamber(ElevatorPanel panel)
    {
        NativeElevatorDoor door = panel._door;
        if (door == null || !ElevatorRegistry.TryGetChamber(door, out var chamber))
            return true;
        if (chamber != null && chamber.netId != 0)
        {
            panel.ColliderId = panel.GetHashFromHeight(panel.transform.position.y);
            panel.AssignChamber(chamber);
        }

        return false;
    }

    internal static bool CanInteract(ElevatorChamber chamber, byte colliderId)
    {
        if (!ElevatorRegistry.IsRegistered(chamber))
            return true;
        if (!ElevatorRegistry.CheckFloors(chamber, ElevatorRegistry.GetDoors(chamber)))
            return false;
        if (!ElevatorPanel.AllPanels.Any(panel =>
                panel != null && panel.AssignedChamber == chamber && panel.ColliderId == colliderId))
        {
            Logger.Warn($"Elevator {chamber.netId} missing door or panel {colliderId}.");
            return false;
        }

        return true;
    }
}
