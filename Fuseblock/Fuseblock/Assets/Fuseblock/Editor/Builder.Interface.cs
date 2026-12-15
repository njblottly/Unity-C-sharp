using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Fuseblock.EditorTools
{
    /// <summary>The screen display, station window, pause menu and the signs in the world.</summary>
    public static partial class Builder
    {
        static Font font;
        static readonly Color Cream = new Color(0.97f, 0.94f, 0.87f), Soft = new Color(0.78f, 0.82f, 0.84f), Orange = new Color(0.95f, 0.5f, 0.27f);

        static RectTransform UI(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size;
            return r;
        }

        static RectTransform Stretch(string name, Transform parent)
        {
            var r = UI(name, parent, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        static Image Pic(RectTransform r, string sprite, Color? color = null, bool sliced = false, float pixel = 4f)
        {
            var i = r.gameObject.AddComponent<Image>();
            i.sprite = sprite == null ? null : ArtForge.SpriteAsset(sprite);
            i.color = color ?? Color.white;
            i.raycastTarget = false;
            if (sliced) { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1f / pixel; }
            else i.preserveAspect = true;
            return i;
        }

        static Text Label(RectTransform r, string text, int size, TextAnchor align, Color? color = null)
        {
            var t = r.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = align; t.text = text; t.color = color ?? Cream;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f), TopLeft = new Vector2(0, 1), BottomMid = new Vector2(0.5f, 0), TopMid = new Vector2(0.5f, 1);

        static PromptRow Row(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, int textSize)
        {
            var r = UI(name, parent, anchor, pivot, pos, new Vector2(100, 48));
            Pic(r, "panel", new Color(1, 1, 1, 0.82f), true, 3f);
            var h = r.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(16, 18, 7, 7); h.spacing = 12; h.childAlignment = TextAnchor.MiddleLeft;
            h.childForceExpandWidth = h.childForceExpandHeight = false; h.childControlWidth = h.childControlHeight = true;
            var fit = r.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var row = r.gameObject.AddComponent<PromptRow>();
            row.key = Pic(UI("Key", r, Mid, Mid, Vector2.zero, new Vector2(36, 36)), "key_e");
            var le = row.key.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = 36; le.preferredHeight = 36;
            row.label = Label(UI("Label", r, Mid, Mid, Vector2.zero, new Vector2(100, 30)), "Prompt", textSize, TextAnchor.MiddleLeft);
            row.label.horizontalOverflow = HorizontalWrapMode.Overflow;
            r.gameObject.SetActive(false);
            return row;
        }

        static Button Btn(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, string text, out Text label, int textSize = 20)
        {
            var r = UI(name, parent, anchor, pivot, pos, size);
            var img = Pic(r, "button", Orange, true, 4f);
            img.raycastTarget = true;
            var b = r.gameObject.AddComponent<Button>();
            var c = b.colors;
            c.normalColor = Color.white; c.highlightedColor = new Color(1.2f, 1.2f, 1.2f); c.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            c.selectedColor = Color.white; c.disabledColor = new Color(0.42f, 0.46f, 0.5f, 0.8f);
            b.colors = c;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            label = Label(Stretch("Label", r), text, textSize, TextAnchor.MiddleCenter, new Color(0.13f, 0.14f, 0.17f));
            return b;
        }

        static Image Bar(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var back = UI("Progress", parent, anchor, pivot, pos, size);
            Pic(back, "panel", Color.white, true, 2f);
            var inner = Stretch("Fill", back);
            inner.offsetMin = new Vector2(5, 5); inner.offsetMax = new Vector2(-5, -5);
            var fill = Pic(inner, "block", Orange);
            fill.preserveAspect = false;
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillAmount = 0f;
            return fill;
        }

        static Canvas WorldCanvas(string name, Transform parent, Vector3 pos, Quaternion rot, Vector2 size, float scale)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.sizeDelta = size; r.localPosition = pos; r.localRotation = rot; r.localScale = Vector3.one * scale;
            return c;
        }

        static RecipeView RecipeBase(string name, Vector2 size)
        {
            var r = UI(name, null, Mid, Mid, Vector2.zero, size);
            var le = r.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = size.y; le.preferredWidth = size.x;
            return r.gameObject.AddComponent<RecipeView>();
        }

        static void BuildRecipeViews()
        {
            // The small row used on wall boards.
            var v = RecipeBase("Recipe row", new Vector2(390, 62));
            var t = v.transform;
            Vector2 left = new Vector2(0, 0.5f);
            v.inputText = Label(UI("Count", t, left, left, new Vector2(4, 0), new Vector2(34, 40)), "2", 30, TextAnchor.MiddleRight);
            v.inputIcon = Pic(UI("In", t, left, left, new Vector2(44, 0), new Vector2(58, 58)), null);
            Pic(UI("Arrow", t, left, left, new Vector2(110, 0), new Vector2(40, 28)), "arrow", Orange);
            v.outputIcon = Pic(UI("Out", t, left, left, new Vector2(160, 0), new Vector2(58, 58)), null);
            v.outputText = Label(UI("Name", t, left, left, new Vector2(226, 0), new Vector2(170, 44)), "Name", 20, TextAnchor.MiddleLeft);
            SavePrefab(v.gameObject, "UI/Recipe row");

            // The big card in the station window.
            v = RecipeBase("Recipe card", new Vector2(1060, 104));
            t = v.transform;
            Pic((RectTransform)t, "panel", new Color(1.25f, 1.25f, 1.25f, 1f), true, 4f);
            v.inputIcon = Pic(UI("In", t, left, left, new Vector2(22, 0), new Vector2(72, 72)), null);
            v.inputText = Label(UI("Stock", t, left, left, new Vector2(102, 0), new Vector2(170, 64)), "Iron\n0 of 2", 20, TextAnchor.MiddleLeft);
            Pic(UI("Arrow", t, left, left, new Vector2(278, 0), new Vector2(50, 35)), "arrow", Orange);
            v.outputIcon = Pic(UI("Out", t, left, left, new Vector2(346, 0), new Vector2(80, 80)), null);
            v.outputText = Label(UI("Name", t, left, left, new Vector2(440, 24), new Vector2(330, 34)), "Name", 30, TextAnchor.MiddleLeft);
            v.description = Label(UI("About", t, left, left, new Vector2(440, -20), new Vector2(370, 48)), "About", 20, TextAnchor.MiddleLeft, Soft);
            v.timeText = Label(UI("Time", t, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-172, 0), new Vector2(84, 30)), "3 sec", 20, TextAnchor.MiddleRight, Soft);
            v.makeButton = Btn("Make", t, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-22, 0), new Vector2(136, 60), "Make", out v.makeLabel, 30);
            SavePrefab(v.gameObject, "UI/Recipe card");
        }

        /// <summary>Everything on the screen, wired to the player.</summary>
        static Hud BuildHud(Transform parent, GameInput input, PlayerHands hands, PlayerMotor motor, Satchel satchel)
        {
            var go = new GameObject("Screen", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            var hud = go.AddComponent<Hud>();
            hud.satchel = satchel; hud.hands = hands; hud.motor = motor;
            hands.hud = hud;
            var play = Stretch("Playing", go.transform);
            hud.playingRoot = play.gameObject;
            hud.crosshair = Pic(UI("Crosshair", play, Mid, Mid, Vector2.zero, new Vector2(20, 20)), "crosshair").gameObject;

            hud.promptRows = new PromptRow[4];
            for (int i = 0; i < 4; i++) hud.promptRows[i] = Row("Prompt " + (i + 1), play, Mid, Mid, new Vector2(0, -110 - i * 62), 30);
            hud.keyUse = ArtForge.SpriteAsset("key_mouse"); hud.keyInteract = ArtForge.SpriteAsset("key_e");
            hud.keyDetach = ArtForge.SpriteAsset("key_f"); hud.keyPutDown = ArtForge.SpriteAsset("key_q");
            hud.warningIcon = ArtForge.SpriteAsset("warning");

            string[] keys = { "ore", "ingot", "rubber", "sand", "glass" };
            var bar = UI("Satchel", play, BottomMid, BottomMid, new Vector2(0, 24), new Vector2(5 * 96 + 24, 104));
            Pic(bar, "panel", new Color(1, 1, 1, 0.82f), true, 4f);
            hud.slots = new MaterialSlot[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                var s = UI("Slot " + Items[keys[i]].displayName, bar, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12 + i * 96, 0), new Vector2(96, 96));
                var slot = s.gameObject.AddComponent<MaterialSlot>();
                slot.item = Items[keys[i]];
                slot.icon = Pic(UI("Icon", s, Mid, Mid, new Vector2(-6, 4), new Vector2(64, 64)), null);
                slot.icon.sprite = slot.item.icon;
                slot.count = Label(UI("Count", s, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-10, 6), new Vector2(60, 30)), "0", 30, TextAnchor.LowerRight);
                hud.slots[i] = slot;
            }

            var held = UI("Held part", play, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-28, 24), new Vector2(390, 88));
            Pic(held, "panel", new Color(1, 1, 1, 0.82f), true, 4f);
            hud.heldRoot = held.gameObject;
            hud.heldIcon = Pic(UI("Icon", held, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(64, 64)), null);
            hud.heldName = Label(UI("Name", held, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(92, 0), new Vector2(286, 60)), "Wheel", 30, TextAnchor.MiddleLeft);

            hud.toastRows = new PromptRow[4];
            for (int i = 0; i < 4; i++) hud.toastRows[i] = Row("Message " + (i + 1), play, TopLeft, TopLeft, new Vector2(28, -28 - i * 62), 30);

            var ban = UI("Banner", play, TopMid, TopMid, new Vector2(0, -120), new Vector2(1440, 150));
            hud.bannerGroup = ban.gameObject.AddComponent<CanvasGroup>();
            hud.bannerGroup.alpha = 0f; hud.bannerGroup.blocksRaycasts = false;
            Pic(ban, "panel", new Color(1, 1, 1, 0.88f), true, 4f);
            hud.bannerTitle = Label(UI("Title", ban, TopMid, TopMid, new Vector2(0, -24), new Vector2(1400, 50)), "Title", 50, TextAnchor.MiddleCenter, new Color(1f, 0.83f, 0.5f));
            hud.bannerText = Label(UI("Text", ban, TopMid, TopMid, new Vector2(0, -92), new Vector2(1400, 36)), "Text", 30, TextAnchor.MiddleCenter);

            var ride = UI("Speed", play, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-28, 24), new Vector2(220, 72));
            Pic(ride, "panel", new Color(1, 1, 1, 0.82f), true, 4f);
            hud.rideRoot = ride.gameObject;
            hud.speedText = Label(Stretch("Text", ride), "0 km/h", 30, TextAnchor.MiddleCenter);

            BuildStationPanel(go.transform, input);
            BuildPauseMenu(go.transform, input);

            var es = new GameObject("EventSystem");
            es.transform.SetParent(parent, false);
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            return hud;
        }

        static void BuildStationPanel(Transform canvas, GameInput input)
        {
            var holder = Stretch("Station window", canvas);
            var p = holder.gameObject.AddComponent<StationPanel>();
            p.input = input;
            var root = Stretch("Window root", holder);
            var dim = Pic(root, "block", new Color(0.05f, 0.06f, 0.08f, 0.5f));
            dim.preserveAspect = false; dim.raycastTarget = true;
            p.root = root.gameObject;
            var w = UI("Window", root, Mid, Mid, Vector2.zero, new Vector2(1140, 860));
            Pic(w, "panel", Color.white, true, 6f);
            p.title = Label(UI("Title", w, TopLeft, TopLeft, new Vector2(44, -34), new Vector2(600, 50)), "Furnace", 50, TextAnchor.MiddleLeft, new Color(1f, 0.83f, 0.5f));
            p.purpose = Label(UI("Purpose", w, TopLeft, TopLeft, new Vector2(44, -92), new Vector2(900, 28)), "Purpose", 20, TextAnchor.MiddleLeft, Soft);
            p.closeButton = Btn("Close", w, Vector2.one, Vector2.one, new Vector2(-40, -36), new Vector2(170, 56), "Close (E)", out _);
            p.list = UI("Recipes", w, TopMid, TopMid, new Vector2(0, -136), new Vector2(1060, 560));
            var v = p.list.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 8; v.childForceExpandHeight = false; v.childControlHeight = true; v.childControlWidth = true;
            p.cardPrefab = Prefab("UI/Recipe card").GetComponent<RecipeView>();

            Vector2 bl = Vector2.zero, br = new Vector2(1, 0);
            p.message = Label(UI("Message", w, bl, bl, new Vector2(44, 112), new Vector2(1040, 28)), "", 20, TextAnchor.MiddleLeft, new Color(1f, 0.78f, 0.5f));
            p.status = Label(UI("Status", w, bl, bl, new Vector2(44, 74), new Vector2(560, 28)), "Ready", 20, TextAnchor.MiddleLeft);
            p.progressFill = Bar(w, bl, bl, new Vector2(44, 36), new Vector2(520, 30));
            p.collectButton = Btn("Collect", w, br, br, new Vector2(-40, 36), new Vector2(480, 64), "Collect", out p.collectLabel);
        }

        static void BuildPauseMenu(Transform canvas, GameInput input)
        {
            var holder = Stretch("Pause menu", canvas);
            var p = holder.gameObject.AddComponent<PauseMenu>();
            p.input = input;
            var root = Stretch("Menu root", holder);
            var dim = Pic(root, "block", new Color(0.05f, 0.06f, 0.08f, 0.65f));
            dim.preserveAspect = false; dim.raycastTarget = true;
            p.root = root.gameObject;
            var w = UI("Window", root, Mid, Mid, Vector2.zero, new Vector2(900, 760));
            Pic(w, "panel", Color.white, true, 6f);
            Label(UI("Title", w, TopMid, TopMid, new Vector2(0, -40), new Vector2(800, 50)), "Controls", 50, TextAnchor.MiddleCenter, new Color(1f, 0.83f, 0.5f));
            Label(UI("Walking", w, TopLeft, TopLeft, new Vector2(60, -130), new Vector2(380, 420)),
                "ON FOOT\n\nWASD\nMouse\nLeft click\nE\nF\nQ\nSpace\nShift", 30, TextAnchor.UpperLeft);
            Label(UI("Walking text", w, TopLeft, TopLeft, new Vector2(270, -130), new Vector2(580, 420)),
                "\n\nWalk\nLook around\nGather, pick up, fuse\nUse a station, release, ride\nDetach a part on the stand\nPut down what you hold\nJump\nRun", 30, TextAnchor.UpperLeft, Soft);
            Label(UI("Riding", w, TopLeft, TopLeft, new Vector2(60, -510), new Vector2(800, 120)),
                "RIDING\nW pedal   S slow or reverse   A/D steer\nSpace brake   E get off", 30, TextAnchor.UpperLeft);
            p.resumeButton = Btn("Resume", w, BottomMid, BottomMid, new Vector2(-170, 40), new Vector2(300, 70), "Resume", out _, 30);
            p.restartButton = Btn("Restart", w, BottomMid, BottomMid, new Vector2(170, 40), new Vector2(300, 70), "Start again", out _, 30);
        }

        /// <summary>The sign that floats above a station and shows what it is doing.</summary>
        static void StationSign(StationVisuals v, string title, Vector3 pos)
        {
            var c = WorldCanvas("Floating sign", v.transform, pos, Quaternion.identity, new Vector2(420, 130), 0.0034f);
            c.gameObject.AddComponent<Billboard>();
            Pic(Stretch("Back", c.transform), "panel", new Color(1, 1, 1, 0.9f), true, 4f);
            Label(UI("Title", c.transform, TopMid, TopMid, new Vector2(0, -12), new Vector2(400, 40)), title, 30, TextAnchor.MiddleCenter, new Color(1f, 0.83f, 0.5f));
            v.statusText = Label(UI("Status", c.transform, TopMid, TopMid, new Vector2(0, -54), new Vector2(400, 28)), "Ready", 20, TextAnchor.MiddleCenter);
            v.progressFill = Bar(c.transform, BottomMid, BottomMid, new Vector2(26, 12), new Vector2(300, 28));
            v.progressRoot = v.progressFill.transform.parent.gameObject;
            v.outputIcon = Pic(UI("Making", c.transform, Vector2.zero, Vector2.zero, new Vector2(20, 4), new Vector2(46, 46)), null);
        }

        static void BoardFor(Station station, Transform parent, Vector3 pos, Quaternion rot, int rowCount)
        {
            float h = 70 + rowCount * 66;
            var holder = Empty("Recipe board", parent, pos, rot);
            var f = new MeshForge();
            float wide = 430 * 0.0034f, tall = h * 0.0034f;
            f.Box(0, 0, 0.04f, wide + 0.12f, tall + 0.12f, 0.06f, M["plank_dark"]);
            f.Box(0, 0, 0.005f, wide, tall, 0.03f, M["plank"]);
            foreach (int s in new[] { -1, 1 }) f.Box(s * (wide * 0.5f - 0.05f), -pos.y * 0.5f, 0.09f, 0.09f, pos.y, 0.07f, M["plank_dark"]);
            f.Build("Board_" + station.stationName, holder, true);
            var c = WorldCanvas("Board", holder, new Vector3(0, 0, -0.018f), Quaternion.identity, new Vector2(430, h), 0.0034f);
            Pic(Stretch("Back", c.transform), "panel", Color.white, true, 3f);
            Label(UI("Title", c.transform, TopMid, TopMid, new Vector2(0, -16), new Vector2(400, 36)), station.stationName + " makes", 30, TextAnchor.MiddleCenter, new Color(1f, 0.83f, 0.5f));
            var list = UI("Rows", c.transform, TopMid, TopMid, new Vector2(0, -60), new Vector2(390, h - 70));
            var v = list.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 4; v.childForceExpandHeight = false; v.childControlHeight = v.childControlWidth = true;
            var b = holder.gameObject.AddComponent<RecipeBoard>();
            b.station = station; b.rows = list; b.rowPrefab = Prefab("UI/Recipe row").GetComponent<RecipeView>();
        }

        /// <summary>A short wooden post with a name and a picture, for the places to gather.</summary>
        static void Signpost(Transform parent, Vector3 pos, float yaw, string text, string itemKey)
        {
            var t = Empty("Sign: " + text, parent, pos, Quaternion.Euler(0, yaw, 0));
            var f = new MeshForge();
            f.Box(0, 0.6f, 0.05f, 0.1f, 1.2f, 0.1f, M["plank_dark"]).Box(0, 1.15f, 0, 1.0f, 0.42f, 0.07f, M["plank"]);
            f.Build("Signpost", t, true);
            var c = WorldCanvas("Words", t, new Vector3(0, 1.15f, -0.04f), Quaternion.identity, new Vector2(290, 120), 0.0034f);
            Vector2 left = new Vector2(0, 0.5f);
            if (itemKey != null)
            {
                var ic = Pic(UI("Icon", c.transform, left, left, new Vector2(6, 0), new Vector2(92, 92)), null);
                ic.sprite = Items[itemKey].icon;
            }
            Label(UI("Text", c.transform, left, left, new Vector2(itemKey == null ? 0 : 112, 0), new Vector2(itemKey == null ? 290 : 178, 100)), text, 40,
                itemKey == null ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, new Color(0.2f, 0.14f, 0.1f));
        }
    }
}
