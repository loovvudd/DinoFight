using System.Linq;
using DinoFight.Audio;
using DinoFight.Data;
using DinoFight.EditorTools.Voxels;
using DinoFight.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DinoFight.EditorTools
{
    /// <summary>Escenas de menú principal y de selección, con su diorama de fondo.</summary>
    internal static class MenuBuilder
    {
        public static void Run()
        {
            BuildMainMenu();
            BuildCharacterSelect();
        }

        private static Transform NewScene(Vector3 cameraPosition, Vector3 cameraAngles, float fieldOfView)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Transform world = new GameObject("World").transform;
            Mesh island = SceneKit.Mesh("Jungle_Island", () => VoxelModels.Island(136, 34, 48, BiomePalette.Jungle, 11, false, true), SceneKit.Voxel, new Vector3(0.5f, 1f, 0.28f));
            SceneKit.Prop(island, world, Vector3.zero);
            StageBuilder.JungleScenery(world);

            GameObject camera = SceneKit.Empty("Menu Camera", null, cameraPosition);
            camera.transform.rotation = Quaternion.Euler(cameraAngles);
            SceneKit.Camera(camera, fieldOfView);
            SceneKit.Sway(camera, new Vector3(0.35f, 0.12f, 0f), Vector3.zero, 16f);
            AssetKit.Wire(camera.GetComponent<Stage.AmbientMotion>(), ("stepsPerSecond", 0f));
            PrefabUtility.InstantiatePrefab(AssetKit.Load<GameObject>(PrefabBuilder.AudioPath));
            UiKit.EventSystem(null);
            return world;
        }

        private static void Save(string name) => EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), $"{ProjectPaths.Scenes}/{name}.unity");

        // ---------------------------------------------------------------- menú principal

        private static void BuildMainMenu()
        {
            Transform world = NewScene(new Vector3(-2.6f, 2.6f, -10.5f), new Vector3(5f, 0f, 0f), 40f);
            SceneKit.Dino("doux", world, new Vector3(-0.4f, 0f, 0.2f), FighterClip.Idle, false, 1.25f, 0f);
            SceneKit.Dino("mort", world, new Vector3(1.6f, 0f, -0.2f), FighterClip.Bite, true, 1.25f, 0.4f);
            SceneKit.Dino("vita", world, new Vector3(-1.9f, 0f, 1.2f), FighterClip.Victory, false, 1.1f, 0.3f);
            SceneKit.Dino("tard", world, new Vector3(3.2f, 0f, 1f), FighterClip.Idle, true, 1.25f, 0.7f);

            SceneTransition transition = UiKit.Transition(null);
            RectTransform canvas = UiKit.Canvas("Main Menu", null, 0);
            RectTransform frame = UiKit.SafeFrame(canvas);

            RectTransform main = UiKit.Box("Main", frame, 0f, 0f, 640f, 360f);
            Sprite logo = UiKit.Sprite("logo");
            UiKit.Picture("Logo", main, logo, 20f, 10f, logo.rect.width, logo.rect.height);
            string[] labels = { "1 JUGADOR", "MULTIJUGADOR", "ENTRENAR", "CONTROLES", "OPCIONES", "CRÉDITOS", "SALIR" };
            Button[] buttons = labels.Select((label, i) => UiKit.Button(label, main, 36f, 134f + i * 27f, 170f, 22f)).ToArray();
            UiKit.Chain(buttons);
            float next = UiKit.Keys(main, 36f, 331f, "↑", "↓", "/", "pad_stick");
            UiKit.Text("Hint", main, "MOVER", next + 2f, 331f, 60f, 15f, 1, TextAnchor.MiddleLeft, null, true);
            next = UiKit.Keys(main, next + 46f, 331f, "ENTER", "/", "pad_a");
            UiKit.Text("Hint", main, "ACEPTAR", next + 2f, 331f, 80f, 15f, 1, TextAnchor.MiddleLeft, null, true);
            UiPanel mainPanel = UiKit.AsPanel(main.gameObject, buttons[0]);

            (UiPanel panel, Button back)[] subs = { BuildControls(frame), BuildSettings(frame), BuildCredits(frame) };
            AssetKit.Wire(canvas.gameObject.AddComponent<MainMenuScreen>(), ("session", DataBuilder.Session), ("channel", DataBuilder.Channel), ("transition", transition),
                ("cancelAction", UiKit.Action("Cancel")), ("mainPanel", mainPanel), ("soloButton", buttons[0]), ("multiplayerButton", buttons[1]),
                ("trainingButton", buttons[2]), ("quitButton", buttons[6]),
                ("subPanels", subs.Select((sub, i) => new (string, object)[] { ("opener", buttons[3 + i]), ("panel", sub.panel), ("back", sub.back) }).ToArray()));
            Save("MainMenu");
        }

        private static (RectTransform root, Button back) Window(Transform frame, string title, float width, float height)
        {
            RectTransform root = UiKit.Box(title, frame, 0f, 0f, 640f, 360f);
            float x = (640f - width) * 0.5f, y = (360f - height) * 0.5f;
            UiKit.Panel("Window", root, x, y, width, height);
            UiKit.Text("Title", root, title, x, y + 9f, width, 20f, 2, TextAnchor.MiddleCenter, UiKit.Gold, true);
            return (root, UiKit.Button("VOLVER", root, 270f, y + height - 34f, 100f, 22f, SoundCue.UiBack));
        }

        private static (UiPanel, Button) BuildControls(Transform frame)
        {
            (RectTransform root, Button back) = Window(frame, "CONTROLES", 584f, 332f);
            float[] columns = { 46f, 166f, 316f, 462f };
            string[] headers = { "ACCIÓN", "TECLADO IZQUIERDO", "TECLADO DERECHO", "MANDO" };
            for (int i = 0; i < 4; i++) UiKit.Text(headers[i], root, headers[i], columns[i], 48f, 130f, 14f, 1, TextAnchor.MiddleLeft, UiKit.Gold);
            (string action, string[] left, string[] right, string[] pad)[] rows =
            {
                ("MOVERSE", new[] { "A", "D" }, new[] { "←", "→" }, new[] { "pad_stick" }),
                ("SALTAR", new[] { "W", "/", "ESPACIO" }, new[] { "↑" }, new[] { "pad_a", "/", "pad_y" }),
                ("ATACAR", new[] { "F" }, new[] { "J" }, new[] { "pad_x" }),
                ("ESPECIAL", new[] { "MANTENER F" }, new[] { "MANTENER J" }, new[] { "MANTENER", "pad_x" }),
                ("BLOQUEAR", new[] { "G" }, new[] { "K" }, new[] { "pad_lt", "/", "pad_rt" }),
                ("EMBESTIR", new[] { "H", "/", "SHIFT" }, new[] { "L" }, new[] { "pad_b", "/", "pad_rb" }),
                ("BAJAR", new[] { "S" }, new[] { "↓" }, new[] { "pad_stick" }),
                ("PAUSA", new[] { "ESC" }, new[] { "ESC" }, new[] { "pad_start" })
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float y = 63f + i * 21f;
                if (i % 2 == 0)
                {
                    Image stripe = UiKit.Picture("Stripe", root, UiKit.Sprite("white"), 40f, y - 2f, 560f, 21f);
                    stripe.color = new Color(1f, 1f, 1f, 0.06f);
                }
                UiKit.Text("Action", root, rows[i].action, columns[0], y, 110f, 16f);
                UiKit.Keys(root, columns[1], y, rows[i].left);
                UiKit.Keys(root, columns[2], y, rows[i].right);
                UiKit.Keys(root, columns[3], y, rows[i].pad);
            }
            UiKit.Text("Tips", root,
                "CUANTO MÁS PORCENTAJE, MÁS LEJOS SALES VOLANDO. ECHA AL RIVAL DEL ESCENARIO\nMANTÉN ATACAR DURANTE CUALQUIER GOLPE PARA ENLAZAR CON EL ESPECIAL DE TU DINOSAURIO\nATACA 3 VECES: CADENA    ABAJO: COLETAZO    LADO: PATADA    ARRIBA: GANCHO\nEN EL AIRE: GIRO, PATADA O PISOTÓN. AL ACERTAR, SALTA, EMBISTE O CAMBIA DE ATAQUE\nBLOQUEAR EN EL INSTANTE JUSTO DESVÍA Y ATURDE",
                46f, 234f, 548f, 62f, 1, TextAnchor.UpperLeft, UiKit.Muted);
            return (UiKit.AsPanel(root.gameObject, back), back);
        }

        private static (UiPanel, Button) BuildItems(Transform frame)
        {
            const int columns = 6;
            const float left = 143f, top = 72f, step = 60f, size = 52f;
            (RectTransform root, Button back) = Window(frame, "OBJETOS", 400f, 288f);
            var toggles = new Button[DataBuilder.ItemRules.Items.Count];
            for (int i = 0; i < toggles.Length; i++)
            {
                Image slot = UiKit.Panel("Item " + DataBuilder.ItemRules.Items[i].name, root, left + i % columns * step, top + i / columns * step, size, size, true);
                slot.raycastTarget = true;
                RectTransform content = UiKit.Box("Content", slot.transform, 0f, 0f, size, size);
                Image icon = UiKit.Picture("Icon", content, DataBuilder.ItemRules.Items[i].Icon, 6f, 6f, 40f, 40f);
                Image crossed = UiKit.Picture("Crossed", content, UiKit.Sprite("crossed"), 12f, 12f, 28f, 28f);
                Image focus = UiKit.Picture("Focus", slot.transform, UiKit.Sprite("cursor"), -3f, -3f, size + 6f, size + 6f, true);
                focus.color = UiKit.Gold;
                Button button = slot.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                UiKit.AddFeedback(button, focus, content, SoundCue.None, 0f);
                AssetKit.Wire(slot.gameObject.AddComponent<ItemToggle>(), ("button", button), ("icon", icon), ("crossedOut", crossed));
                toggles[i] = button;
            }
            PixelText itemName = UiKit.Text("Name", root, "OBJETO", 120f, 196f, 400f, 18f, 2, TextAnchor.MiddleCenter, UiKit.Gold, true);
            PixelText description = UiKit.Text("Description", root, "", 120f, 216f, 400f, 14f, 1, TextAnchor.MiddleCenter);
            Button all = UiKit.Button("QUITAR TODOS", root, 143f, 240f, 150f, 22f);
            Button frequency = UiKit.Button("CANTIDAD", root, 303f, 240f, 192f, 22f);
            PixelText amount = UiKit.Text("State", frequency.transform.Find("Content"), "NORMAL", 96f, 0f, 82f, 21f, 1, TextAnchor.MiddleRight, UiKit.Gold, true);

            // Rejilla con navegación explícita: arriba y abajo cambian de fila y desembocan en los botones.
            for (int i = 0; i < toggles.Length; i++)
            {
                int row = i / columns, column = i % columns;
                Selectable below = i + columns < toggles.Length ? toggles[i + columns] : column < columns / 2 ? all : frequency;
                toggles[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit, selectOnLeft = toggles[row * columns + (column + columns - 1) % columns],
                    selectOnRight = toggles[row * columns + (column + 1) % columns], selectOnUp = row > 0 ? toggles[i - columns] : back, selectOnDown = below
                };
            }
            Selectable lastRow(int column) => toggles[toggles.Length - columns + column];
            all.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = lastRow(1), selectOnDown = back, selectOnLeft = frequency, selectOnRight = frequency };
            frequency.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = lastRow(4), selectOnDown = back, selectOnLeft = all, selectOnRight = all };
            back.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = all, selectOnDown = toggles[0] };

            AssetKit.Wire(root.gameObject.AddComponent<ItemsPanel>(), ("rules", DataBuilder.ItemRules), ("channel", DataBuilder.Channel),
                ("toggles", toggles.Select(toggle => toggle.GetComponent<ItemToggle>())), ("itemName", itemName), ("itemDescription", description),
                ("allButton", all), ("allLabel", all.transform.Find("Content/Label").GetComponent<PixelText>()), ("frequencyButton", frequency), ("frequencyLabel", amount));
            return (UiKit.AsPanel(root.gameObject, toggles[0]), back);
        }

        private static (UiPanel, Button) BuildSettings(Transform frame)
        {
            (RectTransform root, Button back) = Window(frame, "OPCIONES", 340f, 216f);
            Slider music = UiKit.Slider("MÚSICA", root, 170f, 114f, 300f);
            Slider effects = UiKit.Slider("EFECTOS", root, 170f, 142f, 300f);
            Slider shake = UiKit.Slider("TEMBLOR", root, 170f, 170f, 300f);
            Button fullscreen = UiKit.Button("PANTALLA COMPLETA", root, 170f, 198f, 300f, 24f);
            PixelText state = UiKit.Text("State", fullscreen.transform.Find("Content"), "NO", 200f, 0f, 84f, 22f, 1, TextAnchor.MiddleRight, UiKit.Gold);
            UiKit.Chain(music, effects, shake, fullscreen, back);
            AssetKit.Wire(root.gameObject.AddComponent<SettingsPanel>(), ("settings", DataBuilder.Settings), ("musicSlider", music), ("effectsSlider", effects),
                ("shakeSlider", shake), ("fullscreenButton", fullscreen), ("fullscreenLabel", state));
            return (UiKit.AsPanel(root.gameObject, music), back);
        }

        private static (UiPanel, Button) BuildCredits(Transform frame)
        {
            (RectTransform root, Button back) = Window(frame, "CRÉDITOS", 400f, 220f);
            UiKit.Text("Body", root,
                "DINOFIGHT\n\nDINOSAURIOS ORIGINALES: ARKS (@SCISSORMARKS)\nANIMACIONES EXTRA CREADAS A PARTIR DE ELLOS\n\nESCENARIOS, INTERFAZ, MÚSICA Y SONIDO\nHECHOS PARA ESTE JUEGO",
                130f, 112f, 380f, 110f, 1, TextAnchor.UpperCenter);
            return (UiKit.AsPanel(root.gameObject, back), back);
        }

        // ---------------------------------------------------------------- selección

        private static void BuildCharacterSelect()
        {
            NewScene(new Vector3(0f, 6.2f, -13f), new Vector3(-2f, 0f, 0f), 46f);
            SceneTransition transition = UiKit.Transition(null);
            RectTransform canvas = UiKit.Canvas("Character Select", null, 0);
            UiKit.Shade(canvas, new Color(0.13f, 0.08f, 0.2f, 0.45f)).raycastTarget = false;
            RectTransform frame = UiKit.SafeFrame(canvas);
            PixelText title = UiKit.Text("Title", frame, "ELIGE TU DINOSAURIO", 0f, 8f, 640f, 26f, 2, TextAnchor.MiddleCenter, UiKit.Gold, true);

            RectTransform fighters = UiKit.Box("Fighters", frame, 0f, 0f, 640f, 360f);
            FighterPreview[] previews = Enumerable.Range(0, MatchSession.MaxPlayers).Select(i => Preview(fighters, 7f + i * 158f, i)).ToArray();
            SelectTile[] fighterTiles = Enumerable.Range(0, DataBuilder.Catalog.Fighters.Count + 1)
                .Select(i => Tile(fighters, 158f + i * 53f, 256f, 50f, 64f, MatchSession.MaxPlayers, new Rect(-7f, -6f, 64f, 64f))).ToArray();
            // La última casilla elige al azar.
            fighterTiles[^1].transform.Find("Picture").GetComponent<Image>().sprite = UiKit.Sprite("mystery");

            RectTransform cpus = UiKit.Box("Cpus", fighters, 12f, 270f, 140f, 36f);
            UiKit.Panel("Back", cpus, 0f, 0f, 140f, 36f);
            UiKit.Text("Label", cpus, "CPU", 14f, 0f, 40f, 35f);
            PixelText cpuCount = UiKit.Text("Count", cpus, "1", 44f, 0f, 40f, 35f, 2, TextAnchor.MiddleCenter, UiKit.Gold);
            UiKit.Keys(cpus, 92f, 9f, "↑", "↓");

            RectTransform stages = UiKit.Box("Stages", frame, 0f, 0f, 640f, 360f);
            SelectTile[] stageTiles = Enumerable.Range(0, 3).Select(i => Tile(stages, 32f + i * 196f, 64f, 184f, 114f, 1, new Rect(12f, 12f, 160f, 90f))).ToArray();
            UiKit.Panel("Stage Info", stages, 130f, 194f, 380f, 56f);
            PixelText stageName = UiKit.Text("Name", stages, "VALLE", 130f, 200f, 380f, 22f, 2, TextAnchor.MiddleCenter);
            PixelText stageHint = UiKit.Text("Hint", stages, "PISTA", 130f, 226f, 380f, 16f, 1, TextAnchor.MiddleCenter, UiKit.Muted);
            SelectRow difficulty = Row("Difficulty", stages, 256f, "NIVEL DE LA CPU", "←", "→");
            SelectRow items = Row("Items", stages, 292f, "OBJETOS", "ENTER");
            (UiPanel itemsPanel, Button itemsBack) = BuildItems(frame);

            float x = UiKit.Keys(frame, 130f, 333f, "←", "→", "↑", "↓", "/", "pad_stick");
            UiKit.Text("Hint", frame, "ELEGIR", x + 2f, 333f, 60f, 15f, 1, TextAnchor.MiddleLeft, null, true);
            x = UiKit.Keys(frame, x + 50f, 333f, "ENTER", "/", "pad_a");
            UiKit.Text("Hint", frame, "ACEPTAR", x + 2f, 333f, 60f, 15f, 1, TextAnchor.MiddleLeft, null, true);
            x = UiKit.Keys(frame, x + 56f, 333f, "ESC", "/", "pad_b");
            UiKit.Text("Hint", frame, "VOLVER", x + 2f, 333f, 60f, 15f, 1, TextAnchor.MiddleLeft, null, true);

            AssetKit.Wire(canvas.gameObject.AddComponent<CharacterSelectScreen>(), ("session", DataBuilder.Session),
                ("controls", AssetKit.Load<InputActionAsset>(ProjectPaths.Controls)), ("channel", DataBuilder.Channel), ("transition", transition),
                ("fighterGroup", fighters.gameObject), ("fighterTiles", fighterTiles), ("previews", previews), ("stageGroup", stages.gameObject),
                ("stageTiles", stageTiles), ("stageName", stageName), ("stageHint", stageHint), ("difficultyRow", difficulty),
                ("itemsRow", items), ("itemRules", DataBuilder.ItemRules), ("itemsPanel", itemsPanel), ("itemsBack", itemsBack), ("title", title),
                ("cpuRow", cpus.gameObject), ("cpuLabel", cpuCount));
            stages.gameObject.SetActive(false);
            itemsPanel.gameObject.SetActive(false);
            Save("CharacterSelect");
        }

        private static SelectRow Row(string name, Transform parent, float y, string label, params string[] keys)
        {
            const float width = 300f, height = 32f;
            Image back = UiKit.Panel(name, parent, 170f, y, width, height);
            back.raycastTarget = true;
            UiKit.Text("Label", back.transform, label, 14f, 0f, 120f, height - 1f);
            PixelText value = UiKit.Text("Value", back.transform, "", 130f, 0f, 104f, height - 1f, 1, TextAnchor.MiddleCenter, UiKit.Gold);
            UiKit.Keys(back.transform, 246f, 8f, keys);
            Image cursor = UiKit.Picture("Cursor", back.transform, UiKit.Sprite("cursor"), -3f, -3f, width + 6f, height + 6f, true);
            cursor.color = UiKit.Gold;
            return AssetKit.Wire(back.gameObject.AddComponent<SelectRow>(), ("cursor", cursor.gameObject), ("value", value));
        }

        private static SelectTile Tile(Transform parent, float x, float y, float width, float height, int players, Rect pictureArea)
        {
            Image back = UiKit.Panel("Tile", parent, x, y, width, height, true);
            back.raycastTarget = true;
            Image picture = UiKit.Picture("Picture", back.transform, null, pictureArea.x, pictureArea.y, pictureArea.width, pictureArea.height);
            var cursors = new GameObject[players];
            for (int i = 0; i < players; i++)
            {
                RectTransform cursor = UiKit.Box("Cursor " + (i + 1), back.transform, 0f, 0f, width, height);
                // Marcos concéntricos, para que se vean aunque varios elijan el mismo.
                float grow = players == 1 ? 5f : 7f - i * 3f;
                Image edge = UiKit.Picture("Frame", cursor, UiKit.Sprite("cursor"), -grow, -grow, width + grow * 2f, height + grow * 2f, true);
                edge.color = players == 1 ? UiKit.Gold : Match.PlayerPalette.ColorOf(i);
                if (players > 1)
                {
                    UiKit.Picture("Tag", cursor, UiKit.Sprite("tag"), 3f + i * 17f, height - 8f, 17f, 13f, true).color = edge.color;
                    UiKit.Text("Number", cursor, (i + 1).ToString(), 3f + i * 17f, height - 8f, 17f, 12f, 1, TextAnchor.MiddleCenter, Color.white, true);
                }
                cursors[i] = cursor.gameObject;
            }
            return AssetKit.Wire(back.gameObject.AddComponent<SelectTile>(), ("picture", picture), ("cursors", cursors));
        }

        private static FighterPreview Preview(Transform parent, float x, int slot)
        {
            const float width = 152f, height = 208f, inner = width - 24f;
            RectTransform card = UiKit.Box("Player " + (slot + 1), parent, x, 38f, width, height);
            RectTransform empty = UiKit.Box("Empty", card, 0f, 0f, width, height);
            Image emptyBack = UiKit.Panel("Back", empty, 0f, 0f, width, height);
            emptyBack.color = new Color(1f, 1f, 1f, 0.55f);
            PixelText invitation = UiKit.Text("Label", empty, "", 0f, 0f, width, height, 1, TextAnchor.MiddleCenter, UiKit.Muted);

            RectTransform root = UiKit.Box("Filled", card, 0f, 0f, width, height);
            UiKit.Panel("Back", root, 0f, 0f, width, height);
            UiKit.Panel("Stage", root, 12f, 18f, inner, 76f, true);
            Image image = UiKit.Picture("Dinosaur", root, UiKit.Sprite("white"), 28f, -4f, 96f, 96f);
            var dinosaur = AssetKit.Wire(image.gameObject.AddComponent<UiClipPlayer>(), ("image", image));
            UiKit.Picture("Role Back", root, UiKit.Sprite("tag"), 20f, 4f, width - 40f, 17f, true).color = Match.PlayerPalette.ColorOf(slot);
            PixelText role = UiKit.Text("Role", root, "JUGADOR", 20f, 4f, width - 40f, 15f, 1, TextAnchor.MiddleCenter, Color.white, true);
            PixelText name = UiKit.Text("Name", root, "DOUX", 12f, 96f, inner, 18f, 2, TextAnchor.MiddleCenter, null, true);

            Image[] Pips(string label, float y)
            {
                UiKit.Text(label, root, label, 14f, y, 60f, 11f);
                return Enumerable.Range(0, 5).Select(i => UiKit.Picture("Pip", root, UiKit.Sprite("pip"), 76f + i * 12.5f, y, 11f, 9f)).ToArray();
            }
            Image[] power = Pips("FUERZA", 117f), speed = Pips("VELOCIDAD", 129f), defense = Pips("DEFENSA", 141f);
            PixelText special = UiKit.Text("Special", root, "", 14f, 154f, inner, 11f, 1, TextAnchor.MiddleLeft, UiKit.Gold);
            PixelText hint = UiKit.Text("Hint", root, "", 14f, 166f, inner, 22f, 1, TextAnchor.UpperLeft, null, false, true);
            PixelText device = UiKit.Text("Device", root, "", 14f, 188f, inner, 11f, 1, TextAnchor.MiddleLeft, UiKit.Muted);

            RectTransform ready = UiKit.Box("Ready", root, 16f, 70f, width - 32f, 22f);
            UiKit.Picture("Back", ready, UiKit.Sprite("tag"), 0f, 0f, width - 32f, 22f, true).color = Match.PlayerPalette.ColorOf(slot);
            UiKit.Text("Label", ready, "¡LISTO!", 0f, 0f, width - 32f, 20f, 2, TextAnchor.MiddleCenter, Color.white, true);
            return AssetKit.Wire(card.gameObject.AddComponent<FighterPreview>(), ("filled", root.gameObject), ("empty", empty.gameObject), ("emptyLabel", invitation),
                ("dinosaur", dinosaur), ("roleLabel", role), ("nameLabel", name), ("specialLabel", special), ("hintLabel", hint),
                ("deviceLabel", device), ("powerPips", power), ("speedPips", speed), ("defensePips", defense), ("readyBanner", ready.gameObject), ("mysteryEgg", UiKit.Sprite("mystery")));
        }
    }
}
