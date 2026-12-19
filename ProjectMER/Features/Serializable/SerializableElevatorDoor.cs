using Interactables.Interobjects;
using LabApi.Features.Networking;
using ProjectMER.Features.Enums;
using UnityEngine;
using ProjectMER.Patches;

namespace ProjectMER.Features.Serializable;

public static class SerializableElevatorDoor
{
	public static GameObject Create(ElevatorDoorType type)
	{
		string expectedName = type switch
		{
			ElevatorDoorType.ElevatorDoor => "ElevatorDoor",
			ElevatorDoorType.ElevatorDoorGateA => "ElevatorDoorGateA",
			_ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
		};

		GameObject prefab = SpawnablePrefabs.List.FirstOrDefault(candidate =>
			string.Equals(candidate.name.Replace(" ", string.Empty), expectedName, StringComparison.OrdinalIgnoreCase) &&
			candidate.GetComponent<ElevatorDoor>() != null)
			?? throw new InvalidOperationException($"Elevator door prefab {expectedName} is unavailable.");

		GameObject instance = GameObject.Instantiate(prefab);
		ElevatorChamberInitialSequenceRegistration.DetachDoor(instance.GetComponent<ElevatorDoor>());
		foreach (ElevatorPanel panel in instance.GetComponentsInChildren<ElevatorPanel>(true))
			panel.enabled = false;
		return instance;
	}
}
