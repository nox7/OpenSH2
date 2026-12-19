using System;
using System.Collections.Generic;
using Assets.Code.Simulation.Economy;
using Assets.Code.Stronghold2.AssetLoading;
using Assets.Code.Stronghold2.TerrainRendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Assets.Code.Stronghold2.ModelRendering
{
  /// <summary>Change-driven granary food layouts, shared native geometry, and draws only for open interiors.</summary>
  [DefaultExecutionOrder(200)]
  public sealed class S2MGranaryRenderer : MonoBehaviour
  {
    /// <summary>Groups instances that share a mesh, submesh and material.</summary>
    private sealed class Part
    {
      public Mesh Mesh;
      public Material Material;
      public int Submesh;
      public Matrix4x4 Local;
      public readonly List<Matrix4x4> Instances = new();
      public readonly Matrix4x4[] World = new Matrix4x4[256];
    }

    /// <summary>Places a mesh part in the local space of one granary.</summary>
    private readonly struct Piece
    {
      /// <summary>Shared geometry used by this piece.</summary>
      public readonly Part Part;
      public readonly Matrix4x4 Local;

      /// <summary>Pairs shared geometry with its local transform.</summary>
      public Piece(Part part, Matrix4x4 local)
      {
        Part = part;
        Local = local;
      }
    }

    /// <summary>Caches the layout produced by the last visible inventory revision.</summary>
    private sealed class Entry
    {
      public S2MGranaryInterior Target;
      public BuildingStorage Store;
      public long Revision = -1;

      /// <summary>Number of occupied slots in this granary.</summary>
      public int Slots;
      public readonly int[] Counts =
      {
        -1,
        -1,
        -1,
        -1
      };

      /// <summary>Local mesh transforms for the current stock levels.</summary>
      public readonly List<Piece> Layout = new(73);
    }

    private readonly Dictionary<int, Entry> entries = new();
    private readonly Dictionary<string, List<Part>> models = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Part> batches = new();
    private readonly List<int> removed = new();
    private EstateInventory inventory;
    private S2MGranaryVisualSettings settings;
    private S2MTerrainSettings terrain;
    private GameObject templates;
    private MaterialPropertyBlock properties;

    /// <summary>Counts bound granaries, including inactive construction previews.</summary>
    public int RegisteredGranaries => entries.Count;

    /// <summary>Counts open granaries with registered storage.</summary>
    public int VisibleGranaries { get; private set; }

    /// <summary>Counts visible mesh parts across all open granaries.</summary>
    public int VisiblePieces { get; private set; }

    /// <summary>Counts occupied display positions across all open granaries.</summary>
    public int VisibleSlots { get; private set; }

    /// <summary>Counts layout rebuilds since the renderer was created.</summary>
    public int LayoutBuilds { get; private set; }

    /// <summary>Counts instanced batches issued by the last draw.</summary>
    public int DrawCalls { get; private set; }

    /// <summary>Loads shared geometry and binds granaries already present on the map.</summary>
    public static S2MGranaryRenderer Create(
      EstateInventory inventory,
      S2MGranaryAssets assets,
      Transform parent,
      S2MTerrainSettings terrain = null,
      S2MGranaryVisualSettings settings = null
      )
    {
      if (parent == null)
      {
        throw new ArgumentNullException(nameof(parent));
      }

      settings ??= new S2MGranaryVisualSettings();
      settings.Validate();

      if (parent.GetComponent<S2MGranaryRenderer>() != null)
      {
        throw new InvalidOperationException("Map already has a granary inventory renderer.");
      }

      var view = parent.gameObject.AddComponent<S2MGranaryRenderer>();
      view.inventory = inventory;
      view.settings = settings;
      view.terrain = terrain ?? new S2MTerrainSettings();
      view.properties = new MaterialPropertyBlock();

      var colors = new Vector4[256];

      for (int i = 0; i < colors.Length; i++)
      {
        colors[i] = new Vector4(1, 1, 1, 0);
      }

      view.properties.SetVectorArray("_ActorLivery", colors);
      view.properties.SetVectorArray("_ActorPlayback", new Vector4[256]);
      view.properties.SetFloat("_ActorReceiveShadows", 1);

      view.templates = new GameObject("Shared granary food geometry");
      view.templates.transform.SetParent(parent, false);

      foreach (var pair in assets.Models)
      {
        var template = Granny2ModelRenderer.Render(
          pair.Value,
          view.templates.transform,
          new Granny2ModelRenderSettings
          {
            UnitScale = view.terrain.HorizontalCellSize / S2MBuildingRenderer.ModelUnitsPerCell,
            UseFoliageMaterials = false,
            FallbackMaterial = Resources.Load<Material>("StaticOriginalModel")
          }
          );

        var parts = new List<Part>();

        foreach (var filter in template.GetComponentsInChildren<MeshFilter>())
        {
          var materials = filter.GetComponent<MeshRenderer>().sharedMaterials;

          for (int sub = 0; sub < filter.sharedMesh.subMeshCount; sub++)
          {
            materials[sub].enableInstancing = true;
            var part = new Part
            {
              Mesh = filter.sharedMesh,
              Material = materials[sub],
              Submesh = sub,
              Local = template.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix
            };

            parts.Add(part);
            view.batches.Add(part);
          }
        }

        view.models.Add(pair.Key, parts);
      }

      view.templates.SetActive(false);
      inventory.Changed += view.OnChanged;

      foreach (var granary in parent.GetComponentsInChildren<S2MGranaryInterior>(true))
      {
        view.Register(granary);
      }

      return view;
    }

    /// <summary>Associates a building ID with its current interior view.</summary>
    public void Register(S2MGranaryInterior target)
    {
      if (target.Placement.Type != "Granary")
      {
        throw new ArgumentException(nameof(target));
      }

      if (target.Owner != null && target.Owner != this)
      {
        target.Owner.Unregister(target);
      }

      if (entries.TryGetValue(target.Placement.Id, out var old) && old.Target == target)
      {
        return;
      }

      entries[target.Placement.Id] = new Entry
      {
        Target = target
      };
      target.Owner = this;
    }

    /// <summary>Removes a binding only if it still owns the building ID.</summary>
    internal void Unregister(S2MGranaryInterior target)
    {
      if (entries.TryGetValue(target.Placement.Id, out var entry) && entry.Target == target)
      {
        entries.Remove(target.Placement.Id);
      }

      target.Owner = null;
    }

    /// <summary>Invalidates the affected granary without rebuilding hidden displays.</summary>
    private void OnChanged(BuildingStorage store)
    {
      if (store.Kind == StorageKind.Granary && entries.TryGetValue(store.BuildingId, out var entry))
      {
        entry.Revision = -1;
      }
    }

    /// <summary>Updates cached transforms only when the displayed stock changes.</summary>
    private void Rebuild(Entry entry, BuildingStorage store)
    {
      bool changed = !ReferenceEquals(entry.Store, store);

      for (int i = 0; i < 4; i++)
      {
        int count = S2MGranaryLayout.DisplayUnits(S2MGranaryAssets.Foods[i], store.Amount(S2MGranaryAssets.Foods[i]), settings);

        changed |= count != entry.Counts[i];
        entry.Counts[i] = count;
      }

      entry.Revision = store.Revision;
      entry.Store = store;

      if (!changed)
      {
        return;
      }

      entry.Layout.Clear();
      entry.Slots = 0;
      LayoutBuilds++;

      for (int i = 0; i < 4; i++)
      {
        var food = S2MGranaryAssets.Foods[i];
        int left = entry.Counts[i];
        int per = S2MGranaryAssets.PerSlot(food);

        for (int slot = 0; left > 0; slot++)
        {
          int count = Math.Min(left, per);

          left -= count;
          entry.Slots++;

          var offset = S2MGranaryLayout.Position(food, slot) * terrain.HorizontalCellSize;
          var matrix = Matrix4x4.TRS(offset, Quaternion.Euler(0, S2MGranaryLayout.Heading(food, slot), 0), Vector3.one);

          foreach (var part in models[S2MGranaryAssets.Path(food, count)])
          {
            entry.Layout.Add(new Piece(part, matrix * part.Local));
          }
        }
      }
    }

    /// <summary>Collects visible instances and prunes discarded construction previews.</summary>
    public void Synchronize()
    {
      VisibleGranaries = 0;
      VisiblePieces = 0;
      VisibleSlots = 0;

      removed.Clear();

      foreach (var batch in batches)
      {
        batch.Instances.Clear();
      }

      foreach (var pair in entries)
      {
        var entry = pair.Value;
        var target = entry.Target;

        // Unity does not guarantee OnDestroy for objects discarded before ever
        // becoming active (for example a cancelled AI preparation).
        if (target == null)
        {
          removed.Add(pair.Key);
          continue;
        }

        if (!settings.Enabled
          || !target.isActiveAndEnabled
          || !target.Interior.IsOpen
          || !inventory.TryGetBuilding(pair.Key, out var store)
          || store.Kind != StorageKind.Granary)
        {
          continue;
        }

        if (entry.Revision != store.Revision || !ReferenceEquals(entry.Store, store))
        {
          Rebuild(entry, store);
        }

        var matrix = target.transform.localToWorldMatrix;
        VisibleGranaries++;
        VisibleSlots += entry.Slots;

        foreach (var piece in entry.Layout)
        {
          piece.Part.Instances.Add(matrix * piece.Local);
          VisiblePieces++;
        }
      }

      foreach (int id in removed)
      {
        entries.Remove(id);
      }
    }

    /// <summary>Submits visible food models in batches of up to 256 instances.</summary>
    public void Draw(Camera camera = null)
    {
      Synchronize();
      DrawCalls = 0;

      foreach (var part in batches)
      {
        for (int start = 0; start < part.Instances.Count; start += 256)
        {
          int count = Math.Min(256, part.Instances.Count - start);

          for (int i = 0; i < count; i++)
          {
            part.World[i] = part.Instances[start + i];
          }

          Graphics.DrawMeshInstanced(
            part.Mesh,
            part.Submesh,
            part.Material,
            part.World,
            count,
            properties,
            ShadowCastingMode.On,
            true,
            gameObject.layer,
            camera,
            LightProbeUsage.Off
            );
          DrawCalls++;
        }
      }
    }

    /// <summary>Draws after building views have evaluated camera proximity.</summary>
    private void LateUpdate() => Draw();

    /// <summary>Detaches inventory events and releases the shared templates.</summary>
    private void OnDestroy()
    {
      if (inventory != null)
      {
        inventory.Changed -= OnChanged;
      }

      if (templates != null)
      {
        if (Application.isPlaying)
        {
          Destroy(templates);
        }
        else
        {
          DestroyImmediate(templates);
        }
      }
    }
  }
}
