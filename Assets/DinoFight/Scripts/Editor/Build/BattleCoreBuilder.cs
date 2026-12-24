using System.Linq;
using DinoFight.CameraRig;
using DinoFight.Core;
using DinoFight.Data;
using DinoFight.Fighters;
using DinoFight.Items;
using DinoFight.Match;
using DinoFight.UI;
using DinoFight.Vfx;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DinoFight.EditorTools
{
    /// <summary>Prefab con todo lo que comparten los escenarios: cámara, árbitro, objetos, efectos e interfaz.</summary>
    internal static class BattleCoreBuilder
    {
        public const string Path = ProjectPaths.Prefabs + "/BattleCore.prefab";

        public static void Run()
        {
            var root = new GameObject("BattleCore");
            Transform parent = root.transform;

            GameObject cameraObject = SceneKit.Empty("Battle Camera", parent, new Vector3(0f, 4.6f, -21f));
            cameraObject.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
            Camera lens = SceneKit.Camera(cameraObject, 40f);
            var battleCamera = AssetKit.Wire(cameraObject.AddComponent<BattleCamera>(), ("lens", lens), ("settings", DataBuilder.Settings));

            Nested(PrefabBuilder.AudioPath, parent);
            VfxLibrary vfx = Nested(PrefabBuilder.VfxPath, parent).GetComponent<VfxLibrary>();
            var clock = SceneKit.Empty("Game Clock", parent).AddComponent<GameClock>();
            var feedback = AssetKit.Wire(SceneKit.Empty("Combat Feedback", parent).AddComponent<CombatFeedback>(),
                ("clock", clock), ("battleCamera", battleCamera), ("vfx", vfx), ("audioChannel", DataBuilder.Channel));
            var items = AssetKit.Wire(SceneKit.Empty("Item Spawner", parent).AddComponent<ItemSpawner>(),
                ("rules", DataBuilder.ItemRules), ("pickupPrefab", PrefabBuilder.Component<ItemPickup>(PrefabBuilder.PickupPath)),
                ("vfx", vfx), ("audioChannel", DataBuilder.Channel));
            var match = AssetKit.Wire(SceneKit.Empty("Match", parent).AddComponent<MatchController>(),
                ("session", DataBuilder.Session), ("fighterPrefab", PrefabBuilder.Component<Fighter>(PrefabBuilder.FighterPath)),
                ("controls", AssetKit.Load<InputActionAsset>(ProjectPaths.Controls)), ("battleCamera", battleCamera),
                ("feedback", feedback), ("clock", clock), ("audioChannel", DataBuilder.Channel), ("items", items));

            UiKit.EventSystem(parent);
            BuildHud(parent, match);
            BuildMenus(parent, match, clock, UiKit.Transition(parent));
            PrefabBuilder.Save(root, Path);
        }

        private static GameObject Nested(string path, Transform parent) =>
            (GameObject)PrefabUtility.InstantiatePrefab(AssetKit.Load<GameObject>(path), parent);

        // ---------------------------------------------------------------- marcadores

        private static void BuildHud(Transform parent, MatchController match)
        {
            RectTransform canvas = UiKit.Canvas("HUD", parent, 0);
            RectTransform frame = UiKit.SafeFrame(canvas);
            FighterHudPanel[] panels = Enumerable.Range(1, MatchSession.MaxPlayers).Select(number => HudPanel(frame, number)).ToArray();

            UiKit.Panel("Clock", frame, 294f, 8f, 52f, 32f);
            PixelText clock = UiKit.Text("Time", frame, "180", 294f, 8f, 52f, 31f, 2, TextAnchor.MiddleCenter);
            PixelText announcer = UiKit.Text("Announcer", frame, "3", 60f, 110f, 520f, 80f, 6, TextAnchor.MiddleCenter, UiKit.Gold, true);
            announcer.rectTransform.pivot = Vector2.one * 0.5f;
            announcer.rectTransform.anchoredPosition = new Vector2(320f, -150f);

            RectTransform hints = UiKit.Box("Training Hints", frame, 110f, 46f, 420f, 38f);
            UiKit.Panel("Back", hints, 0f, 0f, 420f, 38f);
            UiKit.Text("Hint", hints, "AL ACERTAR, SALTA, EMBISTE U OTRO ATAQUE PARA SEGUIR EL COMBO\nMANTÉN PULSADO ATACAR PARA LANZAR TU ESPECIAL", 0f, 0f, 420f, 37f, 1, TextAnchor.MiddleCenter);

            AssetKit.Wire(canvas.gameObject.AddComponent<BattleHud>(), ("match", match), ("panels", panels),
                ("clockLabel", clock), ("announcer", announcer), ("trainingHints", hints.gameObject));
        }

        /// <summary>Placa de 150×58 en la parte baja. El marcador las centra según cuántos jueguen.</summary>
        private static FighterHudPanel HudPanel(Transform frame, int number)
        {
            const float width = 150f, height = 58f;
            RectTransform root = UiKit.Node("Player " + number, frame);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0f);
            root.anchoredPosition = new Vector2(0f, 4f);
            root.sizeDelta = new Vector2(width, height);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            RectTransform shake = UiKit.Box("Shake", root, 0f, 0f, width, height);

            UiKit.Tiled(UiKit.Picture("Plate", shake, UiKit.Sprite("hud_plate"), 0f, 12f, width, 46f));
            Image portrait = UiKit.Picture("Portrait", shake, null, -11f, -11f, 64f, 64f);
            Image tag = UiKit.Picture("Role Back", shake, UiKit.Sprite("tag"), 4f, 44f, 28f, 13f, true);
            PixelText role = UiKit.Text("Role", shake, "J1", 4f, 44f, 28f, 12f, 1, TextAnchor.MiddleCenter, Color.white, true);
            PixelText name = UiKit.Text("Name", shake, "DINO", 48f, 1f, 60f, 12f, 1, TextAnchor.MiddleLeft, null, true);
            Image[] stocks = Enumerable.Range(0, 3).Select(i =>
                UiKit.Picture("Egg", shake, UiKit.Sprite("stock"), 110f + i * 13f, 2f, 11f, 13f)).ToArray();

            PixelText percent = UiKit.Text("Percent", shake, "0%", 48f, 16f, 98f, 24f, 3, TextAnchor.MiddleLeft, null, true);
            percent.rectTransform.pivot = new Vector2(0f, 0.5f);
            percent.rectTransform.anchoredPosition = new Vector2(48f, -28f);
            PixelText combo = UiKit.Text("Combo", root, "", 0f, -16f, width, 14f, 1, TextAnchor.MiddleCenter, UiKit.Gold, true);
            combo.rectTransform.pivot = Vector2.one * 0.5f;
            combo.rectTransform.anchoredPosition = new Vector2(width * 0.5f, 12f);
            Image Meter(string label, float y, string color)
            {
                UiKit.Picture(label + " Frame", shake, UiKit.Sprite("bar_frame"), 47f, y, 97f, 8f, true);
                return UiKit.Bar(label, shake, 50f, y + 2f, 91f, 4f, SceneKit.Hex(color), false);
            }
            Image guard = Meter("Guard", 40f, "#6fd0ff"), special = Meter("Special", 47f, "#ffd05c");

            var colors = new Gradient();
            colors.SetKeys(new[]
            {
                new GradientColorKey(Color.white, 0f), new GradientColorKey(SceneKit.Hex("#ffe08a"), 0.25f),
                new GradientColorKey(SceneKit.Hex("#ff9a3c"), 0.5f), new GradientColorKey(SceneKit.Hex("#ff4a3c"), 0.75f), new GradientColorKey(SceneKit.Hex("#c0203c"), 1f)
            }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return AssetKit.Wire(root.gameObject.AddComponent<FighterHudPanel>(), ("group", group), ("portrait", portrait), ("nameLabel", name), ("roleBack", tag), ("roleLabel", role),
                ("percentLabel", percent), ("comboLabel", combo), ("guardFill", guard), ("specialFill", special), ("stockIcons", stocks), ("shakeRoot", shake), ("percentColors", colors));
        }

        // ---------------------------------------------------------------- pausa y resultados

        private static void BuildMenus(Transform parent, MatchController match, GameClock clock, SceneTransition transition)
        {
            RectTransform canvas = UiKit.Canvas("Menus", parent, 10);

            RectTransform pause = UiKit.Stretch(UiKit.Node("Pause", canvas));
            UiKit.Shade(pause, new Color(0.08f, 0.05f, 0.12f, 0.65f));
            RectTransform frame = UiKit.SafeFrame(pause);
            UiKit.Panel("Window", frame, 220f, 84f, 200f, 176f);
            UiKit.Text("Title", frame, "PAUSA", 220f, 94f, 200f, 24f, 3, TextAnchor.MiddleCenter, UiKit.Gold, true);
            Button resume = UiKit.Button("CONTINUAR", frame, 236f, 134f, 168f);
            Button restart = UiKit.Button("REINICIAR", frame, 236f, 162f, 168f);
            Button select = UiKit.Button("CAMBIAR DINOSAURIO", frame, 236f, 190f, 168f);
            Button menu = UiKit.Button("MENÚ PRINCIPAL", frame, 236f, 218f, 168f);
            UiKit.Chain(resume, restart, select, menu);
            UiPanel pausePanel = UiKit.AsPanel(pause.gameObject, resume);

            RectTransform results = UiKit.Stretch(UiKit.Node("Results", canvas));
            RectTransform sheet = UiKit.SafeFrame(results);
            UiKit.Panel("Window", sheet, 396f, 34f, 228f, 250f);
            UiKit.Panel("Portrait Frame", sheet, 462f, 48f, 96f, 78f, true);
            Image portrait = UiKit.Picture("Portrait", sheet, UiKit.Sprite("white"), 446f, 6f, 128f, 128f);
            var player = AssetKit.Wire(portrait.gameObject.AddComponent<UiClipPlayer>(), ("image", portrait));
            PixelText winner = UiKit.Text("Winner", sheet, "¡GANA!", 396f, 132f, 228f, 22f, 2, TextAnchor.MiddleCenter, UiKit.Gold, true);
            PixelText caption = UiKit.Text("Caption", sheet, "JUGADOR 1", 396f, 156f, 228f, 14f, 1, TextAnchor.MiddleCenter);
            Button rematch = UiKit.Button("REVANCHA", sheet, 416f, 180f, 188f);
            Button again = UiKit.Button("CAMBIAR DINOSAURIO", sheet, 416f, 208f, 188f);
            Button exit = UiKit.Button("MENÚ PRINCIPAL", sheet, 416f, 236f, 188f);
            UiKit.Chain(rematch, again, exit);
            UiPanel resultsPanel = UiKit.AsPanel(results.gameObject, rematch);

            AssetKit.Wire(canvas.gameObject.AddComponent<BattleMenus>(), ("match", match), ("clock", clock), ("transition", transition), ("channel", DataBuilder.Channel),
                ("pausePanel", pausePanel), ("resumeButton", resume), ("pauseRestartButton", restart), ("pauseSelectButton", select), ("pauseMenuButton", menu),
                ("resultsPanel", resultsPanel), ("winnerLabel", winner), ("winnerCaption", caption), ("winnerPortrait", player),
                ("rematchButton", rematch), ("resultsSelectButton", again), ("resultsMenuButton", exit));
        }
    }
}
