using System.Collections.Generic;

namespace Dawn
{
    /// <summary>게임 전역에서 접근하는 유일한 지점. GameDirector가 채운다.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Game
    {
        public static GameConfig Config;
        public static GameDirector Director;
        public static RunState Run;
        public static Arena Arena;
        public static TimeDirector Time;
        public static IGameInput Input;
        public static PlayerController Player;
        public static readonly List<Enemy> Enemies = new List<Enemy>();
        public static EnemySystem Horde;
        public static ProjectileSystem Projectiles;
        public static TelegraphSystem Telegraphs;
        public static HazardSystem Hazards;
        public static MagicSystem Magic;
        public static OrbSystem Orbs;
        public static CameraRig Camera;
        public static FxSystem Fx;
        public static ScreenFx Screen;
        public static SkyDirector Sky;
        public static AudioDirector Audio;
        public static GameUi Ui;

        public static FeelSettings Feel => Config.feel;

        public static void Clear()
        {
            Config = null;
            Director = null;
            Run = null;
            Arena = null;
            Time = null;
            Input = null;
            Player = null;
            Enemies.Clear();
            Horde = null;
            Projectiles = null;
            Telegraphs = null;
            Hazards = null;
            Magic = null;
            Orbs = null;
            Camera = null;
            Fx = null;
            Screen = null;
            Sky = null;
            Audio = null;
            Ui = null;
        }
    }
}
