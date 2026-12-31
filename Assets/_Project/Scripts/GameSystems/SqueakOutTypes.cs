using System;

#pragma warning disable UAL0010, UAL0013

namespace HamsterEscape.GameSystems
{
    public enum DeathId
    {
        PancakeProtocol = 0,     // #1 Flattened
        SoggyCollapse = 1,       // #2 Soggy Soup
        OrbitalSplat = 2,        // #3 Orbital Splat
        IntoTheVoid = 3,         // #4 Into the Void
        CrispyNugget = 4,        // #5 Crispy Kittu
        ForbiddenSnack = 5,      // #6 Forbidden Snack
        PopcornMode = 6,         // #7 Popcorn Mode
        StrawberrySmoothie = 7,  // #8 Strawberry Smoothie
        HeartAttack = 8,         // #9 Heart Attack
        Bookmark = 9,            // #10 Bookmarked
        ToxicSpill = 10,         // #11 Toxic Spill
        WindBlasted = 11         // #12 Wind Blasted
    }

    public enum DeathVfxKind
    {
        DustCrumbs = 0,
        WaterSplash = 1,
        BloodSplat = 2,
        VoidFade = 3,
        ElectricSparks = 4,
        CrumbsAndBlush = 5,
        SteamSoot = 6,
        BerrySplash = 7,
        ShockFreeze = 8,
        PaperCrumbs = 9,
        ToxicBubbles = 10,
        WindDust = 11
    }

    [Serializable]
    public readonly struct DeathInfo
    {
        public readonly DeathId Id;
        public readonly int Number;
        public readonly string ShortName;
        public readonly string StampTitle;
        public readonly string Subtitle;
        public readonly string ShaderName;
        public readonly DeathVfxKind VfxKind;
        public readonly float TotalSeconds;

        public DeathInfo(
            DeathId id, int number, string shortName, string stampTitle,
            string subtitle, string shaderName, DeathVfxKind vfxKind, float totalSeconds)
        {
            Id = id;
            Number = number;
            ShortName = shortName;
            StampTitle = stampTitle;
            Subtitle = subtitle;
            ShaderName = shaderName;
            VfxKind = vfxKind;
            TotalSeconds = totalSeconds;
        }
    }

    public static class DeathCatalog
    {
        public const int TotalDeaths = 12;

        // ShortName values stay stable so MAT_DFX_XX_<ShortName>.mat asset names never break.
        public static readonly DeathInfo[] All = new[]
        {
            new DeathInfo(DeathId.PancakeProtocol, 1, "Flattened", "DEATH #1: FLATTENED", "Squashed flat by a giant palm splat!", "Kittu/ComicSquashFlat", DeathVfxKind.BloodSplat, 2.3f),
            new DeathInfo(DeathId.SoggyCollapse, 2, "Soggy Soup", "DEATH #2: SOGGY SOUP", "Soaked soggy in the dripping puddle!", "Kittu/WetFurDarken", DeathVfxKind.WaterSplash, 2.2f),
            new DeathInfo(DeathId.OrbitalSplat, 3, "Orbital Splat", "DEATH #3: ORBITAL SPLAT", "Launched straight into spinning blades!", "Kittu/SmearStretchTrail", DeathVfxKind.BloodSplat, 2.2f),
            new DeathInfo(DeathId.IntoTheVoid, 4, "Into the Void", "DEATH #4: VACUUM VOID", "Sucked straight up the vacuum hose!", "Kittu/FadeToDepthFog", DeathVfxKind.VoidFade, 2.1f),
            new DeathInfo(DeathId.CrispyNugget, 5, "Crispy Kittu", "DEATH #5: CRISPY KITTU", "Zapped crispy by exposed live wires!", "Kittu/XRaySkeletonBlink", DeathVfxKind.ElectricSparks, 2.2f),
            new DeathInfo(DeathId.ForbiddenSnack, 6, "Forbidden Snack", "DEATH #6: GLUE BOARD", "Stuck solid on sticky amber glue!", "Kittu/CheekPuffThermal", DeathVfxKind.CrumbsAndBlush, 2.3f),
            new DeathInfo(DeathId.PopcornMode, 7, "Popcorn Mode", "DEATH #7: POPCORN MODE", "Toasted by the red-hot vent updraft!", "Kittu/CaramelToastRamp", DeathVfxKind.SteamSoot, 2.2f),
            new DeathInfo(DeathId.StrawberrySmoothie, 8, "Smoothie", "DEATH #8: SMOOTHIE", "Blended at max turbo pulse speed!", "Kittu/SwirlSilhouetteMask", DeathVfxKind.BerrySplash, 2.2f),
            new DeathInfo(DeathId.HeartAttack, 9, "Heart Attack", "DEATH #9: HEART ATTACK", "TV scare -> freeze -> BOOM! Bones!", "Kittu/FreezeOutlineHighContrast", DeathVfxKind.ShockFreeze, 2.4f),
            new DeathInfo(DeathId.Bookmark, 10, "Bookmarked", "DEATH #10: SNAP TRAPPED", "Snapped flat by the wooden mousetrap!", "Kittu/RibbonBookmarkProp", DeathVfxKind.PaperCrumbs, 2.2f),
            new DeathInfo(DeathId.ToxicSpill, 11, "Toxic Spill", "DEATH #11: TOXIC SPILL", "Glowed bright green and went limp!", "Kittu/ToxicGreenRim", DeathVfxKind.ToxicBubbles, 2.3f),
            new DeathInfo(DeathId.WindBlasted, 12, "Wind Blasted", "DEATH #12: WIND BLASTED", "Blown sideways like a dizzy pinwheel!", "Kittu/WindStretchSoot", DeathVfxKind.WindDust, 2.2f)
        };

        public static DeathInfo Get(DeathId id)
        {
            int idx = (int)id;
            return idx >= 0 && idx < All.Length ? All[idx] : All[0];
        }
    }
}
