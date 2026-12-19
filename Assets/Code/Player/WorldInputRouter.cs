using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Assets.Code.Player
{
  /// <summary>Routes mouse input to the world only outside registered UI Toolkit surfaces.</summary>
  public sealed class WorldInputRouter
  {
    private readonly List<VisualElement> roots = new();
    private int uiFrame = -1;
    private int heldByUi;
    private int lastFrame = -1;
    private int worldButtons;
    private int pressed;
    private int released;
    private int held;

    /// <summary>Current mouse position in bottom-left screen coordinates.</summary>
    public Vector2 Position { get; private set; }

    /// <summary>World actions may use this frame's pointer only when this is true.</summary>
    public bool AllowsWorldPointer { get; private set; }

    /// <summary>World camera scroll, preserving the original input sensitivity.</summary>
    public float Scroll { get; private set; }

    /// <summary>Horizontal movement available for world camera rotation.</summary>
    public float RotationDrag { get; private set; }

    /// <summary>True for a new world press. Button indices are left, right and middle.</summary>
    public bool WasPressed(int button) => (pressed & (1 << button)) != 0;

    /// <summary>True while a world press continues without crossing the HUD.</summary>
    public bool IsHeld(int button) => (held & (1 << button)) != 0;

    /// <summary>Only reports releases of gestures that remained in the world.</summary>
    public bool WasReleased(int button) => (released & (1 << button)) != 0;

    /// <summary>Registers a whole document or subtree. Transparent layout containers should ignore picking.</summary>
    public void Register(VisualElement root)
    {
      if (roots.Contains(root))
      {
        return;
      }

      roots.Add(root);
      root.RegisterCallback<PointerDownEvent>(OnDown, TrickleDown.TrickleDown);
      root.RegisterCallback<PointerUpEvent>(OnUp, TrickleDown.TrickleDown);
      root.RegisterCallback<WheelEvent>(OnWheel, TrickleDown.TrickleDown);
    }

    /// <summary>Detaches a HUD surface before its document is removed.</summary>
    public void Unregister(VisualElement root)
    {
      if (!roots.Remove(root))
      {
        return;
      }

      root.UnregisterCallback<PointerDownEvent>(OnDown, TrickleDown.TrickleDown);
      root.UnregisterCallback<PointerUpEvent>(OnUp, TrickleDown.TrickleDown);
      root.UnregisterCallback<WheelEvent>(OnWheel, TrickleDown.TrickleDown);
    }

    /// <summary>Remember ownership even when the target closes itself in its event callback.</summary>
    private void OnDown(PointerDownEvent evt)
    {
      if (evt.pointerId == PointerId.mousePointerId)
      {
        uiFrame = Time.frameCount;
        heldByUi |= 1 << evt.button;
      }
    }

    /// <summary>Keep the release frame blocked even after capture ends.</summary>
    private void OnUp(PointerUpEvent evt)
    {
      if (evt.pointerId == PointerId.mousePointerId)
      {
        uiFrame = Time.frameCount;
        heldByUi &= ~(1 << evt.button);
      }
    }

    /// <summary>Observe wheel events before a control can consume them.</summary>
    private void OnWheel(WheelEvent evt) => uiFrame = Time.frameCount;

    /// <summary>Tests the topmost pick and pointer capture on each registered panel.</summary>
    public bool IsOverUi(Vector2 screenPosition)
    {
      screenPosition.y = Screen.height - screenPosition.y;

      foreach (var root in roots)
      {
        var panel = root.panel;

        if (panel == null)
        {
          continue;
        }

        if (panel.GetCapturingElement(PointerId.mousePointerId) is VisualElement capture &&
            (capture == root || root.Contains(capture)))
        {
          return true;
        }

        var point = RuntimePanelUtils.ScreenToPanel(panel, screenPosition);
        var target = panel.Pick(point);

        if (target != null && (target == root || root.Contains(target)))
        {
          return true;
        }
      }

      return false;
    }

    /// <summary>Reads once per frame after UI event dispatch. World tools share the result in LateUpdate.</summary>
    public void Sample()
    {
      if (lastFrame == Time.frameCount)
      {
        return;
      }

      lastFrame = Time.frameCount;

      if (!Application.isFocused)
      {
        Reset();
        return;
      }

      int down = 0;
      int up = 0;
      int buttons = 0;

      var mouse = Mouse.current;

      if (mouse == null)
      {
        Reset();
        return;
      }

      var pointer = mouse.position.ReadValue();
      float scroll = mouse.scroll.ReadValue().y / 120f;
      float delta = mouse.delta.ReadValue().x;

      for (int i = 0; i < 3; i++)
      {
        var button = i == 0 ? mouse.leftButton : i == 1 ? mouse.rightButton : mouse.middleButton;

        down |= button.wasPressedThisFrame ? 1 << i : 0;
        up |= button.wasReleasedThisFrame ? 1 << i : 0;
        buttons |= button.isPressed ? 1 << i : 0;
      }

      Route(
        pointer,
        down,
        up,
        buttons,
        scroll,
        delta
        );
    }

    /// <summary>Cancel a world drag on HUD entry and suppress UI presses through their release outside the HUD.</summary>
    internal void Route(
      Vector2 pointer,
      int down,
      int up,
      int buttons,
      float scroll,
      float delta
      )
    {
      Position = pointer;

      bool blocked = uiFrame == Time.frameCount || IsOverUi(Position);

      if (blocked)
      {
        heldByUi |= buttons;
        worldButtons = 0;
      }

      AllowsWorldPointer = !blocked && heldByUi == 0;
      heldByUi &= buttons;

      pressed = AllowsWorldPointer ? down : 0;
      worldButtons |= pressed;
      released = AllowsWorldPointer ? up & worldButtons : 0;
      worldButtons &= buttons;
      held = AllowsWorldPointer ? worldButtons : 0;

      Scroll = AllowsWorldPointer ? scroll : 0;
      RotationDrag = IsHeld(2) ? delta : 0;
    }

    /// <summary>Discards stale gestures on focus or device loss.</summary>
    internal void Reset()
    {
      heldByUi = 0;
      worldButtons = 0;
      pressed = 0;
      released = 0;
      held = 0;
      AllowsWorldPointer = false;
      Scroll = 0;
      RotationDrag = 0;
    }
  }
}
