using System;
using System.Collections.Generic;
using UnityEngine;

namespace VaultMenu
{
    internal static class DwellerService
    {
        private static readonly ESpecialStat[] SpecialStats =
        {
            ESpecialStat.Strength,
            ESpecialStat.Perception,
            ESpecialStat.Endurance,
            ESpecialStat.Charisma,
            ESpecialStat.Intelligence,
            ESpecialStat.Agility,
            ESpecialStat.Luck,
        };

        public static int GetMaxLevel()
        {
            if (MonoSingleton<LevelTables>.IsInstanceValid && MonoSingleton<LevelTables>.Instance.Character != null)
            {
                return MonoSingleton<LevelTables>.Instance.Character.MaxLevel;
            }
            return 50;
        }

        public static Dweller GetSelectedDweller(DwellerManager manager)
        {
            if (manager == null)
            {
                return null;
            }
            return manager.Active3DSelectedDweller ?? manager.SelectedDweller;
        }

        public static (int Spawned, int PlacedInVault) SpawnDwellers(
            Vault vault,
            int count,
            EDwellerRarity rarity,
            bool autoAssignToVault)
        {
            if (vault == null || !MonoSingleton<DwellerSpawner>.IsInstanceValid)
            {
                return (0, 0);
            }

            DwellerSpawner spawner = MonoSingleton<DwellerSpawner>.Instance;
            int spawned = 0;
            int placed = 0;

            for (int i = 0; i < count; i++)
            {
                Dweller dweller = TryCreateWaitingDweller(spawner, rarity);
                if (dweller == null)
                {
                    continue;
                }

                spawned++;

                if (autoAssignToVault && vault.CanAddDwellers(1))
                {
                    Room targetRoom = FindAvailableRoomForDweller(vault);
                    if (targetRoom != null && spawner.TransferDweller(dweller, targetRoom, EMovementMode.Instant))
                    {
                        placed++;
                    }
                }
            }

            return (spawned, placed);
        }

        public static int MoveWaitingDwellersToVault(Vault vault)
        {
            if (vault == null || !MonoSingleton<DwellerSpawner>.IsInstanceValid)
            {
                return 0;
            }

            DwellerSpawner spawner = MonoSingleton<DwellerSpawner>.Instance;
            var waitingSnapshot = new List<WaitingPosition>(spawner.DwellersWaiting);
            int moved = 0;

            for (int i = 0; i < waitingSnapshot.Count; i++)
            {
                if (!vault.CanAddDwellers(1))
                {
                    break;
                }

                if (waitingSnapshot[i] is DwellerWaitingPosition dwPos && dwPos.Dweller != null)
                {
                    Room targetRoom = FindAvailableRoomForDweller(vault);
                    if (targetRoom != null && spawner.TransferDweller(dwPos.Dweller, targetRoom, EMovementMode.Instant))
                    {
                        moved++;
                    }
                }
            }

            return moved;
        }

        public static int ApplyToLivingDwellers(List<Dweller> dwellers, Action<Dweller> action)
        {
            if (dwellers == null || action == null)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < dwellers.Count; i++)
            {
                Dweller d = dwellers[i];
                if (d == null || d.Health == null || d.Health.PermaDeath)
                {
                    continue;
                }

                action(d);
                count++;
            }

            return count;
        }

        public static void AddXp(Dweller dweller, float amount)
        {
            if (dweller == null || dweller.Experience == null)
            {
                return;
            }

            if (dweller.Experience.ReadyToCollectLevelUp)
            {
                SetLevel(dweller, dweller.Experience.CurrentLevel + 1);
            }

            dweller.Experience.AddExp(amount);
        }

        public static void SetLevel(Dweller dweller, int targetLevel)
        {
            if (dweller == null || dweller.Experience == null)
            {
                return;
            }

            int clamped = Mathf.Clamp(targetLevel, 1, GetMaxLevel());
            dweller.Experience.ReadyToCollectLevelUp = false;
            dweller.RemoveIconPanel(EDwellerIconPanelType.LevelUp);
            dweller.Experience.SetLevelAndMinExp(clamped);
            dweller.Health?.FillHealth();
        }

        public static void HealAndCure(Dweller dweller)
        {
            if (dweller == null || dweller.Health == null)
            {
                return;
            }

            if (dweller.Health.RadiationValue > 0f)
            {
                dweller.Health.RemoveRadiation(dweller.Health.RadiationValue);
            }
            dweller.Health.FillHealth();
        }

        public static void MaxHappiness(Dweller dweller)
        {
            dweller?.Happiness?.AddHappiness(100f);
        }

        public static void MaxSpecial(Dweller dweller)
        {
            if (dweller == null || dweller.Stats == null)
            {
                return;
            }

            int maxStat = dweller.Stats.MaxStatsValue;
            for (int i = 0; i < SpecialStats.Length; i++)
            {
                dweller.Stats.GetStat(SpecialStats[i]).SetValueAndMinExp(maxStat);
            }
        }

        private static Dweller TryCreateWaitingDweller(DwellerSpawner spawner, EDwellerRarity rarity)
        {
            try
            {
                Dweller dweller = spawner.CreateWaitingDweller(
                    EGender.Any,
                    shouldAppearInTheMiddle: false,
                    middleModifier: 0,
                    rarity: rarity,
                    forceCreate: true
                );
                if (dweller != null)
                {
                    return dweller;
                }
            }
            catch
            {
            }

            if (rarity == EDwellerRarity.Common)
            {
                return null;
            }

            try
            {
                return spawner.CreateWaitingDweller(
                    EGender.Any,
                    shouldAppearInTheMiddle: false,
                    middleModifier: 0,
                    rarity: EDwellerRarity.Common,
                    forceCreate: true
                );
            }
            catch
            {
                return null;
            }
        }

        private static Room FindAvailableRoomForDweller(Vault vault)
        {
            Room fallback = null;
            List<Room> rooms = vault.Rooms;

            for (int i = 0; i < rooms.Count; i++)
            {
                Room room = rooms[i];
                if (room == null ||
                    room.RoomType == ERoomType.Entrance ||
                    room.RoomType == ERoomType.FakeWasteland ||
                    room.RoomType == ERoomType.Elevator ||
                    !room.CanDoAction(ERoomAction.AddDweller))
                {
                    continue;
                }

                if (room.RoomType == ERoomType.LivingQuarters)
                {
                    fallback ??= room;
                    continue;
                }

                return room;
            }

            return fallback;
        }
    }
}
