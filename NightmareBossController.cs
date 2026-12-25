using System.Collections.Generic;
using UnityEngine;

namespace NightmarePantheon
{
    /// <summary>
    /// Android-оптимизированный контроллер босса для порта Team Spore:
    /// - переиспользование лимитированного пула снарядов (без лагов/GC на телефоне)
    /// - более крупный контрастный визуал сфер для маленького экрана
    /// - фазы ярости (66% и 33% HP), контратаки, метеоры и теневой клон
    /// </summary>
    public class NightmareBossController : MonoBehaviour
    {
        private HealthManager _hm;
        private ModSettings _settings;
        private BossProfile _profile;

        private int _maxHp;
        private int _lastHp;
        private int _phase = 1;

        private float _hazardTimer;
        private float _retaliationCooldown;
        private float _fsmRescanTimer = 0.75f;
        private bool _cloneSpawned;

        private static Sprite _orbSprite;
        private static Sprite _shardSprite;

        private readonly List<GameObject> _activeProjectiles = new List<GameObject>();
        private readonly List<GameObject> _spawnedClones = new List<GameObject>();

        public void Initialize(HealthManager hm, ModSettings settings, BossProfile profile)
        {
            _hm = hm;
            _settings = settings;
            _profile = profile;

            float hpScale = Mathf.Max(1.0f, _settings.HpMultiplier * (_profile.HpScale / 1.55f));
            _maxHp = Mathf.Max(100, Mathf.RoundToInt(_hm.hp * hpScale));
            _hm.hp = _maxHp;
            _lastHp = _maxHp;

            _hazardTimer = _profile.HazardInterval * 0.75f;

            // Патчим все FSM босса сразу при инициализации (без MonoMod детуров)
            FsmNightmarePatcher.PatchGameObjectHierarchy(gameObject, _settings, _profile);
            ApplyVisualTint(new Color(1.0f, 0.78f, 0.78f, 1.0f));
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

            // Периодически допатчиваем динамически создаваемые дочерние FSM (например, снаряды)
            _fsmRescanTimer -= Time.deltaTime;
            if (_fsmRescanTimer <= 0f)
            {
                _fsmRescanTimer = 1.25f;
                FsmNightmarePatcher.PatchGameObjectHierarchy(gameObject, _settings, _profile);
            }

            // Чистка уничтоженных объектов
            _activeProjectiles.RemoveAll(o => o == null);
            _spawnedClones.RemoveAll(o => o == null);

            // Фазы ярости
            float ratio = (float)_hm.hp / Mathf.Max(1, _maxHp);
            if (_settings.EnableEnragePhases)
            {
                if (_phase < 3 && ratio <= 0.33f)
                {
                    _phase = 3;
                    ApplyVisualTint(new Color(1.0f, 0.22f, 0.35f, 1.0f));
                    SpawnProjectileRing(_profile.RingProjectileCount + 4, 12.8f * _settings.ProjectileSpeedMultiplier, Color.magenta);
                    if (_settings.EnableShadowClones && _profile.AllowClone && !_cloneSpawned)
                        SpawnShadowClone();
                }
                else if (_phase < 2 && ratio <= 0.66f)
                {
                    _phase = 2;
                    ApplyVisualTint(new Color(1.0f, 0.45f, 0.45f, 1.0f));
                    SpawnProjectileRing(_profile.RingProjectileCount + 2, 11.0f * _settings.ProjectileSpeedMultiplier, new Color(1f, 0.15f, 0.2f));
                    if (_settings.EnableShadowClones && _profile.AllowClone && !_cloneSpawned && _settings.Preset != DifficultyPreset.Torment)
                        SpawnShadowClone();
                }
            }

            // Контратака при получении урона
            _retaliationCooldown -= Time.deltaTime;
            if (_settings.EnableRetaliationBursts && _hm.hp < _lastHp && _retaliationCooldown <= 0f)
            {
                _retaliationCooldown = _phase == 3 ? 0.65f : 1.0f;
                SpawnHomingBurst(_phase == 3 ? 3 : 2);
            }
            _lastHp = _hm.hp;

            // Периодический хаос на арене
            _hazardTimer -= Time.deltaTime;
            if (_hazardTimer <= 0f)
            {
                float speedScale = _phase == 3 ? 0.56f : (_phase == 2 ? 0.74f : 1.0f);
                _hazardTimer = Mathf.Max(0.55f, _profile.HazardInterval * speedScale / Mathf.Max(1f, _settings.SpeedMultiplier * 0.72f));
                TriggerArenaChaos();
            }
        }

        private bool CanSpawnProjectile()
        {
            return _activeProjectiles.Count < Mathf.Max(8, _settings.MaxActiveProjectiles);
        }

        private void TriggerArenaChaos()
        {
            if (!_settings.EnableBulletHell && !_settings.EnableArenaHazards) return;

            switch (_profile.Style)
            {
                case ChaosStyle.ProjectileStorm:
                    if (_settings.EnableBulletHell)
                        SpawnProjectileRing(_profile.RingProjectileCount + (_phase - 1) * 2, 10.0f * _settings.ProjectileSpeedMultiplier, new Color(1f, 0.15f, 0.3f));
                    break;

                case ChaosStyle.MeteorRain:
                    if (_settings.EnableArenaHazards)
                        SpawnMeteorRain(2 + _phase);
                    break;

                case ChaosStyle.DashFrenzy:
                    if (_settings.EnableBulletHell)
                        SpawnHomingBurst(2 + (_phase == 3 ? 1 : 0));
                    if (_settings.EnableArenaHazards && _phase >= 2)
                        SpawnMeteorRain(2);
                    break;

                case ChaosStyle.VoidPulse:
                    if (_settings.EnableBulletHell)
                        SpawnProjectileRing(_profile.RingProjectileCount, 9.0f * _settings.ProjectileSpeedMultiplier, new Color(0.75f, 0.15f, 1.0f));
                    if (_settings.EnableArenaHazards)
                        SpawnVoidShockwave();
                    break;

                case ChaosStyle.SwarmOverload:
                default:
                    if (_settings.EnableBulletHell)
                        SpawnProjectileRing(Mathf.Max(6, _profile.RingProjectileCount - 2), 9.5f * _settings.ProjectileSpeedMultiplier, new Color(1f, 0.38f, 0.1f));
                    if (_settings.EnableArenaHazards)
                        SpawnMeteorRain(2);
                    break;
            }
        }

        private void SpawnProjectileRing(int count, float speed, Color color)
        {
            Vector3 origin = transform.position;
            float phaseOffset = Time.time * 1.25f;

            for (int i = 0; i < count; i++)
            {
                if (!CanSpawnProjectile()) break;
                float angle = phaseOffset + (Mathf.PI * 2f * i) / count;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                CreateHazardProjectile(origin, dir * speed, color, 0.56f, 4.0f, false);
            }
        }

        private void SpawnHomingBurst(int count)
        {
            HeroController hero = HeroController.instance;
            if (hero == null) return;

            Vector3 origin = transform.position;
            Vector2 toHero = ((Vector2)(hero.transform.position - origin)).normalized;
            float baseAngle = Mathf.Atan2(toHero.y, toHero.x);
            float spread = 0.25f;

            for (int i = 0; i < count; i++)
            {
                if (!CanSpawnProjectile()) break;
                float offset = (i - (count - 1) * 0.5f) * spread;
                float a = baseAngle + offset;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float speed = 12.2f * _settings.ProjectileSpeedMultiplier;
                CreateHazardProjectile(origin, dir * speed, new Color(1f, 0.08f, 0.45f), 0.50f, 3.4f, _phase == 3);
            }
        }

        private void SpawnMeteorRain(int count)
        {
            HeroController hero = HeroController.instance;
            Vector3 center = hero != null ? hero.transform.position : transform.position;

            for (int i = 0; i < count; i++)
            {
                if (!CanSpawnProjectile()) break;
                float x = center.x + Random.Range(-7.0f, 7.0f);
                float y = center.y + Random.Range(9.0f, 13.0f);
                Vector2 vel = new Vector2(Random.Range(-1.2f, 1.2f), -11.8f * _settings.ProjectileSpeedMultiplier);
                CreateHazardProjectile(new Vector3(x, y, 0f), vel, new Color(1.0f, 0.22f, 0.1f), 0.62f, 3.0f, false, true);
            }
        }

        private void SpawnVoidShockwave()
        {
            if (!CanSpawnProjectile()) return;
            Vector3 origin = transform.position;
            CreateHazardProjectile(origin, Vector2.left * (10.5f * _settings.ProjectileSpeedMultiplier), new Color(0.65f, 0.1f, 1.0f), 0.78f, 3.5f, false);
            if (CanSpawnProjectile())
                CreateHazardProjectile(origin, Vector2.right * (10.5f * _settings.ProjectileSpeedMultiplier), new Color(0.65f, 0.1f, 1.0f), 0.78f, 3.5f, false);
        }

        private void SpawnShadowClone()
        {
            _cloneSpawned = true;
            GameObject clone = new GameObject("NightmareShadowClone_" + gameObject.name);
            clone.transform.position = transform.position + new Vector3(Random.Range(-3.2f, 3.2f), Random.Range(0.5f, 2.2f), 0f);
            clone.layer = 17;

            SpriteRenderer sr = clone.AddComponent<SpriteRenderer>();
            sr.sprite = GetOrCreateOrbSprite();
            sr.color = new Color(0.35f, 0.0f, 0.5f, 0.95f);
            sr.sortingOrder = 52;
            clone.transform.localScale = Vector3.one * 1.25f;

            CircleCollider2D col = clone.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.55f;

            DamageHero dmg = clone.AddComponent<DamageHero>();
            dmg.damageDealt = _settings.InstantKillMode ? 99 : Mathf.Min(3, 1 + _settings.ExtraContactDamage);
            dmg.hazardType = 1;

            ShadowCloneBehaviour behaviour = clone.AddComponent<ShadowCloneBehaviour>();
            behaviour.Init(transform, _settings);

            _spawnedClones.Add(clone);
        }

        private void CreateHazardProjectile(
            Vector3 position,
            Vector2 velocity,
            Color color,
            float scale,
            float lifetime,
            bool homing,
            bool isShard = false)
        {
            GameObject proj = new GameObject("NightmareHazard");
            proj.transform.position = position;
            proj.transform.localScale = Vector3.one * scale;
            proj.layer = 17;

            SpriteRenderer sr = proj.AddComponent<SpriteRenderer>();
            sr.sprite = isShard ? GetOrCreateShardSprite() : GetOrCreateOrbSprite();
            sr.color = color;
            sr.sortingOrder = 50;

            CircleCollider2D col = proj.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = isShard ? 0.36f : 0.42f;

            Rigidbody2D rb = proj.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.isKinematic = true;
            rb.velocity = velocity;

            DamageHero dmg = proj.AddComponent<DamageHero>();
            dmg.damageDealt = _settings.InstantKillMode ? 99 : Mathf.Min(3, 1 + _settings.ExtraContactDamage);
            dmg.hazardType = 1;

            NightmareProjectile projBehaviour = proj.AddComponent<NightmareProjectile>();
            projBehaviour.Init(rb, velocity, lifetime, homing);

            _activeProjectiles.Add(proj);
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
            for (int i = 0; i < _activeProjectiles.Count; i++)
                if (_activeProjectiles[i] != null) Destroy(_activeProjectiles[i]);
            _activeProjectiles.Clear();

            for (int i = 0; i < _spawnedClones.Count; i++)
                if (_spawnedClones[i] != null) Destroy(_spawnedClones[i]);
            _spawnedClones.Clear();
        }

        private void OnDestroy()
        {
            CleanupAll();
        }

        private static Sprite GetOrCreateOrbSprite()
        {
            if (_orbSprite != null) return _orbSprite;
            const int size = 32; // Меньшая текстура — экономия VRAM на Android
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
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            _orbSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            return _orbSprite;
        }

        private static Sprite GetOrCreateShardSprite()
        {
            if (_shardSprite != null) return _shardSprite;
            const int w = 16, h = 40;
            Texture2D tex = new Texture2D(w, h, TextureFormat.ARGB32, false);
            for (int y = 0; y < h; y++)
            {
                float progress = (float)y / (h - 1);
                float halfWidth = (w * 0.46f) * Mathf.Sin(progress * Mathf.PI);
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - (w - 1) * 0.5f);
                    tex.SetPixel(x, y, dx <= halfWidth ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            _shardSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            return _shardSprite;
        }
    }

    public class NightmareProjectile : MonoBehaviour
    {
        private Rigidbody2D _rb;
        private Vector2 _velocity;
        private float _life;
        private bool _homing;

        public void Init(Rigidbody2D rb, Vector2 velocity, float lifetime, bool homing)
        {
            _rb = rb;
            _velocity = velocity;
            _life = lifetime;
            _homing = homing;
        }

        private void Update()
        {
            _life -= Time.deltaTime;
            if (_life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (_homing && HeroController.instance != null && _rb != null)
            {
                Vector2 dir = ((Vector2)(HeroController.instance.transform.position - transform.position)).normalized;
                _velocity = Vector2.Lerp(_velocity, dir * _velocity.magnitude, Time.deltaTime * 2.1f);
                _rb.velocity = _velocity;
            }
        }
    }

    public class ShadowCloneBehaviour : MonoBehaviour
    {
        private Transform _owner;
        private ModSettings _settings;
        private float _pulseTimer = 1.6f;

        public void Init(Transform owner, ModSettings settings)
        {
            _owner = owner;
            _settings = settings;
        }

        private void Update()
        {
            if (_owner == null)
            {
                Destroy(gameObject);
                return;
            }

            HeroController hero = HeroController.instance;
            if (hero == null) return;

            float speed = 4.3f * Mathf.Clamp(_settings.SpeedMultiplier, 1f, 2.1f);
            Vector3 target = hero.transform.position;
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);

            float s = 1.15f + Mathf.Sin(Time.time * 8f) * 0.12f;
            transform.localScale = Vector3.one * s;

            _pulseTimer -= Time.deltaTime;
            if (_pulseTimer <= 0f)
            {
                _pulseTimer = Mathf.Max(1.2f, 2.3f / Mathf.Max(1f, _settings.SpeedMultiplier * 0.8f));
                transform.position += (target - transform.position).normalized * 1.9f;
            }
        }
    }
}
