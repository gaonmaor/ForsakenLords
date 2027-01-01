using System;
using System.Collections.Generic;
using Godot;

namespace ForsakenLords.Input
{
    /// <summary>
    /// Touch-first landscape RTS camera:
    /// - 1-finger drag pans with gentle inertia; short tap emits OnWorldTap.
    /// - 1-finger hold (0.42s) opens Quick Menu / Radial Wheel; holding and then dragging transitions into Box Selection!
    /// - 2-finger pinch zooms smoothly.
    /// - PC support: WASD/Arrow keys, right/middle-drag pan, mouse wheel zoom, left-click tap, right-click quick order, Shift+drag or hold-and-drag box select.
    /// </summary>
    public partial class CameraTouchController : Camera2D
    {
        public event Action<Vector2>? OnWorldTap;
        public event Action<Vector2>? OnWorldDoubleTap;
        public event Action<Vector2>? OnWorldDoubleClick;
        public event Action<Vector2>? OnWorldRightClick;
        public event Action<Vector2, Vector2>? OnWorldLongPress; // (screenPos, worldPos)
        public event Action? OnHoldDragStart;
        public event Action? OnPinchCancelMenu;
        public event Action<Rect2?>? OnLassoUpdate;
        public event Action<Rect2>? OnLassoCommit;

        public bool LassoModeEnabled { get; set; }
        public float MinZoom { get; set; } = 0.52f;
        public float MaxZoom { get; set; } = 1.65f;
        public Vector2 WorldBounds { get; set; } = new(3072f, 2112f);
        public bool InputEnabled { get; set; } = true;
        public bool AllowLongPress { get; set; } = true;
        public bool SuppressSingleFingerDrag { get; set; }

        private readonly Dictionary<int, Vector2> _activeTouches = new();
        private Vector2 _touchStartPos;
        private int _primaryTouchId = -1;
        private int _pendingReleaseTouchId = -1;
        private bool _touchIsDragging;
        private bool _touchHoldCancelled;
        private bool _touchLongPressFired;
        private double _touchDownTimeSec = -10.0;
        private float _prevPinchDist;

        private bool _mousePanning;
        private bool _mousePanIsRight;
        private bool _mouseRightPressedInWorld;
        private bool _mouseRightLongPressFired;
        private bool _mouseRightDragged;
        private double _mouseRightDownTimeSec = -10.0;
        private Vector2 _mouseDownPos;
        private bool _mouseLeftDown;
        private bool _mouseLeftDragged;
        private double _mouseLeftDownTimeSec = -10.0;
        private bool _lassoActive;
        private bool _holdDragLasso;
        private Vector2 _lassoStartScreen;
        private double _lastTouchTapTimeSec = -10.0;
        private Vector2 _lastTouchTapScreenPos;
        private double _lastMouseLeftClickTimeSec = -10.0;
        private Vector2 _lastMouseLeftClickPos;

        private Vector2 _inertia;
        private Vector2 _targetZoom = new(0.95f, 0.95f);
        private Vector2 _zoomAnchorScreen;
        private bool _hasZoomAnchor;
        private float _shakeIntensity;
        private readonly Random _shakeRng = new(42);

        private const float TapThresholdPx = 15f;
        private const float DesktopTouchTapThresholdPx = 24f;
        private const float LongPressWobblePx = 26f;
        private const float DesktopLongPressWobblePx = 38f;
        private const float LongPressDelaySec = 0.28f;
        private const float DesktopLongPressDelaySec = 0.36f;
        private const float DesktopRightLongPressDelaySec = 0.42f;
        private const float HoldDragStartThresholdPx = 14f;
        private const float DesktopHoldDragStartThresholdPx = 22f;
        private const float KeyPanSpeed = 680f;
        private const float JoyPanSpeed = 780f;
        private const float JoyStickDeadzone = 0.18f;
        private const float JoyZoomDeadzone = 0.26f;
        private const double TouchGhostMouseSuppressSec = 0.22;

        private readonly bool _isDesktopOs = OS.GetName() is "Windows" or "Linux" or "macOS";
        private double _lastTouchEventTimeSec = -10.0;
        private bool _touchPanPrimed;

        public float ShakeScale { get; set; } = 1.0f;
        /// <summary>0 = Auto (62% on Windows/desktop touchscreens like ROG Ally for Android-like feel, 100% on Android/Web). Otherwise 0.35..1.50.</summary>
        public float TouchPanSensitivity { get; set; }
        public float EffectiveTouchSensitivity => TouchPanSensitivity > 0.01f
            ? Math.Clamp(TouchPanSensitivity, 0.30f, 1.50f)
            : (_isDesktopOs ? 0.62f : 1.0f);

        private float ActiveTapThresholdPx => _isDesktopOs ? DesktopTouchTapThresholdPx : TapThresholdPx;
        private float ActiveLongPressWobblePx => _isDesktopOs ? DesktopLongPressWobblePx : LongPressWobblePx;
        private float ActiveLongPressDelaySec => _isDesktopOs ? DesktopLongPressDelaySec : LongPressDelaySec;
        private float ActiveHoldDragStartThresholdPx => _isDesktopOs ? DesktopHoldDragStartThresholdPx : HoldDragStartThresholdPx;
        private bool IsGhostMouseFromTouch() => _isDesktopOs && (Time.GetTicksMsec() * 0.001 - _lastTouchEventTimeSec) < TouchGhostMouseSuppressSec;

        public bool TryGetLongPressProgress(out Vector2 screenPos, out float progress)
        {
            screenPos = Vector2.Zero;
            progress = 0f;
            if (!InputEnabled || !AllowLongPress) return false;
            double nowSec = Time.GetTicksMsec() * 0.001;
            if (_activeTouches.Count == 1 && _primaryTouchId >= 0 && !_touchIsDragging && !_touchHoldCancelled && !_touchLongPressFired && !_lassoActive)
            {
                double elapsed = nowSec - _touchDownTimeSec;
                if (elapsed >= 0.08 && elapsed < ActiveLongPressDelaySec)
                {
                    screenPos = _touchStartPos;
                    progress = (float)Math.Clamp((elapsed - 0.08) / (ActiveLongPressDelaySec - 0.08), 0.0, 1.0);
                    return true;
                }
            }
            else if (_mousePanning && _mousePanIsRight && _mouseRightPressedInWorld && !_mouseRightDragged && !_mouseRightLongPressFired)
            {
                Vector2 curMouse = GetViewport().GetMousePosition();
                if (curMouse.DistanceTo(_mouseDownPos) < LongPressWobblePx)
                {
                    double elapsed = nowSec - _mouseRightDownTimeSec;
                    if (elapsed >= 0.08 && elapsed < DesktopRightLongPressDelaySec)
                    {
                        screenPos = _mouseDownPos;
                        progress = (float)Math.Clamp((elapsed - 0.08) / (DesktopRightLongPressDelaySec - 0.08), 0.0, 1.0);
                        return true;
                    }
                }
            }
            return false;
        }

        public void AddShake(float intensity)
        {
            float scaled = intensity * Math.Clamp(ShakeScale, 0f, 1.5f);
            if (scaled <= 0.01f) return;
            _shakeIntensity = Math.Clamp(Math.Max(_shakeIntensity, scaled), 0f, 12f);
        }

        public override void _Ready()
        {
            Enabled = true;
            Zoom = _targetZoom;
            Position = new Vector2(560f, 1680f);
        }

        public void FocusWorldPosition(Vector2 worldPos)
        {
            _inertia = Vector2.Zero;
            Position = ClampToBounds(worldPos);
        }

        public void AdjustZoom(float factor)
        {
            _hasZoomAnchor = false;
            float z = Math.Clamp(_targetZoom.X * factor, MinZoom, MaxZoom);
            _targetZoom = new Vector2(z, z);
        }

        private double _lastDragTimeSec = -10.0;

        public override void _Notification(int what)
        {
            if (what == NotificationApplicationFocusOut || what == NotificationWMWindowFocusOut || what == NotificationApplicationPaused)
            {
                _holdDragLasso = false;
                _lassoActive = false;
                _touchIsDragging = false;
                _touchHoldCancelled = false;
                _touchLongPressFired = false;
                _mouseLeftDown = false;
                _mouseLeftDragged = false;
                _mousePanning = false;
                _mousePanIsRight = false;
                _mouseRightPressedInWorld = false;
                _mouseRightDragged = false;
                _mouseRightLongPressFired = false;
                _activeTouches.Clear();
                _primaryTouchId = -1;
                _inertia = Vector2.Zero;
                OnLassoUpdate?.Invoke(null);
            }
        }

        public void SetZoomImmediate(float zoom)
        {
            float z = Math.Clamp(zoom, MinZoom, MaxZoom);
            _targetZoom = new Vector2(z, z);
            Zoom = _targetZoom;
            _hasZoomAnchor = false;
        }

        public override void _Process(double delta)
        {
            float dt = (float)delta;

            // Smooth zoom lerp (keeps pinch midpoint / mouse cursor point anchored when active)
            if (!Zoom.IsEqualApprox(_targetZoom))
            {
                Vector2 worldBefore = _hasZoomAnchor ? ScreenToWorld(_zoomAnchorScreen) : Vector2.Zero;
                Zoom = Zoom.Lerp(_targetZoom, Math.Clamp(dt * 12f, 0f, 1f));
                if (_hasZoomAnchor)
                {
                    Vector2 worldAfter = ScreenToWorld(_zoomAnchorScreen);
                    Position = ClampToBounds(Position + (worldBefore - worldAfter));
                }
            }
            else
            {
                _hasZoomAnchor = false;
            }

            // Long-press detection (0.42s hold with minimal movement) for Radial Thumb Wheel / Quick Menu
            // and hold-then-drag Box Selection
            if (!InputEnabled)
            {
                if (_holdDragLasso || _lassoActive)
                {
                    _holdDragLasso = false;
                    _lassoActive = false;
                    OnLassoUpdate?.Invoke(null);
                }
                _touchIsDragging = false;
                _touchHoldCancelled = false;
                _touchLongPressFired = false;
                _mouseLeftDown = false;
                _mouseLeftDragged = false;
                _mousePanning = false;
                _mousePanIsRight = false;
                _mouseRightPressedInWorld = false;
                _mouseRightDragged = false;
                _mouseRightLongPressFired = false;
                _inertia = Vector2.Zero;
                _activeTouches.Clear();
                _primaryTouchId = -1;
                _pendingReleaseTouchId = -1;
            }
            if (_pendingReleaseTouchId >= 0)
            {
                // A 1-finger press started on the world and lifted over a HUD widget that swallowed the release before _UnhandledInput
                int relId = _pendingReleaseTouchId;
                _pendingReleaseTouchId = -1;
                if (_activeTouches.Remove(relId))
                {
                    if (relId == _primaryTouchId)
                    {
                        _primaryTouchId = -1;
                        foreach (var kv in _activeTouches) { _primaryTouchId = kv.Key; break; }
                    }
                    if (_activeTouches.Count == 0)
                    {
                        _touchIsDragging = false;
                        _touchHoldCancelled = false;
                        _touchLongPressFired = false;
                    }
                }
            }
            if (InputEnabled && AllowLongPress)
            {
                double nowSec = Time.GetTicksMsec() * 0.001;
                if (_activeTouches.Count == 1 && _primaryTouchId >= 0 && !_touchIsDragging && !_touchHoldCancelled && !_touchLongPressFired && !_lassoActive && (nowSec - _touchDownTimeSec) >= ActiveLongPressDelaySec)
                {
                    _touchLongPressFired = true;
                    OnWorldLongPress?.Invoke(_touchStartPos, ScreenToWorld(_touchStartPos));
                }
                else if (_mousePanning && _mousePanIsRight && _mouseRightPressedInWorld && !_mouseRightDragged && !_mouseRightLongPressFired && (nowSec - _mouseRightDownTimeSec) >= DesktopRightLongPressDelaySec)
                {
                    Vector2 curMouse = GetViewport().GetMousePosition();
                    if (curMouse.DistanceTo(_mouseDownPos) < LongPressWobblePx)
                    {
                        _mouseRightLongPressFired = true;
                        OnWorldLongPress?.Invoke(_mouseDownPos, ScreenToWorld(_mouseDownPos));
                    }
                }
            }

            if (InputEnabled && GetViewport().GuiGetFocusOwner() is not LineEdit and not TextEdit
                && !Godot.Input.IsKeyPressed(Key.Ctrl) && !Godot.Input.IsKeyPressed(Key.Alt))
            {
                Vector2 keyDir = Vector2.Zero;
                if (Godot.Input.IsKeyPressed(Key.W) || Godot.Input.IsKeyPressed(Key.Up)) keyDir.Y -= 1f;
                if (Godot.Input.IsKeyPressed(Key.S) || Godot.Input.IsKeyPressed(Key.Down)) keyDir.Y += 1f;
                if (Godot.Input.IsKeyPressed(Key.A) || Godot.Input.IsKeyPressed(Key.Left)) keyDir.X -= 1f;
                if (Godot.Input.IsKeyPressed(Key.D) || Godot.Input.IsKeyPressed(Key.Right)) keyDir.X += 1f;
                if (keyDir.LengthSquared() > 0.01f)
                {
                    Position += keyDir.Normalized() * (KeyPanSpeed / Math.Max(0.4f, Zoom.X)) * dt;
                    _inertia = Vector2.Zero;
                    _hasZoomAnchor = false;
                }

                // Gamepad / ROG Ally / Steam Deck Left Joystick map scrolling + D-pad nudge + Right Stick Y zoom
                var pads = Godot.Input.GetConnectedJoypads();
                if (pads.Count > 0)
                {
                    Vector2 bestStick = Vector2.Zero;
                    Vector2 dpadDir = Vector2.Zero;
                    float bestZoomAxis = 0f;
                    for (int pi = 0; pi < pads.Count; pi++)
                    {
                        int joyId = pads[pi];
                        Vector2 raw = new(
                            Godot.Input.GetJoyAxis(joyId, JoyAxis.LeftX),
                            Godot.Input.GetJoyAxis(joyId, JoyAxis.LeftY));
                        if (raw.LengthSquared() > bestStick.LengthSquared()) bestStick = raw;

                        if (Godot.Input.IsJoyButtonPressed(joyId, JoyButton.DpadLeft)) dpadDir.X -= 1f;
                        if (Godot.Input.IsJoyButtonPressed(joyId, JoyButton.DpadRight)) dpadDir.X += 1f;
                        if (Godot.Input.IsJoyButtonPressed(joyId, JoyButton.DpadUp)) dpadDir.Y -= 1f;
                        if (Godot.Input.IsJoyButtonPressed(joyId, JoyButton.DpadDown)) dpadDir.Y += 1f;

                        float ry = Godot.Input.GetJoyAxis(joyId, JoyAxis.RightY);
                        if (Math.Abs(ry) > Math.Abs(bestZoomAxis)) bestZoomAxis = ry;
                    }
                    float stickLen = bestStick.Length();
                    if (stickLen > JoyStickDeadzone)
                    {
                        float normMag = Math.Clamp((stickLen - JoyStickDeadzone) / (1f - JoyStickDeadzone), 0f, 1f);
                        float curved = normMag * (0.50f + 0.50f * normMag);
                        Position += (bestStick / stickLen) * curved * (JoyPanSpeed / Math.Max(0.4f, Zoom.X)) * dt;
                        _inertia = Vector2.Zero;
                        _hasZoomAnchor = false;
                    }
                    else if (dpadDir.LengthSquared() > 0.01f)
                    {
                        Position += dpadDir.Normalized() * (JoyPanSpeed * 0.65f / Math.Max(0.4f, Zoom.X)) * dt;
                        _inertia = Vector2.Zero;
                        _hasZoomAnchor = false;
                    }
                    if (Math.Abs(bestZoomAxis) > JoyZoomDeadzone)
                    {
                        float zm = Math.Clamp((Math.Abs(bestZoomAxis) - JoyZoomDeadzone) / (1f - JoyZoomDeadzone), 0f, 1f);
                        float factor = 1f - Math.Sign(bestZoomAxis) * zm * 1.45f * dt;
                        float z = Math.Clamp(_targetZoom.X * factor, MinZoom, MaxZoom);
                        _targetZoom = new Vector2(z, z);
                        _hasZoomAnchor = false;
                    }
                }
            }

            // Apply touch drag inertia when released
            if (_activeTouches.Count == 0 && !_mousePanning && _inertia.LengthSquared() > 4f)
            {
                Position += _inertia * dt;
                _inertia *= MathF.Exp(-8.5f * dt);
            }
            else if (_activeTouches.Count == 0)
            {
                _inertia = Vector2.Zero;
            }

            // Camera micro-shake with smooth exponential decay
            if (_shakeIntensity > 0.1f)
            {
                float ox = ((float)_shakeRng.NextDouble() * 2f - 1f) * _shakeIntensity;
                float oy = ((float)_shakeRng.NextDouble() * 2f - 1f) * _shakeIntensity;
                Offset = new Vector2(ox, oy);
                _shakeIntensity *= MathF.Exp(-9.5f * dt);
            }
            else if (Offset != Vector2.Zero)
            {
                Offset = Vector2.Zero;
                _shakeIntensity = 0f;
            }

            Position = ClampToBounds(Position);
        }

        public override void _Input(InputEvent @event)
        {
            if (!InputEnabled) return;

            if (@event is InputEventMouseButton lmb && lmb.ButtonIndex == MouseButton.Left && !lmb.Pressed && _lassoActive && _mouseLeftDown)
            {
                bool wasHoldDrag = _holdDragLasso;
                _mouseLeftDown = false;
                _mouseLeftDragged = false;
                _holdDragLasso = false;
                _lassoActive = false;
                Rect2 wr = MakeWorldRect(_lassoStartScreen, lmb.Position);
                OnLassoUpdate?.Invoke(null);
                if (wr.Size.X > 10f || wr.Size.Y > 10f) OnLassoCommit?.Invoke(wr);
                else if (!wasHoldDrag) OnWorldTap?.Invoke(ScreenToWorld(lmb.Position));
                GetViewport().SetInputAsHandled();
                return;
            }
            // Intercept hold-then-drag box selection even after a full-screen Quick Menu / Radial Wheel overlay opens
            if (@event is InputEventScreenTouch st)
            {
                _lastTouchEventTimeSec = Time.GetTicksMsec() * 0.001;
                if (st.Pressed && (_holdDragLasso || _lassoActive || _touchLongPressFired || _activeTouches.Count >= 1) && st.Index != _primaryTouchId)
                {
                    // Second finger cancels active lasso/hold-drag/Quick Menu and hands off cleanly to pinch zoom
                    bool hadMenuOrLasso = _holdDragLasso || _lassoActive || _touchLongPressFired;
                    _holdDragLasso = false;
                    _lassoActive = false;
                    _touchLongPressFired = false;
                    _touchHoldCancelled = true;
                    _touchIsDragging = true;
                    _activeTouches[st.Index] = st.Position;
                    _prevPinchDist = ComputePinchDistance();
                    if (hadMenuOrLasso)
                    {
                        OnPinchCancelMenu?.Invoke();
                        OnLassoUpdate?.Invoke(null);
                        GetViewport().SetInputAsHandled();
                    }
                    return;
                }
                if (!st.Pressed && (_holdDragLasso || _lassoActive) && st.Index == _primaryTouchId)
                {
                    bool wasHoldDrag = _holdDragLasso;
                    _holdDragLasso = false;
                    _lassoActive = false;
                    _touchIsDragging = false;
                    _touchHoldCancelled = false;
                    _touchLongPressFired = false;
                    _activeTouches.Remove(st.Index);
                    _primaryTouchId = -1;
                    Rect2 wr = MakeWorldRect(_lassoStartScreen, st.Position);
                    OnLassoUpdate?.Invoke(null);
                    if (wr.Size.X > 10f || wr.Size.Y > 10f) OnLassoCommit?.Invoke(wr);
                    else if (!wasHoldDrag) OnWorldTap?.Invoke(ScreenToWorld(st.Position));
                    GetViewport().SetInputAsHandled();
                    return;
                }
                if (!st.Pressed && _touchLongPressFired && st.Index == _primaryTouchId && !_holdDragLasso && _activeTouches.Count <= 1)
                {
                    // Release after stationary hold (no drag): clear tracking so overlay button receives tap cleanly
                    _touchLongPressFired = false;
                    _activeTouches.Remove(st.Index);
                    _primaryTouchId = -1;
                    return;
                }
                // Clean up world-started drags/pinches even if finger slides onto and lifts over a HUD control that swallows ScreenTouch
                // (never swallow short 1-finger taps when a desktop mouse cursor happens to hover a HUD widget on hybrid touch/mouse devices!)
                if (!st.Pressed && _activeTouches.ContainsKey(st.Index) && (_touchIsDragging || _activeTouches.Count >= 2))
                {
                    _activeTouches.Remove(st.Index);
                    if (st.Index == _primaryTouchId)
                    {
                        _primaryTouchId = -1;
                        foreach (var kv in _activeTouches) { _primaryTouchId = kv.Key; break; }
                    }
                    if (_activeTouches.Count == 1 && _primaryTouchId >= 0 && _activeTouches.TryGetValue(_primaryTouchId, out Vector2 remPos))
                    {
                        _touchStartPos = remPos;
                        _inertia = Vector2.Zero;
                        _hasZoomAnchor = false;
                    }
                    if (_activeTouches.Count < 2) _prevPinchDist = 0f;
                    if (_activeTouches.Count == 0)
                    {
                        _touchIsDragging = false;
                        _touchHoldCancelled = false;
                        _touchLongPressFired = false;
                        if (Time.GetTicksMsec() * 0.001 - _lastDragTimeSec > 0.08) _inertia = Vector2.Zero;
                    }
                }
                else if (!st.Pressed && _activeTouches.ContainsKey(st.Index))
                {
                    // Do not mark handled so normal world taps still reach _UnhandledInput; if HUD swallows the release, _Process purges it before long-press fires!
                    _pendingReleaseTouchId = st.Index;
                }
                return;
            }
            if (@event is InputEventScreenDrag sd && sd.Index == _primaryTouchId && (_holdDragLasso || _lassoActive || (_activeTouches.Count == 1 && _touchLongPressFired)))
            {
                _lastTouchEventTimeSec = Time.GetTicksMsec() * 0.001;
                _activeTouches[sd.Index] = sd.Position;
                if (!_holdDragLasso && !_lassoActive)
                {
                    if (sd.Position.DistanceTo(_touchStartPos) >= ActiveHoldDragStartThresholdPx)
                    {
                        _holdDragLasso = true;
                        _lassoActive = true;
                        _touchIsDragging = true;
                        _lassoStartScreen = _touchStartPos;
                        OnHoldDragStart?.Invoke();
                        OnLassoUpdate?.Invoke(MakeScreenRect(_lassoStartScreen, sd.Position));
                        GetViewport().SetInputAsHandled();
                    }
                    GetViewport().SetInputAsHandled();
                    return;
                }
                OnLassoUpdate?.Invoke(MakeScreenRect(_lassoStartScreen, sd.Position));
                GetViewport().SetInputAsHandled();
                return;
            }
            if (@event is InputEventMouseMotion mm && _mousePanIsRight && _mousePanning && _mouseRightLongPressFired)
            {
                // Keep desktop right-hold Quick Menu / Radial Wheel open without hijacking into box-select lasso on cursor drift
                GetViewport().SetInputAsHandled();
                return;
            }
            if (@event is InputEventMouseMotion mmL && _mouseLeftDown && _holdDragLasso)
            {
                OnLassoUpdate?.Invoke(MakeScreenRect(_lassoStartScreen, mmL.Position));
                GetViewport().SetInputAsHandled();
                return;
            }
            // Keep world-started left-drag marquee box-select and right/middle-drag camera pan alive even when cursor crosses HUD chrome!
            if (@event is InputEventMouseMotion mmActive && (_mousePanning || _mouseLeftDown))
            {
                HandleMouseMotion(mmActive);
                if (_lassoActive || _mouseRightDragged || (_mousePanning && !_mousePanIsRight))
                    GetViewport().SetInputAsHandled();
                return;
            }
            if (@event is InputEventMouseButton mb && !mb.Pressed)
            {
                if (mb.ButtonIndex == MouseButton.Middle && _mousePanning && !_mousePanIsRight)
                {
                    _mousePanning = false;
                    return;
                }
                if (mb.ButtonIndex == MouseButton.Left && _mouseLeftDown && !_holdDragLasso && !_lassoActive)
                {
                    // If Left was pressed in world and released over a HUD widget, do not leave _mouseLeftDown stuck
                    if (GetViewport().GuiGetHoveredControl() != null)
                    {
                        _mouseLeftDown = false;
                        _mouseLeftDragged = false;
                        return;
                    }
                }
                if ((mb.ButtonIndex == MouseButton.Left || mb.ButtonIndex == MouseButton.Right)
                    && (_holdDragLasso || (mb.ButtonIndex == MouseButton.Right && (_mousePanning || _mouseRightLongPressFired))))
                {
                    bool hadLasso = _holdDragLasso;
                    bool hadAnyLasso = _holdDragLasso || _lassoActive;
                    bool hadRightLongPress = mb.ButtonIndex == MouseButton.Right && _mouseRightLongPressFired;
                    bool rightShortClick = mb.ButtonIndex == MouseButton.Right && _mouseRightPressedInWorld && !_mouseRightLongPressFired && !_mouseRightDragged && mb.Position.DistanceTo(_mouseDownPos) < TapThresholdPx;
                    _holdDragLasso = false;
                    _lassoActive = false;
                    _mouseLeftDown = false;
                    _mousePanning = false;
                    _mousePanIsRight = false;
                    _mouseRightPressedInWorld = false;
                    _mouseRightDragged = false;
                    _mouseRightLongPressFired = false;
                    if (!hadLasso && hadAnyLasso) OnLassoUpdate?.Invoke(null);
                    if (hadLasso)
                    {
                        Rect2 wr = MakeWorldRect(_lassoStartScreen, mb.Position);
                        OnLassoUpdate?.Invoke(null);
                        if (wr.Size.X > 10f || wr.Size.Y > 10f) OnLassoCommit?.Invoke(wr);
                        GetViewport().SetInputAsHandled();
                    }
                    else if (hadRightLongPress)
                    {
                        // Consume release so stationary right-hold never leaks into OnWorldRightClick
                        GetViewport().SetInputAsHandled();
                    }
                    else if (rightShortClick)
                    {
                        OnWorldRightClick?.Invoke(ScreenToWorld(mb.Position));
                        GetViewport().SetInputAsHandled();
                    }
                }
            }
        }

        public override void _UnhandledInput(InputEvent @event)
        {
            if (!InputEnabled) return;

            if (@event is InputEventScreenTouch st)
            {
                HandleScreenTouch(st);
                return;
            }
            if (@event is InputEventScreenDrag sd)
            {
                HandleScreenDrag(sd);
                return;
            }
            if (@event is InputEventMouseButton mb)
            {
                HandleMouseButton(mb);
                return;
            }
            if (@event is InputEventMouseMotion mm)
            {
                HandleMouseMotion(mm);
            }
        }

        private void HandleScreenTouch(InputEventScreenTouch st)
        {
            _lastTouchEventTimeSec = Time.GetTicksMsec() * 0.001;
            if (!st.Pressed && st.Index == _pendingReleaseTouchId)
                _pendingReleaseTouchId = -1;
            if (st.Pressed)
            {
                _activeTouches[st.Index] = st.Position;
                if (_activeTouches.Count == 1)
                {
                    _primaryTouchId = st.Index;
                    _touchStartPos = st.Position;
                    _touchIsDragging = false;
                    _touchPanPrimed = false;
                    _touchHoldCancelled = false;
                    _touchLongPressFired = false;
                    _touchDownTimeSec = Time.GetTicksMsec() * 0.001;
                    _inertia = Vector2.Zero;
                    if (LassoModeEnabled)
                    {
                        _lassoActive = true;
                        _lassoStartScreen = st.Position;
                        OnLassoUpdate?.Invoke(new Rect2(st.Position, Vector2.Zero));
                    }
                }
                else if (_activeTouches.Count == 2)
                {
                    _touchIsDragging = true;
                    _touchHoldCancelled = true;
                    _touchLongPressFired = false;
                    _lastTouchTapTimeSec = -10.0;
                    if (_lassoActive) { _lassoActive = false; OnLassoUpdate?.Invoke(null); }
                    _prevPinchDist = ComputePinchDistance();
                }
            }
            else
            {
                if (_lassoActive && st.Index == _primaryTouchId)
                {
                    _lassoActive = false;
                    Rect2 wr = MakeWorldRect(_lassoStartScreen, st.Position);
                    OnLassoUpdate?.Invoke(null);
                    if (wr.Size.X > 10f || wr.Size.Y > 10f) OnLassoCommit?.Invoke(wr);
                    else OnWorldTap?.Invoke(ScreenToWorld(st.Position));
                    _activeTouches.Remove(st.Index);
                    _primaryTouchId = -1;
                    return;
                }
                bool wasTap = _activeTouches.Count == 1 && st.Index == _primaryTouchId && !_touchIsDragging && !_touchLongPressFired;
                _activeTouches.Remove(st.Index);

                if (wasTap)
                {
                    Vector2 world = ScreenToWorld(st.Position);
                    double now = Time.GetTicksMsec() * 0.001;
                    if ((now - _lastTouchTapTimeSec) <= 0.38 && st.Position.DistanceTo(_lastTouchTapScreenPos) <= 48f)
                    {
                        _lastTouchTapTimeSec = -10.0;
                        OnWorldDoubleTap?.Invoke(world);
                    }
                    else
                    {
                        _lastTouchTapTimeSec = now;
                        _lastTouchTapScreenPos = st.Position;
                        OnWorldTap?.Invoke(world);
                    }
                }

                if (_activeTouches.Count < 2)
                    _prevPinchDist = 0f;
                if (_activeTouches.Count == 1)
                {
                    using var e = _activeTouches.GetEnumerator();
                    if (e.MoveNext())
                    {
                        _primaryTouchId = e.Current.Key;
                        _touchStartPos = e.Current.Value;
                        _touchIsDragging = true;
                        _inertia = Vector2.Zero;
                    }
                }
                else if (_activeTouches.Count == 0)
                {
                    _primaryTouchId = -1;
                    if (Time.GetTicksMsec() * 0.001 - _lastDragTimeSec > 0.08)
                        _inertia = Vector2.Zero;
                }
            }
        }

        private void HandleScreenDrag(InputEventScreenDrag sd)
        {
            _lastTouchEventTimeSec = Time.GetTicksMsec() * 0.001;
            // Never inject ghost touches that originated on HUD/Minimap controls into world camera tracking!
            if (!_activeTouches.ContainsKey(sd.Index)) return;
            _activeTouches[sd.Index] = sd.Position;

            if (_activeTouches.Count == 1 && sd.Index == _primaryTouchId)
            {
                float moveDist = sd.Position.DistanceTo(_touchStartPos);
                double heldSec = Time.GetTicksMsec() * 0.001 - _touchDownTimeSec;
                bool inHoldWobbleWindow = AllowLongPress && !_touchHoldCancelled && !_touchIsDragging && heldSec >= 0.08;
                float dragThresh = inHoldWobbleWindow ? ActiveLongPressWobblePx : ActiveTapThresholdPx;
                if (!_touchIsDragging && moveDist >= dragThresh)
                {
                    _touchIsDragging = true;
                    _touchPanPrimed = false; // Skip initial deadzone jump frame so ROG Ally/Windows touch never teleports
                    _touchHoldCancelled = true;
                }
                if (!_touchHoldCancelled && moveDist >= ActiveLongPressWobblePx)
                    _touchHoldCancelled = true;

                if (_lassoActive)
                {
                    OnLassoUpdate?.Invoke(MakeScreenRect(_lassoStartScreen, sd.Position));
                }
                else if (_touchIsDragging && !SuppressSingleFingerDrag)
                {
                    if (!_touchPanPrimed)
                    {
                        _touchPanPrimed = true;
                        _lastDragTimeSec = Time.GetTicksMsec() * 0.001;
                        return;
                    }
                    _hasZoomAnchor = false;
                    _lastDragTimeSec = Time.GetTicksMsec() * 0.001;
                    float maxStepPx = _isDesktopOs ? 78f : 128f;
                    Vector2 clampedRel = sd.Relative.LimitLength(maxStepPx);
                    float sens = EffectiveTouchSensitivity;
                    Vector2 worldDelta = (-clampedRel * sens) / Zoom;
                    Position = ClampToBounds(Position + worldDelta);
                    float frameDt = Math.Clamp((float)GetProcessDeltaTime(), 1f / 240f, 1f / 15f);
                    Vector2 instVel = worldDelta / frameDt;
                    float maxInertia = _isDesktopOs ? 1350f : 2200f;
                    _inertia = _inertia.Lerp(instVel, _isDesktopOs ? 0.25f : 0.35f).LimitLength(maxInertia);
                }
            }
            else if (_activeTouches.Count >= 2)
            {
                float dist = ComputePinchDistance();
                if (_prevPinchDist > 10f && dist > 10f)
                {
                    float factor = dist / _prevPinchDist;
                    float z = Math.Clamp(_targetZoom.X * factor, MinZoom, MaxZoom);
                    _zoomAnchorScreen = ComputePinchMidpoint();
                    _hasZoomAnchor = true;
                    _targetZoom = new Vector2(z, z);
                }
                _prevPinchDist = dist;
            }
        }

        private void HandleMouseButton(InputEventMouseButton mb)
        {
            if (mb.ButtonIndex != MouseButton.WheelUp && mb.ButtonIndex != MouseButton.WheelDown && IsGhostMouseFromTouch())
                return;
            if (mb.ButtonIndex == MouseButton.WheelUp && mb.Pressed)
            {
                float z = Math.Clamp(_targetZoom.X * 1.12f, MinZoom, MaxZoom);
                _zoomAnchorScreen = mb.Position;
                _hasZoomAnchor = true;
                _targetZoom = new Vector2(z, z);
                return;
            }
            if (mb.ButtonIndex == MouseButton.WheelDown && mb.Pressed)
            {
                float z = Math.Clamp(_targetZoom.X * 0.89f, MinZoom, MaxZoom);
                _zoomAnchorScreen = mb.Position;
                _hasZoomAnchor = true;
                _targetZoom = new Vector2(z, z);
                return;
            }
            if (mb.ButtonIndex == MouseButton.Middle || mb.ButtonIndex == MouseButton.Right)
            {
                if (mb.Pressed)
                {
                    _mousePanning = true;
                    _mousePanIsRight = mb.ButtonIndex == MouseButton.Right;
                    _mouseDownPos = mb.Position;
                    _mouseRightLongPressFired = false;
                    if (_mousePanIsRight)
                    {
                        _mouseRightPressedInWorld = true;
                        _mouseRightDragged = false;
                        _mouseRightDownTimeSec = Time.GetTicksMsec() * 0.001;
                    }
                }
                else
                {
                    bool wasRightClick = mb.ButtonIndex == MouseButton.Right && _mouseRightPressedInWorld && !_mouseRightLongPressFired && !_mouseRightDragged && mb.Position.DistanceTo(_mouseDownPos) < TapThresholdPx;
                    _mousePanning = false;
                    _mousePanIsRight = false;
                    _mouseRightPressedInWorld = false;
                    _mouseRightDragged = false;
                    _mouseRightLongPressFired = false;
                    if (wasRightClick)
                        OnWorldRightClick?.Invoke(ScreenToWorld(mb.Position));
                }
                return;
            }
            if (mb.ButtonIndex == MouseButton.Left)
            {
                if (mb.Pressed)
                {
                    _mouseLeftDown = true;
                    _mouseLeftDragged = false;
                    _mouseLeftDownTimeSec = Time.GetTicksMsec() * 0.001;
                    _mouseDownPos = mb.Position;
                    if (LassoModeEnabled)
                    {
                        _lassoActive = true;
                        _lassoStartScreen = mb.Position;
                        OnLassoUpdate?.Invoke(new Rect2(mb.Position, Vector2.Zero));
                    }
                }
                else if (_mouseLeftDown)
                {
                    _mouseLeftDown = false;
                    if (_lassoActive)
                    {
                        _lassoActive = false;
                        Rect2 wr = MakeWorldRect(_lassoStartScreen, mb.Position);
                        OnLassoUpdate?.Invoke(null);
                        if (wr.Size.X > 10f || wr.Size.Y > 10f) OnLassoCommit?.Invoke(wr);
                        else OnWorldTap?.Invoke(ScreenToWorld(mb.Position));
                    }
                    else if (!_mouseLeftDragged)
                    {
                        Vector2 world = ScreenToWorld(mb.Position);
                        double now = Time.GetTicksMsec() * 0.001;
                        if ((now - _lastMouseLeftClickTimeSec) <= 0.36 && mb.Position.DistanceTo(_lastMouseLeftClickPos) <= 24f)
                        {
                            _lastMouseLeftClickTimeSec = -10.0;
                            OnWorldDoubleClick?.Invoke(world);
                        }
                        else
                        {
                            _lastMouseLeftClickTimeSec = now;
                            _lastMouseLeftClickPos = mb.Position;
                            OnWorldTap?.Invoke(world);
                        }
                    }
                }
            }
        }

        private void HandleMouseMotion(InputEventMouseMotion mm)
        {
            if (IsGhostMouseFromTouch()) return;
            if (_mousePanning)
            {
                MouseButtonMask panMask = _mousePanIsRight ? MouseButtonMask.Right : MouseButtonMask.Middle;
                if ((mm.ButtonMask & panMask) == 0)
                {
                    _mousePanning = false;
                    _mousePanIsRight = false;
                    _mouseRightPressedInWorld = false;
                    _mouseRightDragged = false;
                    return;
                }
                if (_mousePanIsRight && !_mouseRightDragged)
                {
                    if (mm.Position.DistanceTo(_mouseDownPos) >= TapThresholdPx)
                        _mouseRightDragged = true;
                    else
                        return; // Prevent micro-jitter from drifting camera or shifting right-click world coords
                }
                Position = ClampToBounds(Position - mm.Relative / Zoom);
            }
            else if (_mouseLeftDown)
            {
                if ((mm.ButtonMask & MouseButtonMask.Left) == 0)
                {
                    _mouseLeftDown = false;
                    _mouseLeftDragged = false;
                    if (_lassoActive) { _lassoActive = false; OnLassoUpdate?.Invoke(null); }
                    return;
                }
                if (_lassoActive)
                {
                    OnLassoUpdate?.Invoke(MakeScreenRect(_lassoStartScreen, mm.Position));
                    return;
                }
                if (!_mouseLeftDragged && !SuppressSingleFingerDrag && mm.Position.DistanceTo(_mouseDownPos) >= TapThresholdPx)
                {
                    _mouseLeftDragged = true;
                    _lassoActive = true;
                    _lassoStartScreen = _mouseDownPos;
                    OnLassoUpdate?.Invoke(MakeScreenRect(_lassoStartScreen, mm.Position));
                }
            }
        }

        private static Rect2 MakeScreenRect(Vector2 a, Vector2 b) =>
            new(new Vector2(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y)), new Vector2(Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y)));

        private Rect2 MakeWorldRect(Vector2 screenA, Vector2 screenB)
        {
            Vector2 wa = ScreenToWorld(screenA);
            Vector2 wb = ScreenToWorld(screenB);
            return new Rect2(new Vector2(Math.Min(wa.X, wb.X), Math.Min(wa.Y, wb.Y)), new Vector2(Math.Abs(wb.X - wa.X), Math.Abs(wb.Y - wa.Y)));
        }

        private float ComputePinchDistance()
        {
            using var e = _activeTouches.Values.GetEnumerator();
            if (!e.MoveNext()) return 0f;
            Vector2 a = e.Current;
            if (!e.MoveNext()) return 0f;
            Vector2 b = e.Current;
            return a.DistanceTo(b);
        }

        private Vector2 ComputePinchMidpoint()
        {
            using var e = _activeTouches.Values.GetEnumerator();
            if (!e.MoveNext()) return GetViewportRect().Size * 0.5f;
            Vector2 a = e.Current;
            if (!e.MoveNext()) return a;
            Vector2 b = e.Current;
            return (a + b) * 0.5f;
        }

        public Vector2 ScreenToWorld(Vector2 screenPos)
        {
            return GetCanvasTransform().AffineInverse() * screenPos;
        }

        private Vector2 ClampToBounds(Vector2 pos)
        {
            Vector2 vp = GetViewportRect().Size / Zoom;
            float halfW = vp.X * 0.5f;
            float halfH = vp.Y * 0.5f;
            float cx = halfW * 2f >= WorldBounds.X
                ? WorldBounds.X * 0.5f
                : Math.Clamp(pos.X, halfW, WorldBounds.X - halfW);
            float cy = halfH * 2f >= WorldBounds.Y
                ? WorldBounds.Y * 0.5f
                : Math.Clamp(pos.Y, halfH, WorldBounds.Y - halfH);
            return new Vector2(cx, cy);
        }
    }
}
