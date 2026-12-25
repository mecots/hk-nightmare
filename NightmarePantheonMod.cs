using System.Collections.Generic;
using Modding;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightmarePantheon
{
    /// <summary>
    /// Версия NightmarePantheon для неофициального порта Hollow Knight на Android от Team Spore.
    /// Использует только чистые Modding.ModHooks (без MonoMod On.* детуров), чтобы стабильно
    /// работать на arm64-v8a / armeabi-v7a.
    /// </summary>
    public class NightmarePantheonMod : Mod, IGlobalSettings<ModSettings>, IMenuMod
    {
        public static ModSettings Settings = new ModSettings();
        public static NightmarePantheonMod Instance { get; private set; }

        private string _currentScene = string.Empty;
        private BossProfile _currentProfile;

        public NightmarePantheonMod() : base("NightmarePantheon") { }

        public override string GetVersion() => "1.1.0-android";

        public void OnLoadGlobal(ModSettings s) => Settings = s ?? new ModSettings();

        public ModSettings OnSaveGlobal() => Settings;

        public override void Initialize()
        {
            Instance = this;
            Log("NightmarePantheon (Team Spore Android) initialized.");

            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += OnSceneChanged;
            ModHooks.OnEnableEnemyHook += OnEnableEnemy;
        }

        private void OnSceneChanged(Scene prev, Scene next)
        {
            _currentScene = next.name ?? string.Empty;
            FsmNightmarePatcher.ClearCache();

            if (ShouldApplyToCurrentScene())
            {
                _currentProfile = BossRegistry.GetProfile(_currentScene);
                Log($"[NightmarePantheon] Профиль: {_currentProfile.DisplayNameRu} ({_currentScene}) | Пресет: {Settings.Preset}");

                // Проходим по уже активным объектам арены, чтобы перехватить боссов, появившихся до хука
                HealthManager[] enemies = Object.FindObjectsOfType<HealthManager>();
                for (int i = 0; i < enemies.Length; i++)
                {
                    AttachBossController(enemies[i]);
                }
            }
            else
            {
                _currentProfile = null;
            }
        }

        private bool ShouldApplyToCurrentScene()
        {
            if (!Settings.Enabled) return false;
            if (!Settings.HallOfGodsOnly) return true;
            return BossRegistry.IsHallOfGodsBossScene(_currentScene);
        }

        private bool OnEnableEnemy(GameObject enemy, bool isAlreadyDead)
        {
            if (isAlreadyDead || enemy == null || !ShouldApplyToCurrentScene())
                return isAlreadyDead;

            HealthManager hm = enemy.GetComponent<HealthManager>();
            if (hm != null)
            {
                AttachBossController(hm);
            }
            else
            {
                var profile = _currentProfile ?? BossRegistry.GetProfile(_currentScene);
                FsmNightmarePatcher.PatchGameObjectHierarchy(enemy, Settings, profile);
            }

            return isAlreadyDead;
        }

        private void AttachBossController(HealthManager hm)
        {
            if (hm == null || hm.isDead) return;
            GameObject enemy = hm.gameObject;
            var profile = _currentProfile ?? BossRegistry.GetProfile(_currentScene);

            if (hm.hp >= 100 && enemy.GetComponent<NightmareBossController>() == null)
            {
                var controller = enemy.AddComponent<NightmareBossController>();
                controller.Initialize(hm, Settings, profile);
            }
            else
            {
                FsmNightmarePatcher.PatchGameObjectHierarchy(enemy, Settings, profile);
            }
        }

        // --- Встроенное меню настроек (Options -> Mods -> NightmarePantheon) ---

        public bool ToggleButtonInsideMenu => true;

        public List<IMenuMod.MenuEntry> GetMenuData(IMenuMod.MenuEntry? toggleButtonEntry)
        {
            var entries = new List<IMenuMod.MenuEntry>();
            if (toggleButtonEntry.HasValue)
                entries.Add(toggleButtonEntry.Value);

            entries.Add(new IMenuMod.MenuEntry
            {
                Name = "Режим сложности",
                Description = "Torment / Abyss / Nightmare",
                Values = new[] { "Torment", "Abyss", "Nightmare" },
                Saver = idx => Settings.ApplyPreset((DifficultyPreset)idx),
                Loader = () => (int)Settings.Preset
            });

            entries.Add(new IMenuMod.MenuEntry
            {
                Name = "Только Зал Богов",
                Description = "Усиливать только арены GG_*",
                Values = new[] { "Выкл", "Вкл" },
                Saver = idx => Settings.HallOfGodsOnly = idx == 1,
                Loader = () => Settings.HallOfGodsOnly ? 1 : 0
            });

            entries.Add(new IMenuMod.MenuEntry
            {
                Name = "Bullet-Hell кольца",
                Description = "Кольца алых сфер от боссов",
                Values = new[] { "Выкл", "Вкл" },
                Saver = idx => Settings.EnableBulletHell = idx == 1,
                Loader = () => Settings.EnableBulletHell ? 1 : 0
            });

            entries.Add(new IMenuMod.MenuEntry
            {
                Name = "Контратака при ударе",
                Description = "Залп сфер в ответ на удар",
                Values = new[] { "Выкл", "Вкл" },
                Saver = idx => Settings.EnableRetaliationBursts = idx == 1,
                Loader = () => Settings.EnableRetaliationBursts ? 1 : 0
            });

            entries.Add(new IMenuMod.MenuEntry
            {
                Name = "Метеоры и волны",
                Description = "Опасности на арене",
                Values = new[] { "Выкл", "Вкл" },
                Saver = idx => Settings.EnableArenaHazards = idx == 1,
                Loader = () => Settings.EnableArenaHazards ? 1 : 0
            });

            entries.Add(new IMenuMod.MenuEntry
            {
                Name = "Теневые клоны",
                Description = "Двойник в фазах ярости",
                Values = new[] { "Выкл", "Вкл" },
                Saver = idx => Settings.EnableShadowClones = idx == 1,
                Loader = () => Settings.EnableShadowClones ? 1 : 0
            });

            entries.Add(new IMenuMod.MenuEntry
            {
                Name = "Лимит сфер (FPS)",
                Description = "Ограничение снарядов для стабильных 60 FPS",
                Values = new[] { "20", "36", "48" },
                Saver = idx => Settings.MaxActiveProjectiles = idx == 0 ? 20 : (idx == 1 ? 36 : 48),
                Loader = () => Settings.MaxActiveProjectiles <= 24 ? 0 : (Settings.MaxActiveProjectiles <= 40 ? 1 : 2)
            });

            entries.Add(new IMenuMod.MenuEntry
            {
                Name = "Смерть с 1 удара",
                Description = "Любой урон убивает мгновенно",
                Values = new[] { "Выкл", "Вкл" },
                Saver = idx => Settings.InstantKillMode = idx == 1,
                Loader = () => Settings.InstantKillMode ? 1 : 0
            });

            return entries;
        }
    }
}
