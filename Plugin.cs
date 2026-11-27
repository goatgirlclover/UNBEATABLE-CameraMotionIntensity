using BepInEx;
using BepInEx.Logging;
using BepInEx.Configuration;
using HarmonyLib;
using System;

namespace CameraMotionIntensity;

[BepInPlugin(Plugin.GUID, Plugin.Name, Plugin.Version)]
public class Plugin : BaseUnityPlugin {
    internal static new ManualLogSource Logger;
    internal static Harmony Harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
    
    public const string Name = "CameraMotionIntensity";
    public const string GUID = "party.goatpup.cameramotionintensity";
    public const string Version = "1.0.1";

    private void Awake() {
        Logger = base.Logger;
        Logger.LogInfo($"Plugin {GUID} is loaded!");
        Harmony.PatchAll();
        CameraMotionIntensity.Config.BindSettings(Config);
    }

    private void OnDestroy() { 
        Harmony.UnpatchSelf(); 
    }
}

public static class Config {
    public static ConfigEntry<int> shakeIntensity;
    public static ConfigEntry<int> offsetIntensity;
    public static ConfigEntry<int> zoomIntensity;
    public static ConfigEntry<int> rotationIntensity;
    public static ConfigEntry<int> chromaticAbberationIntensity;
    public static ConfigEntry<bool> disableHitRotation;

    public static void BindSettings(ConfigFile Config) {
        shakeIntensity = Config.Bind(
            "Settings",
            "Camera Shake Intensity",
            100,
            new ConfigDescription(
                "Camera shake intensity multiplier.",
                new AcceptableValueRange<int>(0, 100))
        );

        zoomIntensity = Config.Bind(
            "Settings",
            "Camera Zoom Intensity",
            100,
            new ConfigDescription(
                "Camera zoom intensity multiplier.",
                new AcceptableValueRange<int>(0, 100))
        );

        rotationIntensity = Config.Bind(
            "Settings",
            "Camera Rotation Intensity",
            100,
            new ConfigDescription(
                "Camera rotation intensity multiplier.",
                new AcceptableValueRange<int>(0, 100))
        );

        offsetIntensity = Config.Bind(
            "Settings",
            "Camera Horz. Offset Intensity",
            100,
            new ConfigDescription(
                "Camera horizontal offset multiplier.",
                new AcceptableValueRange<int>(0, 100))
        );

        chromaticAbberationIntensity = Config.Bind(
            "Settings",
            "Chromatic Abberation Intensity",
            100,
            new ConfigDescription(
                "Camera chromatic abberation intensity multiplier.",
                new AcceptableValueRange<int>(0, 100))
        );

        disableHitRotation = Config.Bind(
            "Settings",
            "Disable Camera Rotation on Input",
            false,
            "Disable automatic camera rotation whenever inputting either lane. Enable to more closely mimic Reduced Camera Motion behavior."
        );
    }
}

[HarmonyPatch]
public static class Patches {
    [HarmonyPrefix]
    [HarmonyPatch(typeof(Rhythm.RhythmCamera), "Shake", new System.Type[] { typeof(float), typeof(float), typeof(float) })]
    static void ShakePrefix(ref float amount, ref float chromaticAbberationAmount) {
        if (Config.shakeIntensity.Value != 100) {
            amount *= Config.shakeIntensity.Value / 100f; 
        }

        if (Config.chromaticAbberationIntensity.Value != 100) {
            chromaticAbberationAmount = 
                0.015f * (1 - (Config.chromaticAbberationIntensity.Value / 100f)) 
                + chromaticAbberationAmount * (Config.chromaticAbberationIntensity.Value / 100f);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Rhythm.RhythmCamera), "HorizontalOffset", new System.Type[] { typeof(float), typeof(float), typeof(bool) })]
    static void OffsetPrefix(ref float amount) {
        if (Config.offsetIntensity.Value != 100) {
            amount *= Config.offsetIntensity.Value / 100f;
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Rhythm.RhythmCamera), "ZoomOffset", new System.Type[] { typeof(float), typeof(float), typeof(bool) })]
    [HarmonyPatch(typeof(Rhythm.RhythmCamera), "SetZoomOffset", new System.Type[] { typeof(float) })]
    [HarmonyPatch(typeof(Rhythm.RhythmCamera), "SetZoomTarget", new System.Type[] { typeof(float), typeof(float) })]
    static void ZoomPrefix(ref float amount) {
        if (Config.zoomIntensity.Value != 100) {
            amount *= Config.zoomIntensity.Value / 100f;
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Rhythm.RhythmCamera), "RotOffset", new System.Type[] { typeof(float), typeof(float), typeof(bool) })]
    [HarmonyPatch(typeof(Rhythm.RhythmCamera), "SetRotOffset", new System.Type[] { typeof(float) })]
    [HarmonyPatch(typeof(Rhythm.RhythmCamera), "SetRotTarget", new System.Type[] { typeof(float), typeof(float) })]
    static void RotPrefix(ref float amount) {
        if (Config.rotationIntensity.Value != 100) {
            amount *= Config.rotationIntensity.Value / 100f;
        }
    }

    // hacky but it works - i don't want to overstep with a full prefix, and doing this with IL transpilers looks like a headache... 
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Rhythm.RhythmBaseCharacter), "Jump")]
    static void CharacterJumpPrefix(Rhythm.RhythmBaseCharacter __instance) {
        if (Config.disableHitRotation.Value) {
            Rhythm.RhythmCamera.RotOffset(-0.5f, -0.05f, true);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Rhythm.RhythmBaseCharacter), "Attack")]
    static void CharacterAtkPrefix(Rhythm.RhythmBaseCharacter __instance) {
        if (Config.disableHitRotation.Value) {
            if (__instance.airborne) {
				Rhythm.RhythmCamera.RotOffset(-2f, -0.05f, true);
			} else {
				Rhythm.RhythmCamera.RotOffset(-0.5f, -0.05f, true);
			}
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Rhythm.RhythmBaseCharacter), "AttackWide")]
    static void CharacterAtkWPrefix(Rhythm.RhythmBaseCharacter __instance) {
        if (Config.disableHitRotation.Value) {
            Rhythm.RhythmCamera.RotOffset(-0.7f, -0.05f, true);
        }
    }
}