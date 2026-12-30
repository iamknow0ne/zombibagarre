using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Owns the screen: which page is up, how big things are, and the HUD underneath.
namespace ZB.Ui
{
    public abstract class Page
    {
        public VisualElement Top { get; private set; }
        public virtual bool PauseCloses => false;
        public virtual bool Dim => true;                    // darken the town behind
        protected abstract void Build(VisualElement top);
        protected virtual VisualElement FirstChoice => null;
        public virtual void Tick(float dt) { }
        public virtual void Back() { UiRoot.I.Pop(); }
        public virtual void Tab(int step) { }
        public virtual void Extra() { }
        public virtual void Shut() { }

        public void Open(VisualElement host)
        {
            Top = Kit.Div(host, "page " + GetType().Name.ToLowerInvariant()); Build(Top); Nav.Begin(FirstChoice);
            Kit.Play(Top, 160, t => { if (Top != null) { Top.style.opacity = t; Top.Move(0, (1 - t) * 14); } });
        }
        public void Close() { Shut(); Top?.RemoveFromHierarchy(); Top = null; }
    }

    public class UiRoot : MonoBehaviour
    {
        public static UiRoot I;
        public static bool Hidden;                          // photographs without any interface
        public static Vector2Int force; public static float dense = 1;   // tests: pretend the screen has this size in pixels, `dense` of them to a point
        public static bool Phone { get; private set; }
        public static bool Tall { get; private set; }
        public static float Scale { get; private set; } = 1;
        public static Vector2 Size { get; private set; }    // of the canvas, in the style sheet's pixels

        public UIDocument doc; public VisualElement root, pages; public Hud hud; public TouchPad touch;
        VisualElement shade, backdrop; readonly List<Page> stack = new List<Page>(); string phase = "", device = ""; Vector2Int lastScreen; float lastUiScale; bool dirty = true;
        public Page Current => stack.Count > 0 ? stack[stack.Count - 1] : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Go()
        {
            var g = new GameObject("interface"); DontDestroyOnLoad(g); g.AddComponent<UiRoot>();
        }

        void Awake()
        {
            I = this; doc = gameObject.AddComponent<UIDocument>(); var own = Instantiate(Resources.Load<PanelSettings>("Ui/Panel")); own.clearColor = false; doc.panelSettings = own;     // a copy: stills change it, and the change must never be saved into the asset (it painted the built game black)
            Ev.Phase += OnPhase;
        }
        void OnDestroy() { Ev.Phase -= OnPhase; hud?.Shut(); }
        void OnPhase(string p) { Follow(); }

        public static void Rebuild() { if (I) I.dirty = true; }

        // ---------- size ----------
        static Vector2Int Screen_ => force.x > 0 ? force : new Vector2Int(Screen.width, Screen.height);

        // The style sheet thinks in a canvas 1080 high on desks, and 390 across the short side on phones.
        void Measure()
        {
            var s = Screen_; float dpi = force.x > 0 ? 0 : Screen.dpi, shortSide = Mathf.Min(s.x, s.y); bool tall = s.y > s.x;
            float inches = dpi > 40 ? shortSide / dpi : 99; Phone = shortSide / (force.x > 0 ? dense : 1) <= 620 || (Application.isMobilePlatform && inches < 4.2f) || tall; Tall = tall;
            float narrow = Mathf.Min(1, (float)s.x / s.y / 1.5f);                             // tablets and square windows: shrink a little rather than crowd
            float baseScale = Phone ? shortSide / (tall && !Application.isMobilePlatform && force.x == 0 && shortSide > 620 && inches > 4.2f ? 620f : 390f) : s.y / 1080f * Mathf.Lerp(1, narrow, 1);
            Scale = Mathf.Max(.2f, baseScale * UiData.UiScale()); doc.panelSettings.scale = Scale; Size = new Vector2(s.x / Scale, s.y / Scale);
            root.On("phone", Phone); root.On("tall", Tall); root.On("wide", !Tall && (float)s.x / s.y > 2.1f); root.On("contrast", UiData.MoreContrast());
            // keep clear of the notch and rounded corners
            var safe = force.x > 0 ? new Rect(0, 0, s.x, s.y) : Screen.safeArea; float side = Phone ? 14 : 0;
            Safe = new Vector4(Mathf.Max(side, safe.xMin / Scale), Mathf.Max(Phone ? 10 : 0, (s.y - safe.yMax) / Scale), Mathf.Max(side, (s.x - safe.xMax) / Scale), Mathf.Max(Phone ? 8 : 0, safe.yMin / Scale));
        }
        public static Vector4 Safe;                         // left, top, right, bottom

        // ---------- building ----------
        void Build()
        {
            dirty = false; device = Nav.Device; hud?.Shut(); root = doc.rootVisualElement; root.Clear(); root.styleSheets.Clear(); root.styleSheets.Add(Resources.Load<StyleSheet>("Ui/style"));
            root.AddToClassList("root"); root.pickingMode = PickingMode.Ignore; Measure(); lastScreen = Screen_; lastUiScale = UiData.UiScale();
            backdrop = Kit.Div(root, "fill"); if (UiDev.Live && Camera.main && Camera.main.targetTexture) { backdrop.style.backgroundImage = Background.FromRenderTexture(Camera.main.targetTexture); backdrop.AddToClassList("backdrop"); }
            else if (UiDev.Backdrop) { backdrop.style.backgroundImage = Background.FromTexture2D(UiDev.Backdrop); backdrop.AddToClassList("backdrop"); }
            hud = new Hud(Kit.Div(root, "fill hud")); touch = new TouchPad(Kit.Div(root, "fill touch"));
            shade = Kit.Pic(root, "Art/vignette", "fill shade"); pages = Kit.Div(root, "fill pages");
            pages.style.paddingLeft = Safe.x; pages.style.paddingTop = Safe.y; pages.style.paddingRight = Safe.z; pages.style.paddingBottom = Safe.w;
            var keep = new List<Page>(stack); stack.Clear(); foreach (var p in keep) { p.Close(); Push(p); }
        }

        // ---------- pages ----------
        public void Push(Page p)
        {
            if (Current != null) Current.Top.Seen(false);
            stack.Add(p); p.Open(pages);
        }
        public void Pop(bool sound = true)
        {
            if (stack.Count < 2) return; if (sound) Ev.Ui("back");
            Current.Close(); stack.RemoveAt(stack.Count - 1); var p = Current; p.Close(); p.Open(pages);          // rebuilt, so it shows what changed meanwhile
        }
        void Only(Page p) { foreach (var q in stack) q.Close(); stack.Clear(); if (p != null) Push(p); else Nav.Begin(null); }

        void Follow()
        {
            if (root == null || phase == Run.phase) return; string was = phase; phase = Run.phase;
            if (phase == "pause" && Current is PausePage) return;
            switch (phase)
            {
                case "boot": case "loading": Only(new LoadingPage()); break;
                case "menu": Only(new TitlePage()); break;
                case "pause": Only(new PausePage()); break;
                case "cards": Only(new CardsPage()); break;
                case "page": Only(StreetPage.Of(Run.page)); break;
                case "dead": Only(new DeathPage()); break;
                case "won": Only(new VictoryPage()); break;
                default: Only(null); break;
            }
            hud.Phase(phase, was);
        }

        // Escape or the pad's menu button. Cmd.Pause may safely be called by the game as well: it only ever pauses.
        static bool PausePressed()
        {
            if (GameDev.deaf) return false;
            var kb = UnityEngine.InputSystem.Keyboard.current; var pad = UnityEngine.InputSystem.Gamepad.current; return (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
        }

        void Update()
        { using var part_ = GameDev.Within("uiroot");
            if (Screen_ != lastScreen || Mathf.Abs(UiData.UiScale() - lastUiScale) > .001f || (Current != null && device != Nav.Device)) dirty = true;
            if (dirty) Build();
            Follow(); float dt = Time.unscaledDeltaTime; root.Seen(!Hidden);
            Current?.Tick(dt); Nav.Tick(Current);
            bool play = phase == "play"; if (play && Current == null && PausePressed()) Cmd.Pause(); hud.Tick(dt, play, play); touch.Tick(play && Nav.Device == "touch");
            float want = Current != null && Current.Dim ? 1 : 0, now = shade.resolvedStyle.opacity; if (Mathf.Abs(want - now) > .001f || shade.style.opacity.value != want) shade.style.opacity = UiData.LessMotion() ? want : Mathf.MoveTowards(now, want, dt * 7);
            bool menu = Current != null; if (UiData.LockCursor() && !Application.isBatchMode) { bool free = menu || Nav.Device == "touch"; UnityEngine.Cursor.visible = menu && Nav.Device == "keyboard"; UnityEngine.Cursor.lockState = free ? CursorLockMode.None : Run.view == View.Shoulder ? CursorLockMode.Locked : CursorLockMode.Confined; }
        }
    }
}
