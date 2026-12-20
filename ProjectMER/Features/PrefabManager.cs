using AdminToys;
using Interactables.Interobjects;
using Interactables.Interobjects.DoorUtils;
using InventorySystem.Items.Firearms.Attachments;
using LabApi.Features.Networking;
using MapGeneration.Distributors;
using Mirror;
using ProjectMER.Features.Enums;
using UnityEngine;
using LightSourceToy = AdminToys.LightSourceToy;
using PrimitiveObjectToy = AdminToys.PrimitiveObjectToy;

namespace ProjectMER.Features;

public static class PrefabManager
{
	public static PrimitiveObjectToy PrimitiveObject { get; private set; }

	public static LightSourceToy LightSource { get; private set; }
	public static DoorVariant DoorLcz { get; private set; }
	public static DoorVariant DoorHcz { get; private set; }
	public static DoorVariant DoorEz { get; private set; }
	public static DoorVariant DoorEzKeycard { get; private set; }
	public static DoorVariant DoorLczKeycard { get; private set; }
	public static DoorVariant DoorGateKeycard { get; private set; }
	public static DoorVariant DoorHeavyBulk { get; private set; }
	public static DoorVariant DoorGate { get; private set; }
	public static DoorVariant DoorSzExteriorDouble { get; private set; }
	public static DoorVariant DoorSzExteriorSingle { get; private set; }
	public static DoorVariant DoorSzInteriorSingle { get; private set; }
	public static DoorVariant DoorGarageWhite { get; private set; }
	public static DoorVariant DoorGarageWhiteTall { get; private set; }
	public static DoorVariant DoorGarageYellow { get; private set; }
	public static DoorVariant DoorPrison { get; private set; }

	public static WorkstationController Workstation { get; private set; }

	public static CapybaraToy Capybara { get; private set; }

	public static TextToy Text { get; private set; }

	public static InvisibleInteractableToy Interactable { get; private set; }

	public static Scp079CameraToy CameraLcz { get; private set; }
	public static Scp079CameraToy CameraHcz { get; private set; }
	public static Scp079CameraToy CameraSz { get; private set; }
	public static Scp079CameraToy CameraEzArm { get; private set; }
	public static Scp079CameraToy CameraEz { get; private set; }

	public static ShootingTarget ShootingTargetSport { get; private set; }
	public static ShootingTarget ShootingTargetDBoy { get; private set; }
	public static ShootingTarget ShootingTargetBinary { get; private set; }

	public static Locker PedestalScp018 { get; private set; }
	public static Locker PedstalScp207 { get; private set; }
	public static Locker PedestalScp244 { get; private set; }
	public static Locker PedestalScp268 { get; private set; }
	public static Locker LockerLargeGun { get; private set; }
	public static Locker LockerRifleRack { get; private set; }
	public static Locker LockerMisc { get; private set; }
	public static Locker LockerRegularMedkit { get; private set; }
	public static Locker LockerAdrenalineMedkit { get; private set; }
	public static Locker PedestalScp500 { get; private set; }
	public static Locker PedstalScp1853 { get; private set; }
	public static Locker PedestalScp2176 { get; private set; }
	public static Locker PedestalScp1576 { get; private set; }
	public static Locker PedestalAntiScp207 { get; private set; }
	public static Locker PedestalScp1344 { get; private set; }
	public static Locker LockerExperimentalWeapon { get; private set; }

	public static WaypointToy Waypoint { get; private set; }
	public static SpawnableCullingParent CullingParent { get; private set; }
	public static GameObject BrokenElectricalBox { get; private set; }
	public static GameObject SimpleBoxes { get; private set; }
	public static GameObject PipesShort { get; private set; }
	public static GameObject BoxesLadder { get; private set; }
	public static GameObject TankSupportedShelf { get; private set; }
	public static GameObject AngledFences { get; private set; }
	public static GameObject HugeOrangePipes { get; private set; }
	public static GameObject PipesLong { get; private set; }
	
	public static ElevatorDoor ElevatorDoor { get; private set; }
	public static ElevatorDoor ElevatorDoorGateA { get; private set; }

	public static ElevatorChamber ElevatorChamber { get; private set; }
	public static ElevatorChamber ElevatorGateAChamber { get; private set; }
	public static ElevatorChamber DiagonalCargoElevatorGateB { get; private set; }
	public static ElevatorChamber ElevatorChamberNuke { get; private set; }
	public static ElevatorChamber ElevatorChamberCargo { get; private set; }
	public static ElevatorChamber Scp914ElevatorChamber { get; private set; }
	public static ElevatorChamber MiniwaveElevatorChamber { get; private set; }
	public static ElevatorChamber ElevatorChamberGates { get; private set; }
	
	public static GameObject TeslaGate { get; private set; }
	
	public static Scp079Generator Generator { get; private set; }
	
	public static bool Initialized { get; private set; }
	
	public static GameObject GetMirrorPrefab(MirrorPrefabType type)
	{
		if (!Initialized)
		{
			RegisterPrefabs();
		}
		
		return type switch
		{
			MirrorPrefabType.BrokenElectricalBox => BrokenElectricalBox,
			MirrorPrefabType.SimpleBoxes => SimpleBoxes,
			MirrorPrefabType.PipesShort => PipesShort,
			MirrorPrefabType.BoxesLadder => BoxesLadder,
			MirrorPrefabType.TankSupportedShelf => TankSupportedShelf,
			MirrorPrefabType.AngledFences => AngledFences,
			MirrorPrefabType.HugeOrangePipes => HugeOrangePipes,
			MirrorPrefabType.PipesLong => PipesLong,
			_ => throw new InvalidOperationException(),
		};
	}

	public static ElevatorDoor GetElevatorDoor(ElevatorDoorType type)
	{
		if (!Initialized)
		{
			RegisterPrefabs();
		}

		ElevatorDoor prefab = type switch
		{
			ElevatorDoorType.ElevatorDoor => ElevatorDoor,
			ElevatorDoorType.ElevatorDoorGateA => ElevatorDoorGateA,
			_ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
		};
		if (prefab == null)
			throw new InvalidOperationException($"Elevator door prefab {type} is unavailable in SpawnablePrefabs.List.");

		return prefab;
	}

	public static ElevatorChamber GetElevatorPrefab(ElevatorType type)
	{
		if (!Initialized)
		{
			RegisterPrefabs();
		}
		
		ElevatorChamber prefab = type switch
		{
			ElevatorType.ElevatorChamber => ElevatorChamber,
			ElevatorType.ElevatorGateAChamber => ElevatorGateAChamber,
			ElevatorType.DiagonalCargoElevatorGateB => DiagonalCargoElevatorGateB,
			ElevatorType.ElevatorChamberNuke => ElevatorChamberNuke,
			ElevatorType.ElevatorChamberCargo => ElevatorChamberCargo,
			ElevatorType.Scp914ElevatorChamber => Scp914ElevatorChamber,
			ElevatorType.MiniwaveElevatorChamber => MiniwaveElevatorChamber,
			ElevatorType.ElevatorChamberGates => ElevatorChamberGates,
			_ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
		};
		if (prefab == null)
			throw new InvalidOperationException($"Elevator chamber prefab {type} is unavailable in SpawnablePrefabs.List.");

		return prefab;
	}

	internal static DoorVariant GetDoorPrefab(DoorType type, DoorPermissionFlags permissions, DoorVariant? fallback = null)
	{
		if (!Initialized)
		{
			RegisterPrefabs();
		}
		
		DoorVariant prefab = type switch
		{
			DoorType.Lcz when permissions != DoorPermissionFlags.None && DoorLczKeycard != null => DoorLczKeycard,
			DoorType.Gate when permissions != DoorPermissionFlags.None && DoorGateKeycard != null => DoorGateKeycard,
			DoorType.Lcz => DoorLcz,
			DoorType.Hcz => DoorHcz,
			DoorType.Ez when permissions != DoorPermissionFlags.None && DoorEzKeycard != null => DoorEzKeycard,
			DoorType.Ez => DoorEz,
			DoorType.Bulkdoor => DoorHeavyBulk,
			DoorType.Gate => DoorGate,
			DoorType.SzExteriorDouble => DoorSzExteriorDouble,
			DoorType.SzExteriorSingle => DoorSzExteriorSingle,
			DoorType.SzInteriorSingle => DoorSzInteriorSingle,
			DoorType.GarageWhite => DoorGarageWhite,
			DoorType.GarageWhiteTall => DoorGarageWhiteTall,
			DoorType.GarageYellow => DoorGarageYellow,
			DoorType.Prison => DoorPrison,
			_ => fallback ?? throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown door type"),
		};

		if (prefab == null)
			throw new InvalidOperationException($"Door prefab {type} is unavailable in SpawnablePrefabs.List.");

		return prefab;
	}

	public static void Reset()
	{
		DoorEzKeycard = null!;
		TeslaGate = null!;
		DoorLczKeycard = null!;
		DoorGateKeycard = null!;
		Initialized = false;
	}
	
	public static void RegisterPrefabs()
	{
		if (Initialized)
			return;
		
		foreach (GameObject gameObject in SpawnablePrefabs.List)
		{
			Logger.Info(gameObject.name);
			if (gameObject.TryGetComponent(out PrimitiveObjectToy primitiveObjectToy))
			{
				PrimitiveObject = primitiveObjectToy;
				continue;
			}

			if (gameObject.TryGetComponent(out LightSourceToy lightSourceToy))
			{
				LightSource = lightSourceToy;
				continue;
			}
			
			if (gameObject.TryGetComponent(out ElevatorDoor elevatorDoor))
			{
				string name = gameObject.name.Replace(" ", string.Empty);
				if (name.Equals(nameof(ElevatorDoor), StringComparison.OrdinalIgnoreCase))
					ElevatorDoor = elevatorDoor;
				else if (name.Equals(nameof(ElevatorDoorGateA), StringComparison.OrdinalIgnoreCase))
					ElevatorDoorGateA = elevatorDoor;
				continue;
			}

			if (gameObject.TryGetComponent(out DoorVariant doorVariant))
			{
				switch (gameObject.name)
				{
					case "LCZ BreakableDoor":
						DoorLcz = doorVariant;
						continue;
					case "HCZ BreakableDoor":
						DoorHcz = doorVariant;
						continue;
					case "Keycard BreakableDoor":
						DoorLczKeycard = doorVariant;
						continue;
					case "Keycard Pryable GateDoor":
						DoorGateKeycard = doorVariant;
						continue;
					case "EZ Keycard BreakableDoor":
						DoorEzKeycard = doorVariant;
						continue;
					case "EZ BreakableDoor":
						DoorEz = doorVariant;
						continue;
					case "HCZ BulkDoor":
						DoorHeavyBulk = doorVariant;
						continue;
					case "Spawnable Unsecured Pryable GateDoor":
						DoorGate = doorVariant;
						continue;
					case "SZ Exterior Double Door":
						DoorSzExteriorDouble = doorVariant;
						continue;
					case "SZ Exterior Single door":
						DoorSzExteriorSingle = doorVariant;
						continue;
					case "SZ Interior Single door":
						DoorSzInteriorSingle = doorVariant;
						continue;
					case "GarageDoor_White Variant":
						DoorGarageWhite = doorVariant;
						continue;
					case "GarageDoor_White_Tall":
						DoorGarageWhiteTall = doorVariant;
						continue;
					case "GarageDoor_Yellow":
						DoorGarageYellow = doorVariant;
						continue;
					case "Prison BreakableDoor":
						DoorPrison = doorVariant;
						continue;
				}
			}

			if (gameObject.TryGetComponent(out ShootingTarget shootingTarget))
			{
				switch (gameObject.name)
				{
					case "sportTargetPrefab":
						ShootingTargetSport = shootingTarget;
						continue;
					case "dboyTargetPrefab":
						ShootingTargetDBoy = shootingTarget;
						continue;
					case "binaryTargetPrefab":
						ShootingTargetBinary = shootingTarget;
						continue;
				}
			}

			if (gameObject.TryGetComponent(out WorkstationController workstationController))
			{
				Workstation = workstationController;
				continue;
			}

			if (gameObject.TryGetComponent(out CapybaraToy capybaraToy))
			{
				Capybara = capybaraToy;
				continue;
			}

			if (gameObject.TryGetComponent(out Scp079CameraToy cameraToy))
			{
				switch (gameObject.name)
				{
					case "LczCameraToy":
						CameraLcz = cameraToy;
						continue;
					case "HczCameraToy":
						CameraHcz = cameraToy;
						continue;
					case "SzCameraToy":
						CameraSz = cameraToy;
						continue;
					case "EzArmCameraToy":
						CameraEzArm = cameraToy;
						continue;
					case "EzCameraToy":
						CameraEz = cameraToy;
						continue;
				}
			}

			if (gameObject.TryGetComponent(out TextToy textToy))
			{
				Text = textToy;
				continue;
			}

			if (gameObject.TryGetComponent(out InvisibleInteractableToy interactableToy))
			{
				Interactable = interactableToy;
				continue;
			}

			if (gameObject.TryGetComponent(out Locker locker))
			{
				switch (gameObject.name)
				{
					case "Scp018PedestalStructure Variant":
						PedestalScp018 = locker;
						continue;
					case "Scp207PedestalStructure Variant":
						PedstalScp207 = locker;
						continue;
					case "Scp244PedestalStructure Variant":
						PedestalScp244 = locker;
						continue;
					case "Scp268PedestalStructure Variant":
						PedestalScp268 = locker;
						continue;
					case "LargeGunLockerStructure":
						LockerLargeGun = locker;
						continue;
					case "RifleRackStructure":
						LockerRifleRack = locker;
						continue;
					case "MiscLocker":
						LockerMisc = locker;
						continue;
					case "RegularMedkitStructure":
						LockerRegularMedkit = locker;
						continue;
					case "AdrenalineMedkitStructure":
						LockerAdrenalineMedkit = locker;
						continue;
					case "Scp500PedestalStructure Variant":
						PedestalScp500 = locker;
						continue;
					case "Scp1853PedestalStructure Variant":
						PedstalScp1853 = locker;
						continue;
					case "Scp2176PedestalStructure Variant":
						PedestalScp2176 = locker;
						continue;
					case "Scp1576PedestalStructure Variant":
						PedestalScp1576 = locker;
						continue;
					case "AntiScp207PedestalStructure Variant":
						PedestalAntiScp207 = locker;
						continue;
					case "Scp1344PedestalStructure Variant":
						PedestalScp1344 = locker;
						continue;
					case "Experimental Weapon Locker":
						LockerExperimentalWeapon = locker;
						continue;
				}
			}

			if (gameObject.TryGetComponent(out WaypointToy waypointToy))
			{
				Waypoint = waypointToy;
				continue;
			}
			
			if (gameObject.TryGetComponent(out SpawnableCullingParent spawnableCullingParent))
			{
				CullingParent = spawnableCullingParent;
				continue;
			}
			
			switch (gameObject.name)
			{
				case "Broken Electrical Box Open Connector":
					BrokenElectricalBox = gameObject;
					continue;
				case "Simple Boxes Open Connector":
					SimpleBoxes = gameObject;
					continue;
				case "Pipes Short Open Connector":
					PipesShort = gameObject;
					continue;
				case "Boxes Ladder Open Connector":
					BoxesLadder = gameObject;
					continue;
				case "Tank-Supported Shelf Open Connector":
					TankSupportedShelf = gameObject;
					continue;
				case "Angled Fences Open Connector":
					AngledFences = gameObject;
					continue;
				case "Huge Orange Pipes Open Connector":
					HugeOrangePipes = gameObject;
					continue;
				case "Tesla Gate Rework":
					TeslaGate = gameObject;
					continue;
				case "Pipes Long Open Connector":
					PipesLong = gameObject;
					continue;
			}
			
			if (gameObject.TryGetComponent(out Scp079Generator scp079Generator))
			{
				Generator = scp079Generator;
				continue;
			}

			if (gameObject.TryGetComponent(out ElevatorChamber elevatorChamber))
			{
				switch (gameObject.name)
				{
					case "ElevatorChamber":
						ElevatorChamber = elevatorChamber;
						break;
					case "Elevator Gate A Chamber":
						ElevatorGateAChamber = elevatorChamber;
						break;
					case "DiagonalCargoElevator_GateB":
						DiagonalCargoElevatorGateB = elevatorChamber;
						break;
					case "ElevatorChamberNuke":
						ElevatorChamberNuke = elevatorChamber;
						break;
					case "ElevatorChamberCargo":
						ElevatorChamberCargo = elevatorChamber;
						break;
					case "Scp914ElevatorChamber":
						Scp914ElevatorChamber = elevatorChamber;
						break;
					case "MiniwaveElevator-chamber":
						MiniwaveElevatorChamber = elevatorChamber;
						break;
					case "ElevatorChamber Gates":
						ElevatorChamberGates = elevatorChamber;
						break;
				}
				continue;
			}
		}

		Initialized = true;
	}
}
