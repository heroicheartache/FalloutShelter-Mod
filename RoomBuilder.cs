using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace VaultMenu
{
    internal static class RoomBuilder
    {
        public static readonly ERoomType[] PlaceableRoomTypes =
        {
            ERoomType.Geothermal,
            ERoomType.NukaCola,
            ERoomType.LivingQuarters,
            ERoomType.Storage,
            ERoomType.MedBay,
            ERoomType.ScienceLab,
            ERoomType.Energy2,
            ERoomType.WaterPlant,
            ERoomType.Hydroponic,
            ERoomType.Water2,
            ERoomType.Cafeteria,
            ERoomType.Gym,
            ERoomType.Armory,
            ERoomType.Classroom,
            ERoomType.Bar,
            ERoomType.Dojo,
            ERoomType.Casino,
            ERoomType.WeaponFactory,
            ERoomType.OutfitFactory,
            ERoomType.DesignFactory,
            ERoomType.Radio,
            ERoomType.Overseer,
            ERoomType.BarberShop,
            ERoomType.Elevator,
        };

        private static readonly ERoomType[] UniqueUtilityRooms =
        {
            ERoomType.Overseer,
            ERoomType.WeaponFactory,
            ERoomType.OutfitFactory,
            ERoomType.BarberShop,
            ERoomType.DesignFactory,
            ERoomType.Radio,
        };

        private static readonly ERoomType[] CoreVaultRotation =
        {
            ERoomType.Geothermal,
            ERoomType.NukaCola,
            ERoomType.LivingQuarters,
            ERoomType.Storage,
            ERoomType.MedBay,
            ERoomType.ScienceLab,
            ERoomType.Geothermal,
            ERoomType.NukaCola,
            ERoomType.LivingQuarters,
            ERoomType.Storage,
            ERoomType.Gym,
            ERoomType.Armory,
            ERoomType.Classroom,
            ERoomType.Bar,
            ERoomType.Dojo,
            ERoomType.Casino,
            ERoomType.WaterPlant,
            ERoomType.Hydroponic,
        };

        public static IEnumerator PlaceNextOpenRoomCoroutine(
            Vault vault,
            ERoomType roomType,
            bool maxUpgrade,
            Action<string> setStatus,
            Action onFinished)
        {
            if (vault == null || vault.ConstructionGrid == null || !MonoSingleton<ConstructionMgr>.IsInstanceValid)
            {
                onFinished?.Invoke();
                yield break;
            }

            ConstructionGrid grid = vault.ConstructionGrid;
            int preferredMaxMerge = roomType == ERoomType.Elevator ? 1 : 3;

            for (int row = 0; row < grid.Rows; row++)
            {
                for (int col = 0; col < grid.Cols; col++)
                {
                    for (int merge = preferredMaxMerge; merge >= 1; merge--)
                    {
                        if (!CanPlaceRoomAt(grid, roomType, row, col, merge, out int maxLvl))
                        {
                            continue;
                        }

                        int targetLevel = maxUpgrade ? maxLvl : 1;
                        yield return PlaceRoomStep(roomType, row, col, merge, targetLevel);
                        vault.UpdateVaultMeshes();
                        vault.CalculateAdjacentRooms();
                        setStatus?.Invoke($"Placed {roomType} ({merge}x, Lv.{targetLevel}) at row {row + 1}, col {col + 1}.");
                        onFinished?.Invoke();
                        yield break;
                    }
                }
            }

            setStatus?.Invoke($"No open space found for {roomType}. Clear rocks or expand the grid.");
            onFinished?.Invoke();
        }

        public static IEnumerator BuildFullVaultCoroutine(
            Vault vault,
            int maxRowsToBuild,
            bool clearRocksFirst,
            bool maxUpgrade,
            Action<string> setStatus,
            Action onFinished)
        {
            if (vault == null || vault.ConstructionGrid == null || !MonoSingleton<ConstructionMgr>.IsInstanceValid)
            {
                onFinished?.Invoke();
                yield break;
            }

            ConstructionGrid grid = vault.ConstructionGrid;
            ConstructionMgr mgr = MonoSingleton<ConstructionMgr>.Instance;

            if (clearRocksFirst)
            {
                int rocksCleared = VaultService.ClearAllRocks(vault);
                if (rocksCleared > 0)
                {
                    setStatus?.Invoke($"Cleared {rocksCleared} rocks. Building vault...");
                    yield return null;
                }
            }

            int rowLimit = Mathf.Clamp(maxRowsToBuild, 1, grid.Rows);
            int builtCount = 0;
            bool prevReconstruct = mgr.ReconstructMode;
            mgr.ReconstructMode = true;

            try
            {
                int primaryElevCol = vault.m_initialBuildZonePos.Col - 1;
                int secondaryElevCol = primaryElevCol + 10;

                for (int row = 0; row < rowLimit; row++)
                {
                    if (CanPlaceRoomAt(grid, ERoomType.Elevator, row, primaryElevCol, 1, out int elevMax))
                    {
                        yield return PlaceRoomStep(ERoomType.Elevator, row, primaryElevCol, 1, maxUpgrade ? elevMax : 1);
                        builtCount++;
                    }

                    if (secondaryElevCol >= 0 && secondaryElevCol < grid.Cols &&
                        CanPlaceRoomAt(grid, ERoomType.Elevator, row, secondaryElevCol, 1, out int elevMax2))
                    {
                        yield return PlaceRoomStep(ERoomType.Elevator, row, secondaryElevCol, 1, maxUpgrade ? elevMax2 : 1);
                        builtCount++;
                    }
                }

                Queue<ERoomType> uniqueQueue = BuildUniqueRoomQueue(vault);
                int rotationIdx = 0;

                for (int row = 0; row < rowLimit; row++)
                {
                    int col = 0;
                    while (col < grid.Cols)
                    {
                        if (!IsCellBuildable(grid, row, col))
                        {
                            col++;
                            continue;
                        }

                        int spanStart = col;
                        while (col < grid.Cols && IsCellBuildable(grid, row, col))
                        {
                            col++;
                        }

                        int cursor = spanStart;
                        while (col - cursor >= 3)
                        {
                            ERoomType chosen = PickNextRoomType(uniqueQueue, ref rotationIdx);
                            int desiredMerge = GetDesiredMergeLevel(col - cursor);

                            if (TryGetPlacement(grid, chosen, row, cursor, desiredMerge, out int chosenMerge, out int chosenMaxLvl))
                            {
                                yield return PlaceRoomStep(chosen, row, cursor, chosenMerge, maxUpgrade ? chosenMaxLvl : 1);
                                builtCount++;
                                setStatus?.Invoke($"Built {builtCount} rooms (row {row + 1}/{rowLimit})...");
                                cursor += Math.Max(1, GetRoomShapeWidth(chosen, chosenMerge));
                                continue;
                            }

                            if (TryGetPlacement(grid, ERoomType.LivingQuarters, row, cursor, desiredMerge, out int fbMerge, out int fbMaxLvl))
                            {
                                yield return PlaceRoomStep(ERoomType.LivingQuarters, row, cursor, fbMerge, maxUpgrade ? fbMaxLvl : 1);
                                builtCount++;
                                cursor += Math.Max(1, GetRoomShapeWidth(ERoomType.LivingQuarters, fbMerge));
                                continue;
                            }

                            cursor += 3;
                        }
                    }
                }
            }
            finally
            {
                mgr.ReconstructMode = prevReconstruct;
            }

            vault.UpdateVaultMeshes();
            vault.CalculateAdjacentRooms();
            vault.UpdateSilhouettes();
            VaultService.FillAllResources(vault.Storage);

            setStatus?.Invoke($"Vault build complete! Placed {builtCount} rooms & elevators.");
            onFinished?.Invoke();
        }

        private static int GetDesiredMergeLevel(int remainingCols)
        {
            if (remainingCols >= 9) return 3;
            if (remainingCols >= 6) return 2;
            return 1;
        }

        private static Queue<ERoomType> BuildUniqueRoomQueue(Vault vault)
        {
            var existingTypes = new HashSet<ERoomType>();
            for (int i = 0; i < vault.Rooms.Count; i++)
            {
                if (vault.Rooms[i] != null)
                {
                    existingTypes.Add(vault.Rooms[i].RoomType);
                }
            }

            var queue = new Queue<ERoomType>();
            for (int i = 0; i < UniqueUtilityRooms.Length; i++)
            {
                ERoomType type = UniqueUtilityRooms[i];
                if (!existingTypes.Contains(type) && IsRoomTypeAvailable(type))
                {
                    queue.Enqueue(type);
                }
            }

            return queue;
        }

        private static ERoomType PickNextRoomType(Queue<ERoomType> uniqueQueue, ref int rotationIdx)
        {
            if (uniqueQueue.Count > 0)
            {
                return uniqueQueue.Dequeue();
            }

            for (int i = 0; i < CoreVaultRotation.Length; i++)
            {
                ERoomType candidate = CoreVaultRotation[rotationIdx % CoreVaultRotation.Length];
                rotationIdx++;
                if (IsRoomTypeAvailable(candidate))
                {
                    return candidate;
                }
            }

            return ERoomType.LivingQuarters;
        }

        private static bool TryGetPlacement(
            ConstructionGrid grid,
            ERoomType roomType,
            int row,
            int col,
            int maxMerge,
            out int resolvedMerge,
            out int maxLevel)
        {
            for (int merge = maxMerge; merge >= 1; merge--)
            {
                if (CanPlaceRoomAt(grid, roomType, row, col, merge, out maxLevel))
                {
                    resolvedMerge = merge;
                    return true;
                }
            }

            resolvedMerge = 0;
            maxLevel = 1;
            return false;
        }

        private static bool IsCellBuildable(ConstructionGrid grid, int row, int col)
        {
            GridCell cell = grid.GetUnlockedGridCell(row, col);
            if (cell == null)
            {
                return false;
            }

            if (cell.GridElement == null)
            {
                return true;
            }

            if (cell.GridElement.m_gridElementType == EGridElementType.BuildZone)
            {
                var bz = cell.GridElement as BuildZone;
                return bz == null || bz.BuildZoneType != EBuildZoneType.Ultracite;
            }

            return false;
        }

        private static bool IsRoomTypeAvailable(ERoomType roomType)
        {
            if (!MonoSingleton<ParameterDataMgr>.IsInstanceValid)
            {
                return false;
            }

            if (MonoSingleton<ParameterDataMgr>.Instance.GetRoomInfoForType(roomType) == null)
            {
                return false;
            }

            ObjectPool roomPool = ObjectPool.GetPool(roomType + "Room", logErrorOnFail: false);
            return roomPool != null && roomPool.m_prefab != null;
        }

        private static int GetRoomShapeWidth(ERoomType roomType, int mergeLevel)
        {
            ObjectPool sectionPool = ObjectPool.GetPool($"{roomType}{mergeLevel}", logErrorOnFail: false);
            if (sectionPool != null && sectionPool.m_prefab != null)
            {
                RoomSectionBase section = sectionPool.m_prefab.GetComponentInChildren<RoomSectionBase>();
                if (section != null && section.m_gridElementShape != null)
                {
                    return section.m_gridElementShape.Col;
                }
            }
            return roomType == ERoomType.Elevator ? 1 : mergeLevel * 3;
        }

        private static bool CanPlaceRoomAt(
            ConstructionGrid grid,
            ERoomType roomType,
            int row,
            int col,
            int mergeLevel,
            out int maxRoomLevel)
        {
            maxRoomLevel = 1;
            if (!MonoSingleton<ParameterDataMgr>.IsInstanceValid)
            {
                return false;
            }

            RoomInfo info = MonoSingleton<ParameterDataMgr>.Instance.GetRoomInfoForType(roomType);
            if (info == null || mergeLevel > info.m_maxMergeLevel)
            {
                return false;
            }

            LevelController levelController = info.GetLevelController(mergeLevel);
            if (levelController == null)
            {
                return false;
            }
            maxRoomLevel = Mathf.Max(1, levelController.GetMaxLevel());

            ObjectPool roomPool = ObjectPool.GetPool(roomType + "Room", logErrorOnFail: false);
            ObjectPool sectionPool = ObjectPool.GetPool($"{roomType}{mergeLevel}", logErrorOnFail: false);
            if (roomPool == null || roomPool.m_prefab == null || sectionPool == null || sectionPool.m_prefab == null)
            {
                return false;
            }

            RoomSectionBase section = sectionPool.m_prefab.GetComponentInChildren<RoomSectionBase>();
            if (section == null || section.m_gridElementShape == null)
            {
                return false;
            }

            return grid.CanGetSpace(section.m_gridElementShape, row, col, flagDuplicates: false, roomType);
        }

        private static IEnumerator PlaceRoomStep(ERoomType roomType, int row, int col, int mergeLevel, int roomLevel)
        {
            ObjectPool sectionPool = ObjectPool.GetPool($"{roomType}{mergeLevel}", logErrorOnFail: false);
            if (sectionPool != null && sectionPool.m_prefab != null)
            {
                RoomSectionBase section = sectionPool.m_prefab.GetComponentInChildren<RoomSectionBase>();
                if (section != null)
                {
                    bool loaded = false;
                    int meshIndex = Mathf.Max(0, roomLevel - 1);
                    try
                    {
                        section.PreLoadMesh(meshIndex, _ => loaded = true);
                    }
                    catch
                    {
                        loaded = true;
                    }

                    float startTime = Time.realtimeSinceStartup;
                    while (!loaded && Time.realtimeSinceStartup - startTime < 2f)
                    {
                        yield return null;
                    }
                }
            }

            ConstructionMgr mgr = MonoSingleton<ConstructionMgr>.Instance;
            Room room = mgr.AddRoom(
                roomType,
                row,
                col,
                mergeLevel,
                roomLevel,
                fromRooms: null,
                firstTime: false,
                fromDeserialisation: false
            );

            if (room != null)
            {
                room.ChangeRoomState(room.GetRoomStateByType(ERoomState.Idle));
                mgr.NotifyRoomConstructed(room);
                room.OnRoomLoaded();
            }

            yield return null;
        }
    }
}
