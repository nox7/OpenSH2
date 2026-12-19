using System;
using System.Collections;
using Assets.Code.Player;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Copy into the test project's runtime assembly. Yield Run with a newly loaded HUD,
/// its router and a 960 by 300 target. Leave hardware input idle during this check.
/// </summary>
public static class WorldInputValidation
{
  /// <summary>Verifies HUD picking, drag cancellation, capture and minimap wheel isolation.</summary>
  public static IEnumerator Run(UIDocument document, WorldInputRouter router)
  {
    var root = document.rootVisualElement;
    var slot = root.Q("minimap-slot");
    var image = slot.Q<Image>("minimap-terrain");
    var world = ScreenPoint(new Vector2(450, 130));
    var hud = ScreenPoint(slot.worldBound.center);
    float initialWidth = image.layout.width;

    foreach (string name in new[] { "minimap-slot", "industry", "frame", "parchment" })
    {
      var bounds = root.Q(name).worldBound;
      var point = name == "frame" ? bounds.position + new Vector2(10, 15) : bounds.center;

      Check(router.IsOverUi(ScreenPoint(point)), name + " allowed world input.");
    }

    Check(!router.IsOverUi(world), "Empty space above the parchment blocked world input.");
    CheckDrags(router, world, hud);

    var future = new VisualElement();

    future.style.position = Position.Absolute;
    future.style.width = 100;
    future.style.height = 80;
    root.Add(future);

    try
    {
      for (int i = 0; i < 10; i++)
      {
        Wheel(slot, -1);
      }

      router.Route(world, 0, 0, 0, 1, 0);
      Check(router.Scroll == 0, "The minimap wheel also zoomed the world.");

      yield return null;
      yield return null;

      Check(router.IsOverUi(ScreenPoint(new Vector2(50, 20))), "New HUD child was ignored.");
      future.CapturePointer(PointerId.mousePointerId);
      Check(router.IsOverUi(world), "Pointer capture leaked to the world.");
      Check(Math.Abs(image.layout.width - initialWidth * 4) < 1, "Ten ticks did not reach maximum zoom.");
    }
    finally
    {
      future.ReleasePointer(PointerId.mousePointerId);
      future.RemoveFromHierarchy();
    }

    Wheel(slot, -1);
    Wheel(slot, 10);

    yield return null;
    yield return null;

    Check(Math.Abs(image.layout.width - initialWidth) < 1, "Zoom did not reset.");
    Check(!router.IsOverUi(world), "Capture remained active after removal.");
  }

  /// <summary>Simulates presses and releases on both sides of the HUD boundary.</summary>
  private static void CheckDrags(
    WorldInputRouter router,
    Vector2 world,
    Vector2 hud
    )
  {
    router.Route(world, 4, 0, 4, 1, 5);
    Check(router.RotationDrag == 5 && router.Scroll == 1 && router.WasPressed(2), "World input blocked.");

    router.Route(hud, 0, 0, 4, 1, 5);
    Check(router.RotationDrag == 0 && router.Scroll == 0 && !router.IsHeld(2), "Drag entered HUD.");

    router.Route(world, 0, 0, 4, 1, 5);
    Check(router.RotationDrag == 0 && router.Scroll == 0, "Cancelled drag resumed.");

    router.Route(world, 0, 4, 0, 0, 0);
    Check(!router.WasReleased(2), "Cancelled drag released in world.");

    router.Route(hud, 1, 0, 1, 0, 0);
    router.Route(world, 0, 1, 0, 0, 0);
    Check(!router.WasReleased(0), "HUD press released in world.");

    router.Route(world, 1, 0, 1, 0, 0);
    router.Route(world, 0, 1, 0, 0, 0);
    Check(router.WasReleased(0), "World click lost.");
  }

  /// <summary>Converts pixel panel coordinates to the input system's bottom-left origin.</summary>
  private static Vector2 ScreenPoint(Vector2 point) => new Vector2(point.x, Screen.height - point.y);

  /// <summary>Dispatches a native wheel event to the minimap through the document hierarchy.</summary>
  private static void Wheel(VisualElement slot, float ticks)
  {
    var input = new Event
    {
      type = EventType.ScrollWheel,
      mousePosition = slot.worldBound.center,
      delta = new Vector2(0, ticks * WheelEvent.scrollDeltaPerTick)
    };

    using var wheel = WheelEvent.GetPooled(input);
    slot.SendEvent(wheel);
  }

  /// <summary>Reports which routing invariant failed.</summary>
  private static void Check(bool condition, string message)
  {
    if (!condition)
    {
      throw new InvalidOperationException(message);
    }
  }
}
