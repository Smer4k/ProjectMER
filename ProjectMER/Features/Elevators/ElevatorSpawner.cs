using Interactables.Interobjects;
using Mirror;
using UnityEngine;
using Sequence = Interactables.Interobjects.ElevatorChamber.ElevatorSequence;
using NativeElevatorDoor = Interactables.Interobjects.ElevatorDoor;

namespace ProjectMER.Features.Elevators;

internal static class ElevatorSpawner
{
    internal static void Register(GameObject instance)
    {
        foreach (ElevatorChamber chamber in instance.GetComponentsInChildren<ElevatorChamber>(true))
            chamber._randomInitialDestination = false;
    }

    internal static void SpawnBoundChamber(ElevatorChamber chamber)
    {
        List<NativeElevatorDoor> doors = ElevatorRegistry.GetDoors(chamber);
        if (!ElevatorRegistry.CheckFloors(chamber, doors))
            throw new InvalidOperationException("Invalid elevator floor mapping.");
        if (doors.Any(door => door.netId == 0))
            throw new InvalidOperationException("Both elevator doors must be spawned first.");
        // Use the same object for the waypoint, panel subscriptions and network identity.
        // A single open door identifies the starting floor. Otherwise use the authored cabin position.
        Vector3 origin = chamber.transform.position;
        bool upperStart = doors[0].NetworkTargetState != doors[1].NetworkTargetState
            ? doors[1].NetworkTargetState
            : (origin - doors[1].TargetPosition).sqrMagnitude < (origin - doors[0].TargetPosition).sqrMagnitude;
        byte level = upperStart ? (byte)1 : (byte)0;
        NativeElevatorDoor landing = doors[level];
        chamber.transform.SetPositionAndRotation(landing.TargetPosition, landing.transform.rotation);
        chamber.Network_syncDestinationLevel = level;
        // No previous stop on first spawn. Native StartSequence initializes the cabin and its inner door.
        chamber.PreviousLevel = -1;
        NetworkIdentity identity = chamber.GetComponent<NetworkIdentity>();
        ElevatorWaypointSetup.Ensure(chamber);
        identity.serverOnly = false;
        identity.enabled = true;
        chamber.enabled = true;
        chamber.gameObject.SetActive(true);
        NetworkServer.Spawn(chamber.gameObject);
        if (identity.netId == 0)
            throw new InvalidOperationException($"Mirror did not assign a netId to '{chamber.name}'.");
        ElevatorRideFrame.Spawn(chamber);
        ElevatorInnerDoor.Spawn(chamber);
        foreach (NativeElevatorDoor door in doors)
        {
            foreach (ElevatorPanel panel in door.GetComponentsInChildren<ElevatorPanel>(true))
            {
                panel._door = door;
                panel.enabled = true;
            }
        }

        // The vanilla departure and arrival curves use separate door-local endpoints.
        // Join them in world space so a short custom shaft never needs a mid-trip warp.
        ElevatorMovement.JoinTravelPaths(doors);
        chamber.OnSequenceChanged += () =>
        {
            if (chamber.CurSequence == Sequence.DoorClosing)
            {
                ElevatorMovement.JoinTravelPaths(doors);
                ElevatorInnerDoor.SetOpen(chamber, false);
            }

            if (chamber.CurSequence == Sequence.DoorOpening)
            {
                ElevatorInnerDoor.SetOpen(chamber, true);
                ElevatorMovement.SendPose(chamber, true);
            }
        };
    }

    internal static void Cleanup(ElevatorChamber chamber)
    {
        ElevatorRideFrame.Destroy(chamber);
        ElevatorInnerDoor.Destroy(chamber);
        ElevatorRegistry.Unregister(chamber);
    }
}
