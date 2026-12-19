using System;
using System.IO;
using Assets.Code.UI.Assets;
using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Code.UI.Hud
{
  /// <summary>Identifies the command group displayed on the parchment.</summary>
  internal enum CommandCategory
  {
    None,
    Castle,
    Siege,
    Town,
    Food,
    Industry,
    Crime
  }

  /// <summary>Connects the bottom-left command bar to the installed in-game atlas.</summary>
  internal sealed class CommandBar
  {
    private const float WIDTH = 872;
    private const float HEIGHT = 193;
    private Button selectedButton;

    /// <summary>The clicked category for this map. Hover never changes the selection.</summary>
    public CommandCategory ActiveCategory { get; private set; } = CommandCategory.None;

    /// <summary>Notifies command content providers when the player changes categories.</summary>
    public event Action<CommandCategory> CategoryChanged;

    /// <summary>Uses atlas regions directly so the frame and tabs share a single texture.</summary>
    public CommandBar(
      VisualElement bar,
      RuntimeUiAssets assets,
      string installation
      )
    {
      var atlas = assets.Load(Path.Combine(installation, "ui", "ingameui.tga"));

      if (atlas == null)
      {
        bar.style.display = DisplayStyle.None;
        return;
      }

      atlas.wrapMode = TextureWrapMode.Clamp;
      atlas.filterMode = FilterMode.Point;

      // Pixel regions are measured from the bottom left of the original 1024-square sheet.
      BindRegion(bar.Q<Image>("frame"), atlas, new Rect(0, 0, 278, HEIGHT));
      BindRegion(bar.Q<Image>("parchment"), atlas, new Rect(278, 0, 594, 137));

      // The frame already contains the gray icons. Only the colored overlays need separate UVs.
      void BindTab(
        string name,
        CommandCategory category,
        int x,
        int y
        )
      {
        var button = bar.Q<Button>(name);

        BindRegion(button.Q<Image>(), atlas, new Rect(x, y, 33, 27));
        button.clicked += () => Select(button, category);
      }

      BindTab("castle", CommandCategory.Castle, 81, 65);
      BindTab("siege", CommandCategory.Siege, 81, 37);
      BindTab("town", CommandCategory.Town, 81, 9);
      BindTab("food", CommandCategory.Food, 115, 65);
      BindTab("industry", CommandCategory.Industry, 115, 37);
      BindTab("crime", CommandCategory.Crime, 115, 9);

      bar.parent.RegisterCallback<GeometryChangedEvent>(evt => Fit(bar, evt.newRect.size));
      Fit(bar, bar.parent.contentRect.size);
    }

    /// <summary>Keeps one persistent highlight while leaving temporary hover styling to USS.</summary>
    private void Select(Button button, CommandCategory category)
    {
      if (ActiveCategory == category)
      {
        return;
      }

      selectedButton?.RemoveFromClassList("selected");
      selectedButton = button;
      selectedButton.AddToClassList("selected");

      ActiveCategory = category;
      CategoryChanged?.Invoke(category);
    }

    /// <summary>Maps native pixels to normalized texture coordinates without allocating a cropped texture.</summary>
    private static void BindRegion(
      Image image,
      Texture2D atlas,
      Rect region
      )
    {
      image.image = atlas;
      image.scaleMode = ScaleMode.StretchToFill;
      image.uv = new Rect(
        region.x / 1024f,
        region.y / 1024f,
        region.width / 1024f,
        region.height / 1024f
        );
    }

    /// <summary>Preserves native pixels unless a small viewport requires a uniform reduction.</summary>
    private static void Fit(VisualElement bar, Vector2 viewport)
    {
      if (viewport.x <= 0 || viewport.y <= 0)
      {
        return;
      }

      float scale = Mathf.Min(1, Mathf.Min(viewport.x / WIDTH, viewport.y / HEIGHT));
      bar.style.scale = new Scale(new Vector3(scale, scale, 1));
    }
  }
}
