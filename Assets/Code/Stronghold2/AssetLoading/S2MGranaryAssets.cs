using System;
using System.Collections.Generic;
using Assets.Code.Simulation.Economy;

namespace Assets.Code.Stronghold2.AssetLoading
{
  /// <summary>Sets the stock levels that fill each display without limiting storage.</summary>
  [Serializable]
  public sealed class S2MGranaryVisualSettings
  {
    /// <summary>Enables the food renderer when the map loads.</summary>
    public bool Enabled = true;

    /// <summary>Stock needed to fill the apple baskets.</summary>
    public int ApplesAtFull = 48;

    /// <summary>Stock needed to fill the bread shelves.</summary>
    public int BreadAtFull = 90;

    /// <summary>Stock needed to fill the cheese shelves.</summary>
    public int CheeseAtFull = 48;

    /// <summary>Stock needed to fill the meat hooks.</summary>
    public int MeatAtFull = 66;

    /// <summary>Rejects thresholds that cannot represent a positive stock level.</summary>
    public void Validate()
    {
      if (ApplesAtFull < 1 || BreadAtFull < 1 || CheeseAtFull < 1 || MeatAtFull < 1)
      {
        throw new ArgumentOutOfRangeException(nameof(S2MGranaryVisualSettings));
      }
    }

    /// <summary>Returns the stock level that fills every slot for this food.</summary>
    public int FullAt(Goods goods) => goods switch
    {
      Goods.Apples => ApplesAtFull,
      Goods.Bread => BreadAtFull,
      Goods.Cheese => CheeseAtFull,
      Goods.Meat => MeatAtFull,
      _ => throw new ArgumentOutOfRangeException(nameof(goods))
    };
  }

  /// <summary>Original granary display variants, independent of stockpile/pantry cart art.</summary>
  public sealed class S2MGranaryAssets
  {
    /// <summary>Defines the shared ordering of food models and cached counts.</summary>
    public static readonly Goods[] Foods =
    {
      Goods.Apples,
      Goods.Bread,
      Goods.Cheese,
      Goods.Meat
    };

    /// <summary>Indexes the loaded food variants by their native paths.</summary>
    public readonly Dictionary<string, Granny2ModelData> Models = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Returns the largest stack represented by a single model.</summary>
    public static int PerSlot(Goods food) => food switch
    {
      Goods.Apples => 2,
      Goods.Bread => 6,
      Goods.Cheese => 4,
      Goods.Meat => 3,
      _ => throw new ArgumentOutOfRangeException(nameof(food))
    };

    /// <summary>Selects the native model for a full or partial stack.</summary>
    public static string Path(Goods food, int count)
    {
      if (count < 1 || count > PerSlot(food))
      {
        throw new ArgumentOutOfRangeException(nameof(count));
      }

      string stem = food switch
      {
        Goods.Apples => "apples",
        Goods.Bread => "bread",
        Goods.Cheese => "cheese",
        Goods.Meat => "meat",
        _ => throw new ArgumentOutOfRangeException(nameof(food))
      };

      return $"meshes/buildings/{stem}_{count:00}.GR2";
    }

    /// <summary>Converts and loads all stack sizes once for the map.</summary>
    public static S2MGranaryAssets Load(
      string installation,
      string converter = null,
      string cacheDirectory = null
      )
    {
      var paths = new List<string>();

      foreach (var food in Foods)
      {
        for (int count = 1; count <= PerSlot(food); count++)
        {
          paths.Add(Path(food, count));
        }
      }

      var result = new S2MGranaryAssets();

      foreach (var pair in Granny2AssetConverter.LoadOrConvertMany(installation, paths, converter, cacheDirectory))
      {
        if (pair.Value.Error != null)
        {
          throw new InvalidOperationException("Granary food asset " + pair.Key, pair.Value.Error);
        }

        result.Models.Add(pair.Key, pair.Value.Model);
      }

      return result;
    }
  }
}
