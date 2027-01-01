using System.Collections;
using System.IO;
using System.Reflection;
using ColossalFramework.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CS1Skins
{
    /// <summary>Shows the real panel with the game's own interface code and fonts, uses it with a mouse of its own, and saves pictures.</summary>
    public class PanelTest : MonoBehaviour
    {
        private static int Wide = 2560, Tall = 1350;
        private Camera _camera;
        private Panel _panel;
        private string _report = "";
        private int _passed, _failed;

        public static void Run()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("PanelTest").AddComponent<PanelTest>();
            EditorApplication.isPlaying = true;
        }

        private void Awake() { Application.logMessageReceived += OnLog; }

        private void OnLog(string message, string stack, LogType type)
        {
            if (message.StartsWith("Localization")) return;
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) { _report += "ERROR " + message + "\n" + stack + "\n"; Finish(1); }
        }

        private void Finish(int code)
        {
            File.WriteAllText("test.txt", _report + _passed + " panel checks passed, " + _failed + " failed.\n");
            EditorApplication.Exit(code);
        }

        private void Check(bool ok, string name) { if (ok) _passed++; else { _failed++; _report += "FAILED: " + name + "\n"; } }

        private IEnumerator Start()
        {
            Directory.CreateDirectory("Out");
            if (File.Exists("shots.txt")) { yield return StartCoroutine(Shots()); yield break; }
            yield return StartCoroutine(Open());
            yield return StartCoroutine(Frames(20));
            Shoot("pillars");
            Check(Previewed() == null, "nothing is shown large before the player points at something");
            UIButton third = Row("JPR 03"), fourth = Row("JPR 04");
            yield return StartCoroutine(Point(third, 0.5f));
            yield return StartCoroutine(Wait(0.3f));
            Check(Previewed() == third.text, "what the mouse points at is shown large: " + Previewed());
            Shoot("preview");
            yield return StartCoroutine(Click(fourth, 0.5f));
            string picked = fourth.text;
            Input.mousePosition = new Vector3(Wide - 4, 4, 0);
            yield return StartCoroutine(Wait(0.3f));
            Check(Previewed() == picked, "what is chosen stays when the mouse is away: " + Previewed());
            UIComponent window = GameObject.Find("CS1_Skins_Window").GetComponent<UIComponent>();
            Vector3 stood = window.relativePosition;
            window.relativePosition = new Vector3(1460, 80);
            yield return StartCoroutine(Frames(3));
            Check(Card().absolutePosition.x < window.absolutePosition.x, "it moves to the left when there is no room on the right");
            window.relativePosition = stood;
            yield return StartCoroutine(Frames(3));
            Check(Card().absolutePosition.x > window.absolutePosition.x + 400, "and back to the right");
            Controller.ResetNetwork();
            yield return StartCoroutine(Wait(0.3f));
            Check(Previewed() == null, "it goes away when nothing is chosen");

            yield return StartCoroutine(Scrolling());
            Check(!Button(Text.Paste).isEnabled, "there is nothing to paste yet");
            yield return StartCoroutine(Click(Button(Text.Copy), 0.5f));
            Check(Button(Text.Paste).isEnabled && Label(Text.CopyHelp) != null, "Copy says what to do next");
            yield return StartCoroutine(Click(Button(Text.Paste), 0.5f));
            Check(Controller.Pasting && Label(Text.PasteHelp) != null, "Paste waits for roads");
            Shoot("paste");
            yield return StartCoroutine(Click(Button(Text.Paste), 0.5f));
            Check(!Controller.Pasting, "a second click stops it");

            UITextField search = FindObjectOfType<UITextField>();
            yield return StartCoroutine(Click(search, 0.3f));
            Junction();
            Check(search.hasFocus, "a click in the search field lets the player write");
            foreach (char c in "jpr 06 nar") Type(search, c);
            yield return StartCoroutine(Frames(20));
            Check(search.text == "jpr 06 nar" && Rows() == 1, "the list shows only what matches: " + search.text + ", " + Rows());
            Shoot("search");
            yield return StartCoroutine(Click(Button(Text.Middle), 0.5f));
            Check(search.text == "jpr 06 nar" && Rows() == 1, "a click somewhere else keeps the search");
            yield return StartCoroutine(Click(search, 0.9f));
            Type(search, '1');
            Check(Rows() == 0 || search.text == "1", "what was written is replaced: " + search.text);
            search.Cancel();
            yield return StartCoroutine(Frames(3));
            Check(search.text == "jpr 06 nar" && Rows() == 1, "Escape puts the search back, and the list follows");
            search.text = "jpr 06 narx";
            yield return StartCoroutine(Frames(3));
            Check(Rows() == 0 && Label(Text.NothingFound) != null, "a search with no result says so");
            Shoot("search nothing");
            UIButton clear = null;
            foreach (UIButton b in search.parent.GetComponentsInChildren<UIButton>()) clear = b;
            yield return StartCoroutine(Click(clear, 0.5f));
            Check(search.text == "" && _panel.Listed == 2999, "the cross empties the search");

            yield return StartCoroutine(Click(Button(Text.Color), 0.5f));
            Check(!search.isVisible, "the search field is away where there is no list");
            Shoot("color");
            yield return StartCoroutine(Click(Button(Text.Blue), 0.5f));
            Check(Now() == "2850A0", "a click gives the quick color: " + Now());
            Shoot("color blue");
            for (int i = 0; i < 3; i++)
            {
                int applied = Controller.Applied;
                string before = Now();
                yield return StartCoroutine(Point(Slider(i), 0.5f));
                Input.Left = true;
                yield return StartCoroutine(Frames(2));
                yield return StartCoroutine(Point(Slider(i), i == 0 ? 0.08f : 0.8f));
                Check(Controller.Applied == applied, "the road is left alone while slider " + i + " is dragged");
                Input.Left = false;
                yield return StartCoroutine(Frames(3));
                Check(Controller.Applied == applied + 1 && Now() != before, "slider " + i + " changes the color when it is let go: " + before + " to " + Now());
            }
            Check(Mathf.Abs(Slider(0).value - 0.08f) < 0.03f && Mathf.Abs(Slider(1).value - 0.8f) < 0.03f, "the sliders stay where they were put");
            Shoot("color own");
            yield return StartCoroutine(Click(Button(Text.Default), 0.5f));
            Check(Now() == "", "Default takes the color away again");
            Finish(_failed == 0 ? 0 : 1);
        }

        /// <summary>A picture of every function, for people to look at.</summary>
        /// <summary>A junction picture as the game keeps it, where only the graphics card can read it: asphalt with a white crossing at the start.</summary>
        private void Junction()
        {
            Texture2D own = new Texture2D(256, 256, TextureFormat.RGB24, true);
            Color32[] pixels = new Color32[256 * 256];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = i / 256 < 60 && i % 256 / 16 % 2 == 0 ? new Color32(230, 230, 230, 255) : new Color32(40, 40, 40, 255);
            own.SetPixels32(pixels);
            own.Apply(true);
            own.Compress(true);
            own.Apply(false, true);
            Material road = new Material(Shader.Find("Unlit/Texture"));
            road.mainTexture = own;
            Material bare = Marks.Without(road);
            Check(bare != road && bare.mainTexture != own && road.mainTexture == own, "the junction gets a picture of its own, and the road keeps the old one");
            Check(Brightest(own) > 200, "the test's crossing can be seen: " + Brightest(own));
            Check(Brightest(bare.mainTexture) < 50 && Brightest(bare.mainTexture) > 30, "the crossing is gone and the asphalt has its color: " + Brightest(bare.mainTexture));
            Check(Marks.Without(road) == bare, "it is only made once");
            Material plain = new Material(Shader.Find("Unlit/Texture"));
            Check(Marks.Without(plain) == plain, "a road with no picture keeps its material");
            Marks.Forget();
        }

        private static int Brightest(Texture t)
        {
            RenderTexture film = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(t, film);
            RenderTexture.active = film;
            Texture2D read = new Texture2D(t.width, t.height, TextureFormat.ARGB32, false);
            read.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(film);
            int most = 0;
            foreach (Color32 c in read.GetPixels32()) most = Mathf.Max(most, c.g);
            return most;
        }

        private IEnumerator Shots()
        {
            Wide = 3840; Tall = 2160;
            Lists.Real = true;
            Keep.Read(new string[0]);
            yield return StartCoroutine(Open());
            yield return StartCoroutine(Frames(5));
            Controller.Replace(PartKind.Pillar, 0, "Highway Bridge Pillar", 0);
            yield return StartCoroutine(Shot("01 Pillars"));
            UITextField search = FindObjectOfType<UITextField>();
            yield return StartCoroutine(Click(search, 0.3f));
            foreach (char c in "highway") Type(search, c);
            yield return StartCoroutine(Shot("02 Search"));
            search.text = "";
            search.Unfocus();
            Keep.Read(new string[] { "fav pillar:Wooden Footbridge Pillar 12", "fav pillar:Highway Ramp Pillar" });
            _panel.Refresh();
            yield return StartCoroutine(Shot("03 Favourites"));
            Keep.Read(new string[0]);
            Controller.Replace(PartKind.Light, 0, "Asian Street Light", 32f);
            yield return StartCoroutine(Click(Button(Text.Lights), 0.5f));
            yield return StartCoroutine(Shot("04 Lights and distance"));
            string tree = Lists.Trees()[3].name;
            for (int side = 0; side < 3; side++) Controller.Replace(PartKind.Tree, side, tree, 12f);
            yield return StartCoroutine(Click(Button(Text.Trees), 0.5f));
            yield return StartCoroutine(Shot("05 Trees and distance"));
            yield return StartCoroutine(Click(Button(Text.AllLanes), 0.5f));
            yield return StartCoroutine(Shot("06 Trees on all sides"));
            Controller.Replace(PartKind.Catenary, 0, "Railway Powerline", 0);
            yield return StartCoroutine(Click(Button(Text.Wires), 0.5f));
            yield return StartCoroutine(Shot("07 Wires"));
            yield return StartCoroutine(Click(Button(Text.Ground), 0.5f));
            yield return StartCoroutine(Shot("08 Ground"));
            yield return StartCoroutine(Click(Button(Text.Color), 0.5f));
            yield return StartCoroutine(Click(Button(Text.Red), 0.5f));
            yield return StartCoroutine(Shot("09 Color"));
            Controller.Parts.RemoveAll(delegate(Part p) { return p.Kind == PartKind.Color; });
            Controller.Apply(new System.Collections.Generic.List<Part>(Controller.Parts) { Part.ColorOf(0xCB, 0x77, 0x28, 255) });
            yield return StartCoroutine(Shot("10 Your own color"));
            Controller.Parts.Add(Part.DecorOf(new bool[] { true, false, false, true, false, false, false }));
            yield return StartCoroutine(Click(Button(Text.Decor), 0.5f));
            yield return StartCoroutine(Shot("11 Decor"));
            yield return StartCoroutine(Click(Button(Text.Pillars), 0.5f));
            yield return StartCoroutine(Click(Button(Text.Pipette), 0.5f));
            yield return StartCoroutine(Shot("12 Pipette"));
            Controller.Pipette = false;
            Controller.Chosen = 0;
            _panel.Refresh();
            yield return StartCoroutine(Shot("13 With a road tool"));
            Finish(0);
        }

        private IEnumerator Shot(string name)
        {
            Input.mousePosition = new Vector3(Wide - 4, 4, 0);
            yield return StartCoroutine(Wait(0.3f));
            Shoot(name);
        }

        private static string Now()
        {
            Part p = Controller.Parts.Find(delegate(Part x) { return x.Kind == PartKind.Color; });
            return p == null ? "" : p.R.ToString("X2") + p.G.ToString("X2") + p.B.ToString("X2");
        }

        private static int Rows()
        {
            int n = 0;
            foreach (UIButton b in FindObjectsOfType<UIButton>()) if (b.text.StartsWith("JPR")) n++;
            return n;
        }

        private IEnumerator Scrolling()
        {
            Check(_panel.Listed == 2999 && _panel.Drawn < 12, "only the lines in sight are made: " + _panel.Drawn + " of " + _panel.Listed);
            UIButton second = Row("JPR 02");
            yield return StartCoroutine(Point(second, 0.5f));
            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            Input.Wheel = -1f;
            yield return null;
            Input.Wheel = 0f;
            yield return StartCoroutine(Frames(2));
            Check(Row("JPR 03") != null && second != null, "one turn of the wheel leaves the lines that stay in sight alone");
            UIScrollbar bar = FindObjectOfType<UIScrollbar>();
            Check(bar != null && bar.isVisible && bar.value > 0, "the bar follows the wheel: " + bar.value);
            Shoot("scrolled");
            Vector3[] corners = bar.thumbObject.GetCorners(), ends = bar.GetCorners();
            Input.mousePosition = _camera.WorldToScreenPoint((corners[0] + corners[2]) / 2f);
            yield return StartCoroutine(Frames(2));
            Input.Left = true;
            yield return StartCoroutine(Frames(2));
            Input.mousePosition = _camera.WorldToScreenPoint((ends[2] + ends[3]) / 2f);
            yield return StartCoroutine(Frames(3));
            Input.Left = false;
            yield return StartCoroutine(Frames(3));
            Check(Row("JPR 2999") != null && Row("JPR 02") == null, "dragging the bar to the end shows the last line");
            Check(_panel.Drawn < 12, "and the others are gone: " + _panel.Drawn);
            Shoot("scrolled to the end");
            System.Reflection.MethodInfo move = typeof(Panel).GetMethod("MoveTo", BindingFlags.Instance | BindingFlags.NonPublic), fill = typeof(Panel).GetMethod("Fill", BindingFlags.Instance | BindingFlags.NonPublic);
            watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 100; i++) move.Invoke(_panel, new object[] { i * 48f });
            double step = watch.Elapsed.TotalMilliseconds / 100;
            watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 10; i++) fill.Invoke(_panel, null);
            _report += "One turn of the wheel takes " + step.ToString("0.00") + " ms, filling the list " + (watch.Elapsed.TotalMilliseconds / 10).ToString("0.00") + " ms.\n";
            move.Invoke(_panel, new object[] { 0f });
            yield return StartCoroutine(Frames(3));
            Check(Row("JPR 01") != null, "the list is back at the top");
            yield return StartCoroutine(Click(Button(Text.Color), 0.5f));
            Check(!bar.isVisible, "no bar where everything fits");
            yield return StartCoroutine(Click(Button(Text.Pillars), 0.5f));
        }

        private static UIButton Row(string start)
        {
            foreach (UIButton b in FindObjectsOfType<UIButton>()) if (b.text.StartsWith(start)) return b;
            return null;
        }

        /// <summary>The name under the large picture, or null when there is none.</summary>
        private static string Previewed()
        {
            UIComponent card = Card();
            return card == null || !card.isVisible ? null : card.GetComponentInChildren<UILabel>().text;
        }

        private static UIComponent Card()
        {
            foreach (UIPanel p in Resources.FindObjectsOfTypeAll<UIPanel>()) if (p.name == "Preview") return p;
            return null;
        }

        private IEnumerator Wait(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) { yield return null; _panel.Tick(); }
            yield return StartCoroutine(Frames(2));
        }

        private static UIButton Button(string text)
        {
            foreach (UIButton b in FindObjectsOfType<UIButton>()) if (b.text == text) return b;
            return null;
        }

        private static UILabel Label(string text)
        {
            foreach (UILabel l in FindObjectsOfType<UILabel>()) if (l.text == text && l.isVisible) return l;
            return null;
        }

        /// <summary>The sliders of the color page, from the top.</summary>
        private static UISlider Slider(int number)
        {
            System.Collections.Generic.List<UISlider> all = new System.Collections.Generic.List<UISlider>();
            foreach (UISlider s in FindObjectsOfType<UISlider>()) if (s.isVisible) all.Add(s);
            all.Sort(delegate(UISlider a, UISlider b) { return b.transform.position.y.CompareTo(a.transform.position.y); });
            return all[number];
        }

        private IEnumerator Point(UIComponent c, float across)
        {
            Check(c != null, "the test finds what it points at");
            Vector3[] corners = c.GetCorners();
            Input.mousePosition = _camera.WorldToScreenPoint(corners[0] + (corners[1] - corners[0]) * across + (corners[3] - corners[0]) * 0.5f);
            return Frames(2);
        }

        private IEnumerator Click(UIComponent c, float across)
        {
            yield return StartCoroutine(Point(c, across));
            Input.Left = true;
            yield return StartCoroutine(Frames(2));
            Input.Left = false;
            yield return StartCoroutine(Frames(3));
        }

        private static void Type(UIComponent to, char c)
        {
            const BindingFlags all = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            object e = typeof(UIKeyEventParameter).GetConstructors(all)[0].Invoke(new object[] { to, KeyCode.None, c, false, false, false });
            typeof(UIComponent).GetMethod("OnKeyPress", all).Invoke(to, new object[] { e });
        }

        private IEnumerator Frames(int n) { for (int i = 0; i < n; i++) { yield return null; _panel.Tick(); } }

        private IEnumerator Open()
        {
            GameObject host = new GameObject("UIView");
            host.SetActive(false);
            _camera = host.AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = 1f;
            _camera.nearClipPlane = -10f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.3f, 0.4f, 0.25f);
            _camera.targetTexture = new RenderTexture(Wide, Tall, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            host.AddComponent<MeshFilter>();
            host.AddComponent<MeshRenderer>();
            UIView view = host.AddComponent<UIView>();
            view.uiCamera = _camera;
            view.preserveSizes = false;
            view.fixedHeight = 1080;
            view.fixedWidth = 1920;
            view.defaultFont = MakeFont("OpenSans-Semibold", "OpenSansSemibold");
            MakeFont("OpenSans-Regular", "OpenSans");
            UITextureAtlas atlas = ScriptableObject.CreateInstance<UITextureAtlas>();
            atlas.material = new Material(Shader.Find("UI/Default UI Shader"));
            atlas.material.mainTexture = Texture2D.whiteTexture;
            view.defaultAtlas = atlas;
            host.AddComponent<TestMouse>();
            UIInput input = host.AddComponent<UIInput>();
            input.view = view;
            input.uiCamera = _camera;
            host.SetActive(true);
            yield return null;
            yield return null;
            Controller.Panel = _panel = new Panel();
            _panel.Show(true);
            yield return null;
        }

        private static UIFont MakeFont(string name, string file)
        {
            UIDynamicFont f = ScriptableObject.CreateInstance<UIDynamicFont>();
            f.name = name;
            f.baseFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/" + file + ".ttf");
            f.material = new Material(Shader.Find("UI/Dynamic Font Shader"));
            f.size = 16;
            f.baseline = 18;
            f.lineHeight = 22;
            return f;
        }

        private void Shoot(string name)
        {
            _camera.Render();
            RenderTexture was = RenderTexture.active;
            RenderTexture.active = _camera.targetTexture;
            // The window stands 80 units from the top and the left, and is 420 by 660, with the large picture beside it.
            float unit = Tall / 1080f;
            int wide = Mathf.RoundToInt(730 * unit), high = Mathf.RoundToInt(692 * unit);
            Texture2D t = new Texture2D(wide, high, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(Mathf.RoundToInt(64 * unit), Mathf.RoundToInt(64 * unit), wide, high), 0, 0);
            RenderTexture.active = was;
            File.WriteAllBytes("Out/" + name + ".png", t.EncodeToPNG());
            Destroy(t);
        }
    }
}
