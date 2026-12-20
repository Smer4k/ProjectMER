using Interactables.Interobjects;
using Interactables.Interobjects.DoorUtils;
using Mirror;
using UnityEngine;

namespace ProjectMER.Features.Elevators;

internal static class ElevatorInnerDoor
{
    private sealed class InnerPrisonDoor
    {
        internal required DoorVariant Door { get; init; }
        internal required Vector3 LocalPosition { get; init; }
        internal required Quaternion LocalRotation { get; init; }
    }

    private static readonly Dictionary<ElevatorChamber, InnerPrisonDoor> InnerDoors = [];

    internal static void Spawn(ElevatorChamber chamber)
    {
        if (InnerDoors.ContainsKey(chamber))
            return;
        if (PrefabManager.DoorPrison == null)
        {
            Logger.Error(
                $"Cannot add inner Prison BreakableDoor to '{chamber.name}' because the prefab is unavailable.");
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
        SetOpen(chamber, true);
    }

    internal static void SetOpen(ElevatorChamber chamber, bool open)
    {
        if (InnerDoors.TryGetValue(chamber, out InnerPrisonDoor innerDoor) && innerDoor.Door != null)
            innerDoor.Door.NetworkTargetState = open;
    }

    internal static void Destroy(ElevatorChamber chamber)
    {
        if (InnerDoors.Remove(chamber, out InnerPrisonDoor innerDoor) && innerDoor.Door != null &&
            innerDoor.Door.netId != 0)
            NetworkServer.Destroy(innerDoor.Door.gameObject);
    }

    internal static bool Contains(DoorVariant door) =>
        InnerDoors.Values.Any(innerDoor => innerDoor.Door == door);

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

    internal static NetworkIdentity? UpdatePose(ElevatorChamber chamber)
    {
        if (InnerDoors.TryGetValue(chamber, out var inner) && inner.Door != null && inner.Door.netId != 0)
        {
            Transform cabin = chamber.transform;
            inner.Door.transform.SetPositionAndRotation(cabin.position + cabin.rotation * inner.LocalPosition,
                cabin.rotation * inner.LocalRotation);
            return inner.Door.netIdentity;
        }

        return null;
    }
}