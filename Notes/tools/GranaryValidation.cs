using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Assets.Code.Simulation.Economy;
using Assets.Code.Stronghold2.AssetLoading;
using Assets.Code.Stronghold2.MapLoading;
using Assets.Code.Stronghold2.ModelRendering;
using Assets.Code.Stronghold2.S2MReader.Resources;
using Assets.Code.Stronghold2.TerrainRendering;

/// <summary>Checks granary visuals against inventory changes and native assets.</summary>
public static class GranaryValidation
{
  const string REPO = "C:/Users/garet/Documents/GitHub/OpenSH2";
  const string INSTALL = "C:/Steam/steamapps/common/Stronghold 2";
  const string OUTPUT = REPO + "/Temp/GranaryValidation";
  const string CONVERTER = REPO + "/Tools/Granny2MeshConverter/bin/Release/net48/OpenSH2.Granny2MeshConverter.exe";

  /// <summary>Collects the checks and model bounds for the batch report.</summary>
  static readonly List<string> report = new();

  /// <summary>Fails validation when an expected condition is absent.</summary>
  static void Check(bool value, string message)
  {
    if (!value)
    {
      throw new Exception(message);
    }
  }

  /// <summary>Populates map properties normally supplied by the binary reader.</summary>
  static void Set(
    object obj,
    string property,
    object value
    ) => obj.GetType().GetProperty(property).SetValue(obj, value);

  /// <summary>Runs the validation in Unity batch mode and writes the result.</summary>
  public static void Run()
  {
    Directory.CreateDirectory(OUTPUT);

    try
    {
      Layout();
      Native();
      report.Add("PASS: granary inventory, visibility, layout and native food rendering.");
      File.WriteAllLines(OUTPUT + "/result.txt", report);
      EditorApplication.Exit(0);
    }
    catch (Exception e)
    {
      report.Add(e.ToString());
      File.WriteAllLines(OUTPUT + "/result.txt", report);
      Debug.LogException(e);
      EditorApplication.Exit(1);
    }
  }

  /// <summary>Checks stock thresholds, unique positions and the clear central aisle.</summary>
  static void Layout()
  {
    var settings = new S2MGranaryVisualSettings();
    int[] limits =
    {
      48,
      90,
      48,
      66
    };
    int k = 0;

    foreach (var food in S2MGranaryAssets.Foods)
    {
      int full = limits[k++];
      Check(S2MGranaryLayout.DisplayUnits(food, 0, settings) == 0, "Zero stock displayed food");
      Check(S2MGranaryLayout.DisplayUnits(food, 1, settings) == 1, "First food unit not visible");
      Check(S2MGranaryLayout.DisplayUnits(food, full, settings) == full && S2MGranaryLayout.DisplayUnits(food, long.MaxValue, settings) == full, "Display overflow/full clamp failed");

      var positions = new HashSet<Vector3>();

      for (int slot = 0; slot < S2MGranaryLayout.Slots(food); slot++)
      {
        Check(positions.Add(S2MGranaryLayout.Position(food, slot)), "Duplicate food slot");
      }
    }

    for (int slot = 0; slot < 24; slot++)
    {
      var p = S2MGranaryLayout.Position(Goods.Apples, slot);
      Check(Math.Abs(p.x - 1.5f) >= .349f, "Apple baskets blocked central aisle");
    }

    var custom = new S2MGranaryVisualSettings
    {
      ApplesAtFull = 480
    };
    Check(S2MGranaryLayout.DisplayUnits(Goods.Apples, 240, custom) == 24, "Custom full threshold did not scale by percentage");
    report.Add("Layout: 24 apple slots ×2, 15 bread slots ×6, 12 cheese slots ×4, 22 hanging meat slots ×3; empty aisle; custom percentage thresholds; long-stock saturation.");
  }

  /// <summary>Creates a placement for a test estate at the requested orientation.</summary>
  static BuildingPlacement Granary(
    int id,
    int estate,
    float x,
    float z,
    float yaw = 0
    )
  {
    var p = new BuildingPlacement();
    Set(p, "Id", id);
    Set(p, "Type", "Granary");
    Set(p, "RuntimeEstateId", (int?)estate);
    Set(p, "RawX", x * 1024);
    Set(p, "RawZ", z * 1024);
    Set(p, "RawY", 0f);
    Set(p, "RotationDegrees", yaw);
    Set(p, "FootprintWidth", 3);
    Set(p, "FootprintHeight", 3);

    return p;
  }

  /// <summary>Updates camera visibility without waiting for another editor frame.</summary>
  static void Refresh(IEnumerable<S2MGranaryInterior> targets)
  {
    foreach (var target in targets)
    {
      target.Interior.SendMessage("LateUpdate");
    }
  }

  /// <summary>Exercises native granary models, inventory changes and staged construction.</summary>
  static void Native()
  {
    var map = S2MFileLoader.Load(INSTALL + "/maps/war_chapter8.s2m");
    var a = Granary(101, 1, 20, 20);
    var b = Granary(102, 1, 30, 20);
    var c = Granary(103, 2, 40, 20);
    Set(map, "BuildingPlacements", new[] { a, b, c });
    Set(map, "Keeps", Array.Empty<Keep>());

    var buildings = new S2MBuildingAssetLoader().Load(map, INSTALL, CONVERTER, OUTPUT + "/Models");
    var batch = buildings.Batches.Single(t => t.Placements[0].Type == "Granary");
    Check(batch.Open != null && batch.Open.SourcePath.EndsWith("granary_open.GR2", StringComparison.OrdinalIgnoreCase), "Missing granary open shell");

    var assets = S2MGranaryAssets.Load(INSTALL, CONVERTER, OUTPUT + "/Models");
    Check(assets.Models.Count == 15, "Missing granary goods variants");

    foreach (var pair in assets.Models)
    {
      report.Add(Path.GetFileName(pair.Key) + " bounds=" + Granny2ModelRenderer.GetLocalBounds(pair.Value, 1 / 204.8f));
    }

    var root = new GameObject("Granary validation");
    var settings = new S2MBuildingRenderSettings
    {
      ViewMode = BuildingViewMode.Open
    };
    var terrain = new S2MTerrainSettings();
    S2MBuildingRenderer.Render(buildings, root.transform, terrain, settings);

    var targets = root.GetComponentsInChildren<S2MGranaryInterior>(true);
    Check(targets.Length == 3 && targets.All(t => t.Interior.IsOpen), "Interior bindings missing");

    var inv = new EstateInventory();
    inv.Register(101, 1, StorageKind.Granary);
    inv.Register(102, 1, StorageKind.Granary);
    inv.Register(103, 2, StorageKind.Granary);

    var visuals = new S2MGranaryVisualSettings();
    var renderer = S2MGranaryRenderer.Create(inv, assets, root.transform, terrain, visuals);
    renderer.Synchronize();
    Check(renderer.VisibleSlots == 0, "Empty granary rendered food");

    foreach (var food in S2MGranaryAssets.Foods)
    {
      Check(inv.TryDeposit(101, 1, food, visuals.FullAt(food)), "Could not fill granary");
    }

    renderer.Synchronize();
    Check(renderer.VisibleSlots == 73, "Full granary slot count incorrect or estate totals duplicated into empty granary");

    int layouts = renderer.LayoutBuilds;
    renderer.Synchronize();
    Check(renderer.LayoutBuilds == layouts, "Unchanged stock rebuilt layout");

    Capture(root, renderer, new Vector3(21.5f, .7f, 21.5f), "Full");

    inv.TryDeposit(101, 1, Goods.Apples, 1000);
    renderer.Synchronize();
    Check(renderer.VisibleSlots == 73 && renderer.LayoutBuilds == layouts && inv.Amount(1, Goods.Apples) == 1048, "Visual cap changed inventory or rebuilt saturated art");

    inv.TryDeposit(103, 2, Goods.Apples, 1);
    renderer.Synchronize();
    Check(renderer.VisibleSlots == 74, "Other estate stock not isolated");

    foreach (var food in S2MGranaryAssets.Foods)
    {
      inv.TryWithdraw(101, food, (int)inv.Estate(1)[food]);
    }

    inv.TryDeposit(101, 1, Goods.Apples, 3);
    inv.TryDeposit(101, 1, Goods.Bread, 7);
    inv.TryDeposit(101, 1, Goods.Cheese, 5);
    inv.TryDeposit(101, 1, Goods.Meat, 4);
    renderer.Synchronize();
    Check(renderer.VisibleSlots == 9, "Partial variant packing failed");

    Capture(root, renderer, new Vector3(21.5f, .7f, 21.5f), "Partial");

    settings.ViewMode = BuildingViewMode.Closed;
    Refresh(targets);
    renderer.Synchronize();
    Check(renderer.VisibleSlots == 0 && renderer.VisibleGranaries == 0, "Food visible through closed exterior");

    inv.TryDeposit(101, 1, Goods.Apples, 20);
    renderer.Synchronize();
    Check(renderer.VisibleSlots == 0, "Hidden inventory update revealed food");

    var camera = new GameObject("Interior camera").AddComponent<Camera>();
    settings.ViewCamera = camera;

    settings.ViewMode = BuildingViewMode.Automatic;

    camera.transform.position = new Vector3(21.5f, 4, 21.5f);
    Refresh(targets);
    renderer.Synchronize();
    Check(targets.Single(t => t.Placement.Id == 101).Interior.IsOpen && renderer.VisibleSlots > 0, "Nearby camera did not reveal stock");

    camera.transform.position = new Vector3(100, 100, 100);
    Refresh(targets);
    renderer.Synchronize();
    Check(renderer.VisibleSlots == 0, "Distant camera did not hide stock");

    UnityEngine.Object.DestroyImmediate(camera.gameObject);

    settings.ViewMode = BuildingViewMode.Open;
    Refresh(targets);

    // The real construction path uses this same staged render entry under an inactive container.
    var staged = new GameObject("Prepared AI granary");
    staged.SetActive(false);
    staged.transform.SetParent(root.transform, false);

    var d = Granary(104, 3, 50, 20, 90);
    Set(map, "BuildingPlacements", new[] { d });
    var data2 = new S2MBuildingAssetLoader().Load(map, INSTALL, CONVERTER, OUTPUT + "/Models");
    S2MBuildingRenderer.Render(data2, staged.transform, terrain, settings);

    Check(renderer.RegisteredGranaries == 4, "Newly rendered granary did not bind automatically");

    inv.Register(104, 3, StorageKind.Granary);
    inv.TryDeposit(104, 3, Goods.Bread, 1);
    renderer.Synchronize();
    int hidden = renderer.VisibleSlots;

    staged.SetActive(true);
    Refresh(staged.GetComponentsInChildren<S2MGranaryInterior>(true));
    renderer.Synchronize();
    Check(renderer.VisibleSlots == hidden + 1, "Published AI granary did not reveal registered food");

    var identity = staged.GetComponentInChildren<S2MGranaryInterior>();
    var local = S2MGranaryLayout.Position(Goods.Apples, 0);
    var expected = Matrix4x4.TRS(new Vector3(50, 0, 20), Quaternion.Euler(0, 90, 0), Vector3.one).MultiplyPoint3x4(local);
    Check(Vector3.Distance(identity.transform.TransformPoint(local), expected) < .001, "Food layout failed to rotate with granary");

    UnityEngine.Object.DestroyImmediate(staged);
    renderer.Synchronize();
    Check(renderer.RegisteredGranaries == 3, "Destroyed granary retained visual binding");

    foreach (var food in S2MGranaryAssets.Foods)
    {
      Check(inv.Amount(2, food) == (food == Goods.Apples ? 1 : 0), "Another estate's inventory was mutated");
    }

    report.Add("Native: 15 real food model variants; full/partial/empty display; no duplicate estate totals; unbounded inventory and saturated art; automatic/forced camera visibility; updates while hidden; staged late granary registration, rotation and removal; stable layouts reuse cached geometry.");
    UnityEngine.Object.DestroyImmediate(root);
  }

  /// <summary>Renders the isolated test building to a PNG for visual inspection.</summary>
  static void Capture(
    GameObject root,
    S2MGranaryRenderer renderer,
    Vector3 center,
    string name
    )
  {
    foreach (var t in root.GetComponentsInChildren<Transform>(true))
    {
      t.gameObject.layer = 30;
    }

    var camera = new GameObject().AddComponent<Camera>();
    camera.cullingMask = 1 << 30;

    camera.transform.position = center + new Vector3(4, 4.5f, -5);
    camera.transform.LookAt(center);
    camera.fieldOfView = 42;
    camera.clearFlags = CameraClearFlags.SolidColor;
    camera.backgroundColor = Color.gray;

    var sun = new GameObject().AddComponent<Light>();
    sun.type = LightType.Directional;
    sun.transform.rotation = Quaternion.Euler(50, -25, 0);
    RenderSettings.ambientLight = Color.gray;

    var rt = new RenderTexture(1100, 900, 24);
    camera.targetTexture = rt;
    var image = new Texture2D(1100, 900, TextureFormat.RGB24, false);

    renderer.Draw(camera);
    camera.Render();
    RenderTexture.active = rt;
    image.ReadPixels(new Rect(0, 0, 1100, 900), 0, 0);
    image.Apply();
    File.WriteAllBytes(OUTPUT + "/" + name + ".png", image.EncodeToPNG());

    RenderTexture.active = null;

    UnityEngine.Object.DestroyImmediate(camera.gameObject);
    UnityEngine.Object.DestroyImmediate(sun.gameObject);
    UnityEngine.Object.DestroyImmediate(rt);
    UnityEngine.Object.DestroyImmediate(image);
  }
}
