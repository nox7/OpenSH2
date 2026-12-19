using System.IO;
using Assets.Code.UI.Assets;
using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Code.UI.Hud
{
  /// <summary>Connects the bottom-left command bar to the installed in-game atlas.</summary>
  internal static class CommandBar
  {
    private const float WIDTH = 872;
    private const float HEIGHT = 193;

    /// <summary>Uses atlas regions directly so the frame and tab share a single texture.</summary>
    public static void Bind(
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
      BindRegion(bar.Q<Image>("selected-tab"), atlas, new Rect(115, 37, 33, 27));

      bar.parent.RegisterCallback<GeometryChangedEvent>(evt => Fit(bar, evt.newRect.size));
      Fit(bar, bar.parent.contentRect.size);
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
