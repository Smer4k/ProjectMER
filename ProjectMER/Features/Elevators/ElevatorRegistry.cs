using Interactables.Interobjects;
using NativeElevatorDoor = Interactables.Interobjects.ElevatorDoor;

namespace ProjectMER.Features.Elevators;

internal static class ElevatorRegistry
{
    private static readonly Dictionary<ElevatorChamber, List<NativeElevatorDoor>> BoundDoors = [];
    private static readonly Dictionary<NativeElevatorDoor, ElevatorChamber> DoorChambers = [];

    private static int NextIsolatedGroup = 1000;
    private static readonly HashSet<ElevatorGroup> OwnedGroups = [];
    private static readonly Dictionary<ElevatorGroup, string> GroupNames = [];

    internal static bool BindDoors(ElevatorChamber chamber, params NativeElevatorDoor?[] doors)
    {
        List<NativeElevatorDoor> boundDoors = doors.OfType<NativeElevatorDoor>()
            .Where(door => door != null)
            .Distinct()
            .OrderBy(door => door.TargetPosition.y)
            .ToList();
        if (boundDoors.Count != 2 || boundDoors.Any(DoorChambers.ContainsKey))
        {
            Logger.Error(
                $"Schematic elevator '{chamber.name}' requires two distinct doors that are not already bound.");
            return false;
        }

        ElevatorGroup isolatedGroup;
        do
        {
            isolatedGroup = (ElevatorGroup)Interlocked.Increment(ref NextIsolatedGroup);
        } while (NativeElevatorDoor.AllElevatorDoors.ContainsKey(isolatedGroup));

        chamber.NetworkAssignedGroup = isolatedGroup;
        string displayName = chamber.name.Trim();
        if (!string.IsNullOrWhiteSpace(displayName))
            GroupNames[isolatedGroup] = displayName;
        BoundDoors.Add(chamber, boundDoors);
        foreach (NativeElevatorDoor door in boundDoors)
        {
            DetachDoor(door);
            door._group = isolatedGroup;
            door.Chamber = chamber;
            DoorChambers.Add(door, chamber);
        }

        // Native door destruction mutates this list. Keep the expected mapping separately.
        List<NativeElevatorDoor> floors = new(boundDoors);
        NativeElevatorDoor.AllElevatorDoors.Add(isolatedGroup, floors);
        OwnedGroups.Add(isolatedGroup);
        chamber._assignedDoorsCache = floors;
        return true;
    }

    internal static bool CheckFloors(ElevatorChamber chamber, List<NativeElevatorDoor> expected)
    {
        ElevatorGroup group = chamber.NetworkAssignedGroup;
        if (!NativeElevatorDoor.AllElevatorDoors.TryGetValue(group, out var floors) || floors.Count != 2 ||
            !ReferenceEquals(chamber._assignedDoorsCache, floors) || chamber.LevelCount != 2)
        {
            Logger.Error(
                $"Elevator '{chamber.name}' group={group}, expected 2 registered floors, found {floors?.Count ?? 0}. Check chamber cache.");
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
        if (!NativeElevatorDoor.AllElevatorDoors.TryGetValue(group, out var floors) || floors.Count == 0)
        {
            NativeElevatorDoor.AllElevatorDoors.Remove(group);
            OwnedGroups.Remove(group);
            GroupNames.Remove(group);
        }
    }

    internal static void DetachDoor(NativeElevatorDoor door)
    {
        if (NativeElevatorDoor.AllElevatorDoors.TryGetValue(door.Group, out List<NativeElevatorDoor> doors))
            doors.Remove(door);
    }

    internal static bool IsRegistered(ElevatorChamber chamber) => BoundDoors.ContainsKey(chamber);

    internal static List<NativeElevatorDoor> GetDoors(ElevatorChamber chamber) => BoundDoors[chamber];

    internal static bool TryGetChamber(NativeElevatorDoor door, out ElevatorChamber chamber) =>
        DoorChambers.TryGetValue(door, out chamber);

    internal static void Unregister(ElevatorChamber chamber)
    {
        if (!BoundDoors.Remove(chamber, out var doors))
            return;
        RemoveEmptyGroup(chamber.NetworkAssignedGroup);
        foreach (var door in doors)
        {
            if (DoorChambers.TryGetValue(door, out var owner) && ReferenceEquals(owner, chamber))
                DoorChambers.Remove(door);
        }
    }

    internal static bool TryResolveGroup(string value, out ElevatorGroup group)
    {
        group = default;
        if (!int.TryParse(value, out int id))
            return false;
        group = (ElevatorGroup)id;
        return ElevatorChamber.TryGetChamber(group, out var chamber) && chamber != null &&
               chamber.netId != 0 && BoundDoors.TryGetValue(chamber, out var doors) && CheckFloors(chamber, doors);
    }
}
