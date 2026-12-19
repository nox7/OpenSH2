using Assets.Code.Stronghold2.S2MReader.Resources;
using UnityEngine;
namespace Assets.Code.Stronghold2.ModelRendering
{
  /// <summary>One identity/visibility binding per granary, including staged AI construction.</summary>
  public sealed class S2MGranaryInterior : MonoBehaviour
  {
    public BuildingPlacement Placement { get; private set; }
    public S2MBuildingInteriorView Interior { get; private set; }
    internal S2MGranaryRenderer Owner;
    public void Initialize(BuildingPlacement placement,S2MBuildingInteriorView interior)
    {Placement=placement;Interior=interior;GetComponentInParent<S2MGranaryRenderer>()?.Register(this);}
    private void OnDestroy(){if(Owner!=null)Owner.Unregister(this);}
  }
}
