using AdminToys;
using Interactables.Interobjects;
using Mirror;
using PlayerRoles.FirstPersonControl;
using RelativePositioning;
using UnityEngine;
using Player = LabApi.Features.Wrappers.Player;

namespace ProjectMER.Features.Elevators;

internal static class ElevatorRideFrame
{
    private sealed class Frame
    {
        internal required WaypointToy Toy { get; init; }
        internal required byte WaypointId { get; init; }
    }

    private static readonly Dictionary<ElevatorChamber, Frame> Frames = [];
    private static readonly Vector3 LocalPosition = new(0f, 1.79180002f, -0.262499988f);
    private static readonly Vector3 BoundsSize = new(4.06599998f, 4.10051727f, 4.37768841f);

    internal static void Spawn(ElevatorChamber chamber)
    {
        if (Frames.ContainsKey(chamber) || PrefabManager.Waypoint == null)
            return;
        var toy = UnityEngine.Object.Instantiate(PrefabManager.Waypoint,
            chamber.transform.position + chamber.transform.rotation * LocalPosition, chamber.transform.rotation);
        toy.name = $"ElevatorRideFrame_{chamber.netId}";
        toy.NetworkIsStatic = false;
        toy.NetworkVisualizeBounds = false;
        toy.NetworkMovementSmoothing = 0;
        toy.NetworkBoundsSize = BoundsSize;
        toy.NetworkPriority = BoundsSize.magnitude * 0.5f + 1f;
        toy.syncInterval = 0f;
        NetworkServer.Spawn(toy.gameObject);
        if (toy.netId == 0)
            throw new InvalidOperationException($"Mirror did not spawn ride frame for '{chamber.name}'.");
        AdminToyWaypoint waypoint = toy.GetComponent<AdminToyWaypoint>();
        waypoint.Priority = toy.NetworkPriority;
        var relativePosition = new RelativePosition(toy.transform.position);
        if (!WaypointBase.TryGetWaypoint<AdminToyWaypoint>(relativePosition.WaypointId,
                out AdminToyWaypoint selected) || selected != waypoint)
        {
            NetworkServer.Destroy(toy.gameObject);
            throw new InvalidOperationException($"Could not register moving passenger waypoint for '{chamber.name}'.");
        }

        toy.enabled = false;
        toy.UpdateWaypointChildren();
        Frames.Add(chamber, new Frame { Toy = toy, WaypointId = relativePosition.WaypointId });
    }

    internal static bool IsRider(ElevatorChamber chamber, NetworkConnectionToClient connection)
    {
        if (!connection.identity || !Frames.TryGetValue(chamber, out var frame) || frame.Toy == null)
            return false;
        return Player.Get(connection.identity) is { IsAlive: true, RoleBase: IFpcRole role } &&
               !role.FpcModule.Noclip.RecentlyActive &&
               chamber.WorldspaceBounds.Contains(role.FpcModule.Position) &&
               role.FpcModule.RelativePosition.WaypointId == frame.WaypointId;
    }

    internal static void Move(ElevatorChamber chamber)
    {
        if (!Frames.TryGetValue(chamber, out var frame) || frame.Toy == null) return;
        frame.Toy.transform.SetPositionAndRotation(
            chamber.transform.position + chamber.transform.rotation * LocalPosition, chamber.transform.rotation);
        frame.Toy.NetworkPosition = frame.Toy.transform.localPosition;
        frame.Toy.NetworkRotation = chamber.transform.rotation;
        frame.Toy.UpdateWaypointChildren();
    }

    internal static NetworkIdentity? PreparePose(ElevatorChamber chamber)
    {
        if (!Frames.TryGetValue(chamber, out var frame) || frame.Toy == null || frame.Toy.netId == 0) return null;
        frame.Toy.SetSyncVarDirtyBit(3UL);
        return frame.Toy.netIdentity;
    }

    internal static EntityStateMessage? SerializePose(NetworkIdentity id)
    {
        using var owner = NetworkWriterPool.Get();
        using var observers = NetworkWriterPool.Get();
        id.SerializeServer(false, owner, observers);
        if (observers.Position == 0)
            return null;
        return new EntityStateMessage { netId = id.netId, payload = observers.ToArraySegment().ToArray() };
    }

    internal static void Destroy(ElevatorChamber chamber)
    {
        if (!Frames.Remove(chamber, out Frame frame) || frame.Toy == null)
            return;
        if (frame.Toy.netId != 0)
            NetworkServer.Destroy(frame.Toy.gameObject);
        else
            UnityEngine.Object.Destroy(frame.Toy.gameObject);
    }
}
