using System;

#pragma warning disable UAL0010, UAL0013

namespace HamsterEscape.GameSystems
{
    public enum GameAct
    {
        Act1SunnyBoxTown = 0,
        Act2SoggyCrawlspace = 1,
        Act3GiantsKitchen = 2,
        Act4GreatLaunchEnding = 3
    }

    public enum DeathId
    {
        PancakeProtocol = 0,
        SoggyCollapse = 1,
        OrbitalSplat = 2,
        SplinterChoke = 3,
        StrawberrySmoothie = 4,
        IntoTheVoid = 5,
        CrispyNugget = 6,
        PopcornMode = 7,
        ForbiddenSnack = 8,
        HeartAttack = 9,
        Bookmark = 10
    }

    [Serializable]
    public readonly struct DeathInfo
    {
        public readonly DeathId Id;
        public readonly int Number;
        public readonly string StampTitle;
        public readonly string Subtitle;
        public readonly bool UsePancakeSwap;
        public readonly bool UseBloodBurst;
        public readonly bool UseSootBurst;
        public readonly int ActNumber;

        public DeathInfo(
            DeathId id, int number, string stampTitle, string subtitle,
            bool usePancakeSwap, bool useBloodBurst, bool useSootBurst, int actNumber)
        {
            Id = id;
            Number = number;
            StampTitle = stampTitle;
            Subtitle = subtitle;
            UsePancakeSwap = usePancakeSwap;
            UseBloodBurst = useBloodBurst;
            UseSootBurst = useSootBurst;
            ActNumber = actNumber;
        }
    }

    public static class DeathCatalog
    {
        public const int TotalDeaths = 11;

        public static readonly DeathInfo[] All = new[]
        {
            new DeathInfo(DeathId.PancakeProtocol, 1, "DEATH #1: PANCAKE PROTOCOL", "Folded. Literally.", true, true, false, 1),
            new DeathInfo(DeathId.SoggyCollapse, 2, "DEATH #2: DROWNED", "Pulled under the dripping leak.", false, false, false, 2),
            new DeathInfo(DeathId.OrbitalSplat, 3, "DEATH #3: ORBITAL SPLAT", "Aimed for the stars. Hit the fan.", true, true, false, 3),
            new DeathInfo(DeathId.SplinterChoke, 4, "DEATH #4: SPLINTERED", "Should have checked the label.", true, true, false, 4),
            new DeathInfo(DeathId.StrawberrySmoothie, 5, "DEATH #5: STRAWBERRY SMOOTHIE", "At least Kittu is delicious.", true, true, false, 9),
            new DeathInfo(DeathId.IntoTheVoid, 6, "DEATH #6: INTO THE VOID", "Tell the sunflower seeds I loved them.", true, true, true, 5),
            new DeathInfo(DeathId.CrispyNugget, 7, "DEATH #7: CRISPY KITTU", "Extra crunchy.", true, true, true, 6),
            new DeathInfo(DeathId.PopcornMode, 8, "DEATH #8: POPCORN MODE", "Best served warm.", true, true, true, 7),
            new DeathInfo(DeathId.ForbiddenSnack, 9, "DEATH #9: FORBIDDEN SNACK", "Worth it? No.", true, true, false, 8),
            new DeathInfo(DeathId.HeartAttack, 10, "DEATH #10: HEART ATTACK", "Literally died of vibes.", true, true, false, 10),
            new DeathInfo(DeathId.Bookmark, 11, "DEATH #11: BOOKMARK", "Saved your place on page 412.", true, true, false, 11)
        };

        public static DeathInfo Get(DeathId id)
        {
            int idx = (int)id;
            return idx >= 0 && idx < All.Length ? All[idx] : All[0];
        }
    }
}
