using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using Comfort.Common;
using EFT;
using UnityEngine;

namespace BetterArmStamina
{
    [BepInPlugin("goatonabicycle.BetterArmStamina", "goatonabicycle-BetterArmStamina", "2.0.0")]
    public class Plugin : BasePlugin
    {
        private static Plugin _instance = null!;

        private ConfigEntry<bool> _enabled = null!;
        private ConfigEntry<float> _standing = null!;
        private ConfigEntry<float> _crouching = null!;
        private ConfigEntry<float> _prone = null!;
        private ConfigEntry<float> _mounted = null!;

        // True while this mod has changed the multiplier, so it is reset to 1 exactly once afterwards.
        private bool _applied;

        public override void Load()
        {
            _instance = this;
            _enabled = Config.Bind("1. General", "Mod Enabled", true, "Enable or disable the entire mod.");
            _standing = BindDrain("Standing ADS Drain", 100f, "while standing");
            _crouching = BindDrain("Crouching ADS Drain", 60f, "while crouching");
            _prone = BindDrain("Prone ADS Drain", 30f, "while prone");
            _mounted = BindDrain("Mounted ADS Drain", 30f, "while mounted or using a bipod");
            AddComponent<Updater>();
        }

        private ConfigEntry<float> BindDrain(string key, float defaultValue, string when)
        {
            var description = new ConfigDescription(
                $"Stamina drain when aiming down sights {when} (percentage, default {defaultValue}%).",
                new AcceptableValueRange<float>(0f, 200f));
            return Config.Bind("2. ADS Stamina Settings", key, defaultValue, description);
        }

        // BasePlugin is not a MonoBehaviour in BepInEx 6, so this component supplies the per-frame call.
        public class Updater : MonoBehaviour
        {
            public Updater(IntPtr pointer) : base(pointer) { }

            private void Update() => _instance.UpdateMultiplier();
        }

        private bool IsActive(Player player) => _enabled.Value && player.ProceduralWeaponAnimation?.IsAiming == true;

        // HandsStamina.Multiplier scales all arm stamina drain and regeneration. The game itself never changes it.
        private void UpdateMultiplier()
        {
            var player = Singleton<GameWorld>.Instance?.MainPlayer;
            if (player == null) return;

            bool aiming = IsActive(player);
            if (!aiming && !_applied) return;

            float target = aiming ? DrainPercent(player) / 100f : 1f;
            var stamina = player.Physical.HandsStamina;
            if (stamina.Multiplier != target)
            {
                stamina.Multiplier = target;
                Log.LogDebug($"Multiplier {target:F2} | Pose: {player.Pose} | Mounted: {player.MovementContext.InMountState}");
            }
            _applied = aiming;
        }

        private float DrainPercent(Player player)
        {
            // InMountState is set by MovementContext.EnterMountedState, which WeaponMountingComponent calls.
            if (player.MovementContext.InMountState) return _mounted.Value;

            return player.Pose switch
            {
                EPlayerPose.Prone => _prone.Value,
                EPlayerPose.Duck => _crouching.Value,
                _ => _standing.Value
            };
        }
    }
}
