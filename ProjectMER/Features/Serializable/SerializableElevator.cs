using LabApi.Features.Wrappers;
using Mirror;
using ProjectMER.Features.Enums;
using ProjectMER.Features.Extensions;
using ProjectMER.Features.Elevators;
using UnityEngine;

namespace ProjectMER.Features.Serializable;

public sealed class SerializableElevator : SerializableObject
{
    public ElevatorType ElevatorType { get; set; } = ElevatorType.ElevatorChamber;

    public override GameObject SpawnOrUpdateObject(Room? room = null, GameObject? instance = null)
    {
        if (instance == null)
        {
            var prefab = PrefabManager.GetElevatorPrefab(ElevatorType).gameObject;
            instance = GameObject.Instantiate(prefab);
        }
        else
        {
            NetworkServer.UnSpawn(instance);
        }

        instance.transform.SetPositionAndRotation(room.GetAbsolutePosition(Position),
            room.GetAbsoluteRotation(Rotation));
        instance.transform.localScale = Scale;
        ElevatorSpawner.Register(instance);
        NetworkServer.Spawn(instance);
        _prevIndex = Index;
        return instance;
    }
}