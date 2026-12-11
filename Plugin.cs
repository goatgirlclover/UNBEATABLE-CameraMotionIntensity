using BepInEx;
using BepInEx.Logging;
using BepInEx.Configuration;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace CameraMotionIntensity;

[BepInPlugin(Plugin.GUID, Plugin.Name, Plugin.Version)]
public class Plugin : BaseUnityPlugin {
    internal static new ManualLogSource Logger;
    internal static Harmony Harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
    
    public const string Name = "CameraMotionIntensity";
    public const string GUID = "party.goatpup.cameramotionintensity";
    public const string Version = "1.1.2";

    private void Awake() {
        Logger = base.Logger;
        Logger.LogInfo($"Plugin {GUID} is loaded!");
        CameraMotionIntensity.Config.BindSettings(Config);
        Harmony.PatchAll();
        CameraMotionIntensity.Config.CheckHitRotationPatch();
    }

    private void OnDestroy() { 
        Harmony.UnpatchSelf(); 
    }

    private void Update() {
        if (CameraMotionIntensity.Config.camFramerateIndependence.Value) {
            Patches.UpdateRhythmCamera(Rhythm.RhythmCamera.instance);
        }
    }
}

public static class Config {
    public static ConfigEntry<int> shakeIntensity;
    public static ConfigEntry<int> chromaticAbberationIntensity;

    public static ConfigEntry<int> offsetIntensity;
    public static ConfigEntry<int> offsetTimeMultiplier;

    public static ConfigEntry<int> zoomIntensity;
    public static ConfigEntry<int> zoomTimeMultiplier;

    public static ConfigEntry<int> rotationIntensity;
    public static ConfigEntry<int> rotationTimeMultiplier;

    public static ConfigEntry<bool> disableHitRotation;
    public static bool hitRotationPatched = true;
    
    public static ConfigEntry<bool> camFramerateIndependence;
    public static ConfigEntry<float> camTweenDuration;
    public static float camSpeed = 0.7f;

    public static ConfigEntry<int> vhsIntensity;

    public static void BindSettings(ConfigFile Config) {
        shakeIntensity = Config.Bind(
            "Settings",
            "Camera Shake Intensity",
            100,
            new ConfigDescription(
                "Camera shake intensity. 100% is the default intensity, while 0% disables camera shake entirely.",
                new AcceptableValueRange<int>(0, 200))
        );

        zoomIntensity = Config.Bind(
            "Settings",
            "Camera Zoom Intensity",
            100,
            new ConfigDescription(
                "Camera zoom intensity. 100% is the default intensity, while 0% disables camera zoom entirely.",
                new AcceptableValueRange<int>(0, 200))
        );

        zoomTimeMultiplier = Config.Bind(
            "Settings",
            "Camera Zoom Time Multiplier",
            100,
            new ConfigDescription(
                "How long it takes for the camera to zoom in and out. Lower is faster.",
                new AcceptableValueRange<int>(0, 200))
        );

        rotationIntensity = Config.Bind(
            "Settings",
            "Camera Rotation Intensity",
            100,
            new ConfigDescription(
                "Camera rotation intensity. 100% is the default intensity, while 0% disables camera rotation entirely.",
                new AcceptableValueRange<int>(0, 200))
        );

        rotationTimeMultiplier = Config.Bind(
            "Settings",
            "Camera Rotation Time Multiplier",
            100,
            new ConfigDescription(
                "How long it takes for the camera to rotate. Lower is faster.",
                new AcceptableValueRange<int>(0, 200))
        );

        offsetIntensity = Config.Bind(
            "Settings",
            "Camera Horz. Offset Intensity",
            100,
            new ConfigDescription(
                "Camera horizontal offset percentage. 100% is the default intensity, while 0% disables horizontal offset entirely.",
                new AcceptableValueRange<int>(0, 200))
        );

        offsetTimeMultiplier = Config.Bind(
            "Settings",
            "Camera Horz. Offset Time Multiplier",
            100,
            new ConfigDescription(
                "How long it takes for the camera to become offset. Lower is faster.",
                new AcceptableValueRange<int>(0, 200))
        );

        chromaticAbberationIntensity = Config.Bind(
            "Settings",
            "Chromatic Abberation Intensity",
            100,
            new ConfigDescription(
                "Camera chromatic abberation intensity. 100% is the default intensity, while 0% keeps chromatic abberation constant.",
                new AcceptableValueRange<int>(0, 200))
        );

        vhsIntensity = Config.Bind(
            "Settings",
            "Camera VHS Offset Intensity",
            100,
            new ConfigDescription(
                "Camera VHS effect offset intensity. Only applies if VHS effect is enabled in graphics settings. 100% is the default intensity.",
                new AcceptableValueRange<int>(0, 200))
        );

        disableHitRotation = Config.Bind(
            "Settings",
            "Disable Camera Rotation on Input",
            false,
            "Disable automatic camera rotation whenever inputting either lane. Enable to more closely mimic vanilla Reduced Camera Motion behavior."
        );
        disableHitRotation.SettingChanged += UpdateSettingsEvent;
        //CheckHitRotationPatch();

        camFramerateIndependence = Config.Bind(
            "Camera Speed",
            "Camera Framerate Independence",
            false,
            "Fixes camera speed changing depending on FPS. Depending on the FPS you're used to, enabling this setting will make the camera feel overall slower as a side effect."
        );

        camTweenDuration = Config.Bind(
            "Camera Speed",
            "Camera Tween Duration",
            0.7f,
            new ConfigDescription(
                "Requires Framerate-Independent Camera enabled. Adjusts how long it takes for the camera to move. Lower is faster. 0.7 is the vanilla value, but will likely feel slower than you're used to.",
                new AcceptableValueRange<float>(0.3f, 1f))
        );
        camTweenDuration.SettingChanged += UpdateSettingsEvent;
        UpdateCamSpeed();
    }

    public static void UpdateSettingsEvent(object sender, EventArgs args) { 
        UpdateCamSpeed();
        CheckHitRotationPatch();
    }

    public static void UpdateCamSpeed() {
        camSpeed = Config.camTweenDuration.Value; 
    }

    public static void CheckHitRotationPatch() {
        var methodInfoJump = typeof(Rhythm.RhythmBaseCharacter).GetMethod("Jump");
        var methodInfoAttack = typeof(Rhythm.RhythmBaseCharacter).GetMethod("Attack");
        var methodInfoAttackWide = typeof(Rhythm.RhythmBaseCharacter).GetMethod("AttackWide");
        var methodInfoPatch =  typeof(Patches).GetMethod("Transpiler");

        if (disableHitRotation.Value && !hitRotationPatched) {
            Plugin.Harmony.Patch(methodInfoJump, null, null, new HarmonyMethod(methodInfoPatch));
            Plugin.Harmony.Patch(methodInfoAttack, null, null, new HarmonyMethod(methodInfoPatch));
            Plugin.Harmony.Patch(methodInfoAttackWide, null, null, new HarmonyMethod(methodInfoPatch));
            hitRotationPatched = true;
            Plugin.Logger.LogInfo("Patched RhythmBaseCharacter (disabled hit rotation)");
        } else if (!disableHitRotation.Value && hitRotationPatched) {
            Plugin.Harmony.Unpatch(methodInfoJump, methodInfoPatch);
            Plugin.Harmony.Unpatch(methodInfoAttack, methodInfoPatch);
            Plugin.Harmony.Unpatch(methodInfoAttackWide, methodInfoPatch);
            hitRotationPatched = false;
            Plugin.Logger.LogInfo("Unpatched RhythmBaseCharacter (enabled hit rotation)");
        }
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
    static void OffsetPrefix(ref float amount, ref float time) {
        if (Config.offsetIntensity.Value != 100) {
            amount *= Config.offsetIntensity.Value / 100f;
        }

        if (Config.offsetTimeMultiplier.Value != 100) {
            time *= Config.offsetTimeMultiplier.Value / 100f;
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Rhythm.RhythmCamera), "ZoomOffset", new System.Type[] { typeof(float), typeof(float), typeof(bool) })]
    [HarmonyPatch(typeof(Rhythm.RhythmCamera), "SetZoomTarget", new System.Type[] { typeof(float), typeof(float) })]
    static void ZoomPrefix(ref float amount, ref float time) {
        if (Config.zoomIntensity.Value != 100) {
            amount *= Config.zoomIntensity.Value / 100f;
        }

        if (Config.zoomTimeMultiplier.Value != 100) {
            time *= Config.zoomTimeMultiplier.Value / 100f;
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Rhythm.RhythmCamera), "SetZoomOffset", new System.Type[] { typeof(float) })]
    static void ZoomPrefixAlt(ref float amount) {
        if (Config.zoomIntensity.Value != 100) {
            amount *= Config.zoomIntensity.Value / 100f;
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Rhythm.RhythmCamera), "RotOffset", new System.Type[] { typeof(float), typeof(float), typeof(bool) })]
    [HarmonyPatch(typeof(Rhythm.RhythmCamera), "SetRotTarget", new System.Type[] { typeof(float), typeof(float) })]
    static void RotPrefix(ref float amount, ref float time) {
        if (Config.rotationIntensity.Value != 100) {
            amount *= Config.rotationIntensity.Value / 100f;
        }

        if (Config.rotationTimeMultiplier.Value != 100) {
            time *= Config.rotationTimeMultiplier.Value / 100f;
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Rhythm.RhythmCamera), "SetRotOffset", new System.Type[] { typeof(float) })]
    static void RotPrefixAlt(ref float amount) {
        if (Config.rotationIntensity.Value != 100) {
            amount *= Config.rotationIntensity.Value / 100f;
        }
    }
    
    [HarmonyPrefix]
    [HarmonyPatch(typeof(Utilities.TweenableFloatContainer), "SetValue")]
    static void VHSPrefix(ref float value) {
        value *= Config.vhsIntensity.Value / 100f;
        if (value == 0f) { value = 0.001f; }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Utilities.TweenableFloatContainer), "TweenValue")]
    static void VHSPrefixTween(ref float start, ref float result) {
        start *= Config.vhsIntensity.Value / 100f;
        if (start == 0f) { start = 0.001f; }
        result *= Config.vhsIntensity.Value / 100f;
        if (result == 0f) { result = 0.001f; }
    }

    [HarmonyPatch]
    [HarmonyPatch(typeof(Rhythm.RhythmBaseCharacter), "Jump")]
    [HarmonyPatch(typeof(Rhythm.RhythmBaseCharacter), "Attack")]
    [HarmonyPatch(typeof(Rhythm.RhythmBaseCharacter), "AttackWide")]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
        var codes = instructions.ToList();
        var methodInfo = SymbolExtensions.GetMethodInfo(() => Rhythm.RhythmCamera.RotOffset(0, 0, false));
        for (var i = 0; i < codes.Count; i++) {
            if (codes[i].Calls(methodInfo)) {
                codes[i].opcode = OpCodes.Nop;
                codes[i - 1].opcode = OpCodes.Nop;
                codes[i - 2].opcode = OpCodes.Nop;
                codes[i - 3].opcode = OpCodes.Nop;
            }
        } 
        return codes.AsEnumerable();
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Rhythm.RhythmCamera), "FixedUpdate")]
    static bool SkipRhythmCameraFixedUpdate() {
        return !CameraMotionIntensity.Config.camFramerateIndependence.Value;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(Rhythm.RhythmCamera), "FixedUpdate")]
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void UpdateRhythmCamera(Rhythm.RhythmCamera __instance) {        
        IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
            var codes = instructions.ToList();
            
            for (var i = 0; i < codes.Count; i++) {
                if (codes[i].opcode == OpCodes.Ldc_R4) {
                    var value = codes[i].operand as float?;
                    if (value == 0.7f) {
                        codes.RemoveAt(i);
                        codes.Insert(i, CodeInstruction.LoadField(typeof(CameraMotionIntensity.Config), "camSpeed"));
                    }
                }
            } 

            return codes.AsEnumerable();
        }

        _ = Transpiler(null);
        return;
    }
    
}