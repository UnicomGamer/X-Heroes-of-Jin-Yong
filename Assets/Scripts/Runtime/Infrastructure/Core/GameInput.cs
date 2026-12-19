using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Core
{
    [RequireComponent(typeof(PlayerInput))]
    public sealed class GameInput : MonoBehaviour
    {
        public const string PreferencesKey = "game.input.bindings.v1";
        private static GameInput instance;
        private PlayerInput player;
        private InputActionMap gameplay;
        public static InputActionMap Gameplay => instance.gameplay;
        public static InputActionAsset Actions => instance.player.actions;
        public static Vector3 PointerPosition => Action("Pointer").ReadValue<Vector2>();
        public static InputAction Action(string name) => Gameplay.FindAction(name, true);
        public static bool Pressed(string name) => Action(name).WasPressedThisFrame();
        public static bool Released(string name) => Action(name).WasReleasedThisFrame();
        public static bool Held(string name) => Action(name).IsPressed();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (instance != null) return;
            var host = new GameObject("Game Input");
            host.SetActive(false);
            DontDestroyOnLoad(host);
            host.AddComponent<GameInput>();
            // R5: 输入绑定界面在 Game.UI 程序集；基础设施层不静态引用上层，运行时按类型名挂载。
            var bindingsType = Type.GetType("Game.UI.InputBindingsUI, Game.UI");
            if (bindingsType != null) host.AddComponent(bindingsType);
            host.SetActive(true);
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            player = GetComponent<PlayerInput>();
            var asset = Resources.Load<InputActionAsset>("Input/GameControls");
            if (asset == null) throw new InvalidOperationException("Missing Input/GameControls.inputactions");
            player.actions = Instantiate(asset);
            player.defaultActionMap = "Gameplay";
            player.notificationBehavior = PlayerNotifications.InvokeCSharpEvents;
            gameplay = player.actions.FindActionMap("Gameplay", true);
            if (PlayerPrefs.HasKey(PreferencesKey))
            {
                try { player.actions.LoadBindingOverridesFromJson(PlayerPrefs.GetString(PreferencesKey)); }
                catch (ArgumentException exception) { Debug.LogWarning("Ignoring invalid key bindings: " + exception.Message); }
            }
            player.ActivateInput();
        }

        public static void SaveBindings()
        {
            PlayerPrefs.SetString(PreferencesKey, Actions.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }

        private void OnDestroy()
        {
            if (instance != this) return;
            var asset = player.actions;
            player.actions = null;
            Destroy(asset);
            instance = null;
        }
    }
}
