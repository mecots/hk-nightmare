using System.Collections.Generic;
using UnityEngine;

namespace NightmarePantheon
{
    /// <summary>
    /// Обновлённый контроллер v2.0 с УНИКАЛЬНЫМИ новыми атаками и фазами для боссов Зала Богов:
    /// - телеграфированные лазеры / алые нити / разрезы (горизонтальные, вертикальные, диагональные)
    /// - столбы Бездны и Алого Пламени из земли
    /// - вращающийся огненный/световой крест
    /// - ловушки из нацеленных копий вокруг игрока
    /// - теневые фантомы с телеграфированными рывками
    /// - индивидуальные 2-я и 3-я фазы для ключевых боссов
    /// </summary>
    public class NightmareBossController : MonoBehaviour
    {
        private HealthManager _hm;
        private ModSettings _settings;
        private BossProfile _profile;
        private string _scenePrefix;

        private int _maxHp;
        private int _lastHp;
        private int _phase = 1;

        private float _specialTimer = 1.6f;
        private float _secondaryTimer = 3.2f;
        private float _retaliationCooldown;
        private float _fsmRescanTimer = 0.85f;
        private bool _phase2Triggered;
        private bool _phase3Triggered;
        private int _attackIndex;

        private static Sprite _pixelSprite;
        private static Sprite _orbSprite;
        private static Sprite _shardSprite;

        private readonly List<GameObject> _activeHazards = new List<GameObject>();

        public void Initialize(HealthManager hm, ModSettings settings, BossProfile profile)
        {
            _hm = hm;
            _settings = settings;
            _profile = profile;
            _scenePrefix = profile != null ? profile.ScenePrefix : string.Empty;

            float hpScale = Mathf.Max(1.0f, _settings.HpMultiplier * (_profile.HpScale / 1.55f));
            _maxHp = Mathf.Max(120, Mathf.RoundToInt(_hm.hp * hpScale));
            _hm.hp = _maxHp;
            _lastHp = _maxHp;

            _specialTimer = Mathf.Max(1.1f, _profile.HazardInterval * 0.72f);
            _secondaryTimer = 2.9f;

            FsmNightmarePatcher.PatchGameObjectHierarchy(gameObject, _settings, _profile);
            ApplyVisualTint(new Color(1.0f, 0.84f, 0.84f, 1.0f));
        }

        private void Update()
        {
            if (_hm == null || _settings == null || !_settings.Enabled) return;
            if (_hm.isDead || _hm.hp <= 0)
            {
                CleanupAll();
                Destroy(this);
                return;
            }

            _fsmRescanTimer -= Time.deltaTime;
            if (_fsmRescanTimer <= 0f)
            {
                _fsmRescanTimer = 1.3f;
                FsmNightmarePatcher.PatchGameObjectHierarchy(gameObject, _settings, _profile);
            }

            _activeHazards.RemoveAll(o => o == null);

            // Проверка перехода в новые фазы
            float ratio = (float)_hm.hp / Mathf.Max(1, _maxHp);
            if (_settings.EnableEnragePhases)
            {
                if (!_phase2Triggered && ratio <= 0.62f)
                {
                    _phase2Triggered = true;
                    _phase = 2;
                    OnEnterPhase2();
                }
                if (!_phase3Triggered && ratio <= 0.30f)
                {
                    _phase3Triggered = true;
                    _phase = 3;
                    OnEnterPhase3();
                }
            }

            // Контратака при ударе (вместо спама шариками — теперь быстрое нацеленное копьё/разрез!)
            _retaliationCooldown -= Time.deltaTime;
            if (_settings.EnableRetaliationBursts && _hm.hp < _lastHp && _retaliationCooldown <= 0f)
            {
                _retaliationCooldown = _phase == 3 ? 0.95f : 1.45f;
                SpawnAimedSpearTrap(_phase == 3 ? 2 : 1, new Color(1.0f, 0.16f, 0.35f), 0.38f);
            }
            _lastHp = _hm.hp;

            // Основная уникальная атака босса
            _specialTimer -= Time.deltaTime;
            if (_specialTimer <= 0f)
            {
                float phaseMult = _phase == 3 ? 0.56f : (_phase == 2 ? 0.74f : 1.0f);
                _specialTimer = Mathf.Max(0.95f, _profile.HazardInterval * 1.15f * phaseMult / Mathf.Max(1f, _settings.SpeedMultiplier * 0.7f));
                ExecuteSignatureAttack();
            }

            // Дополнительная фазовая атака во 2-й и 3-й фазах
            if (_phase >= 2)
            {
                _secondaryTimer -= Time.deltaTime;
                if (_secondaryTimer <= 0f)
                {
                    _secondaryTimer = _phase == 3 ? 2.6f : 3.9f;
                    ExecutePhaseBonusAttack();
                }
            }
        }

        private void OnEnterPhase2()
        {
            ApplyVisualTint(new Color(1.0f, 0.45f, 0.45f, 1.0f));
            Color theme = GetBossThemeColor();

            if (IsGrimm())
            {
                // Фаза 2 Гримма: вращающийся огненный крест
                SpawnRotatingLaserCross(transform.position, 4, 24f, 0.55f, 38f, 3.8f, theme);
            }
            else if (IsRadiance())
            {
                // Фаза 2 Лучезарности: плотная решётка золотых лучей
                SpawnBeamVolley(5, true, new Color(1.0f, 0.92f, 0.4f), 0.5f);
            }
            else if (IsPureVessel())
            {
                // Фаза 2 Чистого Сосуда: волна столбов Бездны снизу
                SpawnGroundPillarWave(6, new Color(0.55f, 0.25f, 1.0f), 0.55f, 0.14f);
            }
            else if (IsHornet() || IsMantis())
            {
                // Фаза 2 Хорнет / Сестёр Боя: клетка нитей + теневой фантом-копейщик
                SpawnHorizontalSlashBarrage(3, theme, 0.48f);
                if (_settings.EnableShadowClones)
                    SpawnDashingPhantom(theme);
            }
            else
            {
                // Для остальных боссов: нацеленный капкан копий + волна столбов
                SpawnAimedSpearTrap(4, theme, 0.5f);
            }
        }

        private void OnEnterPhase3()
        {
            ApplyVisualTint(new Color(1.0f, 0.18f, 0.35f, 1.0f));
            Color theme = IsPureVessel() ? new Color(0.45f, 0.1f, 1.0f) : Color.magenta;

            if (IsGrimm())
            {
                // Фаза 3 Гримма «Последний вальс»: 6-лучевой вращающийся крест + столбы пламени
                SpawnRotatingLaserCross(transform.position, 6, 26f, 0.55f, 52f, 4.6f, new Color(1.0f, 0.12f, 0.2f));
                SpawnPillarChase(5, new Color(1.0f, 0.25f, 0.08f), 0.48f, 0.28f);
            }
            else if (IsRadiance())
            {
                // Фаза 3 Лучезарности «Неугасимый свет»: крест + косые лучи
                SpawnRotatingLaserCross(GetHeroPosition(), 4, 28f, 0.55f, 34f, 4.0f, new Color(1.0f, 0.95f, 0.55f));
                SpawnBeamVolley(6, false, new Color(1.0f, 0.85f, 0.3f), 0.45f);
            }
            else if (IsPureVessel())
            {
                // Фаза 3 Чистого Сосуда «Усмирение Пустоты»: двойной шквал столбов + вращающиеся клинки
                SpawnRotatingLaserCross(transform.position, 4, 25f, 0.5f, 48f, 4.2f, new Color(0.75f, 0.4f, 1.0f));
                SpawnGroundPillarWave(7, new Color(0.35f, 0.05f, 0.8f), 0.46f, 0.1f);
            }
            else if (IsHornet() || IsMantis())
            {
                // Фаза 3: двойная клетка (крест) + ещё один фантом
                SpawnCrossGrid(theme, 0.45f);
                if (_settings.EnableShadowClones)
                    SpawnDashingPhantom(new Color(0.85f, 0.1f, 0.45f));
            }
            else
            {
                // Финальная фаза берсерка для остальных боссов
                SpawnGroundPillarWave(6, theme, 0.48f, 0.12f);
                SpawnAimedSpearTrap(5, theme, 0.42f);
            }
        }

        private void ExecuteSignatureAttack()
        {
            if (!_settings.EnableBulletHell && !_settings.EnableArenaHazards) return;
            _attackIndex++;
            Color theme = GetBossThemeColor();

            if (IsGrimm())
            {
                switch (_attackIndex % 3)
                {
                    case 0: SpawnPillarChase(_phase == 3 ? 5 : 3, new Color(1.0f, 0.2f, 0.08f), 0.52f, 0.34f); break;
                    case 1: SpawnRotatingLaserCross(transform.position, 4, 22f, 0.5f, _phase == 3 ? 46f : 32f, 2.8f, theme); break;
                    case 2: SpawnAimedSpearTrap(_phase == 3 ? 5 : 3, theme, 0.45f); break;
                }
            }
            else if (IsRadiance())
            {
                switch (_attackIndex % 3)
                {
                    case 0: SpawnBeamVolley(_phase == 3 ? 6 : 4, true, new Color(1.0f, 0.92f, 0.42f), 0.52f); break;
                    case 1: SpawnBeamVolley(_phase == 3 ? 5 : 3, false, new Color(1.0f, 0.85f, 0.25f), 0.48f); break;
                    case 2: SpawnRotatingLaserCross(GetHeroPosition(), 4, 24f, 0.52f, 26f, 2.6f, new Color(1.0f, 0.95f, 0.5f)); break;
                }
            }
            else if (IsPureVessel())
            {
                switch (_attackIndex % 3)
                {
                    case 0: SpawnGroundPillarWave(_phase == 3 ? 7 : 5, new Color(0.62f, 0.35f, 1.0f), 0.52f, 0.14f); break;
                    case 1: SpawnCrossGrid(new Color(0.85f, 0.72f, 1.0f), 0.48f); break;
                    case 2: SpawnAimedSpearTrap(_phase == 3 ? 6 : 4, new Color(0.7f, 0.4f, 1.0f), 0.42f); break;
                }
            }
            else if (IsHornet() || IsMantis())
            {
                switch (_attackIndex % 3)
                {
                    case 0: SpawnHorizontalSlashBarrage(_phase == 3 ? 4 : 2, theme, 0.46f); break;
                    case 1: SpawnAimedSpearTrap(_phase == 3 ? 5 : 3, theme, 0.42f); break;
                    case 2: SpawnCrossGrid(theme, 0.50f); break;
                }
            }
            else if (IsDreamWarrior())
            {
                switch (_attackIndex % 2)
                {
                    case 0: SpawnAimedSpearTrap(_phase == 3 ? 6 : 4, new Color(1.0f, 0.75f, 0.25f), 0.44f); break;
                    case 1: SpawnBeamVolley(_phase == 3 ? 5 : 3, false, new Color(1.0f, 0.65f, 0.2f), 0.52f); break;
                }
            }
            else
            {
                // Тяжёлые и прочие боссы: сейсмические столбы, разрезы и нацеленные копья
                switch (_attackIndex % 3)
                {
                    case 0: SpawnGroundPillarWave(_phase == 3 ? 6 : 4, theme, 0.55f, 0.15f); break;
                    case 1: SpawnHorizontalSlashBarrage(_phase == 3 ? 3 : 2, theme, 0.5f); break;
                    case 2: SpawnAimedSpearTrap(_phase == 3 ? 4 : 3, theme, 0.48f); break;
                }
            }
        }

        private void ExecutePhaseBonusAttack()
        {
            Color theme = GetBossThemeColor();
            if (_phase == 3 && _settings.EnableShadowClones && (_attackIndex % 2 == 0))
            {
                SpawnDashingPhantom(theme);
            }
            else
            {
                SpawnAimedSpearTrap(_phase == 3 ? 4 : 2, theme, 0.45f);
            }
        }

        // ==================== НОВЫЕ ТИПЫ АТАК ====================

        /// <summary>1. Волна вертикальных столбов (Бездны / Огня / Шипов) по арене с честным телеграфом.</summary>
        private void SpawnGroundPillarWave(int count, Color color, float telegraph, float stepDelay)
        {
            Vector3 heroPos = GetHeroPosition();
            float spacing = 2.55f;
            float startX = heroPos.x - spacing * (count - 1) * 0.5f;
            float baseY = heroPos.y - 2.2f;

            for (int i = 0; i < count; i++)
            {
                float delay = i * stepDelay;
                float x = startX + i * spacing;
                CreateTelegraphedBeam(new Vector3(x, baseY + 8f, 0f), 90f, 22f, 0.9f, telegraph + delay, 0.36f, color);
            }
        }

        /// <summary>2. Серия столбов пламени, бьющих прямо по позиции игрока с интервалом.</summary>
        private void SpawnPillarChase(int count, Color color, float telegraph, float interval)
        {
            GameObject spawner = new GameObject("NightmarePillarChase");
            var runner = spawner.AddComponent<DelayedSequenceRunner>();
            runner.Init(count, interval, () =>
            {
                if (_hm == null || _hm.isDead) return;
                Vector3 hp = GetHeroPosition();
                CreateTelegraphedBeam(new Vector3(hp.x, hp.y + 5f, 0f), 90f, 24f, 1.05f, telegraph, 0.38f, color);
            });
            TrackHazard(spawner);
        }

        /// <summary>3. Залп длинных вертикальных или косых лучей.</summary>
        private void SpawnBeamVolley(int count, bool vertical, Color color, float telegraph)
        {
            Vector3 heroPos = GetHeroPosition();
            for (int i = 0; i < count; i++)
            {
                float angle = vertical ? 90f : (35f + i * (110f / Mathf.Max(1, count - 1)));
                float offsetX = (i - (count - 1) * 0.5f) * 3.1f;
                Vector3 pos = new Vector3(heroPos.x + offsetX, heroPos.y + 2f, 0f);
                CreateTelegraphedBeam(pos, angle, 28f, 0.65f, telegraph + i * 0.08f, 0.32f, color);
            }
        }

        /// <summary>4. Горизонтальные разрезы / алые нити на разной высоте.</summary>
        private void SpawnHorizontalSlashBarrage(int count, Color color, float telegraph)
        {
            Vector3 heroPos = GetHeroPosition();
            for (int i = 0; i < count; i++)
            {
                float offsetY = (i - (count - 1) * 0.5f) * 2.15f;
                Vector3 pos = new Vector3(heroPos.x, heroPos.y + offsetY, 0f);
                CreateTelegraphedBeam(pos, 0f, 28f, 0.55f, telegraph + i * 0.09f, 0.28f, color);
            }
        }

        /// <summary>5. Перекрёстная решётка (плюс или крест прямо на игроке).</summary>
        private void SpawnCrossGrid(Color color, float telegraph)
        {
            Vector3 heroPos = GetHeroPosition();
            float baseAngle = (_attackIndex % 2 == 0) ? 0f : 45f;
            CreateTelegraphedBeam(heroPos, baseAngle, 28f, 0.6f, telegraph, 0.34f, color);
            CreateTelegraphedBeam(heroPos, baseAngle + 90f, 28f, 0.6f, telegraph, 0.34f, color);
        }

        /// <summary>6. Кольцо нацеленных копий, замирающих вокруг игрока и пронзающих центр.</summary>
        private void SpawnAimedSpearTrap(int count, Color color, float telegraph)
        {
            Vector3 target = GetHeroPosition();
            float radius = 6.2f;
            float baseAngle = Time.time * 1.4f;

            for (int i = 0; i < count; i++)
            {
                float a = baseAngle + (Mathf.PI * 2f * i) / count;
                Vector3 pos = target + new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
                float deg = Mathf.Atan2(target.y - pos.y, target.x - pos.x) * Mathf.Rad2Deg;
                CreateTelegraphedBeam(pos, deg, 16f, 0.42f, telegraph, 0.28f, color);
            }
        }

        /// <summary>7. Вращающийся огненный/световой крест.</summary>
        private void SpawnRotatingLaserCross(Vector3 center, int arms, float length, float telegraph, float rotSpeedDeg, float duration, Color color)
        {
            GameObject root = new GameObject("NightmareLaserCross");
            root.transform.position = center;
            var cross = root.AddComponent<RotatingCrossBehaviour>();
            cross.Init(arms, length, 0.52f, telegraph, rotSpeedDeg, duration, color, GetDamage());
            TrackHazard(root);
        }

        /// <summary>8. Теневой фантом-копейщик, делающий телеграфированный рывок сквозь игрока.</summary>
        private void SpawnDashingPhantom(Color color)
        {
            Vector3 heroPos = GetHeroPosition();
            float side = Random.value > 0.5f ? 1f : -1f;
            Vector3 start = new Vector3(heroPos.x + side * 8.5f, heroPos.y + Random.Range(-0.8f, 1.4f), 0f);
            float angle = side > 0 ? 180f : 0f;

            // Сначала тонкая полоса-телеграф траектории рывка
            CreateTelegraphedBeam(new Vector3(heroPos.x, start.y, 0f), angle, 24f, 0.72f, 0.45f, 0.24f, color);

            // Затем сам стремительно пролетающий фантом
            GameObject phantom = new GameObject("NightmarePhantomDash");
            phantom.transform.position = start;
            phantom.layer = 17;

            var sr = phantom.AddComponent<SpriteRenderer>();
            sr.sprite = GetOrbSprite();
            sr.color = new Color(color.r, color.g, color.b, 0.95f);
            sr.sortingOrder = 55;
            phantom.transform.localScale = new Vector3(1.55f, 0.95f, 1f);

            var col = phantom.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.45f;

            var dmg = phantom.AddComponent<DamageHero>();
            dmg.damageDealt = GetDamage();
            dmg.hazardType = 1;

            var mover = phantom.AddComponent<PhantomDashBehaviour>();
            mover.Init(new Vector2(-side * 22f, 0f), 0.42f, 1.35f);
            TrackHazard(phantom);
        }

        // ==================== ПОСТРОЕНИЕ ЛУЧА ====================

        private void CreateTelegraphedBeam(Vector3 center, float angleDeg, float length, float width, float telegraph, float activeTime, Color color)
        {
            if (_activeHazards.Count > Mathf.Max(20, _settings.MaxActiveProjectiles + 14))
                return;

            GameObject beam = new GameObject("NightmareBeam");
            beam.transform.position = center;
            beam.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            beam.layer = 17;

            var sr = beam.AddComponent<SpriteRenderer>();
            sr.sprite = GetPixelSprite();
            sr.sortingOrder = 52;

            var col = beam.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1f, 1f);
            col.enabled = false;

            var dmg = beam.AddComponent<DamageHero>();
            dmg.damageDealt = GetDamage();
            dmg.hazardType = 1;

            var behaviour = beam.AddComponent<TelegraphedBeamBehaviour>();
            behaviour.Init(sr, col, length, width, telegraph, activeTime, color);
            TrackHazard(beam);
        }

        private void TrackHazard(GameObject go)
        {
            if (go != null) _activeHazards.Add(go);
        }

        private int GetDamage()
        {
            return _settings.InstantKillMode ? 99 : Mathf.Min(3, 1 + _settings.ExtraContactDamage);
        }

        private Vector3 GetHeroPosition()
        {
            return HeroController.instance != null ? HeroController.instance.transform.position : transform.position;
        }

        private bool IsGrimm() => _scenePrefix.Contains("GG_Grimm");
        private bool IsRadiance() => _scenePrefix.Contains("GG_Radiance");
        private bool IsPureVessel() => _scenePrefix.Contains("GG_Hollow_Knight");
        private bool IsHornet() => _scenePrefix.Contains("GG_Hornet");
        private bool IsMantis() => _scenePrefix.Contains("GG_Mantis_Lords");
        private bool IsDreamWarrior() => _scenePrefix.Contains("GG_Ghost_");

        private Color GetBossThemeColor()
        {
            if (IsGrimm()) return new Color(1.0f, 0.14f, 0.22f);
            if (IsRadiance()) return new Color(1.0f, 0.9f, 0.35f);
            if (IsPureVessel()) return new Color(0.68f, 0.38f, 1.0f);
            if (IsHornet()) return new Color(1.0f, 0.28f, 0.42f);
            if (IsMantis()) return new Color(0.25f, 1.0f, 0.78f);
            if (IsDreamWarrior()) return new Color(1.0f, 0.72f, 0.22f);
            return new Color(1.0f, 0.22f, 0.32f);
        }

        private void ApplyVisualTint(Color tint)
        {
            var tk2d = GetComponent<tk2dSprite>();
            if (tk2d != null)
            {
                tk2d.color = tint;
                return;
            }
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.color = tint;
            }
        }

        private void CleanupAll()
        {
            for (int i = 0; i < _activeHazards.Count; i++)
                if (_activeHazards[i] != null) Destroy(_activeHazards[i]);
            _activeHazards.Clear();
        }

        private void OnDestroy()
        {
            CleanupAll();
        }

        public static Sprite GetPixelSprite()
        {
            if (_pixelSprite != null) return _pixelSprite;
            Texture2D tex = new Texture2D(4, 4, TextureFormat.ARGB32, false);
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply();
            _pixelSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return _pixelSprite;
        }

        public static Sprite GetOrbSprite()
        {
            if (_orbSprite != null) return _orbSprite;
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                    if (dist <= 1f)
                    {
                        float alpha = dist < 0.7f ? 1f : Mathf.Clamp01((1f - dist) / 0.3f);
                        float core = dist < 0.42f ? 1f : 0.75f;
                        tex.SetPixel(x, y, new Color(core, core, core, alpha));
                    }
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            _orbSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            return _orbSprite;
        }
    }

    public class TelegraphedBeamBehaviour : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private BoxCollider2D _col;
        private float _length;
        private float _width;
        private float _telegraph;
        private float _activeTime;
        private Color _color;
        private float _timer;
        private bool _activated;

        public void Init(SpriteRenderer sr, BoxCollider2D col, float length, float width, float telegraph, float activeTime, Color color)
        {
            _sr = sr;
            _col = col;
            _length = length;
            _width = width;
            _telegraph = telegraph;
            _activeTime = activeTime;
            _color = color;

            transform.localScale = new Vector3(_length, Mathf.Max(0.09f, _width * 0.16f), 1f);
            _sr.color = new Color(_color.r, _color.g, _color.b, 0.38f);
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            if (!_activated)
            {
                // Пульсация предупреждающей линии
                float pulse = 0.28f + Mathf.PingPong(_timer * 6f, 0.25f);
                _sr.color = new Color(_color.r, _color.g, _color.b, pulse);

                if (_timer >= _telegraph)
                {
                    _activated = true;
                    _timer = 0f;
                    _col.enabled = true;
                    transform.localScale = new Vector3(_length, _width, 1f);
                    _sr.color = new Color(1f, 1f, 1f, 0.96f);
                }
            }
            else
            {
                float p = Mathf.Clamp01(_timer / _activeTime);
                _sr.color = Color.Lerp(Color.white, new Color(_color.r, _color.g, _color.b, 0.1f), p);
                transform.localScale = new Vector3(_length, _width * (1f - p * 0.72f), 1f);

                if (_timer >= _activeTime)
                {
                    Destroy(gameObject);
                }
            }
        }
    }

    public class RotatingCrossBehaviour : MonoBehaviour
    {
        private float _telegraph;
        private float _rotSpeed;
        private float _duration;
        private float _timer;
        private bool _active;
        private readonly List<SpriteRenderer> _srs = new List<SpriteRenderer>();
        private readonly List<BoxCollider2D> _cols = new List<BoxCollider2D>();
        private Color _color;
        private float _length;
        private float _width;

        public void Init(int arms, float length, float width, float telegraph, float rotSpeedDeg, float duration, Color color, int damage)
        {
            _length = length;
            _width = width;
            _telegraph = telegraph;
            _rotSpeed = rotSpeedDeg;
            _duration = duration;
            _color = color;

            for (int i = 0; i < arms; i++)
            {
                GameObject arm = new GameObject("CrossArm_" + i);
                arm.transform.SetParent(transform, false);
                arm.transform.localRotation = Quaternion.Euler(0f, 0f, (360f * i) / arms);
                arm.transform.localPosition = arm.transform.localRotation * new Vector3(length * 0.5f, 0f, 0f);
                arm.transform.localScale = new Vector3(length, width * 0.18f, 1f);
                arm.layer = 17;

                var sr = arm.AddComponent<SpriteRenderer>();
                sr.sprite = NightmareBossController.GetPixelSprite();
                sr.color = new Color(color.r, color.g, color.b, 0.35f);
                sr.sortingOrder = 53;

                var col = arm.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1f, 1f);
                col.enabled = false;

                var dmg = arm.AddComponent<DamageHero>();
                dmg.damageDealt = damage;
                dmg.hazardType = 1;

                _srs.Add(sr);
                _cols.Add(col);
            }
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            if (!_active)
            {
                if (_timer >= _telegraph)
                {
                    _active = true;
                    _timer = 0f;
                    for (int i = 0; i < _cols.Count; i++)
                    {
                        _cols[i].enabled = true;
                        _srs[i].color = new Color(_color.r, _color.g, _color.b, 0.94f);
                        _srs[i].transform.localScale = new Vector3(_length, _width, 1f);
                    }
                }
            }
            else
            {
                transform.Rotate(0f, 0f, _rotSpeed * Time.deltaTime);
                if (_timer >= _duration)
                {
                    Destroy(gameObject);
                }
            }
        }
    }

    public class PhantomDashBehaviour : MonoBehaviour
    {
        private Vector2 _velocity;
        private float _delay;
        private float _lifetime;
        private float _timer;

        public void Init(Vector2 velocity, float delay, float lifetime)
        {
            _velocity = velocity;
            _delay = delay;
            _lifetime = lifetime;
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            if (_timer >= _delay)
            {
                transform.position += (Vector3)(_velocity * Time.deltaTime);
            }
            if (_timer >= _delay + _lifetime)
            {
                Destroy(gameObject);
            }
        }
    }

    public class DelayedSequenceRunner : MonoBehaviour
    {
        private int _remaining;
        private float _interval;
        private float _timer;
        private System.Action _action;

        public void Init(int count, float interval, System.Action action)
        {
            _remaining = count;
            _interval = interval;
            _action = action;
            _timer = 0f;
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                _action?.Invoke();
                _remaining--;
                _timer = _interval;
                if (_remaining <= 0)
                    Destroy(gameObject);
            }
        }
    }
}
