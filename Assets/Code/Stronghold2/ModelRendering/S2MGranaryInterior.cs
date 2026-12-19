using Assets.Code.Stronghold2.S2MReader.Resources;
using UnityEngine;

namespace Assets.Code.Stronghold2.ModelRendering
{
  /// <summary>One identity/visibility binding per granary, including staged AI construction.</summary>
  public sealed class S2MGranaryInterior : MonoBehaviour
  {
    /// <summary>Identifies the storage building associated with this view.</summary>
    public BuildingPlacement Placement { get; private set; }

    /// <summary>Tracks whether the open building shell is visible.</summary>
    public S2MBuildingInteriorView Interior { get; private set; }

    /// <summary>Tracks the map renderer that registered this binding.</summary>
    internal S2MGranaryRenderer Owner;

    /// <summary>Binds an existing or newly constructed granary to its map renderer.</summary>
    public void Initialize(BuildingPlacement placement, S2MBuildingInteriorView interior)
    {
      Placement = placement;
      Interior = interior;
      GetComponentInParent<S2MGranaryRenderer>()?.Register(this);
    }

    /// <summary>Releases the binding when the granary is removed.</summary>
    private void OnDestroy()
    {
      if (Owner != null)
      {
        Owner.Unregister(this);
      }
    }
  }
}
