using AdminToys;
using InventorySystem.Items.Pickups;
using Interactables.Interobjects;
using LabApi.Features.Wrappers;
using MEC;
using Mirror;
using ProjectMER.Events.Handlers;
using ProjectMER.Features.Actions;
using ProjectMER.Features.ClientSideToys;
using ProjectMER.Features.Enums;
using ProjectMER.Features.Serializable;
using ProjectMER.Features.Serializable.Schematics;
using ProjectMER.Patches;
using UnityEngine;
using Utf8Json;
using Utils.NonAllocLINQ;
using Locker = MapGeneration.Distributors.Locker;
using Object = UnityEngine.Object;
using NativeElevatorDoor = Interactables.Interobjects.ElevatorDoor;

namespace ProjectMER.Features.Objects;

public class SchematicObject : MonoBehaviour
{
	/// <summary>
	/// Gets the schematic name.
	/// </summary>
	public string Name { get; private set; }

	/// <summary>
	/// Gets a schematic directory path.
	/// </summary>
	public string DirectoryPath { get; private set; }

	/// <summary>
	/// Gets or sets the global position of the object.
	/// </summary>
	public Vector3 Position
	{
		get => transform.position;
		set
		{
			transform.position = value;
		}
	}

	/// <summary>
	/// Gets or sets the global rotation of the object.
	/// </summary>
	public Quaternion Rotation
	{
		get => transform.rotation;
		set
		{
			transform.rotation = value;
		}
	}

	/// <summary>
	/// Gets or sets the global euler angles of the object.
	/// </summary>
	public Vector3 EulerAngles
	{
		get => Rotation.eulerAngles;
		set => Rotation = Quaternion.Euler(value);
	}

	/// <summary>
	/// Gets or sets the scale of the object.
	/// </summary>
	public Vector3 Scale
	{
		get => transform.localScale;
		set
		{
			transform.localScale = value;
		}
	}

	public IReadOnlyList<GameObject> AttachedBlocks
	{
		get
		{
			if (_attachedBlocks.Count != 0 && _attachedBlocks.All(x => x != null))
				return _attachedBlocks;

			_attachedBlocks.Clear();
			foreach (Transform transform in GetComponentsInChildren<Transform>())
			{
				if (transform == this.transform)
					continue;

				_attachedBlocks.Add(transform.gameObject);
			}

			return _attachedBlocks;
		}
	}

	public IReadOnlyList<NetworkIdentity> NetworkIdentities
	{
		get
		{
			if (_networkIdentities.Count > 0 && _networkIdentities.All(x => x != null))
				return _networkIdentities;

			_networkIdentities.Clear();
			foreach (GameObject block in AttachedBlocks)
			{
				if (block.TryGetComponent(out NetworkIdentity networkIdentity))
					_networkIdentities.Add(networkIdentity);
			}

			return _networkIdentities;
		}
	}

	public IReadOnlyList<AdminToyBase> AdminToyBases
	{
		get
		{
			if (_adminToyBases.Count > 0 && _adminToyBases.All(x => x != null))
				return _adminToyBases;

			_adminToyBases.Clear();
			foreach (NetworkIdentity netId in NetworkIdentities)
			{
				if (netId.TryGetComponent(out AdminToyBase adminToyBase))
					_adminToyBases.Add(adminToyBase);
			}

			return _adminToyBases;
		}
	}

	public AnimationController AnimationController => AnimationController.Get(this);

	public SchematicObject Init(SchematicObjectDataList data)
	{
		Name = Path.GetFileNameWithoutExtension(data.Path);
		DirectoryPath = data.Path;

		ObjectFromId = new Dictionary<int, Transform>(data.Blocks.Count + 1)
		{
			{ data.RootObjectId, transform },
		};

		ActionHostsByObjectId.Clear();
		ActionsByObjectId.Clear();

		CreateRecursiveFromID(data.RootObjectId, data.Blocks, transform);
		BindElevatorReferences(data.Blocks);
		SpawnElevatorNetworkObjects(data.Blocks);
		AddRigidbodies();
		AddAnimators();
		
		Timing.CallDelayed(0.3f, () =>
		{
			foreach (var playerBlockers in transform.GetComponentsInChildren<PlayerBlockerObject>())
			{
				playerBlockers.UpdateVisibility();
			}

			// foreach (var cullingZone in transform.GetComponentsInChildren<CullingZoneObject>())
			// {
			// 	_ = cullingZone.InitializeAsync();
			// }
		});

		Timing.CallDelayed(0.4f, () =>
		{
			InitCullingZones(data.Blocks);
		});
		
		Timing.CallDelayed(0.7f, () =>
		{
			foreach (var damageableObject in transform.GetComponentsInChildren<DamageableObject>())
			{
				damageableObject.RegisterChildDestructibles(data.Blocks);
			}
		});

		Timing.CallDelayed(2f, () =>
		{
			foreach (var locker in transform.GetComponentsInChildren<Locker>())
			{
				foreach (var itemPickupBase in locker.GetComponentsInChildren<ItemPickupBase>())
				{
					if (itemPickupBase.TryGetComponent(out Rigidbody rigidbody))
						rigidbody.isKinematic = false;
				}
			}
		});
		
		Schematic.OnSchematicSpawned(new(this, Name));
		return this;
	}

	public async Awaitable<SchematicObject?> AsyncInit(SchematicObjectDataList data)
	{
		_asyncBlockCounter = 0;
		Name = Path.GetFileNameWithoutExtension(data.Path);
		DirectoryPath = data.Path;

		ObjectFromId = new Dictionary<int, Transform>(data.Blocks.Count + 1)
		{
			{ data.RootObjectId, transform },
		};

		ActionHostsByObjectId.Clear();
		ActionsByObjectId.Clear();

		await AsyncCreateRecursiveFromId(data.RootObjectId, data.Blocks, transform);
		if (destroyCancellationToken.IsCancellationRequested)
		{
			return null;
		}
		BindElevatorReferences(data.Blocks);
		SpawnElevatorNetworkObjects(data.Blocks);
		AddRigidbodies();
		AddAnimators();

		await Awaitable.WaitForSecondsAsync(0.3f, destroyCancellationToken);
		if (destroyCancellationToken.IsCancellationRequested)
		{
			return null;
		}
		foreach (var playerBlockers in transform.GetComponentsInChildren<PlayerBlockerObject>())
		{
			playerBlockers.UpdateVisibility();
		}

		await Awaitable.WaitForSecondsAsync(0.4f, destroyCancellationToken);
		if (destroyCancellationToken.IsCancellationRequested)
		{
			return null;
		}
		
		InitCullingZones(data.Blocks);
		await Awaitable.WaitForSecondsAsync(0.7f, destroyCancellationToken);
		if (destroyCancellationToken.IsCancellationRequested)
		{
			return null;
		}
		
		foreach (var damageableObject in transform.GetComponentsInChildren<DamageableObject>())
		{
			damageableObject.RegisterChildDestructibles(data.Blocks);
		}

		await Awaitable.WaitForSecondsAsync(0.5f, destroyCancellationToken);
		if (destroyCancellationToken.IsCancellationRequested)
		{
			return null;
		}
		foreach (var locker in transform.GetComponentsInChildren<Locker>())
		{
			foreach (var itemPickupBase in locker.GetComponentsInChildren<ItemPickupBase>())
			{
				if (itemPickupBase.TryGetComponent(out Rigidbody rigidbody))
					rigidbody.isKinematic = false;
			}
		}
		
		Schematic.OnSchematicSpawned(new(this, Name));
		return this;
	}

	private async Awaitable AsyncCreateRecursiveFromId(int id, List<SchematicBlockData> blocks,
		Transform parentGameObject)
	{
		// Уступаем кадр каждые 1000 созданных блоков.
		if (++_asyncBlockCounter % 1000 == 0)
			await Awaitable.NextFrameAsync(destroyCancellationToken);

		if (destroyCancellationToken.IsCancellationRequested)
		{
			return;
		}
		
		SchematicBlockData? blockData = blocks.Find(c => c.ObjectId == id);
		Transform? childGameObjectTransform = transform; // Create the object first before creating children.

		if (blockData != null)
			childGameObjectTransform = CreateObject(blockData, parentGameObject);

		if (childGameObjectTransform == null)
			return;

		int[] parentSchematics = blocks
			.Where(bl => bl.BlockType == BlockType.Schematic)
			.Select(bl => bl.ObjectId)
			.ToArray();

		bool isCullingZone = childGameObjectTransform.TryGetComponent<CullingZoneObject>(out var cullingZoneObject);

		// Gets all the ObjectIds of all the schematic blocks inside "blocks" argument.
		foreach (SchematicBlockData block in blocks.FindAll(c => c.ParentId == id))
		{
			if (parentSchematics.Contains(block.ParentId)) // The block is a child of some schematic inside "parentSchematics" array, therefore it will be skipped to avoid spawning it and its children twice.
				continue;

			if (isCullingZone)
			{
				await AsyncCreateRecursiveCullingZone(cullingZoneObject!, block.ObjectId, blocks, childGameObjectTransform);
				continue;
			}

			await AsyncCreateRecursiveFromId(block.ObjectId, blocks, childGameObjectTransform); // The child now becomes the parent
		}

		if (isCullingZone)
			cullingZoneObject!.Init();
	}

	private void CreateRecursiveFromID(int id, List<SchematicBlockData> blocks, Transform parentGameObject)
	{
		SchematicBlockData? blockData = blocks.Find(c => c.ObjectId == id);
		Transform? childGameObjectTransform = transform; // Create the object first before creating children.

		if (blockData != null)
			childGameObjectTransform = CreateObject(blockData, parentGameObject);

		if (childGameObjectTransform == null)
			return;
		
		int[] parentSchematics = blocks.Where(bl => bl.BlockType == BlockType.Schematic).Select(bl => bl.ObjectId).ToArray();
		var isCullingZone = childGameObjectTransform.TryGetComponent<CullingZoneObject>(out var cullingZoneObject);
		// Gets all the ObjectIds of all the schematic blocks inside "blocks" argument.
		foreach (SchematicBlockData block in blocks.FindAll(c => c.ParentId == id))
		{
			if (parentSchematics.Contains(block.ParentId)) // The block is a child of some schematic inside "parentSchematics" array, therefore it will be skipped to avoid spawning it and its children twice.
				continue;
			if (isCullingZone)
			{
				CreateRecursiveCullingZone(cullingZoneObject, block.ObjectId, blocks, childGameObjectTransform);
				continue;
			}
			CreateRecursiveFromID(block.ObjectId, blocks, childGameObjectTransform); // The child now becomes the parent
		}
		if (isCullingZone)
			cullingZoneObject.Init();
	}
	
	private async Awaitable AsyncCreateRecursiveCullingZone(CullingZoneObject cullingZoneObject, int id,
		List<SchematicBlockData> blocks, Transform parentGameObject)
	{
		if (++_asyncBlockCounter % 1000 == 0)
			await Awaitable.NextFrameAsync(destroyCancellationToken);

		if (destroyCancellationToken.IsCancellationRequested)
		{
			return;
		}
		
		SchematicBlockData? blockData = blocks.Find(c => c.ObjectId == id);
		Transform? childGameObjectTransform = transform;

		if (blockData != null)
			childGameObjectTransform = CreateObject(blockData, parentGameObject);

		if (childGameObjectTransform == null)
			return;

		if (childGameObjectTransform.TryGetComponent<CullingZoneObject>(out var cullingZone))
		{
			cullingZoneObject = cullingZone;
		}
		else if (blockData != null)
		{
			cullingZoneObject.RegisterObject(childGameObjectTransform.gameObject, blockData.BlockType);
		}

		int[] parentSchematics = blocks
			.Where(bl => bl.BlockType == BlockType.Schematic)
			.Select(bl => bl.ObjectId)
			.ToArray();

		foreach (SchematicBlockData block in blocks.FindAll(c => c.ParentId == id))
		{
			if (parentSchematics.Contains(block.ParentId))
				continue;

			await AsyncCreateRecursiveCullingZone(cullingZoneObject, block.ObjectId, blocks, childGameObjectTransform);
		}
	}

	private void CreateRecursiveCullingZone(CullingZoneObject cullingZoneObject, int id, List<SchematicBlockData> blocks, Transform parentGameObject)
	{
		SchematicBlockData? blockData = blocks.Find(c => c.ObjectId == id);
		Transform? childGameObjectTransform = transform; // Create the object first before creating children.

		if (blockData != null)
			childGameObjectTransform = CreateObject(blockData, parentGameObject);

		if (childGameObjectTransform == null)
			return;

		if (childGameObjectTransform.TryGetComponent<CullingZoneObject>(out var cullingZone))
		{
			cullingZoneObject = cullingZone;
		}
		else if (blockData != null)
		{
			cullingZoneObject.RegisterObject(childGameObjectTransform.gameObject, blockData.BlockType);
		}
		
		int[] parentSchematics = blocks.Where(bl => bl.BlockType == BlockType.Schematic).Select(bl => bl.ObjectId).ToArray();

		// Gets all the ObjectIds of all the schematic blocks inside "blocks" argument.
		foreach (SchematicBlockData block in blocks.FindAll(c => c.ParentId == id))
		{
			if (parentSchematics.Contains(block.ParentId)) // The block is a child of some schematic inside "parentSchematics" array, therefore it will be skipped to avoid spawning it and its children twice.
				continue;

			CreateRecursiveCullingZone(cullingZoneObject, block.ObjectId, blocks, childGameObjectTransform); // The child now becomes the parent
		}
	}

	private Transform? CreateObject(SchematicBlockData block, Transform parentTransform)
	{
		if (block == null)
			return null;
		
		if (parentTransform != null && block.ShouldCreateClientSideToy() && parentTransform.GetComponentInParent<CullingZoneObject>() == null)
			return CreateClientSideToy(block, parentTransform);

		GameObject? gameObject = block.Create(this, parentTransform);
		
		if (gameObject == null)
			return null;

		if (block.BlockType == BlockType.Elevator)
			ElevatorChamberInitialSequenceRegistration.Register(gameObject);
		
		if (block.BlockType == BlockType.Camera)
			gameObject.GetComponent<Scp079CameraToy>()?.SetRoom(null, null);

		if (block.BlockType is not BlockType.Teleport and not BlockType.PlayerSpawnPoint and
		    not BlockType.Elevator and not BlockType.ElevatorDoor)
			NetworkServer.Spawn(gameObject);
		
		ObjectFromId.Add(block.ObjectId, gameObject.transform);

		if (ProjectMER.Singleton.Config.ActionEnabled)
		{
			RegisterActionHost(block);

			if (block.BlockType == BlockType.Interactable)
			{
				ActionInteractableToy.Register(block, InteractableToy.Get(gameObject.GetComponent<InvisibleInteractableToy>()), this);
			}
		}

		if (block.BlockType != BlockType.Light &&
		    TryGetAnimatorController(block.AnimatorName, out RuntimeAnimatorController animatorController))
		{
			_animators.Add(gameObject, animatorController);
			gameObject.AddComponent<AnimatorMarker>();
		}

		return gameObject.transform;
	}

	private Transform? CreateClientSideToy(SchematicBlockData block, Transform parentTransform)
	{
		ClientSideToyAnchor anchor = block.CreateClientSideToyAnchor();
		var anchorGameObject = anchor.gameObject;
		anchorGameObject.name = block.Name;

		Transform objectTransform = anchorGameObject.transform;
		objectTransform.SetParent(parentTransform);
		objectTransform.SetLocalPositionAndRotation(block.Position, Quaternion.Euler(block.Rotation));
		objectTransform.localScale = block.Scale;
		
		if (!block.TryCreateClientSideToy(anchor, parentTransform, out ClientSideAdminToy? clientSideToy))
		{
			GameObject.Destroy(anchorGameObject);
			return null;
		}

		ClientSideToyManager.Register(clientSideToy!);
		ObjectFromId.Add(block.ObjectId, objectTransform);
		return objectTransform;
	}

	private void RegisterActionHost(SchematicBlockData block)
	{
		List<ActionEventList> actionEvents = ActionEventSerialization.ReadEventListsFromProperties(block.Properties);
		if (actionEvents.Count == 0)
			return;
			
		ActionEventHostObject actionHost = new(this, block.ObjectId);
		actionHost.SetActionEvents(actionEvents);

		ActionHostsByObjectId[block.ObjectId] = actionHost;
		ActionsByObjectId[block.ObjectId] = actionHost.ActionsByEventId;
	}

	public bool TryGetActionsByEventId(int objectId, string eventId, out List<ActionGame> actions)
	{
		actions = null!;

		if (!ActionsByObjectId.TryGetValue(objectId, out Dictionary<string, List<ActionGame>> actionsByEventId))
			return false;

		return actionsByEventId.TryGetValue(eventId, out actions);
	}

	public CoroutineHandle RunActionsByEventId(int objectId, string eventId, Player? target = null)
	{
		if (!ActionHostsByObjectId.TryGetValue(objectId, out ActionEventHostObject actionHost))
			return default;

		return actionHost.RunActions(eventId, target);
	}
	
	private bool TryGetAnimatorController(string animatorName, out RuntimeAnimatorController animatorController)
	{
		animatorController = null!;

		if (string.IsNullOrEmpty(animatorName))
			return false;

		Object? animatorObject = null;
		var list = AssetBundle.GetAllLoadedAssetBundles();
		if (list != null)
		{
			AssetBundle? assetBundle = null;
			foreach (var asset in list)
			{
				if (asset?.mainAsset?.name == animatorName)
				{
					assetBundle = asset;
					break;
				}
			}

			if (assetBundle != null)
			{
				foreach (var asset in assetBundle.LoadAllAssets())
				{
					if (asset is RuntimeAnimatorController controller)
					{
						animatorObject = controller;
						break;
					}
				}
			}
		}
		
		if (animatorObject is null)
		{
			string path = Path.Combine(DirectoryPath, animatorName);

			if (!File.Exists(path))
			{
				Logger.Warn($"{gameObject.name} block of schematic should have a {animatorName} animator attached, but the file does not exist!");
				return false;
			}

			var assets = AssetBundle.LoadFromFile(path).LoadAllAssets();
			foreach (var asset in assets)
			{
				if (asset is RuntimeAnimatorController controller)
				{
					animatorObject = controller;
					break;
				}
			}
		}
		
		if (animatorObject == null)
		{
			Logger.Error($"Animator {animatorName} not found!");
			return false;
		}
		
		animatorController = (RuntimeAnimatorController)animatorObject;
		return true;
	}

	private bool AddAnimators()
	{
		bool isAnimated = false;
		if (!_animators.IsEmpty())
		{
			isAnimated = true;
			foreach (KeyValuePair<GameObject, RuntimeAnimatorController> pair in _animators)
				pair.Key.AddComponent<Animator>().runtimeAnimatorController = pair.Value;
		}

		_animators.Clear();
		AssetBundle.UnloadAllAssetBundles(false);
		return isAnimated;
	}

	private bool AddRigidbodies()
	{
		bool hasRigidbodies = false;
		string rigidbodyPath = Path.Combine(DirectoryPath, $"{Name}-Rigidbodies.json");
		if (!File.Exists(rigidbodyPath))
			return false;

		foreach (KeyValuePair<int, SerializableRigidbody> dict in JsonSerializer.Deserialize<Dictionary<int, SerializableRigidbody>>(File.ReadAllText(rigidbodyPath)))
		{
			if (!ObjectFromId.TryGetValue(dict.Key, out Transform transform))
				continue;

			if (!transform.gameObject.TryGetComponent(out Rigidbody rigidbody))
				rigidbody = transform.gameObject.AddComponent<Rigidbody>();

			rigidbody.isKinematic = dict.Value.IsKinematic;
			rigidbody.useGravity = dict.Value.UseGravity;
			rigidbody.constraints = dict.Value.Constraints;
			rigidbody.mass = dict.Value.Mass;

			hasRigidbodies = true;
		}

		return hasRigidbodies;
	}

	private void InitCullingZones(List<SchematicBlockData> blocks)
	{
		foreach (var block in blocks)
		{
			if (block.BlockType != BlockType.CullingZone)
				continue;
			if (!block.Properties.TryGetValue("ConnectedZones", out var connectedZonesObj))
			{
				continue;
			}
			var connector = ObjectFromId[block.ObjectId].GetComponent<CullingZoneObject>();
			if (connector == null)
				continue;
			foreach (var id in (List<object>)connectedZonesObj)
			{
				if (!ObjectFromId.TryGetValue(Convert.ToInt32(id), out var target) ||
				    !target.TryGetComponent<CullingZoneObject>(out var zone))
				{
					continue;
				}
				connector.ConnectedZones.Add(zone);
			}
		}
	}

	private void BindElevatorReferences(List<SchematicBlockData> blocks)
	{
		foreach (SchematicBlockData elevatorBlock in blocks)
		{
			if (elevatorBlock.BlockType != BlockType.Elevator || elevatorBlock.Properties == null)
			{
				continue;
			}

			if (!ObjectFromId.TryGetValue(elevatorBlock.ObjectId, out Transform elevatorTransform) ||
			    !elevatorTransform.TryGetComponent(out ElevatorChamber chamber))
			{
				Logger.Warn($"Could not find spawned elevator chamber for '{elevatorBlock.Name}'.");
				continue;
			}

			string? topDoorId = GetDoorId(elevatorBlock.Properties, "TopElevatorDoorId", "ElevatorDoorId");
			string? bottomDoorId = GetDoorId(elevatorBlock.Properties, "BottomElevatorDoorId");
			if (topDoorId == null && bottomDoorId == null)
			{
				Logger.Warn($"Elevator '{elevatorBlock.Name}' has no serialized elevator door IDs. Recompile the schematic with both doors assigned.");
				continue;
			}
			if (elevatorBlock.Properties.ContainsKey("TopElevatorDoorId") &&
			    (topDoorId == null || bottomDoorId == null))
			{
				Logger.Warn($"Elevator '{elevatorBlock.Name}' has an incomplete top/bottom door reference. Assign both doors and recompile the schematic.");
				continue;
			}

			NativeElevatorDoor? topDoor;
			NativeElevatorDoor? bottomDoor;
			if (topDoorId != null && topDoorId == bottomDoorId)
			{
				List<NativeElevatorDoor> matchingDoors = FindElevatorDoors(elevatorBlock, blocks, topDoorId)
					.OrderBy(door => (door.transform.position - elevatorTransform.position).sqrMagnitude)
					.Take(2)
					.OrderBy(door => door.transform.position.y)
					.ToList();
				if (matchingDoors.Count < 2)
				{
					Logger.Warn($"Elevator '{elevatorBlock.Name}' uses the same ID for both doors, but fewer than two matching door objects were found.");
					continue;
				}

				bottomDoor = matchingDoors.FirstOrDefault();
				topDoor = matchingDoors.LastOrDefault();
				Logger.Warn($"Elevator '{elevatorBlock.Name}' has a duplicate door ID '{topDoorId}'. " +
				            "Using the two nearest matching doors as its lower and upper doors.");
			}
			else
			{
				topDoor = FindElevatorDoor(elevatorBlock, blocks, "top", topDoorId);
				bottomDoor = FindElevatorDoor(elevatorBlock, blocks, "bottom", bottomDoorId);
			}

			if (topDoor == null && bottomDoor == null)
				continue;

			if (topDoorId != null && topDoor == null || bottomDoorId != null && bottomDoor == null)
				continue;

			if (!ElevatorChamberInitialSequenceRegistration.BindDoors(chamber, topDoor, bottomDoor))
				continue;
		}
	}

	private void SpawnElevatorNetworkObjects(List<SchematicBlockData> blocks)
	{
		foreach (SchematicBlockData block in blocks.Where(block => block.BlockType == BlockType.ElevatorDoor))
		{
			if (!ObjectFromId.TryGetValue(block.ObjectId, out Transform doorTransform))
				continue;

			foreach (NativeElevatorDoor door in doorTransform.GetComponentsInChildren<NativeElevatorDoor>(true))
				door.enabled = true;

			SpawnElevatorNetworkObject(block, doorTransform.gameObject);
			if (block.Properties.TryGetValue("IsOpen", out object isOpen))
				foreach (NativeElevatorDoor door in doorTransform.GetComponentsInChildren<NativeElevatorDoor>(true))
					door.NetworkTargetState = Convert.ToBoolean(isOpen);
		}

		foreach (SchematicBlockData block in blocks.Where(block => block.BlockType == BlockType.Elevator))
		{
			if (!ObjectFromId.TryGetValue(block.ObjectId, out Transform elevatorTransform))
				continue;

			if (!elevatorTransform.TryGetComponent(out ElevatorChamber templateChamber) ||
			    !ElevatorChamberInitialSequenceRegistration.BoundDoors.ContainsKey(templateChamber))
			{
				Logger.Error($"Skipping elevator '{block.Name}' because it has no valid two-door binding.");
				continue;
			}

			try
			{
				if (block.Properties.TryGetValue("ElevatorName", out object name) && name is string displayName && !string.IsNullOrWhiteSpace(displayName))
				{
					templateChamber.name = displayName;
					ElevatorChamberInitialSequenceRegistration.SetGroupName(templateChamber, displayName);
				}
				ElevatorChamberInitialSequenceRegistration.SpawnBoundChamber(templateChamber);
			}
			catch (Exception exception)
			{
				Logger.Error($"Failed to spawn schematic elevator '{block.Name}': {exception}");
			}
		}
	}

	private static void SpawnElevatorNetworkObject(SchematicBlockData block, GameObject gameObject)
	{
		NetworkIdentity? identity = gameObject.GetComponent<NetworkIdentity>();
		if (identity == null)
		{
			Logger.Error($"Cannot spawn {block.BlockType} '{block.Name}' because its root has no NetworkIdentity.");
			return;
		}

		NetworkServer.Spawn(gameObject);
		int rendererCount = gameObject.GetComponentsInChildren<Renderer>(true).Length;
	}

	private static string? GetDoorId(Dictionary<string, object> properties, string propertyName, string? legacyPropertyName = null)
	{
		if (properties.TryGetValue(propertyName, out object doorIdValue))
			return Convert.ToString(doorIdValue);

		if (legacyPropertyName != null && properties.TryGetValue(legacyPropertyName, out doorIdValue))
			return Convert.ToString(doorIdValue);

		return null;
	}

	private NativeElevatorDoor? FindElevatorDoor(
		SchematicBlockData elevatorBlock,
		List<SchematicBlockData> blocks,
		string position,
		string? doorId)
	{
		NativeElevatorDoor? door = FindElevatorDoors(elevatorBlock, blocks, doorId).FirstOrDefault();
		if (door == null)
		{
			Logger.Warn($"Could not find {position} elevator door '{doorId}' for '{elevatorBlock.Name}'.");
			return null;
		}

		return door;
	}

	private List<NativeElevatorDoor> FindElevatorDoors(
		SchematicBlockData elevatorBlock,
		List<SchematicBlockData> blocks,
		string? doorId)
	{
		if (string.IsNullOrEmpty(doorId))
			return [];
		string? elevatorId = elevatorBlock.Properties != null && elevatorBlock.Properties.TryGetValue("Id", out object elevatorIdValue)
			? Convert.ToString(elevatorIdValue)
			: null;

		return blocks
			.Where(block => block.BlockType == BlockType.ElevatorDoor && block.Properties != null &&
			                block.Properties.TryGetValue("Id", out object idValue) &&
			                Convert.ToString(idValue) == doorId &&
			                (elevatorId == null || !block.Properties.TryGetValue("ElevatorId", out object ownerValue) ||
			                 Convert.ToString(ownerValue) == elevatorId))
			.Select(block => ObjectFromId.TryGetValue(block.ObjectId, out Transform doorTransform) &&
			                doorTransform.TryGetComponent(out NativeElevatorDoor door)
				? door
				: null)
			.Where(door => door != null)
			.Cast<NativeElevatorDoor>()
			.Distinct()
			.ToList();
	}


	public void Destroy() => Destroy(gameObject);

	private void OnDestroy()
	{
		// In case Destroy was called on SchematicObject instead of MapEditorObject.
		if (gameObject.TryGetComponent<MapEditorObject>(out var mapEditorObject))
		{
			IndicatorObject.TryDestroyIndicator(mapEditorObject);
			if (MapUtils.LoadedMaps.TryGetValue(mapEditorObject.MapName, out var loadedMap))
			{
				if (loadedMap.TryRemoveElement(mapEditorObject.Id))
					loadedMap.DestroyObject(mapEditorObject.Id);
			}
		}
		
		AnimationController.Dictionary.Remove(this);
		foreach (var obj in ObjectFromId.Values)
		{
			if (obj == null)
				continue;
			if (obj.parent == null)
				NetworkServer.Destroy(obj.gameObject);
		}
		ActionHostsByObjectId.Clear();
		ActionsByObjectId.Clear();
		NetworkServer.Destroy(gameObject);
		Schematic.OnSchematicDestroyed(new(this, Name));
	}

	public Dictionary<int, Transform> ObjectFromId = [];
	public Dictionary<int, ActionEventHostObject> ActionHostsByObjectId { get; } = [];
	public Dictionary<int, Dictionary<string, List<ActionGame>>> ActionsByObjectId { get; } = [];
	public Dictionary<int, AudioPlayerSettings> AudioPlayerSettingsByObjectId { get; } = [];
	public Dictionary<string, SchematicTeleportObject> TeleportObjects { get; } = new();
	
	private readonly List<GameObject> _attachedBlocks = [];
	private readonly List<NetworkIdentity> _networkIdentities = [];
	private readonly List<AdminToyBase> _adminToyBases = [];
	private readonly Dictionary<GameObject, RuntimeAnimatorController> _animators = [];
	private int _asyncBlockCounter;
}
