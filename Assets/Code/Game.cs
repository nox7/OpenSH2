using System;

namespace Assets.Code
{
  /// <summary>Holds the configuration and simulation state for the current game.</summary>
  class Game
  {
    private static Game Instance = null;

    /// <summary>Creates the single game instance before the frontend loads.</summary>
    public static Game Initialize(string _version = "", string _filePath = "")
    {
      if (Instance != null)
      {
        throw new Exception("Already initialized Game instance.");
      }

      Instance = new Game();
      Instance.Configs = new ConfigValues();

      return Instance;
    }

    /// <summary>Returns the instance created during startup.</summary>
    public static Game GetInstance()
    {
      return Instance!;
    }

    /// <summary>Configuration shared by the frontend and campaign loader.</summary>
    public ConfigValues Configs { get; private set; }

    /// <summary>Current frontend or map lifecycle state.</summary>
    public GameState State { get; set; } = GameState.NONE;

    /// <summary>Clock shared by simulation systems.</summary>
    public Simulation.SimulationClock Simulation { get; } = new();

    /// <summary>Resource stores for the loaded map.</summary>
    public Simulation.Economy.EstateInventory Inventory { get; internal set; }

    /// <summary>AI controllers for the loaded map.</summary>
    public Stronghold2.MapLoading.S2MAiRuntime AI { get; internal set; }

    /// <summary>Pauses or resumes the simulation clock.</summary>
    public bool IsPaused
    {
      get => Simulation.IsPaused;
      set => Simulation.IsPaused = value;
    }

    /// <summary>Version and installation defaults used by the frontend.</summary>
    public class ConfigValues
    {
      /// <summary>Creates configuration values with defaults for omitted arguments.</summary>
      /// <param name="_version">Version shown in the frontend.</param>
      /// <param name="_filePath">Installation directory override.</param>
      public ConfigValues(string _version = "", string _filePath = "")
      {
        Version = _version == string.Empty ? Version : _version;
        GamePath = _filePath == string.Empty ? GamePath : _version;
      }

      /// <summary>Version displayed on the main menu.</summary>
      public string Version { get; private set; } = "0.1.0";

      /// <summary>Root directory for game files.</summary>
      public string GamePath { get; private set; } = "C:/Steam/steamapps/common/Stronghold 2";
    }
  }
}
