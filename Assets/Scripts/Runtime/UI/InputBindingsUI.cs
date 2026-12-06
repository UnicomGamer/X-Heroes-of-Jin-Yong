using System;
using Game.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class InputBindingsUI : MonoBehaviour
    {
        private static readonly string[] ActionNames = { "RoleList", "Move", "Item", "Rest", "Cancel", "ShowBars", "QuickSave", "QuickLoad", "Debug", "AdvanceDialogue" };
        private static readonly string[] Labels = { "角色列表", "移动", "物品", "休息", "返回 / 取消", "显示状态条", "快速存档", "快速读档", "调试", "推进对话" };
        private readonly Text[] bindingLabels = new Text[ActionNames.Length];
        private GameObject modal;
        private Button entryButton;
        private Text status;
        private Font font;
        private InputActionRebindingExtensions.RebindingOperation operation;
        private bool resumeGameplay;
        private GameObject previousSelection;

        private void Start()
        {
            font = Resources.Load<Font>("fonts/MSYaHei");
            var canvasObject = new GameObject("Input Settings", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            var entry = Button(canvasObject.transform, "按键设置", Open);
            entryButton = entry;
            var entryRect = entry.GetComponent<RectTransform>();
            entryRect.anchorMin = entryRect.anchorMax = entryRect.pivot = new Vector2(1, 1);
            entryRect.anchoredPosition = new Vector2(-24, -24);
            entryRect.sizeDelta = new Vector2(130, 42);

            modal = new GameObject("Bindings Modal", typeof(RectTransform), typeof(Image));
            modal.transform.SetParent(canvasObject.transform, false);
            Stretch(modal.GetComponent<RectTransform>());
            modal.GetComponent<Image>().color = new Color(0, 0, 0, 0.85f);
            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            panel.transform.SetParent(modal.transform, false);
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.12f, 0.04f);
            panelRect.anchorMax = new Vector2(0.88f, 0.96f);
            panelRect.offsetMin = panelRect.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0.08f, 0.11f, 0.13f, 1);
            var layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 14, 14);
            layout.spacing = 5;
            layout.childControlHeight = layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            var title = Label(panel.transform, "按键设置", 26);
            title.gameObject.AddComponent<LayoutElement>().preferredHeight = 38;
            for (int index = 0; index < ActionNames.Length; index++)
            {
                int row = index;
                var button = Button(panel.transform, "", () => Rebind(row));
                button.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
                bindingLabels[index] = button.GetComponentInChildren<Text>();
            }
            status = Label(panel.transform, "选择一项后按新键；Esc 取消改键。", 18);
            status.gameObject.AddComponent<LayoutElement>().preferredHeight = 35;
            var reset = Button(panel.transform, "恢复默认按键", ResetBindings);
            reset.gameObject.AddComponent<LayoutElement>().preferredHeight = 38;
            var close = Button(panel.transform, "关闭", Close);
            close.gameObject.AddComponent<LayoutElement>().preferredHeight = 38;
            var buttons = panel.GetComponentsInChildren<Button>();
            for (int index = 0; index < buttons.Length; index++)
            {
                var navigation = new Navigation { mode = Navigation.Mode.Explicit };
                navigation.selectOnUp = buttons[(index + buttons.Length - 1) % buttons.Length];
                navigation.selectOnDown = buttons[(index + 1) % buttons.Length];
                navigation.selectOnLeft = navigation.selectOnUp;
                navigation.selectOnRight = navigation.selectOnDown;
                buttons[index].navigation = navigation;
            }
            modal.SetActive(false);
        }

        private void Open()
        {
            if (modal.activeSelf) return;
            previousSelection = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
            resumeGameplay = GameInput.Gameplay.enabled;
            GameInput.Gameplay.Disable();
            modal.SetActive(true);
            entryButton.interactable = false;
            RefreshLabels();
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(bindingLabels[0].GetComponentInParent<Button>().gameObject);
        }

        private void Close()
        {
            operation?.Cancel();
            modal.SetActive(false);
            entryButton.interactable = true;
            if (resumeGameplay) GameInput.Gameplay.Enable();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(previousSelection);
        }

        private void Rebind(int index)
        {
            operation?.Cancel();
            var action = GameInput.Action(ActionNames[index]);
            string previousPath = action.bindings[0].overridePath;
            status.text = "请按新的键盘按键（Esc 取消）…";
            operation = action.PerformInteractiveRebinding(0)
                .WithControlsHavingToMatchPath("<Keyboard>")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnComplete(rebind =>
                {
                    string path = action.bindings[0].effectivePath;
                    bool duplicate = false;
                    foreach (string name in ActionNames)
                    {
                        var other = GameInput.Action(name);
                        if (other != action && string.Equals(other.bindings[0].effectivePath, path, StringComparison.OrdinalIgnoreCase)) duplicate = true;
                    }
                    if (duplicate)
                    {
                        if (previousPath == null) action.RemoveBindingOverride(0);
                        else action.ApplyBindingOverride(0, previousPath);
                        status.text = "该按键已被使用，请选择另一个按键。";
                    }
                    else
                    {
                        GameInput.SaveBindings();
                        status.text = "按键已保存。";
                    }
                    rebind.Dispose();
                    operation = null;
                    RefreshLabels();
                })
                .OnCancel(rebind =>
                {
                    rebind.Dispose();
                    operation = null;
                    status.text = "已取消改键。";
                })
                .Start();
        }

        private void ResetBindings()
        {
            operation?.Cancel();
            GameInput.Actions.RemoveAllBindingOverrides();
            GameInput.SaveBindings();
            RefreshLabels();
            status.text = "已恢复默认按键。";
        }

        private void RefreshLabels()
        {
            for (int index = 0; index < ActionNames.Length; index++)
                bindingLabels[index].text = Labels[index] + "    " + GameInput.Action(ActionNames[index]).GetBindingDisplayString(0);
        }

        private void OnDestroy() => operation?.Dispose();

        private Text Label(Transform parent, string value, int size)
        {
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(parent, false);
            var text = label.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.text = value;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }

        private Button Button(Transform parent, string text, UnityEngine.Events.UnityAction clicked)
        {
            var target = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
            target.transform.SetParent(parent, false);
            target.GetComponent<Image>().color = new Color(0.17f, 0.23f, 0.26f, 1);
            var button = target.GetComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(0.7f, 0.85f, 1, 1);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;
            button.onClick.AddListener(clicked);
            Stretch(Label(target.transform, text, 20).rectTransform);
            return button;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
