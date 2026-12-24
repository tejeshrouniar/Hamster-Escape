namespace HamsterEscape
{
    public enum GameState
    {
        Playing,
        Paused,
        Respawning,
        Completing,
        Completed
    }

    public enum SfxId
    {
        Jump,
        Land,
        Seed,
        Key,
        Checkpoint,
        Plate,
        Gate,
        Hazard,
        Respawn,
        Unlock,
        Complete,
        UiClick,
        Pause
    }

    /// <summary>
    /// Single source of truth for the asset slot keys used by the placeholder art,
    /// supplied-art sync tool and docs/ASSET_MANIFEST.md.
    /// </summary>
    public static class AssetKeys
    {
        // Player animation slots (frame sequences)
        public const string HamsterIdle = "hamster_idle";
        public const string HamsterRun = "hamster_run";
        public const string HamsterJump = "hamster_jump";
        public const string HamsterFall = "hamster_fall";
        public const string HamsterHurt = "hamster_hurt";

        // World art slots
        public const string CageOpen = "cage_open";
        public const string Seed = "seed";
        public const string Key = "key";
        public const string TilePlatform = "tile_platform";
        public const string BgLiving = "bg_living";
        public const string BgHallway = "bg_hallway";
        public const string BgKitchen = "bg_kitchen";
        public const string PlateUp = "plate_up";
        public const string PlateDown = "plate_down";
        public const string Gate = "gate";
        public const string WeightCheese = "weight_cheese";
        public const string CheckpointOff = "checkpoint_off";
        public const string CheckpointOn = "checkpoint_on";
        public const string HazardStrip = "hazard_strip";
        public const string ExitDoorClosed = "exit_door_closed";
        public const string ExitDoorOpen = "exit_door_open";

        // HUD icon slots
        public const string IconSeed = "icon_seed";
        public const string IconKey = "icon_key";

        public static readonly string[] AllSpriteKeys =
        {
            HamsterIdle, HamsterRun, HamsterJump, HamsterFall, HamsterHurt,
            CageOpen, Seed, Key, TilePlatform,
            BgLiving, BgHallway, BgKitchen,
            PlateUp, PlateDown, Gate, WeightCheese,
            CheckpointOff, CheckpointOn, HazardStrip,
            ExitDoorClosed, ExitDoorOpen,
            IconSeed, IconKey
        };

        /// <summary>Slots that expect multiple frames (key_00.png, key_01.png, ...).</summary>
        public static readonly string[] MultiFrameSpriteKeys =
        {
            HamsterIdle, HamsterRun, HamsterJump, HamsterFall, HamsterHurt,
            Seed, Key
        };

        public static readonly SfxId[] AllSfx = (SfxId[])System.Enum.GetValues(typeof(SfxId));

        public static string Sfx(SfxId id)
        {
            return "sfx_" + id.ToString().ToLowerInvariant();
        }
    }
}
