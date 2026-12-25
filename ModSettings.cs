using System;

namespace NightmarePantheon
{
    public enum DifficultyPreset
    {
        Torment,    // Жёстко, но комфортно на сенсорном управлении
        Abyss,      // Экстремальный bullet-hell + клоны + контратаки
        Nightmare   // Максимальный ад + смерть с 1 удара
    }

    [Serializable]
    public class ModSettings
    {
        public bool Enabled = true;
        public bool HallOfGodsOnly = true;
        public DifficultyPreset Preset = DifficultyPreset.Abyss;

        public float HpMultiplier = 1.55f;
        public float SpeedMultiplier = 1.5f;
        public float ProjectileSpeedMultiplier = 1.55f;

        public bool EnableBulletHell = true;
        public bool EnableRetaliationBursts = true;
        public bool EnableArenaHazards = true;
        public bool EnableShadowClones = true;
        public bool EnableEnragePhases = true;
        public bool InstantKillMode = false;
        public int ExtraContactDamage = 1;

        // Лимит активных снарядов для стабильных 60 FPS на Android
        public int MaxActiveProjectiles = 36;

        public void ApplyPreset(DifficultyPreset preset)
        {
            Preset = preset;
            switch (preset)
            {
                case DifficultyPreset.Torment:
                    HpMultiplier = 1.3f;
                    SpeedMultiplier = 1.3f;
                    ProjectileSpeedMultiplier = 1.35f;
                    EnableBulletHell = true;
                    EnableRetaliationBursts = false;
                    EnableArenaHazards = true;
                    EnableShadowClones = false;
                    EnableEnragePhases = true;
                    InstantKillMode = false;
                    ExtraContactDamage = 1;
                    MaxActiveProjectiles = 24;
                    break;

                case DifficultyPreset.Abyss:
                    HpMultiplier = 1.55f;
                    SpeedMultiplier = 1.5f;
                    ProjectileSpeedMultiplier = 1.55f;
                    EnableBulletHell = true;
                    EnableRetaliationBursts = true;
                    EnableArenaHazards = true;
                    EnableShadowClones = true;
                    EnableEnragePhases = true;
                    InstantKillMode = false;
                    ExtraContactDamage = 1;
                    MaxActiveProjectiles = 36;
                    break;

                case DifficultyPreset.Nightmare:
                    HpMultiplier = 2.1f;
                    SpeedMultiplier = 1.85f;
                    ProjectileSpeedMultiplier = 1.95f;
                    EnableBulletHell = true;
                    EnableRetaliationBursts = true;
                    EnableArenaHazards = true;
                    EnableShadowClones = true;
                    EnableEnragePhases = true;
                    InstantKillMode = true;
                    ExtraContactDamage = 2;
                    MaxActiveProjectiles = 48;
                    break;
            }
        }
    }
}
