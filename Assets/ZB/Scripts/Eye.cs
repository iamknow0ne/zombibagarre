using System.Collections;
using System.IO;
using UnityEngine;

// Stills from the main camera. In a windowless editor it also gives the camera a picture to draw into.
namespace ZB
{
    public class Eye : MonoBehaviour
    {
        public static string file;                 // set a path: the next frame is written there
        public static int width = 1920, height = 1080;
        RenderTexture rt;

        [RuntimeInitializeOnLoadMethod]
        static void Go()
        {
            if (!Application.isBatchMode) return;
            DontDestroyOnLoad(new GameObject("eye").AddComponent<Eye>().gameObject);
            Application.targetFrameRate = 60; Application.runInBackground = true;
        }

        void LateUpdate() { StartCoroutine(Draw()); }

        IEnumerator Draw()
        {
            yield return null;
            var c = Camera.main; if (!c) yield break;
            if (!rt || rt.width != width || rt.height != height)
            {
                if (rt) { c.targetTexture = null; rt.Release(); }
                rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); rt.Create();
            }
            if (c.targetTexture != rt) c.targetTexture = rt;
            if (file == null) yield break;
            var f = file; file = null;
            var old = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(width, height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, width, height), 0, 0); t.Apply(); RenderTexture.active = old;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(f)));
            File.WriteAllBytes(f, t.EncodeToJPG(88)); Destroy(t);
        }
    }
}
