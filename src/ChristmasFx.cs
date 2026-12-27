using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CDDZTrainer
{
    /// <summary>
    /// All the Christmas mods. Every effect is created by this class and removed by it again
    /// (AllOff / Dispose), so turning things off or refreshing the mod leaves nothing behind.
    /// </summary>
    internal sealed class ChristmasFx
    {
        public bool ForceDecorations;
        public bool Snow;
        public bool Lights;
        public bool Hats;
        public bool HatsSelf;
        public bool WinterFog;
        public bool PresentDrops;
        public bool CandyGun;

        public float SnowAmount = 0.6f;
        public string Info = "Not applied yet";

        readonly Action<string> say;

        public ChristmasFx(Action<string> sayCallback)
        {
            say = sayCallback;
        }

        // ============================================================ forced decorations
        // The game already ships a seasonal system (SeasonalDecorationsManager + SeasonalOverrideSet).
        // A set only activates inside its start/end dates, and SetNowOverride(DateTime) lets us pretend
        // it is Dec 25, then executeOverride(set) swaps in the Santa commentators / festive audience.

        readonly HashSet<int> handledManagers = new HashSet<int>();
        readonly List<object> touchedSets = new List<object>();

        public void SetForceDecorations(bool on)
        {
            ForceDecorations = on;
            if (on)
            {
                handledManagers.Clear();
                ApplyDecorations();
                say("Christmas decorations " + (touchedSets.Count > 0 ? "forced ON" : "requested, see Info"));
            }
            else
            {
                RestoreDecorations();
                say("Christmas decorations OFF (existing ones go away on the next level load)");
            }
        }

        /// <summary>Re-run the override even on managers we already handled.</summary>
        public void ReapplyDecorations()
        {
            handledManagers.Clear();
            ApplyDecorations();
            say(Info);
        }

        static bool CoversDate(object set, int month, int day)
        {
            int sm = GameApi.GetInt(set, "StartMonth", -1);
            int sd = GameApi.GetInt(set, "StartDay", -1);
            int em = GameApi.GetInt(set, "EndMonth", -1);
            int ed = GameApi.GetInt(set, "EndDay", -1);
            if (sm < 0 || em < 0) return false;

            int d = month * 100 + day;
            int start = sm * 100 + sd;
            int end = em * 100 + ed;

            if (start <= end) return d >= start && d <= end;
            return d >= start || d <= end;      // range wraps over New Year
        }

        static string DescribeSet(object set)
        {
            return GameApi.GetInt(set, "StartMonth", 0) + "/" + GameApi.GetInt(set, "StartDay", 0) + " - " +
                   GameApi.GetInt(set, "EndMonth", 0) + "/" + GameApi.GetInt(set, "EndDay", 0);
        }

        public static string DescribeSeasonalSets()
        {
            StringBuilder sb = new StringBuilder();
            try
            {
                Type mgrType = GameApi.FindType("SeasonalDecorationsManager");
                if (mgrType == null) return "SeasonalDecorationsManager not found";

                UnityEngine.Object[] found = GameApi.FindAll(mgrType);
                if (found.Length == 0) return "no SeasonalDecorationsManager in this scene";

                foreach (UnityEngine.Object o in found)
                {
                    IEnumerable sets = GameApi.GetMember(o, "SeasonalOverrides") as IEnumerable;
                    if (sets == null) continue;
                    int i = 0;
                    foreach (object set in sets)
                    {
                        if (set != null)
                            sb.AppendLine("  set " + i + ": " + DescribeSet(set) + (CoversDate(set, 12, 25) ? "   <- covers Dec 25" : ""));
                        i++;
                    }
                }
            }
            catch (Exception e)
            {
                sb.AppendLine("failed: " + e.GetBaseException().Message);
            }
            return sb.ToString();
        }

        void ApplyDecorations()
        {
            Type mgrType = GameApi.FindType("SeasonalDecorationsManager");
            if (mgrType == null)
            {
                Info = "This game version has no SeasonalDecorationsManager.";
                return;
            }

            UnityEngine.Object[] found = GameApi.FindAll(mgrType);
            if (found.Length == 0)
            {
                Info = "No seasonal manager in this scene yet. It is applied automatically when one appears.";
                return;
            }

            int applied = 0;
            StringBuilder seen = new StringBuilder();

            foreach (UnityEngine.Object o in found)
            {
                Component mgr = o as Component;
                if (mgr == null) continue;

                int id = mgr.GetInstanceID();
                if (handledManagers.Contains(id)) continue;
                handledManagers.Add(id);

                IEnumerable sets = GameApi.GetMember(mgr, "SeasonalOverrides") as IEnumerable;
                if (sets == null) continue;

                foreach (object set in sets)
                {
                    if (set == null) continue;
                    seen.Append(DescribeSet(set)).Append("; ");
                    if (!CoversDate(set, 12, 25)) continue;

                    GameApi.Call(set, "SetNowOverride", new DateTime(DateTime.Now.Year, 12, 25));
                    if (!touchedSets.Contains(set)) touchedSets.Add(set);
                    if (GameApi.Call(mgr, "executeOverride", set)) applied++;
                }
            }

            if (applied > 0) Info = "Christmas set applied (" + applied + "). Commentators and audience are festive.";
            else if (seen.Length > 0) Info = "No override set covers Dec 25. Sets found: " + seen;
            else Info = "Seasonal manager found but it has no override sets.";
        }

        void RestoreDecorations()
        {
            foreach (object set in touchedSets) GameApi.SetField(set, "_hasNowOverride", false);
            touchedSets.Clear();
            handledManagers.Clear();
            Info = "Restored the real date (nothing forced).";
        }

        // ============================================================ snow

        GameObject snowGo;
        ParticleSystem snowPs;
        Material snowMaterial;
        float appliedSnow = -1f;

        void BuildSnow()
        {
            snowGo = new GameObject("CDDZTrainer_Snow");
            snowPs = snowGo.AddComponent<ParticleSystem>();
            snowPs.Stop();

            ParticleSystem.MainModule main = snowPs.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 6f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.2f);
            main.startColor = new Color(1f, 1f, 1f, 0.9f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 4000;
            main.gravityModifier = 0f;

            ParticleSystem.VelocityOverLifetimeModule vel = snowPs.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.7f, 0.7f);
            vel.y = new ParticleSystem.MinMaxCurve(-4f, -2.2f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.7f, 0.7f);

            ParticleSystem.ShapeModule shape = snowPs.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(80f, 1f, 80f);

            ParticleSystemRenderer renderer = snowGo.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            string[] shaders = { "Sprites/Default", "Legacy Shaders/Particles/Alpha Blended", "Particles/Standard Unlit", "Unlit/Transparent" };
            foreach (string name in shaders)
            {
                Shader s = Shader.Find(name);
                if (s == null) continue;

                Material m = new Material(s);
                m.mainTexture = Gfx.FlakeTexture();
                renderer.sharedMaterial = m;
                snowMaterial = m;
                break;
            }
            appliedSnow = -1f;
            snowPs.Play();
        }

        void UpdateSnow()
        {
            Camera cam = GameApi.GetCamera();
            if (cam == null) return;

            if (snowGo == null) BuildSnow();
            snowGo.transform.position = cam.transform.position + new Vector3(0f, 14f, 0f);

            if (Mathf.Abs(appliedSnow - SnowAmount) > 0.001f)
            {
                appliedSnow = SnowAmount;
                ParticleSystem.EmissionModule emission = snowPs.emission;
                emission.rateOverTime = 40f + 700f * SnowAmount;
            }
        }

        void StopSnow()
        {
            if (snowGo != null) UnityEngine.Object.Destroy(snowGo);
            if (snowMaterial != null) UnityEngine.Object.Destroy(snowMaterial);
            snowGo = null;
            snowPs = null;
            snowMaterial = null;
        }

        // ============================================================ festive lights

        GameObject lightsRoot;
        readonly List<Light> lightList = new List<Light>();
        static readonly Color[] lightColors =
        {
            new Color(1f, 0.15f, 0.15f), new Color(0.2f, 1f, 0.25f),
            new Color(1f, 0.85f, 0.3f), new Color(0.3f, 0.5f, 1f)
        };

        void UpdateLights()
        {
            Camera cam = GameApi.GetCamera();
            if (cam == null) return;

            if (lightsRoot == null)
            {
                lightsRoot = new GameObject("CDDZTrainer_Lights");
                lightList.Clear();
                for (int i = 0; i < 8; i++)
                {
                    GameObject g = new GameObject("Bulb" + i);
                    g.transform.SetParent(lightsRoot.transform, false);
                    Light l = g.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.range = 20f;
                    l.intensity = 1.1f;
                    l.shadows = LightShadows.None;
                    l.color = lightColors[i % lightColors.Length];
                    lightList.Add(l);
                }
            }

            float t = Time.time;
            lightsRoot.transform.position = cam.transform.position;
            for (int i = 0; i < lightList.Count; i++)
            {
                Light l = lightList[i];
                if (l == null) continue;
                float a = t * 0.55f + i * (Mathf.PI * 2f / lightList.Count);
                l.transform.localPosition = new Vector3(Mathf.Cos(a) * 7f, 2.5f + Mathf.Sin(t * 1.3f + i) * 1.2f, Mathf.Sin(a) * 7f);
                l.intensity = 0.9f + 0.5f * Mathf.Sin(t * 3.2f + i * 1.7f);
            }
        }

        void StopLights()
        {
            if (lightsRoot != null) UnityEngine.Object.Destroy(lightsRoot);
            lightsRoot = null;
            lightList.Clear();
        }

        // ============================================================ winter fog

        bool fogSaved;
        bool savedFog;
        Color savedFogColor;
        FogMode savedFogMode;
        float savedFogDensity;

        void ApplyFog(bool on)
        {
            if (on)
            {
                if (!fogSaved)
                {
                    savedFog = RenderSettings.fog;
                    savedFogColor = RenderSettings.fogColor;
                    savedFogMode = RenderSettings.fogMode;
                    savedFogDensity = RenderSettings.fogDensity;
                    fogSaved = true;
                }
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(0.78f, 0.86f, 0.95f);
                RenderSettings.fogDensity = 0.006f;
            }
            else if (fogSaved)
            {
                RenderSettings.fog = savedFog;
                RenderSettings.fogColor = savedFogColor;
                RenderSettings.fogMode = savedFogMode;
                RenderSettings.fogDensity = savedFogDensity;
                fogSaved = false;
            }
        }

        // ============================================================ santa hats

        readonly Dictionary<int, GameObject> hats = new Dictionary<int, GameObject>();
        readonly Dictionary<int, GameObject> hatsSelf = new Dictionary<int, GameObject>();

        static Transform GetHead(Component robot)
        {
            object result;
            if (GameApi.TryCall(robot, "GetBodyPart", out result, "Head"))
            {
                Component part = result as Component;
                if (part != null) return part.transform;
            }
            return null;
        }

        static GameObject BuildHat(Transform head)
        {
            Bounds b = new Bounds(head.position, Vector3.zero);
            bool has = false;
            foreach (Renderer r in head.GetComponentsInChildren<Renderer>())
            {
                if (r == null || !r.enabled) continue;
                if (!has) { b = r.bounds; has = true; }
                else b.Encapsulate(r.bounds);
            }

            float s = has ? Mathf.Clamp(Mathf.Min(b.size.x, b.size.z), 0.35f, 0.9f) : 0.5f;
            Vector3 top = has ? new Vector3(b.center.x, b.max.y, b.center.z) : head.position + Vector3.up * 0.3f;

            GameObject root = new GameObject("CDDZTrainer_Hat");
            root.transform.position = top;

            Color red = new Color(0.85f, 0.08f, 0.1f);
            Color white = new Color(0.97f, 0.97f, 0.97f);

            // Cylinders are 2 tall by default, so the Y scale is half of the height we want.
            Gfx.Part(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.06f * s, 0f), new Vector3(1.12f * s, 0.06f * s, 1.12f * s), white);
            Gfx.Part(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.245f * s, 0f), new Vector3(0.9f * s, 0.125f * s, 0.9f * s), red);
            Gfx.Part(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.495f * s, 0f), new Vector3(0.65f * s, 0.125f * s, 0.65f * s), red);
            Gfx.Part(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.745f * s, 0f), new Vector3(0.4f * s, 0.125f * s, 0.4f * s), red);
            Gfx.Part(PrimitiveType.Sphere, root.transform, new Vector3(0f, 0.95f * s, 0f), new Vector3(0.22f * s, 0.22f * s, 0.22f * s), white);

            root.transform.SetParent(head, true);
            return root;
        }

        void UpdateHats()
        {
            Component player = GameApi.GetPlayer();
            if (player == null) return;

            List<int> gone = new List<int>();
            foreach (KeyValuePair<int, GameObject> kv in hats)
            {
                if (kv.Value == null) gone.Add(kv.Key);
            }
            foreach (int id in gone) hats.Remove(id);

            foreach (Component enemy in GameApi.GetEnemies(player))
            {
                if (enemy == null || !GameApi.IsAlive(enemy)) continue;

                int id = enemy.GetInstanceID();
                if (hats.ContainsKey(id)) continue;

                Transform head = GetHead(enemy);
                if (head == null) continue;

                hats[id] = BuildHat(head);
            }
        }

        void UpdateHatsSelf()
        {
            // Remove destroyed hats
            List<int> gone = new List<int>();

            foreach (KeyValuePair<int, GameObject> kv in hatsSelf)
            {
                if (kv.Value == null)
                    gone.Add(kv.Key);
            }

            foreach (int id in gone)
                hatsSelf.Remove(id);

            // Get the local player
            Component selfPlayer = GameApi.GetPlayer();

            if (selfPlayer == null || !GameApi.IsAlive(selfPlayer))
                return;

            int playerId = selfPlayer.GetInstanceID();

            if (hatsSelf.ContainsKey(playerId))
                return;

            Transform head = GetHead(selfPlayer);

            if (head == null)
                return;

            hatsSelf[playerId] = BuildHat(head);
        }
        void RemoveHats()
        {
            foreach (KeyValuePair<int, GameObject> kv in hats)
            {
                if (kv.Value != null) UnityEngine.Object.Destroy(kv.Value);
            }
            hats.Clear();
        }

        void RemoveHatsSelf()
        {
            foreach (KeyValuePair<int, GameObject> kv in hatsSelf)
            {
                if (kv.Value != null) UnityEngine.Object.Destroy(kv.Value);
            }
            hatsSelf.Clear();
        }

        // ============================================================ presents

        sealed class Present
        {
            public GameObject Go;
            public float Born;
            public float BaseY;
        }

        readonly List<Present> presents = new List<Present>();

        public void DropPresent(Vector3 position)
        {
            if (!PresentDrops) return;

            if (presents.Count >= 20)
            {
                if (presents[0].Go != null) UnityEngine.Object.Destroy(presents[0].Go);
                presents.RemoveAt(0);
            }

            Color[] wraps = { new Color(0.85f, 0.08f, 0.1f), new Color(0.1f, 0.6f, 0.2f), new Color(0.2f, 0.4f, 0.9f) };
            Color wrap = wraps[UnityEngine.Random.Range(0, wraps.Length)];
            Color gold = new Color(1f, 0.82f, 0.25f);

            GameObject root = new GameObject("CDDZTrainer_Present");
            root.transform.position = position + new Vector3(0f, 0.6f, 0f);
            root.transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);

            Gfx.Part(PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(0.5f, 0.5f, 0.5f), wrap);
            Gfx.Part(PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(0.52f, 0.52f, 0.1f), gold);
            Gfx.Part(PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(0.1f, 0.52f, 0.52f), gold);
            Gfx.Part(PrimitiveType.Sphere, root.transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.18f, 0.18f, 0.18f), gold);

            Present p = new Present();
            p.Go = root;
            p.Born = Time.time;
            p.BaseY = root.transform.position.y;
            presents.Add(p);
        }

        void UpdatePresents(float dt)
        {
            if (presents.Count == 0) return;

            Component player = GameApi.GetPlayer();
            Vector3 playerPos = (player != null) ? player.transform.position : new Vector3(0f, -9999f, 0f);

            for (int i = presents.Count - 1; i >= 0; i--)
            {
                Present p = presents[i];
                if (p.Go == null) { presents.RemoveAt(i); continue; }

                Transform t = p.Go.transform;
                t.Rotate(0f, 90f * dt, 0f, Space.World);
                Vector3 pos = t.position;
                pos.y = p.BaseY + Mathf.Sin((Time.time - p.Born) * 3f) * 0.12f;
                t.position = pos;

                bool expired = Time.time - p.Born > 25f;
                bool grabbed = player != null && (pos - (playerPos + Vector3.up)).sqrMagnitude < 3.5f * 3.5f;

                if (grabbed)
                {
                    GameApi.Call(player, "MaxOutCurrentEnergy");
                    say("Present collected! Energy refilled.");
                }
                if (grabbed || expired)
                {
                    UnityEngine.Object.Destroy(p.Go);
                    presents.RemoveAt(i);
                }
            }
        }

        void RemovePresents()
        {
            foreach (Present p in presents)
            {
                if (p.Go != null) UnityEngine.Object.Destroy(p.Go);
            }
            presents.Clear();
        }

        // ============================================================ per-frame / slow tick / cleanup

        /// <summary>Cheap per-frame work: follow the camera, animate lights, spin presents.</summary>
        public void Frame(float dt)
        {
            if (Snow) UpdateSnow(); else if (snowGo != null) StopSnow();
            if (Lights) UpdateLights(); else if (lightsRoot != null) StopLights();
            UpdatePresents(dt);
        }

        /// <summary>Twice a second: things that only need to be re-checked now and then (new robots, new scenes).</summary>
        public void SlowTick()
        {
            if (ForceDecorations) ApplyDecorations();          // only touches managers it has not handled yet
            if (WinterFog) ApplyFog(true);
            if (Hats) UpdateHats(); else if (hats.Count > 0) RemoveHats();
        }

        public void SetSnow(bool on)
        {
            Snow = on;
            say("Snow " + (on ? "ON" : "OFF"));
        }

        public void SetLights(bool on)
        {
            Lights = on;
            say("Festive lights " + (on ? "ON" : "OFF"));
        }

        public void SetFog(bool on)
        {
            WinterFog = on;
            ApplyFog(on);
            say("Winter fog " + (on ? "ON" : "OFF"));
        }

        public void SetHats(bool on)
        {
            Hats = on;
            if (on) UpdateHats(); else RemoveHats();
            say("Santa hats " + (on ? "ON" : "OFF"));
        }

        public void SetHatsSelf(bool on)
        {
            Hats = on;
            if (on) UpdateHatsSelf(); else RemoveHatsSelf();
            say("Santa hats " + (on ? "ON" : "OFF"));
        }

        public void SetPresents(bool on)
        {
            PresentDrops = on;
            if (!on) RemovePresents();
            say("Present drops " + (on ? "ON (kill robots, walk over the gifts)" : "OFF"));
        }

        public void SetCandyGun(bool on)
        {
            CandyGun = on;
            say("Candy cane gun " + (on ? "ON" : "OFF"));
        }

        public void AllOn()
        {
            SetForceDecorations(true);
            Snow = true;
            Lights = true;
            WinterFog = true;
            ApplyFog(true);
            PresentDrops = true;
            CandyGun = true;
            SetHats(true);
            say("Merry Christmas! Everything festive is ON");
        }

        public void AllOff()
        {
            if (ForceDecorations) SetForceDecorations(false);
            Snow = false;
            Lights = false;
            WinterFog = false;
            PresentDrops = false;
            CandyGun = false;
            Hats = false;
            StopSnow();
            StopLights();
            ApplyFog(false);
            RemoveHats();
            RemoveHatsSelf();
            RemovePresents();
        }

        public void Dispose()
        {
            RestoreDecorations();
            ForceDecorations = false;
            Snow = false;
            Lights = false;
            WinterFog = false;
            PresentDrops = false;
            Hats = false;
            StopSnow();
            StopLights();
            ApplyFog(false);
            RemoveHats();
            RemoveHatsSelf();
            RemovePresents();
        }
    }
}