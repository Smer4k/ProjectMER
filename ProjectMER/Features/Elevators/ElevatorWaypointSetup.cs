using Interactables.Interobjects;
using RelativePositioning;
using UnityEngine;

namespace ProjectMER.Features.Elevators;

internal static class ElevatorWaypointSetup
{
    internal static void Ensure(ElevatorChamber chamber)
    {
        ElevatorWaypoint waypoint = chamber._waypoint;
        if (waypoint == null)
            waypoint = chamber.GetComponentInChildren<ElevatorWaypoint>(true);
        if (waypoint == null)
        {
            Transform waypointTransform = FindWaypointTransform(chamber.transform) ?? chamber.transform;
            waypoint = waypointTransform.gameObject.AddComponent<ElevatorWaypoint>();
        }

        waypoint.Elevator = chamber;
        chamber._waypoint = waypoint;
    }

    internal static void InitializeClient(ElevatorChamber chamber)
    {
        if ((int)chamber.NetworkAssignedGroup >= 1000)
            Ensure(chamber);
    }

    private static Transform? FindWaypointTransform(Transform root)
    {
        for (int index = 0; index < root.childCount; index++)
        {
            Transform child = root.GetChild(index);
            if (string.Equals(child.name, "Waypoint", StringComparison.OrdinalIgnoreCase))
                return child;
            Transform? nested = FindWaypointTransform(child);
            if (nested != null)
                return nested;
        }

        return null;
    }
}
