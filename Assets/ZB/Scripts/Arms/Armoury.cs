using System.Collections.Generic;
using UnityEngine;

// Gives the game its weapons: Make.Weapon(id, tier). The models are prefabs in Resources/Arms.
namespace ZB
{
    public static class Armoury
    {
        public static readonly string[] Guns = { "carbine", "shotgun", "smg", "revolver", "marksman", "flame", "launcher", "arc" };
        public static readonly string[] Blades = { "katana", "dual", "axe", "spear", "hammer" };
        public static readonly string[] Thrown = { "frag", "wildfire", "whiteout", "blackout" };
        static readonly Dictionary<string, Gun> prefab = new Dictionary<string, Gun>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Plug() { prefab.Clear(); Make.Weapon = Weapon; }

        public static WeaponModel Weapon(string id, int tier)
        {
            if (!prefab.TryGetValue(id, out var p)) prefab[id] = p = Resources.Load<Gun>("Arms/" + id);
            if (!p) return StandIn.Weapon(id);
            var g = Object.Instantiate(p); g.name = id; g.Dress(tier); return g;
        }

        public static bool Melee(string id) { return System.Array.IndexOf(Blades, id) >= 0; }
    }
}
