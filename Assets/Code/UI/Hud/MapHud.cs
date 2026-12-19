using System;
using Assets.Code.Player;
using Assets.Code.UI.Assets;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Assets.Code.UI.Hud
{
  /// <summary>Owns the map's screen-space panel and shares installed artwork across HUD components.</summary>
  internal sealed class MapHud : IDisposable
  {
    private readonly RuntimeUiAssets assets = new();
    private GameObject host;
    private PanelSettings panel;
    private WorldInputRouter input;
    private VisualElement root;

    /// <summary>Map-local category state and selection notifications for command panels.</summary>
    public CommandBar Commands { get; private set; }

    /// <summary>Live layers inside this map's command bar.</summary>
    public MinimapView Minimap { get; private set; }

    /// <summary>Mounts the HUD independently of the frontend document that closes after loading.</summary>
    public void Show(string installation, WorldInputRouter input)
    {
      // A child of Main would inherit the frontend UIDocument and disappear with it.
      host = new GameObject("Map HUD");
      panel = ScriptableObject.CreateInstance<PanelSettings>();
      panel.name = "OpenSH2 Map HUD";
      panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("OpenSH2/Hud/HudTheme");
      panel.scaleMode = PanelScaleMode.ConstantPixelSize;
      panel.sortingOrder = 100;

      var document = host.AddComponent<UIDocument>();
      document.panelSettings = panel;
      document.visualTreeAsset = Resources.Load<VisualTreeAsset>("OpenSH2/Hud/MapHud");

      root = document.rootVisualElement;
      root.pickingMode = PickingMode.Ignore;
      root.style.flexGrow = 1;

      this.input = input;
      input.Register(root);

      Commands = new CommandBar(
        root.Q("command-bar"),
        assets,
        installation
        );

      Minimap = host.AddComponent<MinimapView>();
    }

    /// <summary>Hides the old map immediately, including during a same-frame reload.</summary>
    public void Dispose()
    {
      input?.Unregister(root);
      input = null;
      root = null;
      Commands = null;

      if (Minimap != null)
      {
        Minimap.Release();
        Minimap = null;
      }

      if (host != null)
      {
        host.SetActive(false);
        Object.Destroy(host);
      }

      if (panel != null)
      {
        Object.Destroy(panel);
      }

      assets.Dispose();
    }
  }
}
