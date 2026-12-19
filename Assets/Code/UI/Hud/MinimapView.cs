using System;
using System.Collections.Generic;
using Assets.Code.Player;
using Assets.Code.Simulation.Labor;
using Assets.Code.Simulation.Population;
using Assets.Code.Stronghold2.ModelRendering;
using Assets.Code.Stronghold2.S2MReader.Resources;
using Assets.Code.Stronghold2.TerrainRendering;
using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Code.UI.Hud
{
  /// <summary>Draws a north-up tactical view after local camera movement and worker updates.</summary>
  [DefaultExecutionOrder(300)]
  internal sealed class MinimapView : MonoBehaviour
  {
    private const float MARKER_INTERVAL = 0.1f;
    private const int ZOOM_NOTCHES = 10;
    private const float MAX_ZOOM = 4;
    private float zoomLevel;
    private Image ground;
    private Rect view;
    private readonly List<int> units = new();
    private readonly Dictionary<int, Color32> estateColors = new();
    private MinimapTerrain terrain;
    private Transform world;
    private PlayerCameraController cameraControls;
    private S2MActorRenderer actors;
    private S2MPopulationController population;
    private S2MLiveryContext livery;
    private S2MTerrainSettings settings;
    private int size;
    private VisualElement slot;
    private VisualElement outline;
    private Texture2D markers;
    private Color32[] pixels;
    private Color32[] previous;
    private int width;
    private int height;
    private Rect lastOutline;
    private float lastHeading = float.NaN;
    private float nextUpdate;
    private bool linear;

    /// <summary>Connects the map's live data sources to the command bar without creating a second camera.</summary>
    public void Initialize(
      S2MFile map,
      Transform world,
      S2MTerrainSettings settings,
      PlayerCameraController cameraControls,
      FoliageResources foliage,
      S2MActorRenderer actors,
      S2MPopulationController population,
      S2MLiveryContext livery
      )
    {
      this.world = world;
      this.settings = settings;
      this.cameraControls = cameraControls;
      this.actors = actors;
      this.population = population;
      this.livery = livery;
      size = map.MapSize;
      linear = QualitySettings.activeColorSpace == ColorSpace.Linear;

      slot = GetComponent<UIDocument>().rootVisualElement.Q("minimap-slot");
      outline = slot.Q("minimap-camera");

      var buildings = S2MSceneryOcclusion.GetOrCreate(world, map);
      terrain = new MinimapTerrain(map, buildings, foliage);

      ground = slot.Q<Image>("minimap-terrain");
      ground.image = terrain.Texture;
      ground.scaleMode = ScaleMode.StretchToFill;

      foreach (var actor in map.Actors)
      {
        if (actor.OnMap && actors.HasActor(actor.Id) && IsUnit(actor))
        {
          units.Add(actor.Id);
        }
      }

      slot.RegisterCallback<GeometryChangedEvent>(Resize);
      slot.RegisterCallback<PointerDownEvent>(OnPointerDown);
      slot.RegisterCallback<WheelEvent>(OnWheel);
      ResizeMarkers(slot.contentRect.size);
    }

    /// <summary>Consumes wheel input over the minimap, including at both zoom limits.</summary>
    private void OnWheel(WheelEvent evt)
    {
      evt.StopPropagation();

      float notches = -evt.delta.y / WheelEvent.scrollDeltaPerTick;
      zoomLevel = Mathf.Clamp(zoomLevel + notches, 0, ZOOM_NOTCHES);
    }

    /// <summary>Inverts the displayed projection, ignoring clicks beyond the playable map.</summary>
    private void OnPointerDown(PointerDownEvent evt)
    {
      if (evt.button != 0 || markers == null || cameraControls == null)
      {
        return;
      }

      evt.StopPropagation();
      var local = evt.localPosition;
      var point = view.position + new Vector2(local.x / width, 1 - local.y / height) * view.width;

      if (point.x < 0 || point.x >= 1 || point.y < 0 || point.y >= 1)
      {
        return;
      }

      float x = settings.FlipX ? 1 - point.x : point.x;
      float z = settings.FlipZ ? 1 - point.y : point.y;
      var target = new Vector3(x, 0, z) * (size * settings.HorizontalCellSize);

      cameraControls.FocusOn(world.TransformPoint(target));
    }

    /// <summary>Moves the map under the centered camera box. The slot clips terrain and exposes black margins.</summary>
    private bool FollowCamera()
    {
      var center = MapPosition(world.InverseTransformPoint(cameraControls.Focus)) / size;
      float span = 1 / Mathf.Lerp(1, MAX_ZOOM, zoomLevel / ZOOM_NOTCHES);
      var next = new Rect(center.x - span * .5f, center.y - span * .5f, span, span);

      if (next == view)
      {
        return false;
      }

      view = next;
      float percent = 100 / span;

      ground.style.width = Length.Percent(percent);
      ground.style.height = Length.Percent(percent);
      ground.style.translate = new Translate(
        Length.Percent(-view.x * 100),
        Length.Percent((view.yMax - 1) * 100)
        );

      return true;
    }

    /// <summary>Projects map cells into the same bottom-left UV window used by the terrain image.</summary>
    private Vector2 Project(Vector2 point) => (point / size - view.position) / view.width;

    /// <summary>Soldier inheritance excludes lords and siege engines. Omit ambient animals and cart props.</summary>
    private static bool IsUnit(ActorPlacement actor)
    {
      return actor.IsSoldier || actor.Type is "Lord" or "Ballista" or "FireBallista" or "Mangonel"
        or "Mantlet" or "Trebuchet" or "Catapult" or "BatteringRam" or "SmallSiegeTower"
        or "LargeSiegeTower" or "CAT" or "BurningCart";
    }

    /// <summary>Sizes the overlay in panel pixels so a single dot remains visible on large maps.</summary>
    private void Resize(GeometryChangedEvent evt) => ResizeMarkers(evt.newRect.size);

    /// <summary>Reuses the overlay while the command bar scales with the viewport.</summary>
    private void ResizeMarkers(Vector2 bounds)
    {
      int newWidth = Mathf.RoundToInt(bounds.x);
      int newHeight = Mathf.RoundToInt(bounds.y);

      if (newWidth < 2 || newHeight < 2 || (newWidth == width && newHeight == height))
      {
        return;
      }

      if (markers != null)
      {
        Destroy(markers);
      }

      width = newWidth;
      height = newHeight;
      pixels = new Color32[width * height];
      previous = null;
      markers = new Texture2D(width, height, TextureFormat.RGBA32, false)
      {
        name = "Minimap units",
        filterMode = FilterMode.Point,
        wrapMode = TextureWrapMode.Clamp
      };

      var overlay = slot.Q<Image>("minimap-units");
      overlay.image = markers;
      overlay.scaleMode = ScaleMode.StretchToFill;

      FollowCamera();
      UpdateMarkers();
      UpdateOutline();
    }

    /// <summary>Reproject on camera movement and sample moving units at ten Hz while stationary.</summary>
    private void LateUpdate()
    {
      if (markers == null || cameraControls == null)
      {
        return;
      }

      terrain.Flush();
      bool moved = FollowCamera();
      UpdateOutline();

      if (moved || Time.unscaledTime >= nextUpdate)
      {
        UpdateMarkers();
      }
    }

    /// <summary>Converts a map-root local point back to serialized cell coordinates.</summary>
    private Vector2 MapPosition(Vector3 local)
    {
      float x = local.x / settings.HorizontalCellSize;
      float z = local.z / settings.HorizontalCellSize;

      return new Vector2(settings.FlipX ? size - x : x, settings.FlipZ ? size - z : z);
    }

    /// <summary>Approximates the visible ground area by a square centered on the terrain pivot.</summary>
    private void UpdateOutline()
    {
      var focus = cameraControls.Focus;
      var camera = cameraControls.ViewCamera;
      var forward = camera.transform.forward;

      // UI rotation is clockwise from map north. A turn can leave the bounds unchanged.
      var direction = world.InverseTransformVector(new Vector3(forward.x, 0, forward.z));
      float heading = Mathf.Atan2(
        settings.FlipX ? -direction.x : direction.x,
        settings.FlipZ ? -direction.z : direction.z
        ) * Mathf.Rad2Deg;

      if (heading != lastHeading)
      {
        lastHeading = heading;
        outline.style.rotate = new Rotate(Angle.Degrees(heading));
      }

      // At the pivot, vertical screen length on level ground grows as the camera tilts.
      float distance = Vector3.Distance(camera.transform.position, focus);
      float vertical = 2 * distance * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f);
      float pitch = Mathf.Max(.01f, -forward.y);
      float side = vertical * Mathf.Sqrt(camera.aspect / pitch);
      float mapWidth = world.TransformVector(Vector3.right * (settings.HorizontalCellSize * size)).magnitude;
      float extent = Mathf.Clamp(side / mapWidth * height / view.width, 3, Mathf.Min(width, height) - 2);
      var bounds = new Rect(
        (width - extent) * .5f,
        (height - extent) * .5f,
        extent,
        extent
        );

      if (bounds == lastOutline)
      {
        return;
      }

      lastOutline = bounds;
      outline.style.width = extent;
      outline.style.height = extent;
      outline.style.left = bounds.x;
      outline.style.top = bounds.y;
    }

    /// <summary>Converts shader-space livery colors to the sRGB UI texture.</summary>
    private Color32 DisplayColor(Color color) => linear ? color.gamma : color;

    /// <summary>Draws residents first so soldiers remain visible in busy settlements.</summary>
    private void UpdateMarkers()
    {
      nextUpdate = Time.unscaledTime + MARKER_INTERVAL;
      Array.Clear(pixels, 0, pixels.Length);
      estateColors.Clear();

      var territories = population.Territories;

      for (int i = 0; i < territories.Count; i++)
      {
        var residents = territories[i].Peasants;

        for (int j = 0; j < residents.Count; j++)
        {
          var resident = residents[j];

          if (resident.State is PeasantState.Unspawned or PeasantState.Removed)
          {
            continue;
          }

          if (!estateColors.TryGetValue(resident.EstateId, out var color))
          {
            color = DisplayColor(livery.ResolveEstate(resident.EstateId).Color);
            estateColors.Add(resident.EstateId, color);
          }

          Mark(resident.Position.X, resident.Position.Z, color);
        }
      }

      foreach (int id in units)
      {
        if (actors.TryGetVisibleActor(id, out var position, out var color))
        {
          var point = MapPosition(position);

          Mark(point.x, point.y, DisplayColor(color));
        }
      }

      // Most updates at this scale leave every dot in the same pixel.
      if (previous != null && System.Runtime.InteropServices.MemoryMarshal.AsBytes(pixels.AsSpan())
        .SequenceEqual(System.Runtime.InteropServices.MemoryMarshal.AsBytes(previous.AsSpan())))
      {
        return;
      }

      markers.SetPixels32(pixels);
      markers.Apply(false, false);
      previous ??= new Color32[pixels.Length];
      (previous, pixels) = (pixels, previous);
    }

    /// <summary>Stamps a two-pixel square, keeping edge units inside the playable rectangle.</summary>
    private void Mark(
      float x,
      float z,
      Color32 color
      )
    {
      var point = Project(new Vector2(x, z));

      if (point.x < 0 || point.y < 0 || point.x >= 1 || point.y >= 1)
      {
        return;
      }

      int column = Mathf.Clamp(Mathf.RoundToInt(point.x * width) - 1, 0, width - 2);
      int row = Mathf.Clamp(Mathf.RoundToInt(point.y * height) - 1, 0, height - 2);
      int index = row * width + column;

      pixels[index] = pixels[index + 1] = color;
      pixels[index + width] = pixels[index + width + 1] = color;
    }

    /// <summary>Disconnects the terrain and drops both runtime textures on map exit.</summary>
    public void Release()
    {
      slot?.UnregisterCallback<WheelEvent>(OnWheel);
      slot?.UnregisterCallback<GeometryChangedEvent>(Resize);
      slot?.UnregisterCallback<PointerDownEvent>(OnPointerDown);
      terrain?.Dispose();
      terrain = null;

      if (markers != null)
      {
        Destroy(markers);
        markers = null;
      }
    }

    /// <summary>Also handles teardown outside normal map cleanup.</summary>
    private void OnDestroy() => Release();
  }
}
