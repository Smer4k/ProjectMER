using HarmonyLib;
using System.Reflection;
using AdminToys;
using Player = LabApi.Features.Wrappers.Player;
using PlayerRoles.FirstPersonControl;
using Interactables.Interobjects;
using Interactables.Interobjects.DoorUtils;
using ProjectMER.Features;
using RelativePositioning;
using Sequence = Interactables.Interobjects.ElevatorChamber.ElevatorSequence;
using Mirror;
using UnityEngine;
using NativeElevatorDoor = Interactables.Interobjects.ElevatorDoor;

namespace ProjectMER.Patches;

internal static class ElevatorChamberInitialSequenceRegistration
{
    private sealed class InnerPrisonDoor
    {
        internal required DoorVariant Door { get; init; }
        internal required Vector3 LocalPosition { get; init; }
        internal required Quaternion LocalRotation { get; init; }
    }

    internal static readonly Dictionary<ElevatorChamber, List<NativeElevatorDoor>> BoundDoors = [];
    internal static readonly Dictionary<NativeElevatorDoor, ElevatorChamber> DoorChambers = [];
    private static readonly Dictionary<ElevatorChamber, InnerPrisonDoor> InnerDoors = [];
    private static readonly AccessTools.FieldRef<NativeElevatorDoor, Vector3> TopPosition =
    AccessTools.FieldRefAccess<NativeElevatorDoor, Vector3>("_topPosition");
    private static readonly AccessTools.FieldRef<NativeElevatorDoor, Vector3> BottomPosition =
    AccessTools.FieldRefAccess<NativeElevatorDoor, Vector3>("_bottomPosition");
    private static int NextIsolatedGroup = 1000;
    private static readonly HashSet<ElevatorGroup> OwnedGroups = [];
    internal static readonly Dictionary<ElevatorGroup, string> GroupNames = [];
    private static Dictionary<ElevatorGroup, List<NativeElevatorDoor>> Groups =>
    AccessTools.StaticFieldRefAccess<NativeElevatorDoor, Dictionary<ElevatorGroup, List<NativeElevatorDoor>>>("AllElevatorDoors");
    internal static readonly AccessTools.FieldRef<ElevatorChamber, List<NativeElevatorDoor>> AssignedDoorsCache =
    AccessTools.FieldRefAccess<ElevatorChamber, List<NativeElevatorDoor>>("_assignedDoorsCache");
    private static readonly AccessTools.FieldRef<ElevatorChamber, bool> RandomInitialDestination =
    AccessTools.FieldRefAccess<ElevatorChamber, bool>("_randomInitialDestination");
    private static readonly AccessTools.FieldRef<ElevatorChamber, ElevatorWaypoint> ChamberWaypoint =
    AccessTools.FieldRefAccess<ElevatorChamber, ElevatorWaypoint>("_waypoint");
    private static readonly FieldInfo WaypointElevator =
    typeof(ElevatorWaypoint).GetField("<Elevator>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static readonly AccessTools.FieldRef<NativeElevatorDoor, ElevatorGroup> DoorGroup =
    AccessTools.FieldRefAccess<NativeElevatorDoor, ElevatorGroup>("_group");
    private static readonly FieldInfo PanelDoor =
    typeof(ElevatorPanel).GetField("_door", BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static readonly Action<ElevatorChamber, int> SetPreviousLevel =
    AccessTools.MethodDelegate<Action<ElevatorChamber, int>>(AccessTools.PropertySetter(typeof(ElevatorChamber), "PreviousLevel"));
    internal static void Register(GameObject instance)
    {
        foreach (ElevatorChamber chamber in instance.GetComponentsInChildren<ElevatorChamber>(true))
            RandomInitialDestination(chamber) = false;
    }

    internal static bool BindDoors(ElevatorChamber chamber, params NativeElevatorDoor?[] doors)
    {
        List<NativeElevatorDoor> boundDoors = doors.OfType<NativeElevatorDoor>()
        .Where(door => door != null)
        .Distinct()
        .OrderBy(door => door.TargetPosition.y)
        .ToList();
        if (boundDoors.Count != 2 || boundDoors.Any(DoorChambers.ContainsKey))
        {
            Logger.Error($"Schematic elevator '{chamber.name}' requires two distinct doors that are not already bound.");
            return false;
        }
        ElevatorGroup isolatedGroup;
        do
        {
            isolatedGroup = (ElevatorGroup)Interlocked.Increment(ref NextIsolatedGroup);
        }
        while (Groups.ContainsKey(isolatedGroup));
        chamber.NetworkAssignedGroup = isolatedGroup;
        string displayName = chamber.name.Trim();
        if (!string.IsNullOrWhiteSpace(displayName))
            GroupNames[isolatedGroup] = displayName;
        BoundDoors.Add(chamber, boundDoors);
        foreach (NativeElevatorDoor door in boundDoors)
        {
            DetachDoor(door);
            DoorGroup(door) = isolatedGroup;
            door.Chamber = chamber;
            DoorChambers.Add(door, chamber);
        }
        // Native door destruction mutates this list. Keep the expected mapping separately.
        List<NativeElevatorDoor> floors = new(boundDoors);
        Groups.Add(isolatedGroup, floors);
        OwnedGroups.Add(isolatedGroup);
        AssignedDoorsCache(chamber) = floors;
        return true;
    }

    internal static bool CheckFloors(ElevatorChamber chamber, List<NativeElevatorDoor> expected)
    {
        ElevatorGroup group = chamber.NetworkAssignedGroup;
        if (!Groups.TryGetValue(group, out var floors) || floors.Count != 2 ||
            !ReferenceEquals(AssignedDoorsCache(chamber), floors) || chamber.LevelCount != 2)
        {
            Logger.Error($"Elevator '{chamber.name}' group={group}, expected 2 registered floors, found {floors?.Count ?? 0}. Check chamber cache.");
            return false;
        }
        for (int level = 0; level < 2; level++)
        {
            if (!chamber.TryGetDoorAtLevel(level, out var door) || door == null ||
                door != expected[level] || door.Group != group || door.Chamber != chamber ||
                !DoorChambers.TryGetValue(door, out var owner) || owner != chamber)
            {
                Logger.Error($"Elevator '{chamber.name}' group={group}, invalid Level {level} door mapping.");
                return false;
            }
        }
        return true;
    }

    internal static void SetGroupName(ElevatorChamber chamber, string name)
    {
        if (!string.IsNullOrWhiteSpace(name))
            GroupNames[chamber.NetworkAssignedGroup] = name.Trim();
    }

    internal static void RemoveEmptyGroup(ElevatorGroup group)
    {
        if (!OwnedGroups.Contains(group))
            return;
        if (!Groups.TryGetValue(group, out var floors) || floors.Count == 0)
        {
            Groups.Remove(group);
            OwnedGroups.Remove(group);
            GroupNames.Remove(group);
        }
    }

    internal static void DetachDoor(NativeElevatorDoor door)
    {
        if (Groups.TryGetValue(door.Group, out List<NativeElevatorDoor> doors))
            doors.Remove(door);
    }

    internal static void SpawnBoundChamber(ElevatorChamber chamber)
    {
        List<NativeElevatorDoor> doors = BoundDoors[chamber];
        if (!CheckFloors(chamber, doors))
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
        SetPreviousLevel(chamber, -1);
        NetworkIdentity identity = chamber.GetComponent<NetworkIdentity>();
        EnsureNativeWaypoint(chamber);
        identity.serverOnly = false;
        identity.enabled = true;
        chamber.enabled = true;
        chamber.gameObject.SetActive(true);
        NetworkServer.Spawn(chamber.gameObject);
        if (identity.netId == 0)
            throw new InvalidOperationException($"Mirror did not assign a netId to '{chamber.name}'.");
        ElevatorRideFrame.Spawn(chamber);
        SpawnInnerPrisonDoor(chamber);
        foreach (NativeElevatorDoor door in doors)
        {
            foreach (ElevatorPanel panel in door.GetComponentsInChildren<ElevatorPanel>(true))
            {
                PanelDoor.SetValue(panel, door);
                panel.enabled = true;
            }
        }
        // The vanilla departure and arrival curves use separate door-local endpoints.
        // Join them in world space so a short custom shaft never needs a mid-trip warp.
        JoinTravelPaths(doors);
        chamber.OnSequenceChanged += () =>
        {
            if (chamber.CurSequence == Sequence.DoorClosing)
            {
                JoinTravelPaths(doors);
                SetInnerDoorState(chamber, false);
            }
            if (chamber.CurSequence == Sequence.DoorOpening)
            {
                SetInnerDoorState(chamber, true);
                SendPose(chamber, true);
            }
        };
    }

    private static void EnsureNativeWaypoint(ElevatorChamber chamber)
    {
        ElevatorWaypoint waypoint = ChamberWaypoint(chamber);
        if (waypoint == null)
            waypoint = chamber.GetComponentInChildren<ElevatorWaypoint>(true);
        if (waypoint == null)
        {
            Transform waypointTransform = FindWaypointTransform(chamber.transform) ?? chamber.transform;
            waypoint = waypointTransform.gameObject.AddComponent<ElevatorWaypoint>();
        }
        WaypointElevator.SetValue(waypoint, chamber);
        ChamberWaypoint(chamber) = waypoint;
    }

    internal static void InitializeClientWaypoint(ElevatorChamber chamber) => EnsureNativeWaypoint(chamber);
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
    [HarmonyPatch(typeof(ElevatorChamber), "UpdateSequence")]
    private static class MovementPatch
    {
        private static void Postfix(ElevatorChamber __instance)
        {
            if (__instance.CurSequence is Sequence.MovingAway or Sequence.Arriving &&
                BoundDoors.ContainsKey(__instance))
            {

                SendPose(__instance, false);
            }
        }
    }

    private static void JoinTravelPaths(List<NativeElevatorDoor> doors)
    {
        NativeElevatorDoor lower = doors[0];
        NativeElevatorDoor upper = doors[1];
        if (lower == null || upper == null)
            return;
        Vector3 midpoint = (lower.TargetPosition + upper.TargetPosition) * 0.5f;
        TopPosition(lower) = lower.transform.InverseTransformPoint(midpoint);
        BottomPosition(upper) = upper.transform.InverseTransformPoint(midpoint);
    }

    private static SpawnMessage Pose(NetworkIdentity identity) => new()
    {
        netId = identity.netId,
        position = identity.transform.localPosition,
        rotation = identity.transform.localRotation,
        scale = identity.transform.localScale,
    };
    private static void SendPose(ElevatorChamber chamber, bool docking)
    {
        NetworkIdentity identity = chamber.netIdentity;
        if (identity == null || identity.netId == 0)
            return;
        NetworkIdentity? door = null;
        if (InnerDoors.TryGetValue(chamber, out var inner) && inner.Door != null && inner.Door.netId != 0)
        {
            Transform cabin = chamber.transform;
            inner.Door.transform.SetPositionAndRotation(cabin.position + cabin.rotation * inner.LocalPosition,
            cabin.rotation * inner.LocalRotation);
            door = inner.Door.netIdentity;
        }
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

    private static void SpawnInnerPrisonDoor(ElevatorChamber chamber)
    {
        if (InnerDoors.ContainsKey(chamber))
            return;
        if (PrefabManager.DoorPrison == null)
        {
            Logger.Error($"Cannot add inner Prison BreakableDoor to '{chamber.name}' because the prefab is unavailable.");
            return;
        }
        Transform anchor = FindChild(chamber.transform, "Door") ?? chamber.transform;
        GameObject instance = UnityEngine.Object.Instantiate(PrefabManager.DoorPrison.gameObject);
        instance.name = $"ElevatorInnerPrisonDoor_{chamber.netId}";
        instance.transform.SetPositionAndRotation(anchor.position, anchor.rotation);
        Vector3 euler = instance.transform.eulerAngles;
        if (Mathf.Abs(Mathf.DeltaAngle(euler.x, 0f)) < 0.1f &&
            Mathf.Abs(Mathf.DeltaAngle(euler.z, 0f)) < 0.1f)
        {
            if (Mathf.Abs(Mathf.DeltaAngle(euler.y, 90f)) < 0.1f ||
                Mathf.Abs(Mathf.DeltaAngle(euler.y, -90f)) < 0.1f)
                instance.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            else if (Mathf.Abs(Mathf.DeltaAngle(euler.y, 0f)) < 0.1f)
                instance.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
        }
        Vector3 scale = instance.transform.localScale;
        scale.z = 0.35516f;
        instance.transform.localScale = scale;
        DoorVariant door = instance.GetComponent<DoorVariant>()
        ?? throw new InvalidOperationException("Prison BreakableDoor prefab has no DoorVariant.");
        foreach (Rigidbody body in instance.GetComponentsInChildren<Rigidbody>(true))
        {
            body.useGravity = false;
            body.isKinematic = true;
        }
        Vector3 localPosition = Quaternion.Inverse(chamber.transform.rotation) *
                                (anchor.position - chamber.transform.position);
        localPosition.x = 0.12f;
        localPosition.z = 1.844f;
        instance.transform.position = chamber.transform.position + chamber.transform.rotation * localPosition;
        Quaternion localRotation = Quaternion.Inverse(chamber.transform.rotation) * instance.transform.rotation;
        InnerDoors[chamber] = new InnerPrisonDoor
        {
            Door = door,
            LocalPosition = localPosition,
            LocalRotation = localRotation,
        };
        NetworkServer.Spawn(instance);
        SetInnerDoorState(chamber, true);
    }

    private static void SetInnerDoorState(ElevatorChamber chamber, bool open)
    {
        if (InnerDoors.TryGetValue(chamber, out InnerPrisonDoor innerDoor) && innerDoor.Door != null)
            innerDoor.Door.NetworkTargetState = open;
    }

    internal static void DestroyInnerPrisonDoor(ElevatorChamber chamber)
    {
        if (InnerDoors.Remove(chamber, out InnerPrisonDoor innerDoor) && innerDoor.Door != null && innerDoor.Door.netId != 0)
            NetworkServer.Destroy(innerDoor.Door.gameObject);
    }

    internal static bool IsInnerPrisonDoor(DoorVariant door) =>
    InnerDoors.Values.Any(innerDoor => innerDoor.Door == door);
    internal static void DestroyRideFrame(ElevatorChamber chamber) => ElevatorRideFrame.Destroy(chamber);
    private static Transform? FindChild(Transform root, string name)
    {
        for (int index = 0; index < root.childCount; index++)
        {
            Transform child = root.GetChild(index);
            if (string.Equals(child.name, name, StringComparison.OrdinalIgnoreCase))
                return child;
            Transform? nested = FindChild(child, name);
            if (nested != null)
                return nested;
        }
        return null;
    }
}

internal static class ElevatorRideFrame
{
    private sealed class Frame
    {
        internal required WaypointToy Toy { get; init; }
        internal required byte WaypointId { get; init; }
    }

    private static readonly Dictionary<ElevatorChamber, Frame> Frames = [];
    private delegate void WriteDelta(NetworkIdentity identity, bool initialState, NetworkWriter ownerWriter, NetworkWriter observersWriter);
    private static readonly WriteDelta SerializeDelta = (WriteDelta)typeof(NetworkIdentity).GetMethod("SerializeServer", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, new[] { typeof(bool), typeof(NetworkWriter), typeof(NetworkWriter) }, null)!.CreateDelegate(typeof(WriteDelta));
    private static readonly Vector3 LocalPosition = new(0f, 1.79180002f, -0.262499988f);
    private static readonly Vector3 BoundsSize = new(4.06599998f, 4.10051727f, 4.37768841f);
    internal static void Spawn(ElevatorChamber chamber)
    {
        if (Frames.ContainsKey(chamber) || PrefabManager.Waypoint == null)
            return;
        var toy = UnityEngine.Object.Instantiate(PrefabManager.Waypoint, chamber.transform.position + chamber.transform.rotation * LocalPosition, chamber.transform.rotation);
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
        if (!WaypointBase.TryGetWaypoint<AdminToyWaypoint>(relativePosition.WaypointId, out AdminToyWaypoint selected) || selected != waypoint)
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
        frame.Toy.transform.SetPositionAndRotation(chamber.transform.position + chamber.transform.rotation * LocalPosition, chamber.transform.rotation);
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
        SerializeDelta(id, false, owner, observers);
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

[HarmonyPatch(typeof(DoorVariant), nameof(DoorVariant.ServerInteract))]
internal static class ElevatorInnerPrisonDoorInteractionPatch
{
    private static bool Prefix(DoorVariant __instance) =>
    !ElevatorChamberInitialSequenceRegistration.IsInnerPrisonDoor(__instance);
}
[HarmonyPatch(typeof(ElevatorChamber), "OnStartClient")]
internal static class SchematicElevatorClientWaypointPatch
{
    private static void Prefix(ElevatorChamber __instance)
    {
        if ((int)__instance.NetworkAssignedGroup >= 1000)
            ElevatorChamberInitialSequenceRegistration.InitializeClientWaypoint(__instance);
    }
}

[HarmonyPatch(typeof(CommandSystem.Commands.RemoteAdmin.ElevatorCommand), "TryParseGroup")]
internal static class SchematicElevatorCommandPatch
{
    private static void Postfix(string __0, ref ElevatorGroup __1, ref bool __result)
    {
        if (__result || !int.TryParse(__0, out int id))
            return;
        ElevatorGroup group = (ElevatorGroup)id;
        if (ElevatorChamber.TryGetChamber(group, out var chamber) && chamber != null &&
            chamber.netId != 0 && ElevatorChamberInitialSequenceRegistration.BoundDoors.ContainsKey(chamber) &&
            ElevatorChamberInitialSequenceRegistration.CheckFloors(chamber, ElevatorChamberInitialSequenceRegistration.BoundDoors[chamber]))
        {
            __1 = group;
            __result = true;
        }
    }
}

[HarmonyPatch(typeof(ElevatorPanel), "FindChamberRegular")]
internal static class SchematicElevatorPanelPatch
{
    private static readonly Action<ElevatorPanel, ElevatorChamber> AssignChamber =
    AccessTools.MethodDelegate<Action<ElevatorPanel, ElevatorChamber>>(
    AccessTools.DeclaredMethod(typeof(ElevatorPanel), "AssignChamber"));
    private static readonly Func<ElevatorPanel, float, byte> GetHashFromHeight =
    AccessTools.MethodDelegate<Func<ElevatorPanel, float, byte>>(
    AccessTools.DeclaredMethod(typeof(ElevatorPanel), "GetHashFromHeight"));
    internal static void RefreshHeight(NativeElevatorDoor door)
    {
        if (!Interactables.InteractableCollider.AllInstances.TryGetValue(door, out var colliders))
            return;
        foreach (var panel in door.GetComponentsInChildren<ElevatorPanel>(true))
        {
            byte id = GetHashFromHeight(panel, panel.transform.position.y);
            if (panel.ColliderId == id || !colliders.TryGetValue(panel.ColliderId, out var current) || current != panel)
                continue;
            colliders.Remove(panel.ColliderId);
            panel.ColliderId = id;
            colliders[id] = panel;
        }
    }

    private static bool Prefix(ElevatorPanel __instance, NativeElevatorDoor ____door)
    {
        if (____door == null || !ElevatorChamberInitialSequenceRegistration.DoorChambers.TryGetValue(____door, out var chamber))
            return true;
        if (chamber != null && chamber.netId != 0)
        {
            __instance.ColliderId = GetHashFromHeight(__instance, __instance.transform.position.y);
            AssignChamber(__instance, chamber);
        }
        return false;
    }
}

[HarmonyPatch(typeof(ElevatorChamber), "ServerInteract")]
internal static class SchematicElevatorInteractionPatch
{
    private static bool Prefix(ElevatorChamber __instance, byte __1)
    {
        if (!ElevatorChamberInitialSequenceRegistration.BoundDoors.TryGetValue(__instance, out var doors))
            return true;
        if (!ElevatorChamberInitialSequenceRegistration.CheckFloors(__instance, doors))
            return false;
        if (!ElevatorPanel.AllPanels.Any(panel =>
            panel != null && panel.AssignedChamber == __instance && panel.ColliderId == __1))
        {
            Logger.Warn($"Elevator {__instance.netId} missing door or panel {__1}.");
            return false;
        }
        return true;
    }
}

[HarmonyPatch(typeof(ElevatorChamber), "OnDestroy")]
internal static class SchematicElevatorCleanupPatch
{
    private static void Postfix(ElevatorChamber __instance)
    {
        ElevatorChamberInitialSequenceRegistration.DestroyRideFrame(__instance);
        ElevatorChamberInitialSequenceRegistration.DestroyInnerPrisonDoor(__instance);
        if (!ElevatorChamberInitialSequenceRegistration.BoundDoors.Remove(__instance, out List<NativeElevatorDoor> doors))
            return;
        ElevatorChamberInitialSequenceRegistration.RemoveEmptyGroup(__instance.NetworkAssignedGroup);
        foreach (NativeElevatorDoor door in doors)
        {
            if (ElevatorChamberInitialSequenceRegistration.DoorChambers.TryGetValue(door, out ElevatorChamber owner) &&
                ReferenceEquals(owner, __instance))
                ElevatorChamberInitialSequenceRegistration.DoorChambers.Remove(door);
        }
    }
}

[HarmonyPatch(typeof(NativeElevatorDoor), "OnDestroy")]
internal static class SchematicElevatorDoorCleanupPatch
{
    private static void Postfix(NativeElevatorDoor __instance)
    {
        ElevatorChamberInitialSequenceRegistration.RemoveEmptyGroup(__instance.Group);
    }
}
