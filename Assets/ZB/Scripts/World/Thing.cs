using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ZB
{
    // Something standing in the street: a bin, a car, a barrel, a lamp. It can be shot, broken, blown up or set alight.
    public class Thing : MonoBehaviour, IHurt
    {
        public enum Way { Fixed, Knock, Smash, Burst, Car }   // never breaks, flies off whole, falls to bits, explodes, burns out
        class Def { public string part, only; public float health = 1, mass = 10; public Surf surf = Surf.Metal; public Way way = Way.Knock; public Vector3 box; public bool ghost, shape, post; public float scale = 1, blast = 3.6f; public string wreck; }
        static readonly Dictionary<string, Def> defs = new();
        static void D(string names, Surf surf, Way way, float health, float mass, bool ghost = false, bool shape = false, float scale = 1, string only = null) { foreach (var n in names.Split(' ')) defs[n] = new Def { part = n, surf = surf, way = way, health = health, mass = mass, ghost = ghost, shape = shape, scale = scale, only = only }; }
        static Thing()
        {
            // Les Serres
            D("palmier0 palmier1", Surf.Wood, Way.Fixed, 0, 0); defs["palmier0"].post = defs["palmier1"].post = true; D("tente_soin tente_lueur", Surf.Cloth, Way.Fixed, 0, 0, false, true); D("charbon", Surf.Stone, Way.Fixed, 0, 0, false, true); D("ruban dalles_brisees palmier2 bananier fougere touffe fane racines0 racines1 racines2 lierre0 lierre1 lierre2 lampe_violette lampe_eteinte lampe_sodium poteau_tram", Surf.Dirt, Way.Fixed, 0, 0, true); D("haie haie_basse haie_coin buis_boule buis_cone", Surf.Dirt, Way.Fixed, 0, 0); D("oranger table_semis0 table_semis1 table_semis2 table_vide", Surf.Wood, Way.Smash, 60, 40); D("pots", Surf.Stone, Way.Smash, 20, 20); D("chassis_froid", Surf.Glass, Way.Smash, 30, 40); D("brouette", Surf.Metal, Way.Knock, 40, 25);
            D("excroissance0 excroissance1", Surf.Flesh, Way.Smash, 45, 60); D("excroissance_mur", Surf.Flesh, Way.Smash, 40, 40, true); D("gaz engrais", Surf.Metal, Way.Burst, 45, 120); defs["gaz"].blast = 5.5f; defs["engrais"].blast = 6; defs["engrais"].surf = Surf.Cloth; D("chaudiere", Surf.Metal, Way.Burst, 420, 5000, false, true); defs["chaudiere"].blast = 7.5f; defs["chaudiere"].wreck = "-"; D("cheminee chateau_eau abri_tram tram grille_g grille_d pilier bassin_coeur pergola compost panneau_jardin", Surf.Metal, Way.Fixed, 0, 0, false, true);
            D("portique chalutier barge canot0 canot1 canot_ber vedette chaland phare chassis tunnel0 tunnel1 wagon_plat heurtoir tapis cabane0 cabane1 cabane2 cuve_morte ancre lateral_sea_marker ocean_buoy boulder_01", Surf.Metal, Way.Fixed, 0, 0, false, true); D("conteneur0 conteneur1 conteneur2 conteneur3 conteneur4 conteneur5 long0 long1 long2 long3 long4 long5", Surf.Metal, Way.Fixed, 0, 0); D("horizon echelle_quai horloge_criee suspension industrial_wall_lamp", Surf.Metal, Way.Fixed, 0, 0, true);
            D("mat_quai mat_signaux candelabre_zb lanterne", Surf.Metal, Way.Fixed, 0, 0); foreach (var n in new[] { "mat_quai", "mat_signaux", "candelabre_zb", "lanterne" }) defs[n].post = true; D("bitte chaine", Surf.Metal, Way.Fixed, 0, 0); D("table_criee chariot industrial_storage_cart worn_metal_rack", Surf.Metal, Way.Smash, 110, 60); D("caisses0 caisses1 caisses2 caisses3 palettes sechoir bobine casiers0 casiers1", Surf.Wood, Way.Smash, 55, 40); D("caisse_seule bac plastic_container wicker_basket_01 lifebuoy life_jacket cordage", Surf.Wood, Way.Knock, 25, 8); D("filet_tas0 filet_tas1 filet_tas2", Surf.Cloth, Way.Smash, 200, 200); D("poissons", Surf.Flesh, Way.Knock, 20, 6);
            D("cuve wagon_citerne camion_citerne", Surf.Metal, Way.Burst, 260, 5000, false, true); defs["cuve"].wreck = "cuve_morte"; defs["wagon_citerne"].wreck = defs["camion_citerne"].wreck = "-"; defs["cuve"].blast = 9.5f; defs["wagon_citerne"].blast = defs["camion_citerne"].blast = 7;
            D("fontaine monument tente portique_station grue", Surf.Stone, Way.Fixed, 0, 0, false, true); D("eglise kiosque_musique garage auvent bus camion conteneur mur_beton mur_jardin palissade", Surf.Stone, Way.Fixed, 0, 0, false, true);
            D("morris kiosque abribus", Surf.Metal, Way.Smash, 160, 300); D("banc", Surf.Wood, Way.Smash, 60, 60); D("corbeille potelet panneau_route panneau_zone feu bitte", Surf.Metal, Way.Knock, 40, 25); D("cloture arceau barriere_metal", Surf.Metal, Way.Knock, 50, 25); D("grille plaque_egout", Surf.Metal, Way.Fixed, 0, 0, true); D("panneau", Surf.Metal, Way.Smash, 90, 120);
            D("sacs_sable sacs_sable_coin", Surf.Cloth, Way.Smash, 260, 400); D("barricade chevaux", Surf.Wood, Way.Smash, 90, 60); D("guirlande", Surf.Cloth, Way.Fixed, 0, 0, true); D("etal0 etal1 etal2 etal3", Surf.Wood, Way.Smash, 80, 80); D("lit_camp caisse_grenades", Surf.Metal, Way.Knock, 40, 25); D("tombe croix_pierre", Surf.Stone, Way.Smash, 90, 200); D("pompe", Surf.Metal, Way.Burst, 70, 200); D("projecteur_mat", Surf.Metal, Way.Smash, 60, 60); D("brasero", Surf.Metal, Way.Knock, 80, 40);
            D("concrete_road_barrier concrete_road_barrier_02", Surf.Stone, Way.Fixed, 0, 0); D("Barrel_01 Barrel_02", Surf.Metal, Way.Burst, 22, 30); D("propane_tank small_lpg_tank", Surf.Metal, Way.Burst, 18, 20); D("barrel_03", Surf.Metal, Way.Knock, 60, 25);
            D("wooden_crate_01 wooden_crate_02 old_military_crate wooden_military_crate cardboard_box_01 plastic_crate_01 plastic_crate_02 plastic_crate_03 wooden_ladder", Surf.Wood, Way.Smash, 30, 12); D("trashbag cement_bag", Surf.Cloth, Way.Knock, 30, 8); D("metal_trash_can old_tyre metal_jerrycan vintage_suitcase wheelchair_01 hand_truck plastic_monobloc_chair_01 round_wooden_table_01 modular_street_seating painted_wooden_bench rusted_wheel_rim_01 television_02 metal_toolbox standing_chalkboard_01 medical_box industrial_pastic_container", Surf.Metal, Way.Knock, 30, 14);
            D("outdoor_table_chair_set_01 potted_plant_01 potted_plant_02 planter_box_01 planter_box_02 planter_box_03", Surf.Wood, Way.Smash, 40, 30); D("portable_generator old_military_compressor power_box_01 utility_box_01 utility_box_02 portable_searchlight flood_lights", Surf.Metal, Way.Smash, 90, 80); D("modular_chainlink_fence large_iron_gate", Surf.Metal, Way.Fixed, 0, 0); D("shrub_01 shrub_02 shrub_03 shrub_04 dry_branches_medium_01 root_cluster_01", Surf.Dirt, Way.Fixed, 0, 0, true); D("nettle_plant weed_plant_02 grass_medium_01 grass_bermuda_01 stone_01", Surf.Dirt, Way.Fixed, 0, 0, true, false, 2.8f); D("gothic_statue", Surf.Stone, Way.Smash, 120, 300); D("covered_car", Surf.Cloth, Way.Fixed, 0, 0);
        }

        Def def; float health; bool gone; Renderer[] rs; public Surf Surface => def.surf; public bool Alive => !gone; public float burning; Color paint;
        static readonly HashSet<string> Small = new() { "lierre0", "lierre1", "lierre2", "fougere", "touffe", "fane", "racines2", "weed_plant_02", "grass_bermuda_01", "grass_medium_01", "lampe_eteinte", "dalles_brisees", "lampe_violette", "ruban" };    // nobody misses their shadow, and every lamp is spared drawing them
        public static readonly List<Thing> All = new();

        public static Thing Make(string name, Transform parent, Vector3 at, float yaw, float scale)
        {
            if (!defs.TryGetValue(name, out var d)) { defs[name] = d = new Def { part = name, way = Way.Fixed, ghost = false }; }
            var part = Kit.Get(d.part, (int)(at.x * 7 + at.z * 13)); if (part == null) return null; var g = Kit.Put(part, parent, at, Quaternion.Euler(0, yaw, 0), Vector3.one * scale * d.scale, !Small.Contains(name)); g.name = name; if (Garden.I && Small.Contains(name)) { var lod = g.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(.024f * QualitySettings.lodBias, new[] { g.GetComponent<Renderer>() }) }); lod.RecalculateBounds(); } /* tufts and ferns need not be drawn across the whole garden */ if (d.ghost) return null; g.layer = Layer.Prop; var b = part.mesh.bounds;
            if (d.post) { var c = g.AddComponent<CapsuleCollider>(); c.radius = .2f; c.height = b.size.y; c.center = Vector3.up * b.size.y / 2; } else if (d.shape) { var c = g.AddComponent<MeshCollider>(); c.sharedMesh = part.mesh; } else { var c = g.AddComponent<BoxCollider>(); c.center = b.center; c.size = Vector3.Max(b.size - new Vector3(.04f, 0, .04f), Vector3.one * .08f); }
            var t = g.AddComponent<Thing>(); t.def = d; t.health = d.health; t.rs = new[] { g.GetComponent<Renderer>() }; All.Add(t); return t;
        }

        // ---------------------------------------------------------------- cars
        // state: parked, open (abandoned, lights on), wreck (burnt out), fire (burning now)
        public static Thing Car(string model, Transform parent, Vector3 at, float yaw, string state, int seed, Vector3 up)
        {
            var part = Kit.Get(model); if (part == null) return null; var q = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, yaw, 0); var g = Kit.Put(part, parent, at, q, Vector3.one); g.name = "car " + model; g.layer = Layer.Prop; var t = g.AddComponent<Thing>(); t.def = new Def { part = model, way = Way.Car, surf = Surf.Metal, health = 170, mass = 1100 }; t.health = 170; var r = g.GetComponent<Renderer>(); t.rs = new[] { r };
            var ms = r.sharedMaterials; var rnd = new System.Random(seed); int colour = rnd.Next(7); bool smashed = state != "parked" || rnd.NextDouble() < .35; for (int i = 0; i < ms.Length; i++) { if (ms[i].name == "peinture_auto") ms[i] = Kit.Mat("peinture_auto" + colour); else if (ms[i].name == "vitre_auto" && smashed) ms[i] = Kit.Mat("vitre_auto_brisee"); else if (ms[i].name == "phare" && state == "open") ms[i] = Kit.Mat("phare_on"); } r.sharedMaterials = ms;
            var b = part.mesh.bounds; var c = g.AddComponent<BoxCollider>(); c.center = new Vector3(b.center.x, b.min.y + b.size.y * .30f, b.center.z); c.size = new Vector3(b.size.x * .97f, b.size.y * .60f, b.size.z * .92f); var c2 = g.AddComponent<BoxCollider>(); c2.center = new Vector3(-b.size.x * .07f, b.min.y + b.size.y * .74f, 0); c2.size = new Vector3(b.size.x * .55f, b.size.y * .5f, b.size.z * .74f);
            if (state == "open") foreach (int s in new[] { -1, 1 }) Lamps.Spot(g.transform.TransformPoint(new Vector3(b.max.x + .05f, .62f, s * .6f)), g.transform.rotation * Quaternion.Euler(4, 90, 0), new Color(1, .86f, .66f), 900, 17, 58, s < 0);
            if (state is "wreck" or "fire") t.Char(); if (state == "fire") t.Blaze(1e9f); All.Add(t); return t;
        }
        void Char() { gone = true; foreach (var r in rs) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) { string n = ms[i].name; ms[i] = Kit.Mat(n.StartsWith("vitre") ? "vitre_auto_brisee" : n is "pneu" ? "noir_mat" : "carcasse"); } r.sharedMaterials = ms; } }
        public void Blaze(float seconds) { burning = Mathf.Max(burning, seconds); var b = rs[0].bounds; Flames.Light(new Vector3(b.center.x, b.min.y + b.size.y * (def.way == Way.Car ? .55f : .9f), b.center.z), def.way == Way.Car ? 1.15f : .5f, seconds, transform); }

        // ---------------------------------------------------------------- damage
        public void Hurt(in Hit h)
        {
            if (gone || def.way == Way.Fixed) return; if (def.way == Way.Car && h.type is Dmg.Bullet or Dmg.Pellet) Pane(); health -= h.amount; if (health > 0) return; Vector3 push = h.dir * Mathf.Clamp(h.force / Mathf.Max(def.mass, 1), .8f, 9) + Vector3.up * 1.4f;
            if (h.type == Dmg.Blast) push = push.normalized * 8; Break(push);
        }
        void Pane() { foreach (var r in rs) { var ms = r.sharedMaterials; bool any = false; for (int i = 0; i < ms.Length; i++) if (ms[i].name == "vitre_auto") { ms[i] = Kit.Mat("vitre_auto_brisee"); any = true; } if (!any) continue; r.sharedMaterials = ms; Ev.Broke(r.bounds.center, Surf.Glass, 1.4f); Rubble.Glass(r.bounds, Vector3.up * .5f, 14); } }

        void Break(Vector3 push)
        {
            if (gone) return; gone = true; var b = rs[0].bounds; Lamps.Out(b.center, .9f + b.extents.y); switch (def.way)
            {
                case Way.Burst: StartCoroutine(Burst(.12f)); return;
                case Way.Car: StartCoroutine(Burst(.9f)); return;
                case Way.Knock: Ev.Broke(b.center, def.surf, b.size.magnitude); Rubble.Throw(rs[0], push, def.mass); Leave(b); return;
                default: Ev.Broke(b.center, def.surf, b.size.magnitude); if (def.surf != Surf.Flesh) Rubble.Chunks(b, push, def.surf, Mathf.Clamp(Mathf.RoundToInt(b.size.magnitude * 2.6f), 3, 12)); Leave(b); return;
            }
        }
        void Leave(Bounds b) { gameObject.SetActive(false); Ways.Changed(b); }

        // A tank that went up stays as a torn shell with a long fire in it.
        void Gutted(Bounds b)
        {
            var w = def.wreck == "-" ? null : Kit.Get(def.wreck); if (w != null) { var r = rs[0]; r.GetComponent<MeshFilter>().sharedMesh = w.mesh; r.sharedMaterials = w.mats; } else Char(); burning = 1e9f; Flames.Light(new Vector3(b.center.x, b.min.y + 1.2f, b.center.z), 2.3f, 1e9f, transform); foreach (float a in new[] { .4f, 2.6f, 4.4f }) Flames.Light(new Vector3(b.center.x + Mathf.Cos(a) * (b.extents.x + .6f), b.min.y + .1f, b.center.z + Mathf.Sin(a) * (b.extents.z + .6f)), .9f, 45, transform, false); Ev.Broke(b.center, Surf.Metal, 6);
        }

        IEnumerator Burst(float wait)
        {
            yield return new WaitForSeconds(wait); var b = rs[0].bounds; var p = b.center; bool car = def.way == Way.Car; float r = car ? 4.6f : def.blast; Ev.Blast(p, r, Dmg.Blast); Ev.Fire(new Vector3(p.x, b.min.y, p.z), r * .7f, 9);
            if (Town.I) Town.I.Damage(p, r, new Hit { amount = car ? 160 : def.wreck != null ? 320 : 120, force = 1400, type = Dmg.Blast, point = p, dir = Vector3.up, normal = Vector3.up, weapon = "", by = this }); if (def.wreck != null) { Gutted(b); yield break; } if (!car) { Leave(b); yield break; }
            Char(); Blaze(75); float v = 3.4f, y = 0; var t = transform; var p0 = t.position; var q0 = t.rotation; var ax = Random.onUnitSphere; ax.y *= .2f; while (y > 0 || v > 0) { v -= 9.8f * Time.deltaTime; y += v * Time.deltaTime; t.position = p0 + Vector3.up * Mathf.Max(0, y); t.rotation = Quaternion.AngleAxis(Mathf.Clamp01(y) * 9, ax) * q0; yield return null; } t.SetPositionAndRotation(p0, q0); Ev.Broke(p, Surf.Metal, 4);
        }
        void OnDestroy() { All.Remove(this); }
    }
}
