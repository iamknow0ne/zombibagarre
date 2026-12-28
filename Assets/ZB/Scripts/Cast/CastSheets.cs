using UnityEngine;

namespace ZB.Cast
{
    // The painted sheets of one set, as texture arrays. (Unity finds a ScriptableObject by its file name: keep this one alone.)
    [PreferBinarySerialization] public class CastSheets : ScriptableObject { public Texture2DArray colour, normal, mask, detail; }
}
