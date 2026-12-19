using System;
using System.Collections.Generic;
using Assets.Code.Simulation.Labor;
using Assets.Code.Stronghold2.AssetLoading;
using Assets.Code.Stronghold2.ModelRendering;
using Assets.Code.Stronghold2.S2MReader.Enums;
using Assets.Code.Stronghold2.S2MReader.Resources;
using UnityEngine;

namespace Assets.Code.UI.Hud
{
  /// <summary>One pixel per playable cell, with live resource and building coverage over ground heights.</summary>
  internal sealed class MinimapTerrain : IDisposable
  {
    private readonly S2MFile map;
    private readonly S2MBuildingOccupancy buildings;
    private readonly FoliageResources foliage;
    private readonly int[] cover;
    private readonly HashSet<int> standing = new();
    private readonly Color32[] pixels;
    private bool dirty;

    /// <summary>Row zero corresponds to the southern edge, as in the world at zero camera yaw.</summary>
    public Texture2D Texture { get; }

    /// <summary>Builds the initial terrain once and subscribes to changes in affected cells.</summary>
    public MinimapTerrain(
      S2MFile map,
      S2MBuildingOccupancy buildings,
      FoliageResources foliage
      )
    {
      this.map = map;
      this.buildings = buildings;
      this.foliage = foliage;

      int size = map.MapSize;
      cover = new int[size * size];
      pixels = new Color32[cover.Length];

      Texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
      {
        name = "Minimap terrain",
        filterMode = FilterMode.Bilinear,
        wrapMode = TextureWrapMode.Clamp
      };

      for (int z = 0; z < size; z++)
      {
        for (int x = 0; x < size; x++)
        {
          Refresh(x, z);
        }
      }

      foreach (var resource in foliage.All)
      {
        UpdateFoliage(resource);
      }

      Flush();
      buildings.FootprintChanged += UpdateBuilding;
      foliage.Changed += UpdateFoliage;
    }

    /// <summary>Combines any number of changes into a single upload per frame.</summary>
    public void Flush()
    {
      if (!dirty)
      {
        return;
      }

      Texture.SetPixels32(pixels);
      Texture.Apply(false, false);
      dirty = false;
    }

    /// <summary>Tracks standing trees once, including reserved trees. Overlapping bushes may share a pixel.</summary>
    private void UpdateFoliage(FoliageResource resource)
    {
      bool visible = resource.State is FoliageState.Available or FoliageState.Reserved;

      if (!(visible ? standing.Add(resource.Id) : standing.Remove(resource.Id)))
      {
        return;
      }

      int x = Mathf.FloorToInt(resource.Position.X);
      int z = Mathf.FloorToInt(resource.Position.Z);
      int side = resource.Bush ? 1 : 2;

      // Forest placements use the coarse two-cell grid. Shrubs use individual map cells.
      x = x / side * side;
      z = z / side * side;

      for (int row = Math.Max(0, z); row < Math.Min(map.MapSize, z + side); row++)
      {
        for (int column = Math.Max(0, x); column < Math.Min(map.MapSize, x + side); column++)
        {
          cover[row * map.MapSize + column] += visible ? 1 : -1;
          Refresh(column, row);
        }
      }
    }

    /// <summary>Reveals the underlying surface again when a building is removed.</summary>
    private void UpdateBuilding(S2MBuildingFootprint footprint)
    {
      for (int z = Math.Max(0, footprint.MinZ); z < Math.Min(map.MapSize, footprint.MaxZExclusive); z++)
      {
        for (int x = Math.Max(0, footprint.MinX); x < Math.Min(map.MapSize, footprint.MaxXExclusive); x++)
        {
          Refresh(x, z);
        }
      }
    }

    /// <summary>Composes actual occupancy, harvestable vegetation, water and ground in map coordinates.</summary>
    private void Refresh(int x, int z)
    {
      int index = z * map.MapSize + x;
      dirty = true;

      if (buildings.IsOccupied(x, z) || map.WallLayer?.GetCell(x, z).HasWall == true)
      {
        pixels[index] = new Color32(30, 25, 20, 255);
        return;
      }

      if (cover[index] > 0)
      {
        pixels[index] = new Color32(48, 80, 24, 255);
        return;
      }

      pixels[index] = map.WaterLayer?.GetWaterType(x, z) switch
      {
        S2MWaterType.Sea => new Color32(24, 56, 96, 255),
        S2MWaterType.River or S2MWaterType.Moat => new Color32(36, 80, 110, 255),
        S2MWaterType.PitchSwamp => new Color32(24, 80, 80, 255),
        _ => Ground(map.HeightLayer.Heights[index])
      };
    }

    /// <summary>Interpolates the lowland, hill and highland colors observed in saved radar previews.</summary>
    private static Color32 Ground(float height)
    {
      var low = new Color32(120, 120, 48, 255);
      var hill = new Color32(168, 144, 80, 255);
      var ridge = new Color32(228, 192, 148, 255);
      var high = new Color32(230, 216, 196, 255);

      if (height < 2048)
      {
        return Color32.Lerp(low, hill, height / 2048);
      }

      if (height < 5120)
      {
        return Color32.Lerp(hill, ridge, (height - 2048) / 3072);
      }

      return Color32.Lerp(ridge, high, (height - 5120) / 768);
    }

    /// <summary>Stops map events before the world and its buildings are torn down.</summary>
    public void Dispose()
    {
      buildings.FootprintChanged -= UpdateBuilding;
      foliage.Changed -= UpdateFoliage;
      UnityEngine.Object.Destroy(Texture);
    }
  }
}
