using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace LaserbeesScythe;

/// <summary>
/// Vanilla ItemScythe timing (v1.22): swoosh at 0.75s, cut at 1.05s, and on the client the action
/// always runs 2.0s and cannot be cancelled by releasing the mouse. The "scythe" hit animation is a
/// 26 frame loop at speed 0.5 (1.733s), with the forward swing between frames 10 and 16 (0.67s-1.07s).
/// So after the cut the animation plays a back-swing plus the start of the next loop that does
/// nothing, and the player can't start a new swing until 2.0s have passed.
///
/// This mod:
///  - ends the action shortly after the cut once the mouse is released,
///  - while the mouse is held, ends each cycle after exactly one animation loop so the next one
///    starts in step with the animation,
///  - pins the hit animation's frame to the action timer so the blade always lands on the cut,
///  - scales the whole swing (timings and animation) by the "Tool mining speed" world setting.
/// All "vanilla seconds" below are at 100% tool speed.
/// </summary>
public static class ScytheTiming
{
    /// <summary>Vanilla cut time (ItemScythe.performActions).</summary>
    public const float CutTime = 1.05f;

    /// <summary>When the mouse has been released, end the action this long (vanilla seconds) after it started.</summary>
    public const float ReleaseEndTime = 1.2f;

    /// <summary>Fallback loop length in vanilla seconds: 26 frames at 30fps * 0.5 speed.</summary>
    public const float FallbackCycleTime = 26f / 15f;

    private static readonly string[] Suffixes = { "", "-fp", "-ifp" };

    /// <summary>Animation metadata objects whose speed we already multiplied, with the multiplier used.</summary>
    private static readonly Dictionary<AnimationMetaData, float> scaledMetas = new();
    private static readonly object metaLock = new();

    /// <summary>
    /// The world's "Tool mining speed" setting (25%-300%). Read from the world config so it is right on
    /// the client too; GlobalConstants.ToolMiningSpeedModifier is only set on the server.
    /// </summary>
    public static float SpeedMul(IWorldAccessor world)
    {
        float mul = GlobalConstants.ToolMiningSpeedModifier;
        string val = world?.Config?.GetAsString("toolMiningSpeed");
        if (!string.IsNullOrEmpty(val) && float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
        {
            mul = parsed;
        }
        return mul > 0.01f ? mul : 1f;
    }

    /// <summary>
    /// Speeds up/slows down the scythe hit animations (and their first person variants) by the tool
    /// speed setting. The metadata is shared by every player entity, so this is done once per object.
    /// </summary>
    public static void EnsureAnimSpeed(ItemSlot slot, EntityAgent byEntity)
    {
        if (byEntity is not EntityPlayer) return;
        string code = slot?.Itemstack?.Collectible?.GetHeldTpHitAnimation(slot, byEntity);
        var metas = byEntity.Properties?.Client?.AnimationsByMetaCode;
        if (string.IsNullOrEmpty(code) || metas == null) return;

        float mul = SpeedMul(byEntity.World);
        lock (metaLock)
        {
            foreach (string suffix in Suffixes)
            {
                if (!metas.TryGetValue(code + suffix, out AnimationMetaData meta) || meta == null) continue;
                scaledMetas.TryGetValue(meta, out float applied);
                if (applied == 0f) applied = 1f;
                if (Math.Abs(applied - mul) < 0.0001f) continue;
                meta.AnimationSpeed = meta.AnimationSpeed / applied * mul;
                scaledMetas[meta] = mul;
            }
        }
    }

    /// <summary>
    /// Returns the loop length in real seconds of the held hit animation, and pins every running copy
    /// of it (third person, first person, immersive first person) to the frame matching realSeconds.
    /// </summary>
    public static float SyncAnimation(ItemSlot slot, EntityAgent byEntity, float realSeconds, float speedMul)
    {
        float cycle = FallbackCycleTime / speedMul;
        if (byEntity is not EntityPlayer plr) return cycle;

        string code = slot?.Itemstack?.Collectible?.GetHeldTpHitAnimation(slot, byEntity);
        if (string.IsNullOrEmpty(code)) return cycle;

        // Loop length from the third person animation (its speed already includes the tool speed).
        RunningAnimation tp = plr.TpAnimManager?.Animator?.GetAnimationState(code);
        if (tp?.Animation != null && tp.meta != null)
        {
            float fps = 30f * tp.meta.GetCurrentAnimationSpeed(1f);
            if (fps > 0f) cycle = tp.Animation.QuantityFrames / fps;
        }

        IAnimationManager[] managers = { plr.AnimManager, plr.TpAnimManager, plr.SelfFpAnimManager };
        for (int m = 0; m < managers.Length; m++)
        {
            IAnimator animator = managers[m]?.Animator;
            if (animator == null) continue;
            bool seen = false;
            for (int k = 0; k < m; k++) if (managers[k]?.Animator == animator) seen = true;
            if (seen) continue;

            foreach (string suffix in Suffixes)
            {
                RunningAnimation anim = animator.GetAnimationState(code + suffix);
                if (anim == null || !anim.Active || !anim.Running || anim.Animation == null || anim.meta == null) continue;
                float fps = 30f * anim.meta.GetCurrentAnimationSpeed(1f);
                int frames = anim.Animation.QuantityFrames;
                if (fps <= 0f || frames <= 0) continue;
                float frame = realSeconds * fps;
                if (frame >= frames) frame %= frames;
                anim.CurrentFrame = Math.Max(0f, frame);
            }
        }
        return cycle;
    }
}

[HarmonyPatch(typeof(ItemScythe), nameof(ItemScythe.OnHeldAttackStart))]
public static class ItemScythe_OnHeldAttackStart_Patch
{
    public static void Prefix(ItemSlot slot, EntityAgent byEntity)
    {
        ScytheTiming.EnsureAnimSpeed(slot, byEntity);
    }
}

[HarmonyPatch(typeof(ItemScythe), nameof(ItemScythe.OnHeldAttackStep))]
public static class ItemScythe_OnHeldAttackStep_Patch
{
    [ThreadStatic] private static float realSeconds;
    [ThreadStatic] private static float speedMul;

    /// <summary>Vanilla code uses fixed times (0.75s sound, 1.05s cut), so feed it tool-speed-scaled time.</summary>
    public static void Prefix(ref float secondsPassed, EntityAgent byEntity)
    {
        realSeconds = secondsPassed;
        speedMul = ScytheTiming.SpeedMul(byEntity?.World);
        secondsPassed *= speedMul;
    }

    public static void Postfix(ItemSlot slot, EntityAgent byEntity, ref bool __result)
    {
        // Server keeps running until the client says stop (vanilla behaviour), so only change the client.
        if (byEntity?.World == null || byEntity.World.Side != EnumAppSide.Client) return;

        ScytheTiming.EnsureAnimSpeed(slot, byEntity);
        float cycle = ScytheTiming.SyncAnimation(slot, byEntity, realSeconds, speedMul);
        float releaseEnd = ScytheTiming.ReleaseEndTime / speedMul;
        bool held = byEntity.Controls.LeftMouseDown;

        if (!held && realSeconds >= releaseEnd)
        {
            __result = false;
            return;
        }
        // Holding: one cut per animation loop. Never end before the cut happened.
        __result = realSeconds < Math.Max(cycle, releaseEnd);
    }
}

[HarmonyPatch(typeof(ItemScythe), nameof(ItemScythe.OnHeldAttackStop))]
public static class ItemScythe_OnHeldAttackStop_Patch
{
    /// <summary>
    /// Scale time by tool speed like in OnHeldAttackStep. The client now stops soon after the cut, so if
    /// network jitter makes the server's timer land a bit short of the cut time when the stop arrives,
    /// still do the cut the client already showed.
    /// </summary>
    public static void Prefix(ref float secondsPassed, EntityAgent byEntity)
    {
        secondsPassed *= ScytheTiming.SpeedMul(byEntity?.World);
        if (byEntity?.World == null || byEntity.World.Side != EnumAppSide.Server) return;
        if (secondsPassed >= 0.9f && secondsPassed <= ScytheTiming.CutTime)
        {
            secondsPassed = ScytheTiming.CutTime + 0.01f;
        }
    }
}

/// <summary>
/// The extra blocks a cut takes (up to 5 in the 3x3x3 around the target) are, in vanilla, any block
/// the scythe can cut, so harvesting a ripe crop also kills nearby seedlings and mowing grass also
/// takes crops and reeds. While a scythe cut is being done, an extra block is only taken when it is
/// the same kind of plant as the one aimed at:
///  - crops: same crop type and same ripeness (ripe carrots only take ripe carrots),
///  - tall grass and frosted tall grass count as one kind,
///  - anything else (reeds, papyrus, tule, horsetail): same plant, e.g. cooper's reed on land or in water.
/// </summary>
public static class CropFilter
{
    [ThreadStatic] public static bool Active;
    [ThreadStatic] public static string TargetKind;

    /// <summary>True for a crop block (anything with crop properties) that hasn't reached its last growth stage.</summary>
    public static bool IsUnripeCrop(Block block)
    {
        if (block?.CropProps == null || block.Code == null) return false;
        if (!int.TryParse(block.LastCodePart(), out int stage)) return false;
        return stage < block.CropProps.GrowthStages;
    }

    /// <summary>A key that is equal for two blocks exactly when they count as the same kind of plant.</summary>
    public static string KindOf(Block block)
    {
        if (block?.Code == null) return null;
        string domain = block.Code.Domain;
        string[] parts = block.Code.Path.Split('-');
        string first = parts[0];

        if (block.CropProps != null)
        {
            // e.g. crop-carrot-7 -> crop-carrot. Keep every part but the growth stage.
            string type = parts.Length > 1 ? string.Join("-", parts, 0, parts.Length - 1) : first;
            return domain + ":" + type + (IsUnripeCrop(block) ? "|unripe" : "|ripe");
        }
        if (first == "tallgrass" || first == "frostedtallgrass") return "grass";
        string plant = parts.Length > 1 ? first + "-" + parts[1] : first;
        return domain + ":" + plant;
    }
}

/// <summary>
/// Turns the same-kind filter on for the duration of a scythe cut. Patches the vanilla cut
/// (ItemShears.OnBlockBrokenWith) plus any modded scythe that overrides it with a wider sweep, such as
/// VintageE's matter scythe. A depth counter keeps the filter on while an override calls the base.
/// </summary>
[HarmonyPatch]
public static class Scythe_OnBlockBrokenWith_Patch
{
    [ThreadStatic] private static int depth;

    /// <summary>Names of the scythe classes whose own cut override is covered, for the startup log.</summary>
    public static readonly List<string> CoveredOverrides = new();

    public static IEnumerable<MethodBase> TargetMethods()
    {
        // The vanilla cut, and ItemScythe.performActions which wraps every cut of every scythe
        // (including subclasses that override OnBlockBrokenWith with their own sweep).
        yield return AccessTools.Method(typeof(ItemShears), nameof(ItemShears.OnBlockBrokenWith));
        MethodInfo perform = AccessTools.Method(typeof(ItemScythe), "performActions");
        if (perform != null) yield return perform;

        // Belt and braces: modded scythes that override the cut (e.g. VintageE's matter scythe).
        // Found by reflection only, so nothing breaks when those mods aren't installed.
        CoveredOverrides.Clear();
        foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;
            try { types = asm.GetTypes(); }
            catch (ReflectionTypeLoadException e) { types = e.Types; }
            catch { continue; }
            foreach (Type t in types)
            {
                if (t == null || t == typeof(ItemScythe) || !typeof(ItemScythe).IsAssignableFrom(t)) continue;
                MethodInfo m = t.GetMethod(nameof(ItemShears.OnBlockBrokenWith), BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (m == null || m.IsAbstract) continue;
                CoveredOverrides.Add(t.FullName);
                yield return m;
            }
        }
    }

    public static void Prefix(object __instance, object[] __args, out bool __state)
    {
        __state = false;
        if (__instance is not ItemScythe scythe) return;
        BlockSelection blockSel = null;
        IWorldAccessor world = null;
        foreach (object arg in __args)
        {
            if (arg is BlockSelection bs) blockSel = bs;
            else if (arg is IWorldAccessor w) world = w;
            else if (arg is Entity e && world == null) world = e.World;
        }
        if (blockSel?.Position == null || world == null) return;
        if (depth == 0)
        {
            CropFilter.TargetKind = CropFilter.KindOf(world.BlockAccessor.GetBlock(blockSel.Position));
            CropFilter.Active = true;
        }
        depth++;
        __state = true;
    }

    public static void Finalizer(bool __state)
    {
        if (!__state) return;
        depth--;
        if (depth <= 0)
        {
            depth = 0;
            CropFilter.Active = false;
            CropFilter.TargetKind = null;
        }
    }
}

[HarmonyPatch(typeof(ItemScythe), nameof(ItemScythe.CanMultiBreak))]
public static class ItemScythe_CanMultiBreak_Patch
{
    public static void Postfix(Block block, ref bool __result)
    {
        if (__result && CropFilter.Active && CropFilter.KindOf(block) != CropFilter.TargetKind)
        {
            __result = false;
        }
    }
}
