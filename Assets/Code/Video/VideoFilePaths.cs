namespace Assets.Code.Video
{
  /// <summary>
  /// Paths to the original game's Bink video files
  /// </summary>
  internal static class VideoFilePaths
  {
    /// <summary>
    /// We will fix this soon.
    /// </summary>
    public static string FireflyLogo { get; private set; } = Game.GetInstance().Configs.GamePath + "/ui/frontend/firefly_logo.bik";
    public static string Intro { get; private set; } = Game.GetInstance().Configs.GamePath + "/ui/frontend/Stronghold2 FMV.bik";
    public static string MainMenuCurtainOpen { get; private set; } = Game.GetInstance().Configs.GamePath + "/ui/frontend/curtain_animation.bik";
    public static string MainMenuCurtainIdle { get; private set; } = Game.GetInstance().Configs.GamePath + "/ui/frontend/curtain_idle.bik";
    public static string MainMenuBackground { get; private set; } = Game.GetInstance().Configs.GamePath + "/ui/frontend/background.bik";
    public static string SeaWater { get; private set; } = Game.GetInstance().Configs.GamePath + "/terrain/river/sea.bik";
    public static string RiverWater { get; private set; } = Game.GetInstance().Configs.GamePath + "/terrain/river/river_full_.bik";
    public static string MoatWater { get; private set; } = Game.GetInstance().Configs.GamePath + "/terrain/river/moat.bik";

  }
}
