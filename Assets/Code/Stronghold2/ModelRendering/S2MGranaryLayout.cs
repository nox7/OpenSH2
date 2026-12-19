using System;
using Assets.Code.Simulation.Economy;
using Assets.Code.Stronghold2.AssetLoading;
using UnityEngine;

namespace Assets.Code.Stronghold2.ModelRendering
{
  /// <summary>Display geometry in building-local map cells. It never changes economic storage capacity.</summary>
  public static class S2MGranaryLayout
  {
    /// <summary>Returns the number of positions reserved for this food.</summary>
    public static int Slots(Goods food) => food switch
    {
      Goods.Apples => 24,
      Goods.Bread => 15,
      Goods.Cheese => 12,
      Goods.Meat => 22,
      _ => throw new ArgumentOutOfRangeException(nameof(food))
    };

    /// <summary>Rounds positive stock up to a visible unit and clamps before multiplication.</summary>
    public static int DisplayUnits(
      Goods food,
      long amount,
      S2MGranaryVisualSettings settings
      )
    {
      if (amount <= 0)
      {
        return 0;
      }

      int full = settings.FullAt(food);
      int capacity = Slots(food) * S2MGranaryAssets.PerSlot(food);

      return amount >= full ? capacity : (int)Math.Ceiling((double)amount * capacity / full);
    }

    /// <summary>Returns the slot position in cells relative to the granary origin.</summary>
    public static Vector3 Position(Goods food, int slot)
    {
      if (slot < 0 || slot >= Slots(food))
      {
        throw new ArgumentOutOfRangeException(nameof(slot));
      }

      float x, z, y;

      switch (food)
      {
        case Goods.Apples:
          int column = slot % 4;
          x = column < 2 ? -.7f + .35f * column : .35f + .35f * (column - 2);
          z = .75f - .3f * (slot / 4);
          y = .35f;
          break;

        case Goods.Bread:

          if (slot < 5)
          {
            x = slot == 4 ? -1.1f : -.25f * slot;
            z = 1.08f;
          }
          else if (slot < 12)
          {
            x = -1.1f;
            z = .81f - .27f * (slot - 5);
          }
          else
          {
            x = -.95f + .25f * (slot - 12);
            z = -1.08f;
          }

          y = .5f;
          break;

        case Goods.Cheese:

          if (slot < 3)
          {
            x = .3f + .3f * slot;
            z = 1.06f;
          }
          else if (slot < 10)
          {
            x = 1.05f;
            z = slot == 9 ? -1.05f : .78f - .3f * (slot - 3);
          }
          else
          {
            x = .75f - .3f * (slot - 10);
            z = -1.06f;
          }

          y = .5f;
          break;

        case Goods.Meat:
          int edge = slot / 6;
          int index = slot % 6;
          float along = -.86f + index * (1.72f / 5);

          if (edge == 0)
          {
            x = -1.14f;
            z = along;
          }
          else if (edge == 1)
          {
            x = along;
            z = 1.14f;
          }
          else if (edge == 2)
          {
            x = 1.14f;
            z = -along;
          }
          else
          {
            x = index < 2 ? .86f - .35f * index : -.51f - .35f * (index - 2);
            z = -1.14f;
          }

          y = 1.51f;
          break;

        default:
          throw new ArgumentOutOfRangeException(nameof(food));
      }

      return new Vector3(1.5f + x, y, 1.5f + z);
    }

    /// <summary>Turns the hanging meat to follow each wall of the granary.</summary>
    public static float Heading(Goods food, int slot) => food == Goods.Meat ? slot < 6 ? 90 : slot < 12 ? 180 : slot < 18 ? 270 : 0 : 0;
  }
}
