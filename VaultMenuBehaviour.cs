using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace VaultMenu
{
    public class VaultMenuBehaviour : MonoBehaviour
    {
        private static readonly EDwellerRarity[] RarityOptions =
        {
            EDwellerRarity.Common,
            EDwellerRarity.Rare,
            EDwellerRarity.Legendary,
        };

        private static readonly string[] TabLabels =
        {
            "Caps & Res",
            "Dwellers & XP",
            "Builder & Rocks",
        };

        private static readonly string[] BuildPresetLabels =
        {
            "Top 5 Floors",
            "Top 10 Floors",
            "All Floors",
        };

        private readonly MenuTheme _theme = new MenuTheme();

        private bool _menuOpen = true;
        private bool _ignoreStorageCap;
        private bool _autoAssignSpawnedDwellers = true;
        private bool _clearRocksBeforeBuild = true;
        private bool _maxUpgradeBuiltRooms = true;
        private bool _isBuilding;
        private int _activeTab;
        private int _rarityIndex;
        private int _selectedRoomTypeIndex;
        private int _buildRowPreset = 1;
        private Rect _windowRect = new Rect(18f, 48f, 415f, 560f);
        private Vector2 _scrollPos;
        private string _statusMessage = "Ready. Press F1 or Insert to toggle menu.";

        private void Update()
        {
            if (WasToggleHotkeyPressed())
            {
                _menuOpen = !_menuOpen;
            }
        }

        private void OnGUI()
        {
            _theme.EnsureInitialized();

            Color prevBg = GUI.backgroundColor;
            Color prevContent = GUI.contentColor;

            GUI.backgroundColor = new Color(0.12f, 0.28f, 0.16f, 0.95f);
            GUI.contentColor = new Color(0.85f, 1f, 0.88f);
            if (GUI.Button(new Rect(14f, 12f, 150f, 28f), _menuOpen ? "Vault Menu [F1] -" : "Vault Menu [F1] +"))
            {
                _menuOpen = !_menuOpen;
            }

            if (_menuOpen)
            {
                float maxH = Mathf.Min(580f, Screen.height - 64f);
                _windowRect.height = Mathf.Max(320f, maxH);
                _windowRect.x = Mathf.Clamp(_windowRect.x, 0f, Mathf.Max(0f, Screen.width - _windowRect.width));
                _windowRect.y = Mathf.Clamp(_windowRect.y, 0f, Mathf.Max(0f, Screen.height - _windowRect.height));

                _windowRect = GUI.Window(77421, _windowRect, DrawWindow, "VAULT-TEC UTILITY MENU", _theme.Window);
            }

            GUI.backgroundColor = prevBg;
            GUI.contentColor = prevContent;
        }

        private void DrawWindow(int id)
        {
            GUI.DragWindow(new Rect(0f, 0f, 10000f, 24f));

            _activeTab = DrawToggleBar(_activeTab, TabLabels, 26f);
            GUILayout.Space(6f);

            _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));
            if (!VaultService.TryGetVault(out Vault vault))
            {
                GUILayout.BeginVertical(_theme.Section);
                GUILayout.Label("Load into a Vault to use Caps, Resource, Dweller, and Builder tools.");
                GUILayout.EndVertical();
            }
            else if (_activeTab == 0)
            {
                DrawResourcesTab(vault);
            }
            else if (_activeTab == 1)
            {
                DrawDwellersTab(vault);
            }
            else
            {
                DrawBuilderTab(vault);
            }
            GUILayout.EndScrollView();

            GUILayout.Space(4f);
            GUILayout.BeginVertical(_theme.Section);
            GUILayout.Label(_statusMessage, _theme.Status);
            GUILayout.EndVertical();
        }

        private void DrawResourcesTab(Vault vault)
        {
            VaultStorage storage = vault.Storage;
            GameResources res = storage.Resources;
            GameResources max = storage.MaxResources;

            GUILayout.BeginVertical(_theme.Section);
            GUILayout.Label($"CAPS (NUKA): {Mathf.FloorToInt(res.Nuka):N0}", _theme.Header);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+1,000", GUILayout.Height(28f))) AddResourceAction(storage, EResource.Nuka, 1000f, "Caps");
            if (GUILayout.Button("+10,000", GUILayout.Height(28f))) AddResourceAction(storage, EResource.Nuka, 10000f, "Caps");
            if (GUILayout.Button("+100,000", GUILayout.Height(28f))) AddResourceAction(storage, EResource.Nuka, 100000f, "Caps");
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(6f);

            GUILayout.BeginVertical(_theme.Section);
            GUILayout.Label("VAULT RESOURCES", _theme.Header);
            _ignoreStorageCap = GUILayout.Toggle(_ignoreStorageCap, " Allow exceeding storage capacity");
            GUILayout.Space(4f);

            if (GUILayout.Button("Fill All Resources to Max", GUILayout.Height(30f)))
            {
                SetStatus(VaultService.FillAllResources(storage)
                    ? "Filled Power, Food, Water, Stimpacks, and RadAway to max."
                    : "All vault resources are already at max capacity.");
            }
            GUILayout.Space(4f);

            foreach (var row in VaultService.VaultResourceRows)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{row.Label}: {Mathf.FloorToInt(res[row.Resource])} / {Mathf.FloorToInt(max[row.Resource])}", GUILayout.Width(185f));
                if (GUILayout.Button($"+{row.Step:0}", GUILayout.Width(65f), GUILayout.Height(24f)))
                {
                    AddResourceAction(storage, row.Resource, row.Step, row.Label);
                }
                if (GUILayout.Button("Max", GUILayout.Width(55f), GUILayout.Height(24f)))
                {
                    SetStatus(VaultService.FillSingleResource(storage, row.Resource)
                        ? $"Filled {row.Label} to storage cap."
                        : $"{row.Label} is already full.");
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();

            GUILayout.Space(6f);

            GUILayout.BeginVertical(_theme.Section);
            GUILayout.Label("VAULT UTILITIES", _theme.Header);
            if (GUILayout.Button("Stop Active Emergency", GUILayout.Height(26f)))
            {
                SetStatus(VaultService.StopEmergency(vault)
                    ? "Stopped active vault emergency."
                    : "No active emergency in the vault.");
            }
            GUILayout.EndVertical();
        }

        private void DrawDwellersTab(Vault vault)
        {
            if (!MonoSingleton<DwellerManager>.IsInstanceValid)
            {
                GUILayout.Label("DwellerManager not ready.");
                return;
            }

            DwellerManager dm = MonoSingleton<DwellerManager>.Instance;
            int waitingCount = MonoSingleton<DwellerSpawner>.IsInstanceValid
                ? MonoSingleton<DwellerSpawner>.Instance.GetNewDwellersWaitingCount()
                : 0;

            GUILayout.BeginVertical(_theme.Section);
            GUILayout.Label($"ADD DWELLERS  (Vault: {vault.Dwellers.Count}/{vault.ClampedMaxDwellers} | Waiting: {waitingCount})", _theme.Header);

            string[] rarityLabels = { "Common", "Rare", "Legendary" };
            _rarityIndex = DrawToggleBar(_rarityIndex, rarityLabels, 24f);
            _autoAssignSpawnedDwellers = GUILayout.Toggle(_autoAssignSpawnedDwellers, " Auto-place directly into Vault rooms (when capacity allows)");

            EDwellerRarity chosenRarity = RarityOptions[_rarityIndex];
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+1 Dweller", GUILayout.Height(26f))) SpawnDwellersAction(vault, 1, chosenRarity);
            if (GUILayout.Button("+5 Dwellers", GUILayout.Height(26f))) SpawnDwellersAction(vault, 5, chosenRarity);
            if (GUILayout.Button("+10 Dwellers", GUILayout.Height(26f))) SpawnDwellersAction(vault, 10, chosenRarity);
            GUILayout.EndHorizontal();

            if (waitingCount > 0 && GUILayout.Button($"Move Waiting Dwellers -> Vault Rooms ({waitingCount})", GUILayout.Height(24f)))
            {
                int moved = DwellerService.MoveWaitingDwellersToVault(vault);
                SetStatus(moved > 0
                    ? $"Moved {moved} waiting dwellers into Vault rooms."
                    : "Could not move waiting dwellers (build more Living Quarters or free room slots).");
            }
            GUILayout.EndVertical();

            GUILayout.Space(6f);

            Dweller selected = DwellerService.GetSelectedDweller(dm);
            GUILayout.BeginVertical(_theme.Section);
            GUILayout.Label("SELECTED DWELLER", _theme.Header);
            if (selected == null)
            {
                GUILayout.Label("Click any Dweller in your Vault to target them.");
            }
            else
            {
                int maxLvl = DwellerService.GetMaxLevel();
                GUILayout.Label($"{selected.Name}  |  Lvl {selected.Experience.CurrentLevel}/{maxLvl}  |  XP: {selected.Experience.ExperienceValue:0}");
                GUILayout.Label($"HP: {selected.Health.HealthValue:0}/{selected.Health.HealthMax:0}  |  Rad: {selected.Health.RadiationValue:0}  |  Happy: {selected.Happiness.HappinessValue:0}%");

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("+1,000 XP", GUILayout.Height(26f)))
                {
                    DwellerService.AddXp(selected, 1000f);
                    SetStatus($"Added 1,000 XP to {selected.Name}.");
                }
                if (GUILayout.Button("+10,000 XP", GUILayout.Height(26f)))
                {
                    DwellerService.AddXp(selected, 10000f);
                    SetStatus($"Added 10,000 XP to {selected.Name}.");
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Level +1", GUILayout.Height(26f)))
                {
                    DwellerService.SetLevel(selected, selected.Experience.CurrentLevel + 1);
                    SetStatus($"{selected.Name} is now Level {selected.Experience.CurrentLevel}.");
                }
                if (GUILayout.Button($"Max Level ({maxLvl})", GUILayout.Height(26f)))
                {
                    DwellerService.SetLevel(selected, maxLvl);
                    SetStatus($"{selected.Name} set to Level {selected.Experience.CurrentLevel}.");
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Heal & Cure Rad", GUILayout.Height(26f)))
                {
                    DwellerService.HealAndCure(selected);
                    SetStatus($"Healed and cured radiation for {selected.Name}.");
                }
                if (GUILayout.Button("100% Happy", GUILayout.Height(26f)))
                {
                    DwellerService.MaxHappiness(selected);
                    SetStatus($"{selected.Name} happiness set to 100%.");
                }
                GUILayout.EndHorizontal();

                if (GUILayout.Button("Max S.P.E.C.I.A.L. (10)", GUILayout.Height(26f)))
                {
                    DwellerService.MaxSpecial(selected);
                    SetStatus($"Maxed S.P.E.C.I.A.L. for {selected.Name}.");
                }
            }
            GUILayout.EndVertical();

            GUILayout.Space(6f);

            List<Dweller> dwellers = dm.Dwellers;
            int maxDwellerLvl = DwellerService.GetMaxLevel();

            GUILayout.BeginVertical(_theme.Section);
            GUILayout.Label($"ALL VAULT DWELLERS ({dwellers.Count})", _theme.Header);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+5,000 XP (All)", GUILayout.Height(26f)))
            {
                int count = DwellerService.ApplyToLivingDwellers(dwellers, d => DwellerService.AddXp(d, 5000f));
                SetStatus($"Added 5,000 XP to {count} dwellers.");
            }
            if (GUILayout.Button("Level +1 (All)", GUILayout.Height(26f)))
            {
                int count = DwellerService.ApplyToLivingDwellers(dwellers, d => DwellerService.SetLevel(d, d.Experience.CurrentLevel + 1));
                SetStatus($"Leveled up {count} dwellers.");
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button($"Max Level ({maxDwellerLvl}) All", GUILayout.Height(26f)))
            {
                int count = DwellerService.ApplyToLivingDwellers(dwellers, d => DwellerService.SetLevel(d, maxDwellerLvl));
                SetStatus($"Set {count} dwellers to Level {maxDwellerLvl}.");
            }
            if (GUILayout.Button("Max S.P.E.C.I.A.L. All", GUILayout.Height(26f)))
            {
                int count = DwellerService.ApplyToLivingDwellers(dwellers, DwellerService.MaxSpecial);
                SetStatus($"Maxed S.P.E.C.I.A.L. for {count} dwellers.");
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Heal & Cure All", GUILayout.Height(26f)))
            {
                int count = DwellerService.ApplyToLivingDwellers(dwellers, DwellerService.HealAndCure);
                SetStatus($"Healed and cured radiation for {count} dwellers.");
            }
            if (GUILayout.Button("100% Happy All", GUILayout.Height(26f)))
            {
                int count = DwellerService.ApplyToLivingDwellers(dwellers, DwellerService.MaxHappiness);
                SetStatus($"Set 100% happiness for {count} dwellers.");
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        private void DrawBuilderTab(Vault vault)
        {
            ConstructionGrid grid = vault.ConstructionGrid;
            int rockCount = grid != null && grid.RockZones != null ? grid.RockZones.Count : 0;
            int totalRows = grid != null ? grid.Rows : 25;
            int totalCols = grid != null ? grid.Cols : 26;

            GUILayout.BeginVertical(_theme.Section);
            GUILayout.Label($"ROCKS & GRID EXPANSION  (Grid: {totalRows}x{totalCols} | Rocks: {rockCount})", _theme.Header);
            if (GUILayout.Button("Remove ALL Rocks in Vault", GUILayout.Height(28f)))
            {
                int cleared = VaultService.ClearAllRocks(vault);
                SetStatus(cleared > 0 ? $"Removed {cleared} rocks from the vault." : "No rocks left to remove.");
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+5 Rows (Down)", GUILayout.Height(26f)))
            {
                ExpandGridAction(vault, 5, 0);
            }
            if (GUILayout.Button("+9 Cols (Right)", GUILayout.Height(26f)))
            {
                ExpandGridAction(vault, 0, 9);
            }
            if (GUILayout.Button("+10 Rows & +9 Cols", GUILayout.Height(26f)))
            {
                ExpandGridAction(vault, 10, 9);
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(6f);

            GUILayout.BeginVertical(_theme.Section);
            GUILayout.Label($"PLACE TONS OF EVERYTHING  (Rooms: {vault.Rooms.Count})", _theme.Header);

            string[] presets = { BuildPresetLabels[0], BuildPresetLabels[1], $"All {totalRows} Floors" };
            _buildRowPreset = DrawToggleBar(_buildRowPreset, presets, 24f);
            _clearRocksBeforeBuild = GUILayout.Toggle(_clearRocksBeforeBuild, " Auto-remove all rocks in the way first");
            _maxUpgradeBuiltRooms = GUILayout.Toggle(_maxUpgradeBuiltRooms, " Max upgrade placed rooms (Lv.3)");

            GUI.enabled = !_isBuilding;
            if (GUILayout.Button(_isBuilding ? "Building Vault..." : "Build Tons of Everything!", GUILayout.Height(34f)))
            {
                int rows = _buildRowPreset == 0 ? 5 : (_buildRowPreset == 1 ? 10 : totalRows);
                _isBuilding = true;
                SetStatus($"Building across top {rows} floors...");
                StartCoroutine(RoomBuilder.BuildFullVaultCoroutine(
                    vault,
                    rows,
                    _clearRocksBeforeBuild,
                    _maxUpgradeBuiltRooms,
                    SetStatus,
                    () => _isBuilding = false
                ));
            }
            GUI.enabled = true;
            GUILayout.EndVertical();

            GUILayout.Space(6f);

            GUILayout.BeginVertical(_theme.Section);
            GUILayout.Label("PLACE SINGLE ROOM (NEXT OPEN SLOT)", _theme.Header);

            ERoomType selectedRoom = RoomBuilder.PlaceableRoomTypes[_selectedRoomTypeIndex];
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<", GUILayout.Width(34f), GUILayout.Height(26f)))
            {
                _selectedRoomTypeIndex = (_selectedRoomTypeIndex - 1 + RoomBuilder.PlaceableRoomTypes.Length) % RoomBuilder.PlaceableRoomTypes.Length;
                selectedRoom = RoomBuilder.PlaceableRoomTypes[_selectedRoomTypeIndex];
            }
            GUILayout.Label(selectedRoom.ToString(), _theme.Header, GUILayout.ExpandWidth(true));
            if (GUILayout.Button(">", GUILayout.Width(34f), GUILayout.Height(26f)))
            {
                _selectedRoomTypeIndex = (_selectedRoomTypeIndex + 1) % RoomBuilder.PlaceableRoomTypes.Length;
                selectedRoom = RoomBuilder.PlaceableRoomTypes[_selectedRoomTypeIndex];
            }
            GUILayout.EndHorizontal();

            GUI.enabled = !_isBuilding;
            if (GUILayout.Button($"Place {selectedRoom} in Next Open Spot", GUILayout.Height(28f)))
            {
                _isBuilding = true;
                StartCoroutine(RoomBuilder.PlaceNextOpenRoomCoroutine(
                    vault,
                    selectedRoom,
                    _maxUpgradeBuiltRooms,
                    SetStatus,
                    () => _isBuilding = false
                ));
            }
            GUI.enabled = true;
            GUILayout.EndVertical();
        }

        private static int DrawToggleBar(int selectedIndex, string[] labels, float height)
        {
            GUILayout.BeginHorizontal();
            for (int i = 0; i < labels.Length; i++)
            {
                if (GUILayout.Toggle(selectedIndex == i, labels[i], GUI.skin.button, GUILayout.Height(height)))
                {
                    selectedIndex = i;
                }
            }
            GUILayout.EndHorizontal();
            return selectedIndex;
        }

        private void AddResourceAction(VaultStorage storage, EResource resource, float amount, string label)
        {
            VaultService.AddResource(storage, resource, amount, _ignoreStorageCap);
            SetStatus($"Added +{amount:N0} {label}.");
        }

        private void ExpandGridAction(Vault vault, int addRows, int addCols)
        {
            if (VaultService.ExpandGrid(vault, addRows, addCols))
            {
                ConstructionGrid grid = vault.ConstructionGrid;
                SetStatus($"Expanded vault grid to {grid.Rows}x{grid.Cols} and widened camera bounds.");
            }
        }

        private void SpawnDwellersAction(Vault vault, int count, EDwellerRarity rarity)
        {
            var result = DwellerService.SpawnDwellers(vault, count, rarity, _autoAssignSpawnedDwellers);
            if (result.Spawned == 0)
            {
                SetStatus("Failed to spawn dwellers (DwellerSpawner/DwellerPool not ready).");
            }
            else if (result.PlacedInVault > 0)
            {
                int queued = result.Spawned - result.PlacedInVault;
                SetStatus(queued > 0
                    ? $"Spawned {result.Spawned} {rarity} dwellers ({result.PlacedInVault} placed in Vault, {queued} waiting at door)."
                    : $"Spawned {result.Spawned} {rarity} dwellers directly into Vault rooms.");
            }
            else
            {
                SetStatus($"Spawned {result.Spawned} {rarity} dwellers at Vault door waiting line.");
            }
        }

        private static bool WasToggleHotkeyPressed()
        {
            try
            {
                Keyboard kb = Keyboard.current;
                if (kb != null)
                {
                    return kb.f1Key.wasPressedThisFrame || kb.insertKey.wasPressedThisFrame;
                }
            }
            catch
            {
            }

            try
            {
                return Input.GetKeyDown(KeyCode.F1) || Input.GetKeyDown(KeyCode.Insert);
            }
            catch
            {
                return false;
            }
        }

        private void SetStatus(string message)
        {
            _statusMessage = message;
        }
    }
}
