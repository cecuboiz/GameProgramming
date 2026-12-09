using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// All game controls in one place, using the new Input System (#28).
// Every action works with keyboard + mouse AND a gamepad (Xbox / PlayStation):
//   Move   WASD / arrows        | left stick   (away from the camera, Fix #29)
//   Look   mouse                | right stick  (turns the camera behind the hero, Fix #29)
//   Fire   left click           | RT / R2      (at the crosshair, helps aim at monsters near it)
//   Run    Shift                | LB / L1 or left stick press
//   Pause  Esc / P              | Start / Options
//   Car    E / F (get in / out) | Y / Triangle            (#29)
//   Drive  W S A D, Shift turbo | left stick, RT gas, LT brake, LB turbo
//   Gun    Q (next found gun)   | X / Square              (#30)
// It also remembers which device was used last (for on-screen hints),
// shakes the gamepad (rumble) and hides the mouse cursor while playing.
public static class GameInput
{
    public enum Device { KeyboardMouse, Gamepad }
    public static Device Current { get; private set; } = Device.KeyboardMouse;

    static InputAction move, aim, fire, run, pause, back, retry, card1, card2, card3, prevHero, nextHero;
    static InputAction interact, brake, switchGun;
    static float rumbleUntil;
    static int hideCursorFrame = -1;
    static int lockCursorFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        if (move == null) CreateActions();
        var driver = new GameObject("Game Input");
        Object.DontDestroyOnLoad(driver);
        driver.hideFlags = HideFlags.HideInHierarchy;
        driver.AddComponent<Driver>();
    }

    static void CreateActions()
    {
        move = new InputAction("Move", InputActionType.Value);
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
        move.AddBinding("<Gamepad>/leftStick");

        aim = new InputAction("Aim", InputActionType.Value, "<Gamepad>/rightStick");
        fire = Button("Fire", "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
        run = Button("Run", "<Keyboard>/leftShift", "<Keyboard>/rightShift", "<Gamepad>/leftShoulder", "<Gamepad>/leftStickPress");
        pause = Button("Pause", "<Keyboard>/escape", "<Keyboard>/p", "<Gamepad>/start");
        back = Button("Back", "<Keyboard>/escape", "<Gamepad>/buttonEast");
        retry = Button("Retry", "<Keyboard>/r", "<Keyboard>/enter", "<Keyboard>/space");
        card1 = Button("Card1", "<Keyboard>/1", "<Keyboard>/numpad1");
        card2 = Button("Card2", "<Keyboard>/2", "<Keyboard>/numpad2");
        card3 = Button("Card3", "<Keyboard>/3", "<Keyboard>/numpad3");
        prevHero = Button("PrevHero", "<Keyboard>/leftArrow", "<Gamepad>/leftShoulder");
        nextHero = Button("NextHero", "<Keyboard>/rightArrow", "<Gamepad>/rightShoulder");
        interact = Button("Interact", "<Keyboard>/e", "<Keyboard>/f", "<Gamepad>/buttonNorth");
        brake = Button("Brake", "<Gamepad>/leftTrigger");
        switchGun = Button("SwitchGun", "<Keyboard>/q", "<Gamepad>/buttonWest");

        foreach (var a in new[] { move, aim, fire, run, pause, back, retry, card1, card2, card3, prevHero, nextHero, interact, brake, switchGun })
            a.Enable();
    }

    static InputAction Button(string name, params string[] paths)
    {
        var action = new InputAction(name, InputActionType.Button);
        foreach (string p in paths) action.AddBinding(p);
        return action;
    }

    // ----- What the game scripts read -----

    public static Vector2 Move { get { return move.ReadValue<Vector2>(); } }
    public static Vector2 AimStick { get { return aim.ReadValue<Vector2>(); } }
    public static bool FireHeld { get { return fire.IsPressed(); } }
    public static bool RunHeld { get { return run.IsPressed(); } }
    public static bool PausePressed { get { return pause.WasPressedThisFrame(); } }
    public static bool BackPressed { get { return back.WasPressedThisFrame(); } }
    public static bool RetryPressed { get { return retry.WasPressedThisFrame(); } }
    public static bool PrevHeroPressed { get { return prevHero.WasPressedThisFrame(); } }
    public static bool NextHeroPressed { get { return nextHero.WasPressedThisFrame(); } }
    public static bool InteractPressed { get { return interact.WasPressedThisFrame(); } }
    public static bool SwitchGunPressed { get { return switchGun.WasPressedThisFrame(); } }

    // Left mouse button went down this frame (clicking a hero on the main menu, #30).
    public static bool ClickPressed
    {
        get { return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame; }
    }

    // Car pedals (#29). Keyboard: W / S. Gamepad: the stick, or RT = gas and LT = brake.
    public static float Throttle
    {
        get
        {
            float t = Move.y;
            if (Current == Device.Gamepad)
            {
                if (fire.IsPressed()) t += 1f;
                if (brake.IsPressed()) t -= 1f;
            }
            return Mathf.Clamp(t, -1f, 1f);
        }
    }

    // 0 / 1 / 2 when a card key was pressed this frame, otherwise -1.
    public static int CardPressed
    {
        get
        {
            if (card1.WasPressedThisFrame()) return 0;
            if (card2.WasPressedThisFrame()) return 1;
            if (card3.WasPressedThisFrame()) return 2;
            return -1;
        }
    }

    // How far the mouse moved this frame, in pixels (turns the camera, Fix #29).
    public static Vector2 LookDelta
    {
        get { return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero; }
    }

    public static Vector2 MousePosition
    {
        get { return Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(Screen.width / 2f, Screen.height / 2f); }
    }

    // Text for the device in use, e.g. Prompt("ESC = resume", "START = resume").
    public static string Prompt(string keyboardMouse, string gamepad)
    {
        return Current == Device.Gamepad ? gamepad : keyboardMouse;
    }

    // Gamepad vibration (does nothing on keyboard).
    public static void Rumble(float low, float high, float duration)
    {
        Gamepad pad = Gamepad.current;
        if (pad == null || Current != Device.Gamepad) return;
        pad.SetMotorSpeeds(low, high);
        rumbleUntil = Mathf.Max(rumbleUntil, Time.unscaledTime + duration);
    }

    public static void StopRumble()
    {
        if (Gamepad.current != null) Gamepad.current.ResetHaptics();
        rumbleUntil = 0f;
    }

    // Called every frame while actually playing: the colored aim reticle replaces the cursor.
    public static void HideCursorThisFrame()
    {
        hideCursorFrame = Time.frameCount;
    }

    // Called every frame while playing (Fix #29): the cursor is locked to the window center,
    // so the mouse can turn the camera all the way around. Menus and pause free it again.
    public static void LockCursorThisFrame()
    {
        lockCursorFrame = Time.frameCount;
    }

    // Gamepad menus: make sure some button inside root is selected (D-pad / A works then).
    public static void KeepSelection(GameObject root)
    {
        if (Current != Device.Gamepad || root == null || EventSystem.current == null) return;
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected != null && selected.activeInHierarchy && selected.transform.IsChildOf(root.transform)) return;

        foreach (Selectable s in root.GetComponentsInChildren<Selectable>())
        {
            if (!s.interactable || s.navigation.mode == Navigation.Mode.None) continue;
            EventSystem.current.SetSelectedGameObject(s.gameObject);
            return;
        }
    }

    // ----- Runs every frame (survives scene loads) -----

    class Driver : MonoBehaviour
    {
        void Update()
        {
            Gamepad pad = Gamepad.current;
            if (pad != null && (pad.leftStick.ReadValue().sqrMagnitude > 0.1f || pad.rightStick.ReadValue().sqrMagnitude > 0.1f
                || pad.dpad.ReadValue().sqrMagnitude > 0.1f || pad.rightTrigger.isPressed || pad.leftShoulder.isPressed
                || pad.buttonSouth.isPressed || pad.buttonEast.isPressed || pad.buttonNorth.isPressed
                || pad.buttonWest.isPressed || pad.leftTrigger.isPressed || pad.startButton.isPressed))
                Current = Device.Gamepad;

            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            if ((mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 4f || mouse.leftButton.wasPressedThisFrame))
                || (keyboard != null && keyboard.anyKey.wasPressedThisFrame))
                Current = Device.KeyboardMouse;

            if (rumbleUntil > 0f && Time.unscaledTime >= rumbleUntil) StopRumble();
        }

        void LateUpdate()
        {
            bool locked = lockCursorFrame >= Time.frameCount - 1 && Current == Device.KeyboardMouse;
            CursorLockMode mode = locked ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState != mode) Cursor.lockState = mode;
            Cursor.visible = !locked && Current == Device.KeyboardMouse && hideCursorFrame != Time.frameCount;
        }

        void OnDisable()
        {
            StopRumble();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
