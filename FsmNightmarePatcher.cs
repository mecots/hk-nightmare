using System;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace NightmarePantheon
{
    /// <summary>
    /// Android-безопасный патчер PlayMaker FSM (без MonoMod On.PlayMakerFSM детуров,
    /// чтобы гарантированно не крашить порт Team Spore на arm64-v8a / armeabi-v7a).
    /// </summary>
    public static class FsmNightmarePatcher
    {
        private static readonly HashSet<int> PatchedFsms = new HashSet<int>();

        public static void ClearCache()
        {
            PatchedFsms.Clear();
        }

        public static void PatchGameObjectHierarchy(GameObject root, ModSettings settings, BossProfile profile)
        {
            if (root == null || !settings.Enabled) return;

            PlayMakerFSM[] fsms = root.GetComponentsInChildren<PlayMakerFSM>(true);
            for (int i = 0; i < fsms.Length; i++)
            {
                PatchFsm(fsms[i], settings, profile);
            }
        }

        public static void PatchFsm(PlayMakerFSM fsm, ModSettings settings, BossProfile profile)
        {
            if (fsm == null || fsm.Fsm == null || !settings.Enabled) return;

            int id = fsm.GetInstanceID();
            if (PatchedFsms.Contains(id)) return;

            GameObject go = fsm.gameObject;
            if (go == null) return;
            if (go.CompareTag("Player") || go.name == "Knight" || go.name.Contains("Camera") ||
                go.name.Contains("HUD") || go.name.Contains("Prompt") || go.name.Contains("Door"))
            {
                return;
            }

            bool isBossLike = go.GetComponent<HealthManager>() != null ||
                              go.GetComponent<DamageHero>() != null ||
                              go.layer == 11 ||
                              go.layer == 17 ||
                              fsm.FsmName.IndexOf("Control", StringComparison.OrdinalIgnoreCase) >= 0 ||
                              fsm.FsmName.IndexOf("Attack", StringComparison.OrdinalIgnoreCase) >= 0 ||
                              fsm.FsmName.IndexOf("Stun", StringComparison.OrdinalIgnoreCase) >= 0 ||
                              fsm.FsmName.IndexOf("Phase", StringComparison.OrdinalIgnoreCase) >= 0 ||
                              fsm.FsmName.IndexOf("Choice", StringComparison.OrdinalIgnoreCase) >= 0;

            if (!isBossLike) return;

            PatchedFsms.Add(id);

            float speedFactor = Mathf.Max(1.0f, settings.SpeedMultiplier * (profile.SpeedScale / 1.55f));
            float projFactor = Mathf.Max(1.0f, settings.ProjectileSpeedMultiplier * (profile.SpeedScale / 1.55f));
            float timerScale = 1f / speedFactor;

            FsmState[] states = fsm.FsmStates;
            if (states == null) return;

            for (int s = 0; s < states.Length; s++)
            {
                FsmState state = states[s];
                if (state?.Actions == null) continue;

                string stateName = state.Name ?? string.Empty;
                bool isStunState = stateName.IndexOf("Stun", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   stateName.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   stateName.IndexOf("Recover", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   stateName.IndexOf("Rest", StringComparison.OrdinalIgnoreCase) >= 0;

                float stateTimerScale = isStunState
                    ? Mathf.Max(0.2f, timerScale * 0.65f)
                    : Mathf.Max(0.28f, timerScale);

                FsmStateAction[] actions = state.Actions;
                for (int a = 0; a < actions.Length; a++)
                {
                    FsmStateAction action = actions[a];
                    if (action == null) continue;

                    if (action is Wait wait && wait.time != null && !wait.time.UseVariable)
                    {
                        if (wait.time.Value > 0.08f)
                            wait.time.Value = Mathf.Max(0.05f, wait.time.Value * stateTimerScale);
                    }
                    else if (action is WaitRandom waitRandom)
                    {
                        if (waitRandom.timeMin != null && !waitRandom.timeMin.UseVariable && waitRandom.timeMin.Value > 0.08f)
                            waitRandom.timeMin.Value = Mathf.Max(0.05f, waitRandom.timeMin.Value * stateTimerScale);
                        if (waitRandom.timeMax != null && !waitRandom.timeMax.UseVariable && waitRandom.timeMax.Value > 0.08f)
                            waitRandom.timeMax.Value = Mathf.Max(0.08f, waitRandom.timeMax.Value * stateTimerScale);
                    }
                    else if (action is SetVelocity2d vel2d)
                    {
                        float boost = Mathf.Min(go.GetComponent<HealthManager>() != null ? speedFactor : projFactor, 2.15f);
                        if (vel2d.x != null && !vel2d.x.UseVariable) vel2d.x.Value *= boost;
                        if (vel2d.y != null && !vel2d.y.UseVariable) vel2d.y.Value *= boost;
                    }
                    else if (action is SetVelocityAsAngle velAngle)
                    {
                        float boost = Mathf.Min(go.GetComponent<HealthManager>() != null ? speedFactor : projFactor, 2.2f);
                        if (velAngle.speed != null && !velAngle.speed.UseVariable)
                            velAngle.speed.Value *= boost;
                    }
                    else if (action is FlingObjectsFromGlobalPool fling)
                    {
                        if (fling.speedMin != null && !fling.speedMin.UseVariable) fling.speedMin.Value *= 1.3f;
                        if (fling.speedMax != null && !fling.speedMax.UseVariable) fling.speedMax.Value *= 1.4f;
                        if (settings.EnableBulletHell)
                        {
                            if (fling.spawnMin != null && !fling.spawnMin.UseVariable && fling.spawnMin.Value > 0 && fling.spawnMin.Value < 10)
                                fling.spawnMin.Value += 2;
                            if (fling.spawnMax != null && !fling.spawnMax.UseVariable && fling.spawnMax.Value > 0 && fling.spawnMax.Value < 12)
                                fling.spawnMax.Value += 2;
                        }
                    }
                }
            }

            DamageHero dmg = go.GetComponent<DamageHero>();
            if (dmg != null)
            {
                if (settings.InstantKillMode)
                    dmg.damageDealt = 99;
                else if (settings.ExtraContactDamage > 0)
                    dmg.damageDealt = Mathf.Min(4, dmg.damageDealt + settings.ExtraContactDamage);
            }
        }
    }
}
