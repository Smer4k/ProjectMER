using LabApi.Features.Wrappers;
using Mirror;
using ProjectMER.Features.Extensions;
using UnityEngine;

namespace ProjectMER.Features.Serializable;

public sealed class SerializableTeslaGate : SerializableObject
{
	internal static GameObject Create()
	{
		var prefab = PrefabManager.TeslaGate;
		if (prefab == null)
			throw new InvalidOperationException("Tesla Gate Rework prefab unavailable.");

		return GameObject.Instantiate(prefab);
	}

	public override GameObject SpawnOrUpdateObject(Room? room = null, GameObject? instance = null)
	{
		if (instance == null)
			instance = Create();
		else
			NetworkServer.UnSpawn(instance);

		instance.transform.SetPositionAndRotation(room.GetAbsolutePosition(Position), room.GetAbsoluteRotation(Rotation));
		instance.transform.localScale = Scale;
		NetworkServer.Spawn(instance);
		_prevIndex = Index;
		return instance;
	}
}
