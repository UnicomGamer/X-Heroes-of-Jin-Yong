using Game.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Game.Tests
{
    public class InputBindingsTests : InputTestFixture
    {
        private InputActionAsset actions;
        private Keyboard keyboard;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            actions = Object.Instantiate(Resources.Load<InputActionAsset>("Input/GameControls"));
            keyboard = InputSystem.AddDevice<Keyboard>();
            actions.FindActionMap("Gameplay", true).Enable();
        }

        [TearDown]
        public override void TearDown()
        {
            actions.Disable();
            Object.DestroyImmediate(actions);
            base.TearDown();
        }

        [TestCase("RoleList", Key.Q)]
        [TestCase("Move", Key.W)]
        [TestCase("Item", Key.E)]
        [TestCase("Rest", Key.R)]
        [TestCase("Cancel", Key.Escape)]
        [TestCase("ShowBars", Key.Tab)]
        [TestCase("QuickSave", Key.F1)]
        [TestCase("QuickLoad", Key.F2)]
        [TestCase("Debug", Key.F9)]
        [TestCase("AdvanceDialogue", Key.Space)]
        public void DefaultShortcutTriggersAction(string name, Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            InputSystem.Update();
            Assert.That(actions.FindAction("Gameplay/" + name, true).IsPressed(), Is.True);
        }

        [Test]
        public void BindingOverrideSurvivesSerializationAndCanBeReset()
        {
            var action = actions.FindAction("Gameplay/Move", true);
            action.ApplyBindingOverride(0, "<Keyboard>/a");
            string saved = actions.SaveBindingOverridesAsJson();
            var restored = InputActionAsset.FromJson(Resources.Load<InputActionAsset>("Input/GameControls").ToJson());
            try
            {
                restored.LoadBindingOverridesFromJson(saved);
                var move = restored.FindAction("Gameplay/Move", true);
                move.Enable();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.A));
                InputSystem.Update();
                Assert.That(move.IsPressed(), Is.True);
                restored.RemoveAllBindingOverrides();
                Assert.That(move.bindings[0].effectivePath, Is.EqualTo("<Keyboard>/w"));
            }
            finally
            {
                restored.Disable();
                Object.DestroyImmediate(restored);
            }
        }

        [Test]
        public void GameplayCanBeSuspendedWithoutDisablingUi()
        {
            var ui = actions.FindActionMap("UI", true);
            ui.Enable();
            actions.FindActionMap("Gameplay", true).Disable();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q, Key.Enter));
            InputSystem.Update();
            Assert.That(actions.FindAction("Gameplay/RoleList", true).IsPressed(), Is.False);
            Assert.That(actions.FindAction("UI/Submit", true).IsPressed(), Is.True);
        }

        [Test]
        public void PointerAndMousePressAreAvailableWithoutKeyboard()
        {
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(250, 150) }.WithButton(MouseButton.Left));
                InputSystem.Update();
                Assert.That(actions.FindAction("Gameplay/Pointer", true).ReadValue<Vector2>(), Is.EqualTo(new Vector2(250, 150)));
                Assert.That(actions.FindAction("Gameplay/Primary", true).IsPressed(), Is.True);
            }
            finally { InputSystem.RemoveDevice(mouse); }
        }
    }
}
