using System.Linq;
using DinoFight.Audio;
using DinoFight.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DinoFight.EditorTools
{
    /// <summary>
    /// Vocabulario visual de la interfaz sobre un lienzo de 640×360: paneles, textos, botones y teclas.
    /// Las posiciones se dan desde la esquina superior izquierda del padre.
    /// </summary>
    internal static class UiKit
    {
        public static readonly Color Ink = SceneKit.Hex("#2b2036");
        public static readonly Color Cream = SceneKit.Hex("#fff3d6");
        public static readonly Color Gold = SceneKit.Hex("#ffd05c");
        public static readonly Color Muted = SceneKit.Hex("#c4b0b8");

        private static string Ui(string name) => $"{ProjectPaths.Art}/UI/{name}.png";
        public static Sprite Sprite(string name) => AssetKit.Load<Sprite>(Ui(name));
        private static PixelFont Font => AssetKit.Load<PixelFont>(ProjectPaths.Art + "/UI/PixelFont.asset");

        // ---------------------------------------------------------------- lienzo

        public static RectTransform Canvas(string name, Transform parent, int order)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(parent, false);
            root.layer = LayerMask.NameToLayer("UI");
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(640f, 360f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referencePixelsPerUnit = ArtImporter.PixelsPerUnit;
            return (RectTransform)root.transform;
        }

        /// <summary>Marco fijo de 640×360 centrado, para que nada se descoloque en pantallas de otra proporción.</summary>
        public static RectTransform SafeFrame(RectTransform canvas)
        {
            RectTransform frame = Node("Frame", canvas);
            frame.anchorMin = frame.anchorMax = frame.pivot = Vector2.one * 0.5f;
            frame.sizeDelta = new Vector2(640f, 360f);
            return frame;
        }

        public static void EventSystem(Transform parent)
        {
            var root = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            root.transform.SetParent(parent, false);
            var module = root.GetComponent<InputSystemUIInputModule>();
            // Se escriben los campos y no las propiedades: estas crean copias temporales que un prefab no conserva.
            AssetKit.Wire(module, ("m_ActionsAsset", AssetKit.Load<InputActionAsset>(ProjectPaths.Controls)),
                ("m_MoveAction", Action("Navigate")), ("m_SubmitAction", Action("Submit")), ("m_CancelAction", Action("Cancel")),
                ("m_PointAction", Action("Point")), ("m_LeftClickAction", Action("Click")), ("m_ScrollWheelAction", Action("ScrollWheel")),
                ("m_MiddleClickAction", null), ("m_RightClickAction", null), ("m_TrackedDevicePositionAction", null), ("m_TrackedDeviceOrientationAction", null));
        }

        public static InputActionReference Action(string name) => AssetDatabase.LoadAllAssetsAtPath(ProjectPaths.Controls)
            .OfType<InputActionReference>().First(r => r.action.actionMap.name == "UI" && r.action.name == name);

        public static SceneTransition Transition(Transform parent)
        {
            RectTransform canvas = Canvas("Transition", parent, 100);
            Image blocker = Stretch(Node("Blocker", canvas)).gameObject.AddComponent<Image>();
            blocker.color = Color.clear;
            var bands = new RectTransform[8];
            for (int i = 0; i < bands.Length; i++)
            {
                RectTransform band = Node("Band", canvas);
                band.anchorMin = new Vector2(0f, i / 8f);
                band.anchorMax = new Vector2(1f, (i + 1) / 8f);
                band.offsetMin = new Vector2(0f, -1f);
                band.offsetMax = new Vector2(0f, 1f);
                band.pivot = new Vector2(0.5f, 0f);
                band.localScale = new Vector3(1f, 0f, 1f);
                var image = band.gameObject.AddComponent<Image>();
                image.color = i % 2 == 0 ? Ink : SceneKit.Hex("#3a2b45");
                image.raycastTarget = false;
                bands[i] = band;
            }
            return AssetKit.Wire(canvas.gameObject.AddComponent<SceneTransition>(), ("bands", bands), ("blocker", blocker));
        }

        // ---------------------------------------------------------------- piezas básicas

        public static RectTransform Node(string name, Transform parent)
        {
            var node = new GameObject(name, typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
            node.transform.SetParent(parent, false);
            return (RectTransform)node.transform;
        }

        public static RectTransform Box(string name, Transform parent, float x, float y, float width, float height)
        {
            RectTransform rect = Node(name, parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        public static RectTransform Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        public static Image Picture(string name, Transform parent, Sprite sprite, float x, float y, float width, float height, bool sliced = false)
        {
            var image = Box(name, parent, x, y, width, height).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.raycastTarget = false;
            return image;
        }

        public static Image Shade(Transform parent, Color color)
        {
            var image = Stretch(Node("Shade", parent)).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Image Panel(string name, Transform parent, float x, float y, float width, float height, bool light = false) =>
            Tiled(Picture(name, parent, Sprite(light ? "panel_light" : "panel"), x, y, width, height));

        /// <summary>Repite la textura en vez de estirarla, para que ningún píxel se deforme.</summary>
        public static Image Tiled(Image image)
        {
            image.type = Image.Type.Tiled;
            return image;
        }

        public static PixelText Text(string name, Transform parent, string content, float x, float y, float width, float height,
            int size = 1, TextAnchor align = TextAnchor.MiddleLeft, Color? color = null, bool outline = false, bool wrap = false)
        {
            var text = Box(name, parent, x, y, width, height).gameObject.AddComponent<PixelText>();
            text.color = color ?? Cream;
            text.raycastTarget = false;
            return AssetKit.Wire(text, ("font", Font), ("text", content), ("pixelSize", size), ("alignment", align), ("outline", outline), ("wrap", wrap));
        }

        public static Image Bar(string name, Transform parent, float x, float y, float width, float height, Color color, bool fromRight)
        {
            Image fill = Picture(name, parent, Sprite("bar_fill"), x, y, width, height);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = fromRight ? 1 : 0;
            fill.color = color;
            return fill;
        }

        // ---------------------------------------------------------------- controles

        public static Button Button(string label, Transform parent, float x, float y, float width, float height = 22f, SoundCue cue = SoundCue.UiConfirm)
        {
            Image back = Tiled(Picture("Button " + label, parent, Sprite("button"), x, y, width, height));
            back.raycastTarget = true;
            Image focus = Tiled(Picture("Focus", back.transform, Sprite("button_focus"), 0f, 0f, width, height));
            RectTransform content = Box("Content", back.transform, 0f, 0f, width, height);
            Text("Label", content, label, 14f, 0f, width - 20f, height - 1f, outline: true);
            var button = back.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = back;
            AddFeedback(button, focus, content, cue);
            return button;
        }

        public static Slider Slider(string label, Transform parent, float x, float y, float width)
        {
            Image back = Tiled(Picture("Slider " + label, parent, Sprite("button"), x, y, width, 24f));
            back.raycastTarget = true;
            Image focus = Tiled(Picture("Focus", back.transform, Sprite("button_focus"), 0f, 0f, width, 24f));
            RectTransform content = Box("Content", back.transform, 0f, 0f, width, 24f);
            Text("Label", content, label, 14f, 0f, 120f, 23f, outline: true);
            float trackX = width - 134f;
            Picture("Track", content, Sprite("bar_frame"), trackX, 5f, 120f, 14f, true);
            RectTransform area = Box("Area", content, trackX + 3f, 8f, 114f, 8f);
            RectTransform fill = Node("Fill", area);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.sizeDelta = Vector2.zero;
            var image = fill.gameObject.AddComponent<Image>();
            image.sprite = Sprite("bar_fill");
            image.color = Gold;
            image.raycastTarget = false;
            var slider = back.gameObject.AddComponent<Slider>();
            slider.transition = Selectable.Transition.None;
            slider.targetGraphic = back;
            slider.fillRect = fill;
            AddFeedback(slider, focus, content, SoundCue.UiMove);
            return slider;
        }

        public static void AddFeedback(Selectable control, Graphic marker, RectTransform content, SoundCue cue, float nudge = 4f) =>
            AssetKit.Wire(control.gameObject.AddComponent<UiFeedback>(), ("channel", DataBuilder.Channel), ("submitCue", cue), ("marker", marker), ("content", content), ("nudge", nudge));

        /// <summary>Navegación vertical en bucle, en el orden dado.</summary>
        public static void Chain(params Selectable[] controls)
        {
            for (int i = 0; i < controls.Length; i++)
                controls[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = controls[(i + controls.Length - 1) % controls.Length],
                    selectOnDown = controls[(i + 1) % controls.Length]
                };
        }

        /// <summary>Fila de teclas o botones de mando. "pad_x" usa su icono; lo demás se dibuja como tecla.</summary>
        public static float Keys(Transform parent, float x, float y, params string[] keys)
        {
            foreach (string key in keys)
            {
                if (key.StartsWith("pad_"))
                {
                    Sprite icon = Sprite(key);
                    Picture(key, parent, icon, x, y + Mathf.Round((17f - icon.rect.height) * 0.5f), icon.rect.width, icon.rect.height);
                    x += icon.rect.width + 2f;
                    continue;
                }
                if (key == "/")
                {
                    Text("Or", parent, "/", x, y, 8f, 16f, 1, TextAnchor.MiddleCenter, Muted);
                    x += 10f;
                    continue;
                }
                float width = key.Length <= 1 ? 15f : 9f + key.Length * 6f;
                Picture("Key " + key, parent, Sprite("key"), x, y, width, 16f, true);
                Text("Label", parent, key, x, y, width, 13f, 1, TextAnchor.MiddleCenter, Ink);
                x += width + 2f;
            }
            return x;
        }

        public static UiPanel AsPanel(GameObject target, Selectable first) => AssetKit.Wire(target.AddComponent<UiPanel>(), ("firstSelected", first));
    }
}
