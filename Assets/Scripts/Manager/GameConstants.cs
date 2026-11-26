namespace BlockClash
{
    public static class GameConstants
    {
        public static class Scenes
        {
            public const string MainMenu = "MainMenu";
            public const string GameScene = "GameScene";
        }

        public static class Storage
        {
            public const string LocalCacheFileName = "player_cloud_cache.json";
        }

        public static class Gameplay
        {
            public const int GridWidth = 8;
            public const int GridHeight = 8;
            public const int TotalGridCells = GridWidth * GridHeight;
            public const int SpawnSlotCount = 3;
            public const int ReviveClearSize = 4;
        }
    }
}
