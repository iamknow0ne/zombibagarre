#if !ZB_WEB
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZB
{
    // Every way of drawing something that has not been used yet costs a stop of a tenth of a second or more, in the middle of a fight.
    // So whole played nights are written down once, in a development build (Unity records nothing in a released one): app.sh build dev, app.sh open <town> -zbtrace, then "Warmth.Save <town>".
    // The file goes to StreamingAssets/Town/<town>/warm.graphicsstate and is prepared behind the loading page. It has to be written again when shaders or materials change much; an old one does no harm.
    public static class Warmth
    {
        static GraphicsStateCollection trace, now; public static string said = ""; static string warm = "";
        static bool Has(string word) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), word) >= 0;
        public static bool Off => Has("-zbcold");      // to compare
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Go() { trace = now = null; warm = said = ""; if (!Application.isEditor && Has("-zbtrace")) { trace = new GraphicsStateCollection(); said = "tracing " + trace.BeginTrace(); } }
        public static string Save(string name) { if (trace == null) return "not tracing"; trace.EndTrace(); string p = WorldRemote.Stills + name + ".graphicsstate"; bool ok = trace.SaveToFile(p); string r = $"{(ok ? "saved" : "NOT saved")} {trace.variantCount} variants, {trace.totalGraphicsStateCount} states: {p}"; trace.BeginTrace(); return r; }
        public static string Said() => said + (now ? $", warmed {now.completedWarmupCount} of {now.totalGraphicsStateCount}" : "");

        // Started with the first step of the town's building, awaited at its last.
        public static void Begin(string town)
        {
            if (Application.isEditor || Off || warm == town) return; string p = Kit.Folder + town + "/warm.graphicsstate"; GraphicsStateCollection c = null; if (!File.Exists(p) || !(c = new GraphicsStateCollection()).LoadFromFile(p)) { said = "nothing written down for " + town; return; }
            warm = town; now = c; began = Time.realtimeSinceStartup; c.WarmUp();
        }
        static float began;
        public static IEnumerator Wait(float most = 25)
        {
            if (!now) yield break; float from = Time.realtimeSinceStartup; while (!now.isWarmedUp && Time.realtimeSinceStartup - from < most) yield return null;
            said = $"{warm}: {(now.isWarmedUp ? "warm" : "not all warm")} after {Time.realtimeSinceStartup - began:0.0} s, waited {Time.realtimeSinceStartup - from:0.0}"; Debug.Log("WARMTH " + Said());
        }
    }
}
#endif
