using System;

namespace Assets.Code
{
    class Game
    {
        private static Game Instance = null;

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

        public static Game GetInstance()
        {
            return Instance!;
        }

        public ConfigValues Configs { get; private set; }
        public GameState State { get; set; } = GameState.NONE;
        public Simulation.SimulationClock Simulation { get; } = new();
        public Simulation.Economy.EstateInventory Inventory { get; internal set; }
        public Stronghold2.MapLoading.S2MAiRuntime AI { get; internal set; }
        public bool IsPaused { get => Simulation.IsPaused; set => Simulation.IsPaused = value; }

        public class ConfigValues
        {
            /// <summary>
            /// @Nox is this _ syntax okay? Thought comes from the following, it makes seperating Constructor Input to Actual Fields & Properties. Its soley for more efficient typing because if you want a Ctor Paran you just type _ all of em in autocompletion
            /// </summary>
            /// <param name="_filePath"></param>
            public ConfigValues(string _version = "",string _filePath = "")
            {
                Version = _version == string.Empty ? Version : _version; 
                GamePath = _filePath == string.Empty ? GamePath : _version;
            }



            public string Version { get; private set; } = "0.1.0";
            public string GamePath { get; private set; } = "D:/Steam/steamapps/common/Stronghold 2";

        }

    }
}
