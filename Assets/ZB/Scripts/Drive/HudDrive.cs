using UnityEngine;
using UnityEngine.UIElements;
using ZB.Play;

// The car's own line in the picture, only while riding: how much it will still take, and how much is left in the tank.
namespace ZB.Ui
{
    public partial class Hud
    {
        // Hooked in with one line at the end of the constructor; it looks after itself from there.
        void Dashboard(VisualElement frame)
        {
            bool phone = Run.device == "touch"; var box = Kit.Div(frame, "dash"); Pin(box, UiRoot.Tall || phone); box.Seen(false); Kit.Pic(box, "Art/soft", "soft"); var icon = Kit.Icon(box, "carhealth", "disc-icon"); icon.style.width = 40; icon.style.height = 40; icon.style.marginRight = 14; icon.style.flexShrink = 0;
            var bars = Kit.Div(box, "dash-bars"); bars.style.flexGrow = 1; var hull = new Paint(bars, "health", true); hull.style.marginBottom = 4; hull.style.flexGrow = 0; var tank = new Paint(bars, "armour"); var word = Kit.Text(box, "", "night-left"); word.style.marginLeft = 12; word.style.marginBottom = 0; word.style.fontSize = 19; word.style.minWidth = 74;
            float a = 0; Car last = null; box.schedule.Execute(() =>
            {
                var c = Hero.I ? Hero.I.car : null; a = Mathf.MoveTowards(a, c ? 1 : 0, .12f); box.style.opacity = a; box.Seen(a > .01f); if (!c) { last = null; return; } if (c != last) { last = c; Pin(box, UiRoot.Tall || Run.device == "touch"); }
                float k = c.health / c.kind.health, f = c.fuel / c.kind.fuel; hull.Set(k); tank.Set(f); box.On("hurt", k < .25f); bool dry = f < .15f; word.Say(c.Fuse >= 0 ? Mathf.CeilToInt(c.Fuse) + " s" : dry ? Mathf.CeilToInt(c.fuel) + " s" : Mathf.RoundToInt(Mathf.Abs(c.speed) * 3.6f) + " km/h"); word.On("hot", c.Fuse >= 0 || dry);
            }).Every(50);
        }
        static void Pin(VisualElement box, bool small)
        {
            var s = box.style; s.position = Position.Absolute; s.flexDirection = FlexDirection.Row; s.alignItems = Align.Center; s.left = small ? 4 : 60; s.width = small ? 230 : 420; if (small) { s.top = 112; s.bottom = StyleKeyword.Auto; } else { s.bottom = 178; s.top = StyleKeyword.Auto; }
        }
    }

    // Three buttons mean something else in a car and look like it: the dodge is the handbrake, the throw is the horn, and the hand that opens crates gets out.
    // What has no meaning there (the hook, the reload of a blade) is hidden by its own rules or stays as it is.
    public partial class TouchPad
    {
        static readonly (string act, string foot, string wheel)[] twice = { ("dodge", "dodge", "handbrake"), ("throw", "throw", "horn"), ("use", "crate", "getout") }; bool wheel;
        void AtTheWheel()
        {
            var h = Hero.I; bool now = h && h.Seated; if (now) { Get("dodge").ring.Set(1); Get("throw").note.Say(""); } if (now == wheel) return; wheel = now;
            foreach (var t in twice) { var b = Get(t.act); var pic = b.e.Q(null, "tap-icon"); if (pic != null) Kit.Show(pic, "Icons/" + (now ? t.wheel : t.foot)); }
        }
    }
}
