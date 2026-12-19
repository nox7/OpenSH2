using System.Threading.Tasks;
using Assets.Code;
using Assets.Code.Stronghold2.MapLoading;
using Assets.Code.Stronghold2.AssetLoading;
using Assets.Code.Stronghold2.ModelRendering;
using Assets.Code.Stronghold2.TerrainRendering;
using Assets.Code.Stronghold2.Construction;
using Assets.Code.UI.Frontend;
using Assets.Code.UI.Hud;
using Assets.Code.Player;
using Assets.Code.Lighting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

[DefaultExecutionOrder(-1000)]
public class Main : MonoBehaviour
{
  [Min(0)]
  [Tooltip("Simulation seconds per real second. Applies live to movement, work timers and gameplay animations. Zero freezes simulation; camera/UI remain responsive.")]
  [SerializeField]
  private float gameSpeed = 1f;

  public float GameSpeed
  {
    get => gameSpeed;
    set
    {
      if (float.IsNaN(value) || float.IsInfinity(value) || value < 0)
      {
        throw new System.ArgumentOutOfRangeException(nameof(value));
      }

      gameSpeed = value;
    }
  }

  [SerializeField]
  private string GameDirectory = "C:\\Steam\\steamapps\\common\\Stronghold 2";

  [Min(0.0001f)]
  [Tooltip("Uniform scale for all map-rendered objects: terrain, water, and vegetation. Keep all map renderers parented to this root so their coordinates remain aligned.")]
  [SerializeField]
  private float gameScale = 1f;

  [Min(0.0001f)]
  [Tooltip("Uniform multiplier for loaded forest tree models, in addition to Game Scale and vegetation asset scaling. Changes tree size without moving trees. Applied when the map loads.")]
  [SerializeField]
  private float treeModelScale = 0.5f;

  [Min(0.0001f)]
  [Tooltip("Apple tree size, independent of forest Tree Model Scale and in addition to Crop Model Scale. Default 1 doubles the former 0.5 forest-based size. Applied when the map loads.")]
  [SerializeField]
  private float appleTreeModelScale = 1f;

  [Min(0.0001f)]
  [Tooltip("Size multiplier for shrub vegetation. Forest objects, including gorse and lavender, use Tree Model Scale. Applied when the map loads.")]
  [SerializeField]
  private float vegetationModelScale = 1f;

  [Min(0.0001f)]
  [Tooltip("Size multiplier for decorative rock models. Keeps their map positions fixed. Applied when the map loads.")]
  [SerializeField]
  private float rockModelScale = 1f;

  [Min(0.0001f)]
  [Tooltip("Size multiplier for natural stone deposits, separate from decorative rocks. Applied when the map loads.")]
  [SerializeField]
  private float naturalStoneModelScale = 1f;

  [Min(0f)]
  [Tooltip("Lightens natural stone's texture before lighting. 1 = original texture; 2 = twice the texture brightness. Applied when the map loads.")]
  [SerializeField]
  private float naturalStoneTextureBrightness = 2f;

  [Min(0.0001f)]
  [Tooltip("Size multiplier for camera-facing grass cards. Keeps their ground anchors fixed. Applied when the map loads.")]
  [SerializeField]
  private float grassModelScale = 1f;

  [Min(0.0001f)]
  [Tooltip("Size multiplier for apple trees, hops and wheat. Apple trees also use Apple Tree Model Scale. Keeps plant positions fixed. Applied when the map loads.")]
  [SerializeField]
  private float cropModelScale = 1f;

  [Min(0.0001f)]
  [Tooltip("Size multiplier for placed units, NPCs and animals, including their equipment and vehicle parts. Keeps map placement anchors fixed. Applied when the map loads.")]
  [SerializeField]
  private float unitModelScale = 1f;

  [SerializeField]
  private S2MVegetationRenderSettings vegetationRenderSettings = new();
  [FormerlySerializedAs("keepRenderSettings")]
  [SerializeField]
  private S2MBuildingRenderSettings buildingRenderSettings = new();
  [SerializeField]
  private S2MWallRenderSettings wallRenderSettings = new();
  [SerializeField]
  private S2MActorRenderSettings actorRenderSettings = new();
  [SerializeField]
  private S2MLiverySettings liverySettings = new();
  [Tooltip("Woodcutting action times and cart speed in map cells per game second. Cart Speed Cells Per Second can be adjusted live.")]
  [SerializeField]
  private Assets.Code.Simulation.Labor.WoodcuttingSettings woodcuttingSettings = new();
  public Assets.Code.Simulation.Labor.LaborManager Labor { get; private set; }
  [Tooltip("Quarry local stone capacity, timing, and block layout. Three workers are required. Reload the map to apply.")]
  [SerializeField]
  private Assets.Code.Simulation.Labor.QuarrySettings quarrySettings = new();
  [Tooltip("Iron mine local capacity, cycle timing and output pile position. Two workers are required. Reload the map to apply.")]
  [SerializeField]
  private Assets.Code.Simulation.Labor.IronMineSettings ironMineSettings = new();
  [Tooltip("Pitch worker walking speed, pumping speed and storage retry interval. One worker produces two pitch after five scoop loops. Reload the map to apply.")]
  [SerializeField]
  private Assets.Code.Simulation.Labor.PitchRigSettings pitchRigSettings = new();
  [Tooltip("Apple growth/season timing, farmer movement/work speed and bounded tree search. One farmer per farm. Reload the map to apply.")]
  [SerializeField]
  private Assets.Code.Simulation.Labor.AppleFarmSettings appleFarmSettings = new();
  [Tooltip("Ox hauling speed, follow distance, loading interval, stone capacity and model scale. Reload the map to apply.")]
  [SerializeField]
  private Assets.Code.Simulation.Labor.OxHaulingSettings oxHaulingSettings = new();
  public Assets.Code.Simulation.Economy.EstateInventory Inventory => Game.GetInstance()?.Inventory;
  [Tooltip("Stockpile pallet count and resource capacities. Reload the map to apply.")]
  [SerializeField]
  private Assets.Code.Simulation.Economy.StorageSettings storageSettings = new();
  [Tooltip("Simulation seconds between individual stockpile deposits, shared by woodcutters and ox handlers. Applied live and affected by game speed.")]
  [SerializeField]
  private Assets.Code.Simulation.Economy.StockpileDeliverySettings stockpileDeliverySettings = new();
  [Tooltip("Shared stockpile item models and packing overrides. Reload the map to apply.")]
  [SerializeField]
  private S2MStockpileVisualSettings stockpileVisualSettings = new();

  /// <summary>Controls the amount of food shown in open granaries.</summary>
  [Tooltip("Granary interior food display thresholds. Storage capacity is independent. Reload the map to apply.")]
  [SerializeField]
  private S2MGranaryVisualSettings granaryVisualSettings = new();

  [Tooltip("Recruitment timing, movement speed, entrance offsets, and campfire ring spacing in map cells. Applied when the map loads.")]
  [SerializeField]
  private Assets.Code.Simulation.Population.PopulationSettings populationSettings = new();
  [Tooltip("Shared pathfinding CPU budget per rendered frame. Independent of simulation speed. Applied live.")]
  [SerializeField]
  private Assets.Code.Simulation.Navigation.PathfindingSettings pathfindingSettings = new();
  [Tooltip("Horse/cart assembly offsets and saw-pit seat alignment. Reload the map to apply.")]
  [SerializeField]
  private HorseCartAssemblySettings horseCartSettings = new();
  [Tooltip("AI scheduling uses simulation time and bounded work budgets.")]
  [SerializeField]
  private Assets.Code.Simulation.AI.AiSettings aiSettings = new();
  [Tooltip("Castle blueprint candidate sets and per-kingdom overrides. Loaded once per map; does not enable blueprint construction.")]
  [SerializeField]
  private Assets.Code.Stronghold2.Castles.CastleBlueprintSettings castleBlueprintSettings = new();
  private S2MAiRuntime aiRuntime;
  private S2MCastleBlueprints loadingBlueprints;
  [Tooltip("Estate granary auto-construction. Respects the map's building-placement policy. Reload the map to change search settings.")]
  [SerializeField]
  private EstateGranarySettings estateGranarySettings = new();
  private S2MEstateGranaryConstruction estateConstruction;
  [Tooltip("Estate housing search and one-time starting wood. Header population level sets the hovel ceiling; each hovel costs six wood.")]
  [SerializeField]
  private EstateHovelSettings estateHovelSettings = new();
  private S2MEstateHovelConstruction estateHousing;
  private BuildingConstructionPlanner constructionPlanner;
  [SerializeField]
  private KingdomStockpileSettings kingdomStockpileSettings = new();
  private S2MKingdomStockpileConstruction kingdomStockpiles;
  private S2MBuildingConstructionService buildingConstruction;
  public S2MBuildingConstructionService BuildingConstruction => buildingConstruction;
  [Tooltip("Estate sawpit placement and optional wood-profile target override. Cost: three wood; staffing: one worker.")]
  [SerializeField]
  private EstateSawpitSettings estateSawpitSettings = new();
  private S2MEstateSawpitConstruction estateSawpits;
  public S2MAiRuntime AI => aiRuntime;

  /// <summary>Start is called once before the first execution of Update after the MonoBehaviour is created</summary>
  void Start()
  {
    if (GetComponent<AtmosphereController>() == null)
    {
      gameObject.AddComponent<AtmosphereController>();
    }

    if (Game.GetInstance() == null)
    {
      Game.Initialize();
    }

    gameObject.AddComponent<FrontendController>().Begin(Game.GetInstance(),
          chapter => LoadMapAsync(WarCampaignMaps.GetPath(chapter)));
  }

  /// <summary>Update is called once per frame</summary>
  void Update()
  {
    var game = Game.GetInstance();
    if (game == null || game.State != GameState.PLAYING)
    {
      return;
    }

    if (Keyboard.current?.pKey.wasPressedThisFrame == true)
    {
      game.IsPaused = !game.IsPaused;
    }

    game.Simulation.Speed = float.IsNaN(gameSpeed) || float.IsInfinity(gameSpeed) ? 1 : Mathf.Max(0, gameSpeed);
    game.Simulation.Advance(Time.unscaledDeltaTime);
    game.AI?.Scheduler.Advance(game.Simulation.DeltaTime);
    if (game.Simulation.DeltaTime > 0 && aiSettings.Enabled)
    {
      constructionPlanner?.CommitPending(game.Simulation.ElapsedSeconds);
    }
  }

  [Tooltip("Startup keeps and estate flagpole/store placement. Applied when the map loads.")]
  [SerializeField]
  private StartupBuildingSettings startupBuildingSettings = new();

  [Tooltip("Local player's fixed-angle camera and controls. Distances and speeds use map units; editable live.")]
  [SerializeField]
  private PlayerCameraSettings playerCameraSettings = new();
  private LocalPlayerSession localPlayer;
  private Camera previousBuildingViewCamera;
  public Camera PlayerCamera => localPlayer?.Camera;
  public PlayerCameraController PlayerControls => localPlayer?.Controls;

  /// <summary>Shared pointer routing for the active map's camera, HUD and world tools.</summary>
  public WorldInputRouter WorldInput => PlayerControls?.WorldInput;

  private GameObject mapWorld;
  private MapHud mapHud;
  public bool IsLoadingMap { get; private set; }
  public string LoadedMapPath { get; private set; }

  /// <summary>Load a UI-selected map; simulation begins only after the complete world is ready.</summary>
  public async Task LoadMapAsync(string mapPath)
  {
    if (IsLoadingMap)
    {
      throw new System.InvalidOperationException("A map is already loading.");
    }

    if (!System.IO.File.Exists(mapPath))
    {
      throw new System.IO.FileNotFoundException("The selected map was not found.", mapPath);
    }

    var game = Game.GetInstance() ?? throw new System.InvalidOperationException("Game is not initialized.");
    IsLoadingMap = true;
    game.State = GameState.LOADING_MAP;
    try
    {
      ClearMap();
      game.Simulation.Reset();
      var loadTimer = System.Diagnostics.Stopwatch.StartNew();
      double previousStage = 0d;
      var loadStages = new System.Collections.Generic.List<string>();

      void RecordStage(string name)
      {
        double elapsed = loadTimer.Elapsed.TotalSeconds;
        loadStages.Add($"{name} {elapsed - previousStage:F3}s");
        previousStage = elapsed;
      }
      string gameInstallPath = GameDirectory;
      var mapFile = S2MFileLoader.Load(mapPath);

      RecordStage("map decoding");
      loadingBlueprints = S2MAiRuntime.PrepareCastleBlueprints(mapFile, gameInstallPath, castleBlueprintSettings);
      S2MStartupBuildings.Apply(mapFile, gameInstallPath, startupBuildingSettings, loadingBlueprints);
      foreach (var issue in mapFile.StartupPlacementIssues)
      {
        Debug.LogWarning(issue);
      }

      RecordStage("startup buildings");
      if (gameScale <= 0f)
      {
        throw new System.InvalidOperationException("Game scale must be positive.");
      }

      if (!(treeModelScale > 0f) || float.IsInfinity(treeModelScale))
      {
        throw new System.InvalidOperationException("Tree model scale must be finite and positive.");
      }

      var sceneryScales = new S2MSceneryModelScales
      {
        Vegetation = vegetationModelScale,
        Rocks = rockModelScale,
        NaturalStone = naturalStoneModelScale,
        Grass = grassModelScale,
        Crops = cropModelScale,
        AppleTrees = appleTreeModelScale
      };
      sceneryScales.Validate();
      S2MBuildingData buildingData = new S2MBuildingAssetLoader().Load(mapFile, gameInstallPath, animationSettings: buildingRenderSettings.AmbientAnimations);
      RecordStage("building assets");
      S2MTerrainTextureData terrainTextures = new S2MTerrainTextureAssetLoader().Load(
        mapFile, gameInstallPath, buildingData.PrimaryHeightCells, buildingData.SurfaceOverrides);
      RecordStage("terrain textures");
      mapWorld = new GameObject("S2M Map World");
      mapWorld.transform.SetParent(transform, worldPositionStays: false);
      mapWorld.transform.localScale = Vector3.one * gameScale;
      var livery = S2MLiveryContext.Create(mapFile, gameInstallPath, mapWorld.transform, liverySettings);
      var terrainSettings = new S2MTerrainSettings
      {
        UsePerCellCornerHeights = true,
        PrimaryHeightCells = buildingData.PrimaryHeightCells,
        TerrainCutoutCells = buildingData.TerrainCutoutCells,
        SurfaceOverrides = buildingData.SurfaceOverrides
      };
      GameObject terrain = S2MTerrainRenderer.Render(
        mapFile,
        mapWorld.transform,
        terrainSettings
        );

      RecordStage("terrain geometry");
      S2MTerrainTextureRenderer.Apply(terrain, terrainTextures, new()
      {
        AdjacentMaterialBlendWidth = 0.5f
      });
      RecordStage("terrain materials");
      S2MBuildingRenderer.Render(buildingData, mapWorld.transform, terrainSettings, buildingRenderSettings);
      foreach (var animation in mapWorld.GetComponentsInChildren<S2MBuildingAmbientAnimation>())
      {
        animation.Clock = Game.GetInstance().Simulation;
      }

      foreach (var fire in mapWorld.GetComponentsInChildren<S2MCampfireRenderer>())
      {
        fire.Clock = Game.GetInstance().Simulation;
      }

      RecordStage("building geometry/materials/colliders");
      S2MWallRenderer.Render(mapFile, gameInstallPath, mapWorld.transform, terrainSettings, wallRenderSettings);
      RecordStage("wall geometry/materials/colliders");
      Debug.Log($"Rendered {buildingData.BuildingCount} supported buildings and completed bridges.");
      var reportedBuildingIssues = new System.Collections.Generic.HashSet<string>();
      foreach (S2MBuildingAssetIssue issue in buildingData.Issues)
      {
        string message = $"{issue.ObjectType}: {issue.Reason}";
        if (reportedBuildingIssues.Add(message))
        {
          Debug.LogWarning(message);
        }
      }

      GameObject water = S2MWaterRenderer.Render(mapFile, mapWorld.transform, new()
      {
        GameInstallPath = gameInstallPath
      });

      RecordStage("water and diagnostics");

      S2MVegetationData vegetationData = new S2MVegetationAssetLoader().Load(
        mapFile,
        gameInstallPath);

      RecordStage("vegetation assets");

      GameObject vegetation = S2MVegetationRenderer.Render(
        vegetationData,
        mapWorld.transform,
        vegetationRenderSettings,
        treeModelScale: treeModelScale,
        modelScales: sceneryScales,
        naturalStoneTextureBrightness: naturalStoneTextureBrightness, dynamicAppleTrees: true);
      
      RecordStage("vegetation rendering");
      populationSettings.Validate();
      horseCartSettings.Validate();
      var navigation = S2MNavigationBuilder.Build(mapFile, populationSettings, buildingData, dynamicFoliage: true);

      woodcuttingSettings.UnitScale = actorRenderSettings.ModelScale * unitModelScale / terrainSettings.HorizontalCellSize;

      var harvestResources = vegetation.GetComponent<S2MFoliageHarvestView>().Initialize(navigation, woodcuttingSettings);

      navigation.PrepareConnectivity();
      navigation.EnablePathRequests(pathfindingSettings);
      navigation.PreparePathRequests();
      RecordStage("navigation connectivity");

      var recruitmentPlans = S2MRecruitmentPlan.Create(mapFile, navigation, populationSettings);
      var laborPlan = S2MLaborPlan.Create(mapFile, navigation, quarrySettings, oxHaulingSettings, ironMineSettings, pitchRigSettings, appleFarmSettings);
      var inventory = S2MStoragePlan.Create(mapFile, storageSettings, stockpileDeliverySettings);

      Game.GetInstance().Inventory = inventory;
      var stockpiles = new Assets.Code.Simulation.Economy.StockpileLocator(inventory, navigation, new S2MStorageAccessProvider(mapFile, navigation));
      laborPlan.OxHauling.ConfigureStorage(inventory, stockpiles);
      foreach (var job in laborPlan.Jobs)
      {
        if (job is Assets.Code.Simulation.Labor.PitchWorkerJob pitch)
        {
          pitch.ConfigureStorage(inventory, stockpiles);
        }
      }

      var granaries = new Assets.Code.Simulation.Economy.StorageLocator(inventory, navigation, new S2MStorageAccessProvider(mapFile, navigation), Assets.Code.Simulation.Economy.StorageKind.Granary);
      foreach (var job in laborPlan.Jobs)
      {
        if (job is Assets.Code.Simulation.Labor.AppleFarmerJob farmer)
        {
          farmer.ConfigureStorage(inventory, granaries);
        }
      }

      vegetation.AddComponent<S2MAppleOrchardView>().Initialize(laborPlan.AppleOrchards, vegetationData, vegetationRenderSettings, treeModelScale, sceneryScales);

      if (stockpileVisualSettings.Enabled)
      {
        S2MStockpileRenderer.Create(mapFile, inventory, S2MStockpileAssets.Load(gameInstallPath, settings: stockpileVisualSettings), mapWorld.transform, terrainSettings);
      }

      if (granaryVisualSettings.Enabled)
      {
        S2MGranaryRenderer.Create(
          inventory,
          S2MGranaryAssets.Load(gameInstallPath),
          mapWorld.transform,
          terrainSettings,
          granaryVisualSettings
          );
      }

      foreach (var job in laborPlan.Jobs)
      {
        if (job is Assets.Code.Simulation.Labor.WoodcutterJob woodcutter)
        {
          woodcutter.ConfigureHarvest(harvestResources, woodcuttingSettings);
          woodcutter.ConfigureStorage(inventory, stockpiles);
        }
      }

      S2MActorData actorData = await new S2MActorAssetLoader().LoadAsync(mapFile, gameInstallPath,
              actorRenderSettings.Overrides, actorRenderSettings.AnimationSamplesPerSecond, placements: laborPlan.StartupActors, assembly: horseCartSettings);
      if (this == null || mapWorld == null)
      {
        throw new System.OperationCanceledException("Map loading was interrupted.");
      }

      var placedActors = S2MActorRenderer.Render(
        actorData,
        mapWorld.transform,
        terrainSettings,
        actorRenderSettings,
        unitModelScale
        );

      placedActors.Clock = game.Simulation;
      var populationData = await S2MCampfirePopulationLoader.LoadRecruitsAsync(mapFile, gameInstallPath,
        recruitmentPlans, actorRenderSettings.AnimationSamplesPerSecond, jobs: laborPlan.Jobs, assembly: horseCartSettings, includeRuntimeWoodcutters: estateSawpitSettings.Enabled);
      if (this == null || mapWorld == null)
      {
        throw new System.OperationCanceledException("Map loading was interrupted.");
      }

      var populationRoot = new GameObject("Estate Population");
      populationRoot.transform.SetParent(mapWorld.transform, false);
      var populationController = populationRoot.AddComponent<S2MPopulationController>();
      populationController.Initialize(mapFile, navigation, recruitmentPlans,
        populationData, terrainSettings, actorRenderSettings, populationSettings, Game.GetInstance().Simulation, unitModelScale, laborPlan.Jobs, horseCartSettings, laborPlan.Buildings);
      Labor = populationController.Labor;
      estateConstruction?.Dispose();
      estateHousing?.Dispose();
      estateSawpits?.Dispose();
      kingdomStockpiles?.Dispose();
      buildingConstruction?.Dispose();
      estateSawpits = null;
      estateConstruction = null;
      estateHousing = null;
      constructionPlanner = null;
      kingdomStockpiles = null;
      buildingConstruction = null;

      aiRuntime?.Dispose();
      aiRuntime = S2MAiRuntime.Create(mapFile, inventory, gameInstallPath, aiSettings, Game.GetInstance().Simulation.ElapsedSeconds, Labor, castleBlueprintSettings, preparedBlueprints: loadingBlueprints);
      loadingBlueprints = null;

      Game.GetInstance().AI = aiRuntime;
      S2MEstateHovelConstruction.InitializeEstateResources(mapFile, aiRuntime.World, inventory, estateHovelSettings.InitialWood);

      if (estateGranarySettings.Enabled || estateHovelSettings.Enabled || estateSawpitSettings.Enabled || kingdomStockpileSettings.Enabled)
      {
        buildingConstruction = new S2MBuildingConstructionService(mapFile, aiRuntime.World, inventory, navigation, Labor, startupBuildingSettings);
        var presentation = new S2MAiBuildingPresentation(mapFile, gameInstallPath, mapWorld.transform, terrainSettings, buildingRenderSettings);
        estateConstruction = new S2MEstateGranaryConstruction(mapFile, aiRuntime.World, inventory, gameInstallPath, navigation, Labor, startupBuildingSettings, estateGranarySettings, construction: buildingConstruction);
        estateConstruction.PreparePresentation = presentation.BeginPreparation;
        estateConstruction.AdditionalPlacementRule = populationController.PreservesRecruitmentSeats;
        estateConstruction.ConstructionFailed += (estate, error) => Debug.LogWarning($"Estate {estate} granary construction failed: {error.Message}");

        estateHousing = new S2MEstateHovelConstruction(mapFile, aiRuntime.World, inventory, gameInstallPath, navigation, Labor, startupBuildingSettings, estateHovelSettings, construction: buildingConstruction);
        estateHousing.PreparePresentation = presentation.BeginPreparation;
        estateHousing.AdditionalPlacementRule = populationController.PreservesRecruitmentSeats;
        estateHousing.BuildingCompleted += populationController.AuthorizeHovel;
        estateHousing.ConstructionFailed += (estate, error) => Debug.LogWarning($"Estate {estate} hovel construction failed: {error.Message}");

        estateSawpits = new S2MEstateSawpitConstruction(mapFile, aiRuntime.World, inventory, gameInstallPath, navigation, Labor, startupBuildingSettings, estateSawpitSettings, foliage: harvestResources, construction: buildingConstruction);
        estateSawpits.PreparePresentation = presentation.BeginPreparation;
        estateSawpits.AdditionalPlacementRule = populationController.PreservesRecruitmentSeats;
        estateSawpits.PrepareLabor = p => populationController.PrepareSawpit(p, harvestResources, woodcuttingSettings, inventory, stockpiles);
        estateSawpits.ConstructionFailed += (estate, error) => Debug.LogWarning($"Estate {estate} sawpit construction failed: {error.Message}");

        kingdomStockpiles = new S2MKingdomStockpileConstruction(mapFile, aiRuntime.World, inventory, gameInstallPath, navigation, Labor, startupBuildingSettings, kingdomStockpileSettings, buildingConstruction);
        kingdomStockpiles.PreparePresentation = presentation.BeginPreparation;
        kingdomStockpiles.AdditionalPlacementRule = populationController.PreservesRecruitmentSeats;
        kingdomStockpiles.ConstructionFailed += (territory, error) => Debug.LogWarning($"Kingdom {territory} stockpile construction failed: {error.Message}");

        var estates = new BuildingConstructionPlanner(estateConstruction, estateHousing, estateSawpits);
        var kingdoms = new GeneralKingdomPlanner(kingdomStockpiles);

        constructionPlanner = new BuildingConstructionPlanner(estateConstruction, estateHousing, estateSawpits, kingdomStockpiles);
        aiRuntime.Scheduler.SetPlanner(new SettlementPlanner(estates, kingdoms));
      }

      RecordStage("placed actors and animations");
      Debug.Log($"Rendered {actorData.PlacedCount}/{mapFile.Actors.Count} placed actors ({actorData.InactiveCount} inactive).");
      foreach (string issue in actorData.Issues)
      {
        Debug.LogWarning("Actor: " + issue);
      }

      Debug.Log($"Map loaded in {loadTimer.Elapsed.TotalSeconds:F3}s: {string.Join(", ", loadStages)}.");

      Debug.Log($"Read S2M header: author={mapFile.Author}, type={mapFile.MapType}, balanced={mapFile.Balanced}, maxPlayers={mapFile.MaxPlayers}, version={mapFile.Version}; rendered {vegetationData.SupportedInstanceCount} scenery placements including {vegetationData.Grass.Count} grass cards ({vegetationData.InactiveInstanceCount} inactive, {vegetationData.UnsupportedInstanceCount} unsupported records).");
      foreach (string issue in vegetationData.Issues)
      {
        Debug.LogWarning(issue);
      }

      var cameraBounds = new Bounds(mapWorld.transform.TransformPoint(new Vector3(mapFile.MapSize * .5f, 0, mapFile.MapSize * .5f)),
              new Vector3(mapFile.MapSize * gameScale, 0, mapFile.MapSize * gameScale));
      foreach (var surface in mapWorld.GetComponentsInChildren<CameraSurface>())
      {
        foreach (var renderer in surface.GetComponentsInChildren<Renderer>())
        {
          cameraBounds.Encapsulate(renderer.bounds);
        }
      }

      previousBuildingViewCamera = buildingRenderSettings.ViewCamera;
      localPlayer = new LocalPlayerSession(mapWorld.transform, cameraBounds,
        S2MPlayerCameraStart.Resolve(mapFile, terrainSettings, mapWorld.transform), gameScale, playerCameraSettings);

      buildingRenderSettings.ViewCamera = localPlayer.Camera;
      RecordStage("local player camera/controls");
      mapHud = new MapHud();
      mapHud.Show(gameInstallPath, WorldInput);
      mapHud.Minimap.Initialize(
        mapFile,
        mapWorld.transform,
        terrainSettings,
        localPlayer.Controls,
        harvestResources,
        placedActors,
        populationController,
        livery
        );
      RecordStage("map HUD");

      LoadedMapPath = System.IO.Path.GetFullPath(mapPath);
      game.State = GameState.PLAYING;
    }
    catch
    {
      ClearMap();
      game.Simulation.Reset();
      game.State = GameState.MAIN_MENU;
      throw;
    }
    finally
    {
      IsLoadingMap = false;
    }
  }

  private void ClearMap()
  {
    mapHud?.Dispose();
    mapHud = null;

    if (localPlayer != null)
    {
      buildingRenderSettings.ViewCamera = previousBuildingViewCamera;
      localPlayer.Dispose();
      localPlayer = null;
    }

    kingdomStockpiles?.Dispose();
    estateSawpits?.Dispose();
    estateHousing?.Dispose();
    estateConstruction?.Dispose();
    buildingConstruction?.Dispose();
    aiRuntime?.Dispose();
    loadingBlueprints?.Dispose();
    loadingBlueprints = null;
    var game = Game.GetInstance();

    if (game != null)
    {
      if (game.AI == aiRuntime)
      {
        game.AI = null;
      }

      game.Inventory = null;
    }

    kingdomStockpiles = null;
    estateSawpits = null;
    estateHousing = null;
    estateConstruction = null;
    buildingConstruction = null;
    constructionPlanner = null;
    aiRuntime = null;
    Labor = null;
    LoadedMapPath = null;

    if (mapWorld != null)
    {
      mapWorld.SetActive(false);
      Destroy(mapWorld);
      mapWorld = null;
    }
  }

  private void OnDestroy()
  {
    ClearMap();
  }
}
