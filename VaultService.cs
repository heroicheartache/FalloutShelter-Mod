using System.Collections.Generic;
using UnityEngine;

namespace VaultMenu
{
    internal static class VaultService
    {
        public static readonly (string Label, EResource Resource, float Step)[] VaultResourceRows =
        {
            ("Power", EResource.Energy, 100f),
            ("Food", EResource.Food, 100f),
            ("Water", EResource.Water, 100f),
            ("Stimpack", EResource.StimPack, 25f),
            ("RadAway", EResource.RadAway, 25f),
        };

        public static bool TryGetVault(out Vault vault)
        {
            vault = MonoSingleton<Vault>.IsInstanceValid ? MonoSingleton<Vault>.Instance : null;
            return vault != null && vault.Storage != null;
        }

        public static void AddResource(VaultStorage storage, EResource resource, float amount, bool ignoreCap)
        {
            if (storage == null || amount <= 0f)
            {
                return;
            }

            storage.AddResource(new GameResources(resource, amount), capped: !ignoreCap, fireCallbacks: true);
        }

        public static bool FillSingleResource(VaultStorage storage, EResource resource)
        {
            if (storage == null)
            {
                return false;
            }

            float needed = storage.MaxResources[resource] - storage.Resources[resource];
            if (needed <= 0f)
            {
                return false;
            }

            storage.AddResource(new GameResources(resource, needed), capped: true, fireCallbacks: true);
            return true;
        }

        public static bool FillAllResources(VaultStorage storage)
        {
            if (storage == null)
            {
                return false;
            }

            var bundle = new GameResources();
            bool anyNeeded = false;

            for (int i = 0; i < VaultResourceRows.Length; i++)
            {
                EResource res = VaultResourceRows[i].Resource;
                float needed = storage.MaxResources[res] - storage.Resources[res];
                if (needed > 0f)
                {
                    bundle[res] = needed;
                    anyNeeded = true;
                }
            }

            if (!anyNeeded)
            {
                return false;
            }

            storage.AddResource(bundle, capped: true, fireCallbacks: true);
            return true;
        }

        public static int ClearAllRocks(Vault vault)
        {
            if (vault == null || vault.ConstructionGrid == null)
            {
                return 0;
            }

            ConstructionGrid grid = vault.ConstructionGrid;
            var rocks = new List<RockZone>(grid.RockZones);
            int removed = 0;

            for (int i = 0; i < rocks.Count; i++)
            {
                RockZone rock = rocks[i];
                if (rock == null)
                {
                    continue;
                }

                rock.EnableWidgetReference(enable: false);
                GridCell cell = rock.GetMainCellGridRef();
                grid.DetachFromGrid(rock);
                if (cell != null && MonoSingleton<ConstructionMgr>.IsInstanceValid)
                {
                    MonoSingleton<ConstructionMgr>.Instance.NotifyDebrisDestroyedAt(cell.Row, cell.Col);
                }
                removed++;
            }

            if (removed > 0)
            {
                vault.UpdateVaultMeshes();
            }

            return removed;
        }

        public static bool ExpandGrid(Vault vault, int addRows, int addCols)
        {
            if (vault == null || vault.ConstructionGrid == null || (addRows <= 0 && addCols <= 0))
            {
                return false;
            }

            ConstructionGrid grid = vault.ConstructionGrid;
            grid.Extends(addRows, addCols);

            float width = grid.Cols * ConstructionGrid.s_CellSize.x;
            float height = grid.Rows * ConstructionGrid.s_CellSize.y;

            if (vault.m_dirt != null)
            {
                vault.m_dirt.transform.localScale = new Vector3(width, height, 1f);
            }

            if (MonoSingleton<CameraController>.IsInstanceValid)
            {
                Vector3 topLeft = grid.TopLeftPosition;
                float padLeft = ConstructionGrid.s_CellSize.x * 4f;
                float padTop = ConstructionGrid.s_CellSize.y * 2f;
                float padRight = ConstructionGrid.s_CellSize.x * 2f;
                float padBottom = ConstructionGrid.s_CellSize.y * 2f;

                float totalW = width + padLeft + padRight;
                float totalH = height + padTop + padBottom;
                Vector3 center = new Vector3(
                    topLeft.x - padLeft + totalW * 0.5f,
                    topLeft.y + padTop - totalH * 0.5f,
                    0f
                );
                MonoSingleton<CameraController>.Instance.SetAvailableBorder(center, new Vector2(totalW, totalH));
            }

            vault.UpdateVaultMeshes();
            vault.CalculateAdjacentRooms();
            return true;
        }

        public static bool StopEmergency(Vault vault)
        {
            if (vault == null || vault.EmergencyState == null || !vault.EmergencyState.InEmergency)
            {
                return false;
            }

            vault.EmergencyState.StopEmergency();
            return true;
        }
    }
}
