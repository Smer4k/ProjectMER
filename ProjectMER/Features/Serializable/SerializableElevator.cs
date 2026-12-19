using LabApi.Features.Networking;
using LabApi.Features.Wrappers;
using Interactables.Interobjects;
using NativeElevatorDoor = Interactables.Interobjects.ElevatorDoor;
using Mirror;
using ProjectMER.Features.Enums;
using ProjectMER.Features.Extensions;
using ProjectMER.Patches;
using UnityEngine;
using MEC;

namespace ProjectMER.Features.Serializable;

public sealed class SerializableElevator : SerializableObject
{
	public ElevatorType ElevatorType { get; set; } = ElevatorType.ElevatorChamberDefault;
	private ElevatorType _previousType;

	public override bool RequiresReloading =>
		ElevatorType != _previousType || base.RequiresReloading;

	private static string GetPrefabName(ElevatorType type) => type switch
	{
		ElevatorType.DiagonalCargoElevatorGateB => "DiagonalCargoElevator_GateB",
		ElevatorType.ElevatorGateAChamber => "Elevator Gate A Chamber",
		ElevatorType.ElevatorChamberGates => "ElevatorChamber Gates",
		ElevatorType.ElevatorChamber => "ElevatorChamber",
		ElevatorType.ElevatorChamberCargo => "ElevatorChamberCargo",
		ElevatorType.ElevatorChamberNuke => "ElevatorChamberNuke",
		ElevatorType.Scp914ElevatorChamber => "Scp914ElevatorChamber",
		ElevatorType.ElevatorChamberDefault => "ElevatorChamber",
		ElevatorType.ElevatorChamberGateA => "Elevator Gate A Chamber",
		_ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
	};

	internal static GameObject Create(ElevatorType type)
	{
		string prefabName = "ElevatorChamber";
		GameObject prefab = SpawnablePrefabs.List.FirstOrDefault(candidate =>
			candidate.name == prefabName && candidate.GetComponent<ElevatorChamber>() != null)
			?? throw new InvalidOperationException($"Elevator prefab {type} is unavailable.");
		GameObject instance = GameObject.Instantiate(prefab);
		return instance;
	}
	

	public override GameObject SpawnOrUpdateObject(Room? room = null, GameObject? instance = null)
	{
		if (instance == null)
			instance = Create(ElevatorType);
		else
			NetworkServer.UnSpawn(instance);
		instance.transform.SetPositionAndRotation(room.GetAbsolutePosition(Position), room.GetAbsoluteRotation(Rotation));
		instance.transform.localScale = Scale;
		ElevatorChamberInitialSequenceRegistration.Register(instance);
		NetworkServer.Spawn(instance);
		_prevIndex = Index;
		_previousType = ElevatorType.ElevatorChamberDefault;
		return instance;

	}

}
