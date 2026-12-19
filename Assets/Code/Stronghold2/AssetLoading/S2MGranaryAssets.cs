using System;
using System.Collections.Generic;
using Assets.Code.Simulation.Economy;
namespace Assets.Code.Stronghold2.AssetLoading
{
  [Serializable] public sealed class S2MGranaryVisualSettings
  {
    public bool Enabled=true;
    public int ApplesAtFull=48,BreadAtFull=90,CheeseAtFull=48,MeatAtFull=66;
    public void Validate()
    {if(ApplesAtFull<1 || BreadAtFull<1 || CheeseAtFull<1 || MeatAtFull<1)throw new ArgumentOutOfRangeException(nameof(S2MGranaryVisualSettings));}
    public int FullAt(Goods goods)=>goods switch{Goods.Apples=>ApplesAtFull,Goods.Bread=>BreadAtFull,Goods.Cheese=>CheeseAtFull,Goods.Meat=>MeatAtFull,_=>throw new ArgumentOutOfRangeException(nameof(goods))};
  }
  /// <summary>Original granary display variants, independent of stockpile/pantry cart art.</summary>
  public sealed class S2MGranaryAssets
  {
    public static readonly Goods[] Foods={Goods.Apples,Goods.Bread,Goods.Cheese,Goods.Meat};
    public readonly Dictionary<string,Granny2ModelData> Models=new(StringComparer.OrdinalIgnoreCase);
    public static int PerSlot(Goods food)=>food switch{Goods.Apples=>2,Goods.Bread=>6,Goods.Cheese=>4,Goods.Meat=>3,_=>throw new ArgumentOutOfRangeException(nameof(food))};
    public static string Path(Goods food,int count)
    {
      if(count<1 || count>PerSlot(food))throw new ArgumentOutOfRangeException(nameof(count));
      string stem=food switch{Goods.Apples=>"apples",Goods.Bread=>"bread",Goods.Cheese=>"cheese",Goods.Meat=>"meat",_=>throw new ArgumentOutOfRangeException(nameof(food))};
      return $"meshes/buildings/{stem}_{count:00}.GR2";
    }
    public static S2MGranaryAssets Load(string installation,string converter=null,string cacheDirectory=null)
    {
      var paths=new List<string>();foreach(var food in Foods)for(int count=1;count<=PerSlot(food);count++)paths.Add(Path(food,count));
      var result=new S2MGranaryAssets();
      foreach(var pair in Granny2AssetConverter.LoadOrConvertMany(installation,paths,converter,cacheDirectory))
      {if(pair.Value.Error!=null)throw new InvalidOperationException("Granary food asset "+pair.Key,pair.Value.Error);result.Models.Add(pair.Key,pair.Value.Model);}
      return result;
    }
  }
}
