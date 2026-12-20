using Interactables.Interobjects;
using Mirror;
using UnityEngine;
using NativeElevatorDoor = Interactables.Interobjects.ElevatorDoor;
using Sequence = Interactables.Interobjects.ElevatorChamber.ElevatorSequence;

namespace ProjectMER.Features.Elevators;

internal static class ElevatorMovement
{
    internal static void Update(ElevatorChamber chamber)
    {
        if (chamber.CurSequence is Sequence.MovingAway or Sequence.Arriving &&
            ElevatorRegistry.IsRegistered(chamber))
            SendPose(chamber, false);
    }

    internal static void JoinTravelPaths(List<NativeElevatorDoor> doors)
    {
        NativeElevatorDoor lower = doors[0];
        NativeElevatorDoor upper = doors[1];
        if (lower == null || upper == null)
            return;
        Vector3 midpoint = (lower.TargetPosition + upper.TargetPosition) * 0.5f;
        lower._topPosition = lower.transform.InverseTransformPoint(midpoint);
        upper._bottomPosition = upper.transform.InverseTransformPoint(midpoint);
    }

    private static SpawnMessage Pose(NetworkIdentity identity) => new()
    {
        netId = identity.netId,
        position = identity.transform.localPosition,
        rotation = identity.transform.localRotation,
        scale = identity.transform.localScale,
    };

    internal static void SendPose(ElevatorChamber chamber, bool docking)
    {
        NetworkIdentity identity = chamber.netIdentity;
        if (identity == null || identity.netId == 0)
            return;
        NetworkIdentity? door = ElevatorInnerDoor.UpdatePose(chamber);
        var cabinPose = Pose(identity);
        var doorPose = door == null ? default : Pose(door);
        ElevatorRideFrame.Move(chamber);
        NetworkIdentity? frame = ElevatorRideFrame.PreparePose(chamber);
        EntityStateMessage? frameUpdate = frame == null ? null : ElevatorRideFrame.SerializePose(frame);
        foreach (var connection in identity.observers.Values)
        {
            if (!connection.isReady)
                continue;

            bool hasFrame = frameUpdate.HasValue && frame!.observers.ContainsKey(connection.connectionId);
            // Keep floor, door and FPC origin together for the whole closed ride.
            if (!docking && hasFrame && ElevatorRideFrame.IsRider(chamber, connection))
                continue;

            connection.Send(cabinPose, Channels.Reliable);
            if (door != null && door.observers.ContainsKey(connection.connectionId))
                connection.Send(doorPose, Channels.Reliable);
            if (hasFrame)
                connection.Send(frameUpdate.GetValueOrDefault(), Channels.Reliable);
        }
    }
}
