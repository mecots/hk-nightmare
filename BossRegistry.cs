using System;
using System.Collections.Generic;

namespace NightmarePantheon
{
    public enum ChaosStyle
    {
        ProjectileStorm,  // Спиральные и кольцевые очереди алых сфер
        MeteorRain,       // Падающие сверху шипы и метеоры бездны
        DashFrenzy,       // Повышенное ускорение рывков + призрачные двойники
        VoidPulse,        // Расширяющиеся волны + наводящиеся сферы
        SwarmOverload     // Смешанный шквал атак и частые контратаки
    }

    public sealed class BossProfile
    {
        public string ScenePrefix { get; }
        public string DisplayNameRu { get; }
        public float HpScale { get; }
        public float SpeedScale { get; }
        public ChaosStyle Style { get; }
        public float HazardInterval { get; }
        public int RingProjectileCount { get; }
        public bool AllowClone { get; }

        public BossProfile(
            string scenePrefix,
            string displayNameRu,
            float hpScale,
            float speedScale,
            ChaosStyle style,
            float hazardInterval,
            int ringProjectileCount,
            bool allowClone)
        {
            ScenePrefix = scenePrefix;
            DisplayNameRu = displayNameRu;
            HpScale = hpScale;
            SpeedScale = speedScale;
            Style = style;
            HazardInterval = hazardInterval;
            RingProjectileCount = ringProjectileCount;
            AllowClone = allowClone;
        }
    }

    public static class BossRegistry
    {
        // Все арены Зала Богов (Godhome GG_* сцены и их _V варианты)
        private static readonly List<BossProfile> Profiles = new List<BossProfile>
        {
            new BossProfile("GG_Gruz_Mother", "Матка Жужж", 1.8f, 1.6f, ChaosStyle.MeteorRain, 2.4f, 8, true),
            new BossProfile("GG_Vengefly", "Король мстекрылов", 1.9f, 1.65f, ChaosStyle.SwarmOverload, 2.2f, 8, true),
            new BossProfile("GG_Brooding_Mawlek", "Задумчивый чревень", 1.6f, 1.55f, ChaosStyle.ProjectileStorm, 2.0f, 10, false),
            new BossProfile("GG_False_Knight", "Ложный Рыцарь", 1.5f, 1.55f, ChaosStyle.MeteorRain, 1.8f, 10, false),
            new BossProfile("GG_Failed_Champion", "Сломленный заступник", 1.45f, 1.65f, ChaosStyle.MeteorRain, 1.5f, 12, false),
            new BossProfile("GG_Hornet_1", "Защитница Хорнет", 1.65f, 1.6f, ChaosStyle.DashFrenzy, 2.1f, 8, true),
            new BossProfile("GG_Hornet_2", "Надзирательница Хорнет", 1.55f, 1.7f, ChaosStyle.DashFrenzy, 1.7f, 10, true),
            new BossProfile("GG_Mega_Moss_Charger", "Массивный мшистый громила", 2.1f, 1.85f, ChaosStyle.MeteorRain, 2.0f, 10, true),
            new BossProfile("GG_Flukemarm", "Тремоматка", 1.8f, 1.5f, ChaosStyle.SwarmOverload, 1.9f, 10, false),
            new BossProfile("GG_Mantis_Lords", "Лорды богомолов", 1.55f, 1.65f, ChaosStyle.DashFrenzy, 2.0f, 8, true),
            new BossProfile("GG_Mantis_Lords_V", "Боевые сёстры", 1.5f, 1.75f, ChaosStyle.DashFrenzy, 1.6f, 10, true),
            new BossProfile("GG_Oblobbles", "Закруглан", 1.55f, 1.6f, ChaosStyle.ProjectileStorm, 1.7f, 12, false),
            new BossProfile("GG_Hive_Knight", "Рыцарь Улья", 1.5f, 1.65f, ChaosStyle.DashFrenzy, 1.8f, 10, true),
            new BossProfile("GG_Broken_Vessel", "Разбитый Сосуд", 1.6f, 1.6f, ChaosStyle.VoidPulse, 2.0f, 10, true),
            new BossProfile("GG_Lost_Kin", "Потерянный собрат", 1.45f, 1.7f, ChaosStyle.VoidPulse, 1.5f, 12, true),
            new BossProfile("GG_Nosk", "Носк", 1.6f, 1.65f, ChaosStyle.MeteorRain, 1.9f, 10, true),
            new BossProfile("GG_Nosk_Hornet", "Крылатый Носк", 1.6f, 1.7f, ChaosStyle.SwarmOverload, 1.7f, 10, true),
            new BossProfile("GG_Collector", "Коллекционер", 1.65f, 1.65f, ChaosStyle.SwarmOverload, 1.8f, 10, true),
            new BossProfile("GG_God_Tamer", "Божья укротительница", 1.6f, 1.6f, ChaosStyle.MeteorRain, 1.9f, 10, false),
            new BossProfile("GG_Crystal_Guardian", "Кристаллический страж", 1.7f, 1.65f, ChaosStyle.ProjectileStorm, 1.8f, 10, true),
            new BossProfile("GG_Crystal_Guardian_2", "Разгневанный страж", 1.6f, 1.75f, ChaosStyle.ProjectileStorm, 1.4f, 12, true),
            new BossProfile("GG_Uumuu", "Ууму", 1.4f, 1.6f, ChaosStyle.VoidPulse, 2.0f, 10, false),
            new BossProfile("GG_Traitor_Lord", "Предавший лорд", 1.5f, 1.65f, ChaosStyle.DashFrenzy, 1.7f, 10, true),
            new BossProfile("GG_Grey_Prince_Zote", "Серый принц Зот", 1.45f, 1.65f, ChaosStyle.SwarmOverload, 1.6f, 12, true),
            new BossProfile("GG_Soul_Warrior", "Воин душ", 1.65f, 1.7f, ChaosStyle.DashFrenzy, 1.9f, 8, true),
            new BossProfile("GG_Soul_Master", "Мастер душ", 1.55f, 1.65f, ChaosStyle.ProjectileStorm, 1.8f, 10, true),
            new BossProfile("GG_Soul_Tyrant", "Душегуб", 1.5f, 1.75f, ChaosStyle.ProjectileStorm, 1.45f, 12, true),
            new BossProfile("GG_Dung_Defender", "Навозный защитник", 1.55f, 1.65f, ChaosStyle.MeteorRain, 1.8f, 10, true),
            new BossProfile("GG_White_Defender", "Белый защитник", 1.45f, 1.75f, ChaosStyle.MeteorRain, 1.5f, 12, true),
            new BossProfile("GG_Watcher_Knights", "Рыцарь-хранитель", 1.45f, 1.6f, ChaosStyle.DashFrenzy, 2.0f, 8, false),
            new BossProfile("GG_Ghost_No_Eyes", "Незрячая", 1.6f, 1.55f, ChaosStyle.VoidPulse, 1.8f, 10, false),
            new BossProfile("GG_Ghost_Marmu", "Марму", 1.75f, 1.75f, ChaosStyle.DashFrenzy, 1.7f, 8, true),
            new BossProfile("GG_Ghost_Xero", "Ксеро", 1.65f, 1.65f, ChaosStyle.ProjectileStorm, 1.7f, 10, false),
            new BossProfile("GG_Ghost_Markoth", "Маркот", 1.45f, 1.65f, ChaosStyle.VoidPulse, 1.45f, 12, false),
            new BossProfile("GG_Ghost_Galien", "Гальен", 1.6f, 1.7f, ChaosStyle.ProjectileStorm, 1.65f, 10, false),
            new BossProfile("GG_Ghost_Gorb", "Горб", 1.7f, 1.7f, ChaosStyle.ProjectileStorm, 1.6f, 12, false),
            new BossProfile("GG_Ghost_Hu", "Старейшина Ху", 1.7f, 1.65f, ChaosStyle.MeteorRain, 1.6f, 10, false),
            new BossProfile("GG_Nailmasters", "Оро и Мато", 1.5f, 1.65f, ChaosStyle.DashFrenzy, 1.8f, 8, false),
            new BossProfile("GG_Painter", "Мастер кисти Шео", 1.5f, 1.65f, ChaosStyle.ProjectileStorm, 1.7f, 10, true),
            new BossProfile("GG_Sly", "Великий мудрец гвоздя Слай", 1.45f, 1.75f, ChaosStyle.DashFrenzy, 1.5f, 10, true),
            new BossProfile("GG_Hollow_Knight", "Чистый Сосуд", 1.45f, 1.7f, ChaosStyle.VoidPulse, 1.45f, 12, true),
            new BossProfile("GG_Grimm", "Мрачный король Гримм (Труппа)", 1.5f, 1.65f, ChaosStyle.ProjectileStorm, 1.6f, 12, true),
            new BossProfile("GG_Grimm_Nightmare", "Король Кошмаров Гримм", 1.4f, 1.75f, ChaosStyle.ProjectileStorm, 1.35f, 14, true),
            new BossProfile("GG_Radiance", "Абсолютная Лучезарность", 1.35f, 1.7f, ChaosStyle.VoidPulse, 1.25f, 16, false),
        };

        private static readonly BossProfile DefaultProfile = new BossProfile(
            "GG_",
            "Неизвестный босс",
            1.5f,
            1.6f,
            ChaosStyle.ProjectileStorm,
            1.8f,
            10,
            false
        );

        public static bool IsHallOfGodsBossScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return false;
            if (!sceneName.StartsWith("GG_", StringComparison.Ordinal)) return false;

            // Исключаем не-боевые комнаты Пантеонов/Зала Богов
            if (sceneName.Equals("GG_Workshop", StringComparison.OrdinalIgnoreCase) ||
                sceneName.Equals("GG_Atrium", StringComparison.OrdinalIgnoreCase) ||
                sceneName.Equals("GG_Atrium_Roof", StringComparison.OrdinalIgnoreCase) ||
                sceneName.Equals("GG_Spa", StringComparison.OrdinalIgnoreCase) ||
                sceneName.Equals("GG_Engine", StringComparison.OrdinalIgnoreCase) ||
                sceneName.Equals("GG_Engine_Prime", StringComparison.OrdinalIgnoreCase) ||
                sceneName.Equals("GG_Engine_Root", StringComparison.OrdinalIgnoreCase) ||
                sceneName.Equals("GG_Unlock", StringComparison.OrdinalIgnoreCase) ||
                sceneName.Equals("GG_Boss_Door_Entrance", StringComparison.OrdinalIgnoreCase) ||
                sceneName.Equals("GG_Blue_Room", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return true;
        }

        public static BossProfile GetProfile(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return DefaultProfile;

            // Сначала ищем более точное (длинное) совпадение, чтобы _V и _2 не перебивались базовым именем
            BossProfile best = null;
            foreach (var p in Profiles)
            {
                if (sceneName.StartsWith(p.ScenePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    if (best == null || p.ScenePrefix.Length > best.ScenePrefix.Length)
                    {
                        best = p;
                    }
                }
            }
            return best ?? DefaultProfile;
        }
    }
}
