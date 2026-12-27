// Old TrainerBehaviour.cs:
/*
using System;

using System.Reflection;
using UnityEngine;

namespace CDDZTrainer
{
    /// <summary>
    /// too lazy to explain but most things run every frame
    /// </summary>
    public class TrainerBehaviour : MonoBehaviour
    {
        bool menuOpen;
        bool gunEquipped;
        bool rapidFire;
        bool frozen;
        bool airJump;
        bool errorLogged;

        GameObject gun;
        float nextFire;

        string status = "";
        float statusUntil;

        int bullshit = -0; // bullshit variable, does nothing, here to make sure mod works when your testing it

        Rect window = new Rect(30f, 30f, 380f, 10f);

        void Start()
        {
            Say("EyeCantTrainer Loaded | " + Config.MenuKey + " = Menu Keybind | " + Config.GunKey + " = Gun Keybind");
        }

        void Update()
        {
            try
            {
                if (Input.GetKeyDown(Config.MenuKey)) SetMenu(!menuOpen);
                if (Input.GetKeyDown(Config.ImmunityKey)) SetImmunity(!ImmunityPatch.Enabled);
                if (Input.GetKeyDown(Config.RapidFireKey)) SetRapid(!rapidFire);
                if (Input.GetKeyDown(Config.GunKey)) SetGun(!gunEquipped);
                if (Input.GetKeyDown(Config.FreezeAllKey)) SetFrozen(!frozen);
                if (Input.GetKeyDown(Config.KillAllKey)) KillAll();
                if (Input.GetKeyDown(Config.DumpKey)) Dump();
                if (airJump && !menuOpen && Input.GetKeyDown(KeyCode.Space))
                {
                    Component player = GameApi.GetPlayer();
                    if (player != null)
                        GameApi.Call(player, "TriggerJump", 16);
                }

                if (menuOpen)
                {
                    // for devs, don't change this, it unlocks then re-locks the cursor
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }

                if (ImmunityPatch.Enabled)
                {
                    // this is so scene change or the like doesn't change anything by adding a flag
                    Component p = GameApi.GetPlayer();
                    if (p != null && !GameApi.IsImmune(p))
                        GameApi.SetImmune(p, true);
                }

                if (gunEquipped)
                {
                    // self-explanatory, if you don't know then your a chud skidder
                    EnsureGun();
                    HandleFiring();
                }
            }
            catch (Exception e)
            {
                if (!errorLogged)
                {
                    errorLogged = true;
                    Debug.LogError("[CDDZTrainer] " + e);
                    Say("Error: " + e.GetBaseException().Message);
                }
            }
        }

        void OnDestroy()
        {
            DestroyGun();
            if (menuOpen)
            {
                // for devs don't touch, ensures mouse unlocks, above ensures gun cleanly deletes it's self, also reduces lag
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        // ------------------------------------------------------------ toggles

        void Say(string message)
        {
            status = message;
            statusUntil = Time.unscaledTime + 3.5f;
            Debug.Log("[CDDZTrainer] " + message);
        }

        void SetMenu(bool open)
        {
            menuOpen = open;
            if (!open)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void AirJump(bool on)
        {
            airJump = on;
            Say("AirJump " + (on ? "ON" : "OFF"));
        }

        void SetImmunity(bool on)
        {
            // essentially uses in game immune flag then fallbacks to a harmony patch that blocks Character.Kill on the player
            bool patched = !on || ImmunityPatch.Install();
            ImmunityPatch.Enabled = on;

            Component player = GameApi.GetPlayer();
            bool flagged = (player != null) && GameApi.SetImmune(player, on);

            if (on && !flagged && !patched)
            {
                ImmunityPatch.Enabled = false;
                Say("Immunity unavailable: " + ImmunityPatch.Status);
                return;
            }
            Say("Immunity " + (on ? "ON" : "OFF") + ((on && !patched) ? " (basic mode)" : ""));
        }

        void SetRapid(bool on)
        {
            rapidFire = on;
            Say("Rapid fire " + (on ? "ON (hold " + Config.FireKey + ")" : "OFF"));
        }

        void SetGun(bool on)
        {
            gunEquipped = on;
            if (on)
            {
                EnsureGun();
                Say("Gun spawned/enabled. Press " + Config.FireKey + " to fire");
            }
            else
            {
                DestroyGun();
                Say("Gun put away/disabled");
            }
        }

        // todo: fix all TriggerJump type mods
        // todo: add 2 new mods tabs and change panel/gui a lil + remove/reduce a few mods (new jump related can be moved), to reduce size to orig/previous size/build of gui when on mods 1 category
        // todo: add stun and perma stun mods via GameApi.Call(Character, "SetStunned", 9999f);

        // un-needed/no longer needed, but it dumps api info which can be easier, remove this or expand it, idc
        void Dump()
        {
            string path = GameApi.DumpApiInfo();
            Say("API info written to " + path);
        }

        void SetFrozen(bool on)
        {
            frozen = on;
            Say("FreezeAll " + (on ? "ON" : "OFF"));
            if (on)
            {
                Component player = GameApi.GetPlayer();
                int frozenEnemies = 0;
                foreach (Component c in GameApi.GetEnemies(player))
                {
                    if (c == null || !GameApi.IsAlive(c)) continue;
                    if (GameApi.Call(c, "SetMovementSimulationDisabled", true)) frozenEnemies++;
                }
                Say("Froze " + frozenEnemies + " enemy robot(s)");
            }
            else
            {
                Component player = GameApi.GetPlayer();
                int frozenEnemies = 0;
                foreach (Component c in GameApi.GetEnemies(player))
                {
                    if (c == null || !GameApi.IsAlive(c)) continue;
                    if (GameApi.Call(c, "SetMovementSimulationDisabled", false)) frozenEnemies++;
                }
                Say("Unfroze " + frozenEnemies + " enemy robot(s)");
            }
        }

        void MakeAllJump()
        {
            Component player = GameApi.GetPlayer();
            int jumped = 0;
            foreach (Component c in GameApi.GetEnemies(player))
            {
                if (c == null || !GameApi.IsAlive(c)) continue;
                if (GameApi.Call(c, "TriggerJump", 16)) jumped++;
            }
            Say("Made " + jumped + " enemy robot(s)" + " jump");
        }

        void LaunchAll_Space()
        {
            Component player = GameApi.GetPlayer();
            int launched = 0;
            foreach (Component c in GameApi.GetEnemies(player))
            {
                if (c == null || !GameApi.IsAlive(c)) continue;
                if (GameApi.Call(c, "TriggerJump", 999.99f)) launched++;
            }
            Say("Launched " + launched + " enemy robot(s)" + " into space");
        }

        void KillAll()
        {
            Component player = GameApi.GetPlayer();
            int killed = 0;
            foreach (Component c in GameApi.GetEnemies(player))
            {
                if (c == null || !GameApi.IsAlive(c)) continue;
                if (GameApi.KillCharacter(c, player)) killed++;
            }
            Say("Killed " + killed + " enemy robot(s)");
        }

        // ---------------------------------------------------------------- gun

        void EnsureGun()
        {
            if (gun != null) return;

            Camera cam = GameApi.GetCamera();
            if (cam == null) return;

            gun = new GameObject("CDDZTrainer_Gun");
            gun.transform.SetParent(cam.transform, false);
            gun.transform.localPosition = new Vector3(0.32f, -0.28f, 0.7f);
            gun.transform.localRotation = Quaternion.identity;

            Color metal = new Color(0.25f, 0.27f, 0.3f);
            Color glow = new Color(0.1f, 0.9f, 1f);
            AddPart(gun.transform, new Vector3(0f, 0f, 0.15f), new Vector3(0.12f, 0.14f, 0.45f), metal);   // body
            AddPart(gun.transform, new Vector3(0f, 0.02f, 0.5f), new Vector3(0.06f, 0.06f, 0.4f), metal);  // barrel
            AddPart(gun.transform, new Vector3(0f, -0.14f, 0.05f), new Vector3(0.08f, 0.2f, 0.1f), metal); // grip
            AddPart(gun.transform, new Vector3(0f, 0.08f, 0.2f), new Vector3(0.03f, 0.03f, 0.3f), glow);   // energy strip
        }

        void DestroyGun()
        {
            if (gun != null)
            {
                UnityEngine.Object.Destroy(gun);
                gun = null;
            }
        }

        void HandleFiring()
        {
            if (menuOpen) return;

            bool wantFire = rapidFire ? Input.GetKey(Config.FireKey) : Input.GetKeyDown(Config.FireKey);
            if (!wantFire || Time.time < nextFire) return;

            nextFire = Time.time + (rapidFire ? Config.RapidFireInterval : Config.NormalFireInterval);
            Fire();
        }

        void Fire()
        {
            Camera cam = GameApi.GetCamera();
            if (cam == null) return;

            Component player = GameApi.GetPlayer();
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            Vector3 muzzle = (gun != null)
                ? gun.transform.TransformPoint(new Vector3(0f, 0.03f, 0.72f))
                : cam.transform.position + cam.transform.forward;

            Vector3 end = ray.origin + ray.direction * 150f;

            RaycastHit[] hits = Physics.RaycastAll(ray, Config.Range);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit hit in hits)
            {
                Component character = GameApi.GetCharacterFrom(hit.collider);

                // Never shoot ourselves; ignore trigger volumes that aren't robots.
                if (character != null && player != null && character == player) continue;
                if (character == null && hit.collider.isTrigger) continue;

                end = hit.point;
                if (character != null && GameApi.IsAlive(character))
                {
                    GameApi.KillCharacter(character, player);
                    SpawnFlash(hit.point);
                }
                break;
            }

            SpawnTracer(muzzle, end);
        }

        // ------------------------------------------------------------- visuals

        static void AddPart(Transform parent, Vector3 localPos, Vector3 scale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Collider col = part.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col); // visual only, must not block shots

            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = scale;
            Paint(part, color);
        }

        static void Paint(GameObject go, Color color)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r == null) return;

            // Prefer an unlit shader so the colour shows regardless of scene lighting.
            string[] shaderNames = { "Universal Render Pipeline/Unlit", "Unlit/Color", "Sprites/Default", "Standard" };
            foreach (string name in shaderNames)
            {
                Shader s = Shader.Find(name);
                if (s != null)
                {
                    r.material = new Material(s);
                    break;
                }
            }
            r.material.color = color;
        }

        static void SpawnTracer(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            float length = delta.magnitude;
            if (length < 0.05f) return;

            GameObject tracer = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Collider col = tracer.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);

            tracer.transform.position = from + delta * 0.5f;
            tracer.transform.rotation = Quaternion.LookRotation(delta);
            tracer.transform.localScale = new Vector3(0.04f, 0.04f, length);
            Paint(tracer, new Color(0.2f, 0.95f, 1f));
            UnityEngine.Object.Destroy(tracer, 0.06f);
        }

        static void SpawnFlash(Vector3 point)
        {
            GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Collider col = flash.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);

            flash.transform.position = point;
            flash.transform.localScale = Vector3.one * 0.8f;
            Paint(flash, new Color(1f, 0.75f, 0.2f));
            UnityEngine.Object.Destroy(flash, 0.12f);
        }

        // ----------------------------------------------------------------- GUI

        // New additions to add a image to the menu gui as it's cooler than just a transparent black cube essentially
        private GUIStyle windowStyle;
        private GUIStyle toggleStyle;
        private GUIStyle buttonStyle;
        private GUIStyle labelStyle;
        private Texture2D bgTexture;
        private bool styleInitialized = false;

        private Color32[] originalPixels;

        // newer variables for settings
        private bool transparentImage = true;
        private bool imageBg = true;

        private int currentImageIndex = 0; // 0 = icon.png, 1 = icon2.png, 2 = icon3.png, 3 = icon4.png | suggested by EyeCantSee, made By EyeCantSee (im crazy </3)
        private int lastLoadedIndex = -1; // security blanket

        private string currImgName;
        private string nextCurrImgName;

        // Window/Category Variables
        private int currentTab = 0; // 0 = Settings, 1 = Mods 1, 2 = Mods 2, 3 = Mods 3, 4 = Credits
        // ^^^^^^^^^^^^^^^^^ --- New for tabs/categories

        // New additions to add a image to the menu gui as it's cooler than just a transparent black cube essentially
        void InitWindowStyle() // kinda hard-coded?
        {
            // if (styleInitialized) return; // no longer needed as settings have been introduced, moved lower in the code

            string modDirectory = System.IO.Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string fileName = "icon.png"; // default fallback

            // Switch statement to pick the correct file based on the index rather than using the bloated shit code that didnt work
            switch (currentImageIndex)
            {
                // nextCurrImgName does next thing as say processes afterwards, so this processes it after and currImgName is for a tick updated visual
                case 0:
                    fileName = "icon.png";
                    currImgName = "Miku Uno";
                    nextCurrImgName = "Wifiskeleton Cat";
                    break;
                case 1:
                    fileName = "icon2.png";
                    currImgName = "Wifiskeleton Cat";
                    nextCurrImgName = "Hot Miku";
                    break;
                case 2:
                    fileName = "icon3.png";
                    currImgName = "Hot Miku";
                    nextCurrImgName = "Kawaii Depreso Miku";
                    break;
                case 3:
                    fileName = "icon4.png";
                    currImgName = "Kawaii Depreso Miku";
                    nextCurrImgName = "Miku Uno";
                    break;
            }

            // orig: string path = System.IO.Path.Combine(modDirectory, fileName);
            // new:
            string path = System.IO.Path.Combine(modDirectory, "Images", fileName); // add Images\ as we are moving towards putting images in a folder to keep them sorted better than previously ever since we added more than 1 icon file (in png format)

            // Restore original state
            if (!System.IO.File.Exists(path))
            {
                path = System.IO.Path.Combine(modDirectory, "Images", "icon.png");
            } // add image folder path

            // new non-hardcoded shit one that works:
            ///*
            if (System.IO.File.Exists(path))
            {
                //if (bgTexture == null)
                if (bgTexture == null || lastLoadedIndex != currentImageIndex) // update to allow extra images
                {
                    byte[] fileData = System.IO.File.ReadAllBytes(path);

                    // Older stuff for one image
                    /*
                    bgTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    bgTexture.LoadImage(fileData);

                    // Cache the original opaque pixels permanently on first load
                    originalPixels = bgTexture.GetPixels32();
                    */

// Newer stuff for extra images
///*
/* new REMOVE IF RETURNING TO OLD
if (bgTexture == null) bgTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);

bgTexture.LoadImage(fileData);
originalPixels = bgTexture.GetPixels32();
lastLoadedIndex = currentImageIndex;
//*/
/* } new Remoce if returning to old

// Always start from a clean copy of the original pixels
Color32[] pixels = (Color32[])originalPixels.Clone();

if (transparentImage)
{
    // Add slight transparency by lowering each pixel's alpha channel
    for (int i = 0; i < pixels.Length; i++)
    {
        // Adjust 0.85f lower for more transparency, higher for less
        pixels[i].a = (byte)(pixels[i].a * 0.85f);
    }
}

bgTexture.SetPixels32(pixels);
bgTexture.Apply();
}
//*/

// old shit hardcoded didnt work:
/*
if (System.IO.File.Exists(path))
{
    byte[] fileData = System.IO.File.ReadAllBytes(path);
    bgTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
    bgTexture.LoadImage(fileData);

    if (transparentImage)
    {
        // Add slight transparency by lowering each pixel's alpha channel
        Color32[] pixels = bgTexture.GetPixels32();
        for (int i = 0; i < pixels.Length; i++)
        {
            // Adjust 0.85f lower for more transparency, higher for less
            pixels[i].a = (byte)(pixels[i].a * 0.85f);
        }
        bgTexture.SetPixels32(pixels);
        bgTexture.Apply();
    } 

    // i know the following is bloated/hardcoded and could be better but i neeeded a quick fix and i felt lazy at the time, plus it still works either way.
    else
    {
        // Reload original pixels or reset alpha back to full (assuming originalPixels is cached)
        Color32[] pixels = bgTexture.GetPixels32();
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i].a = (byte)(pixels[i].a * 1.0f); // Reset alpha to fully opaque
        }
        bgTexture.SetPixels32(pixels);
        bgTexture.Apply();
    }
}
*/

// fix initialisation for text coloration depending on image type by number
/* if (!styleInitialized) new remove if returning to old
{
    windowStyle = new GUIStyle(GUI.skin.window);
    toggleStyle = new GUIStyle(GUI.skin.toggle);
    buttonStyle = new GUIStyle(GUI.skin.button);
    labelStyle = new GUIStyle(GUI.skin.label);
    styleInitialized = true;
}

if (bgTexture != null)
{
    windowStyle.normal.background = bgTexture;
    windowStyle.active.background = bgTexture;
    windowStyle.hover.background = bgTexture;
    windowStyle.focused.background = bgTexture;
    windowStyle.onNormal.background = bgTexture;
    windowStyle.onActive.background = bgTexture;
    windowStyle.onHover.background = bgTexture;
    windowStyle.onFocused.background = bgTexture;
}

// newer color returner for img change & no bloating
Color dynamicTextColor = (currentImageIndex == 0) ? Color.black : Color.white;

windowStyle.normal.textColor = dynamicTextColor;
windowStyle.active.textColor = dynamicTextColor;
windowStyle.hover.textColor = dynamicTextColor;
windowStyle.focused.textColor = dynamicTextColor;
windowStyle.onNormal.textColor = dynamicTextColor;
windowStyle.onActive.textColor = dynamicTextColor;
windowStyle.onHover.textColor = dynamicTextColor;
windowStyle.onFocused.textColor = dynamicTextColor;

toggleStyle.normal.textColor = dynamicTextColor;
toggleStyle.active.textColor = dynamicTextColor;
toggleStyle.hover.textColor = dynamicTextColor;
toggleStyle.focused.textColor = dynamicTextColor;
toggleStyle.onNormal.textColor = dynamicTextColor;
toggleStyle.onActive.textColor = dynamicTextColor;
toggleStyle.onHover.textColor = dynamicTextColor;
toggleStyle.onFocused.textColor = dynamicTextColor;

buttonStyle.normal.textColor = dynamicTextColor;
buttonStyle.active.textColor = dynamicTextColor;
buttonStyle.hover.textColor = dynamicTextColor;
buttonStyle.focused.textColor = dynamicTextColor;

labelStyle.normal.textColor = dynamicTextColor;
}

void OnGUI()
{
if (Time.unscaledTime < statusUntil)
{
    GUI.Label(new Rect(20f, Screen.height - 40f, 900f, 30f), "[EyeTrainer] " + status);
}

if (menuOpen)
{
    // New panel for category/tabs
    // Ensure window has safe initial coordinates if uninitialized
    if (window.width == 0) window = new Rect(100f, 100f, 320f, 300f);

    // --- DOCKED SIDE TAB PANEL (Using safe non-layout GUI.Button to prevent layout crashes) --- (idc if you think its shit AJ)
    Rect sideTabRect = new Rect(window.x - 90f, window.y, 85f, 175f);

    GUIStyle panelStyle = imageBg ? windowStyle : GUI.skin.box;

    GUI.Box(sideTabRect, "", panelStyle);

    GUIStyle sideBtnStyle = imageBg ? buttonStyle : GUI.skin.button;

    if (GUI.Button(new Rect(sideTabRect.x + 5f, sideTabRect.y + 8f, 75f, 28f), "Settings", sideBtnStyle)) currentTab = 0;
    if (GUI.Button(new Rect(sideTabRect.x + 5f, sideTabRect.y + 40f, 75f, 28f), "Mods 1", sideBtnStyle)) currentTab = 1;
    if (GUI.Button(new Rect(sideTabRect.x + 5f, sideTabRect.y + 72f, 75f, 28f), "Mods 2", sideBtnStyle)) currentTab = 2;
    if (GUI.Button(new Rect(sideTabRect.x + 5f, sideTabRect.y + 104f, 75f, 28f), "Mods 3", sideBtnStyle)) currentTab = 3;
    if (GUI.Button(new Rect(sideTabRect.x + 5f, sideTabRect.y + 136f, 75f, 28f), "Credits", sideBtnStyle)) currentTab = 4;

    // ------------------------------------------------------------------------

    // --- MAIN WINDOW ---

    if (imageBg)
    {
        InitWindowStyle();

        window = GUILayout.Window(0x7C0DE, window, DrawWindow, "EyeCantSee\'s Clone Drone Trainer  (" + Config.MenuKey + " to close)", windowStyle);
    }

    else
    {
        window = GUILayout.Window(0x7C0DE, window, DrawWindow, "EyeCantSee\'s Clone Drone Trainer  (" + Config.MenuKey + " to close)");
    }
}
}

void DrawWindow(int id)
{
// Variables
GUIStyle tStyle = imageBg ? toggleStyle : GUI.skin.toggle;
GUIStyle bStyle = imageBg ? buttonStyle : GUI.skin.button;
GUIStyle lStyle = imageBg ? labelStyle : GUI.skin.label;

// -----------------------------------------------------

// Settings
if (currentTab == 0)
{
    GUILayout.Space(2f);

    if (GUILayout.Button("Change Background Image (Current: " + (currentImageIndex + 1) + " / " + currImgName + ")", bStyle))
    {
        if (imageBg == false)
        {
            Say("Error: No Current Image as Background - Enable The Image as Background Setting");
        }

        else if (imageBg == true)
        {
            currentImageIndex = (currentImageIndex + 1) % 4;
            Say("Current Image: " + (currentImageIndex + 1) + " / " + nextCurrImgName);
        }

        else
            return;
    }

    GUILayout.Space(6f);

    imageBg = GUILayout.Toggle(imageBg, " Image as Background ", tStyle);
    transparentImage = GUILayout.Toggle(transparentImage, " Transparent Image ", tStyle);

    if (!imageBg) transparentImage = false; // simple if statement to ensure transparent image is off when image background is as it can't do anything

    GUILayout.Label("Current Image: " + (currentImageIndex + 1) + " / " + currImgName, lStyle);
}

// -----------------------------------------------------

// Mods 1
else if (currentTab == 1)
{
    bool aj = GUILayout.Toggle(airJump, " Air Jump", tStyle);
    if (aj != airJump) AirJump(aj);

    bool imm = GUILayout.Toggle(ImmunityPatch.Enabled, " Immunity  [" + Config.ImmunityKey + "]", tStyle);
    if (imm != ImmunityPatch.Enabled) SetImmunity(imm);

    bool rf = GUILayout.Toggle(rapidFire, " Rapid Fire  [" + Config.RapidFireKey + "]", tStyle);
    if (rf != rapidFire) SetRapid(rf);

    bool g = GUILayout.Toggle(gunEquipped, " Custom Gun  [" + Config.GunKey + "]   Fire [" + Config.FireKey + "]", tStyle);
    if (g != gunEquipped) SetGun(g);

    bool fe = GUILayout.Toggle(frozen, " Freeze All Other Robots  [" + Config.FreezeAllKey + "]", tStyle);
    if (fe != frozen) SetFrozen(fe);

    GUILayout.Space(6f);

    if (GUILayout.Button("Make All Other Robots Jump", bStyle)) MakeAllJump();
    if (GUILayout.Button("Launch All Other Robots" + " " + "Into Space", bStyle)) LaunchAll_Space();
    if (GUILayout.Button("Kill All Other Robots  [" + Config.KillAllKey + "]", bStyle)) KillAll();
    if (GUILayout.Button("Write API info to file  [" + Config.DumpKey + "]", bStyle)) Dump();

    GUILayout.Space(6f);

    GUILayout.Label("Immunity Patch: " + ImmunityPatch.Status, lStyle);
}

// -----------------------------------------------------

// Mods 2
else if (currentTab == 2)
{
    GUILayout.Label("empty", lStyle);
}

// -----------------------------------------------------

// Mods 3
else if (currentTab == 3)
{
    GUILayout.Label("empty", lStyle);
}

// -----------------------------------------------------

// Credits
else if (currentTab == 4)
{
    GUILayout.Label("Welcome to EyeCantSee's Trainer!", lStyle);
    GUILayout.Space(6f);
    GUILayout.Label("Trainer Made By: EyeCantSee", lStyle);
    GUILayout.Space(6f);
    GUILayout.Label("eyecantsee0466_ On Discord", lStyle);
    GUILayout.Space(6f);
    if (GUILayout.Button("Click Me For Credits", lStyle))
    {
        Say(
            "Menu/Trainer Made By: EyeCantSee (eyecantsee0466_ On Discord)" +
            "\n" +
            "Background Image Switcher Suggestion By: EyeCantSee"
        );
    }
    GUILayout.Space(6f);
    GUILayout.Label(
        "Menu/Trainer Made By: EyeCantSee (eyecantsee0466_ On Discord)" +
        "\n" +
        "Background Image Switcher Suggestion By: EyeCantSee",
        lStyle
    );
}

// -----------------------------------------------------

GUI.DragWindow();
}
}
}
*/ //new remove if returning to old



// New TrainerBehaviour.cs:
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CDDZTrainer
{
    /// <summary>
    /// Gameplay logic (this file) + menu (TrainerBehaviour.Gui.cs). Most things run in Update;
    /// slower checks (new robots, new scenes) run twice a second in SlowTick.
    /// </summary>
    public partial class TrainerBehaviour : MonoBehaviour
    {
        bool menuOpen;
        bool gunEquipped;
        bool rapidFire;
        bool frozen;
        bool permaStun;
        bool pacify;
        bool airJump;
        bool fly;
        bool speedOn;
        bool infEnergy;

        float jumpPower = 14f;
        float flySpeed = 12f;
        float speedMult = 2f;
        float timeScale = 1f;
        bool timeScaleTouched;

        readonly HashSet<string> loggedErrors = new HashSet<string>();

        ChristmasFx xmas;

        GameObject gun;
        bool gunIsCandy;
        float nextFire;
        int shotCount;
        float nextAirJump;
        float nextSlowTick;

        string status = "";
        float statusUntil;

        // Things we changed on the game's objects, so they can be put back.
        readonly List<Component> frozenList = new List<Component>();
        readonly List<Component> pacifiedList = new List<Component>();
        object infSource;
        bool infPrevious;
        Component speedPlayer;
        float speedOriginal;
        float speedApplied = -1f;

        void Start()
        {
            xmas = new ChristmasFx(Say);
            LoadPrefs();
            Say("EyeCantTrainer Loaded | " + Config.MenuKey + " = Menu | " + Config.GunKey + " = Gun | " + Config.ChristmasKey + " = Christmas");
        }

        // ------------------------------------------------------------------ main loop

        void Update()
        {
            Safe("hotkeys", HandleHotkeys);

            if (menuOpen)
            {
                // for devs, don't change this, it unlocks then re-locks the cursor
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            Safe("immunity", KeepImmunity);
            if (!menuOpen) Safe("movement", HandleMovementMods);
            if (gunEquipped) Safe("gun", GunFrame);
            if (xmas != null) Safe("christmas", FrameChristmas);

            if (Time.unscaledTime >= nextSlowTick)
            {
                nextSlowTick = Time.unscaledTime + 0.5f;
                Safe("slow tick", SlowTick);
            }
        }

        void FrameChristmas()
        {
            xmas.Frame(Time.unscaledDeltaTime);
        }

        /// <summary>Runs one piece of work; a failure is logged once and never stops the rest of the frame.</summary>
        void Safe(string what, Action work)
        {
            try
            {
                work();
            }
            catch (Exception e)
            {
                string key = what + ": " + e.GetBaseException().Message;
                if (loggedErrors.Add(key))
                {
                    Debug.LogError("[CDDZTrainer] " + e);
                    Say("Error in " + key);
                }
            }
        }

        void HandleHotkeys()
        {
            if (Input.GetKeyDown(Config.MenuKey)) SetMenu(!menuOpen);
            if (Input.GetKeyDown(Config.ImmunityKey)) SetImmunity(!ImmunityPatch.Enabled);
            if (Input.GetKeyDown(Config.RapidFireKey)) SetRapid(!rapidFire);
            if (Input.GetKeyDown(Config.GunKey)) SetGun(!gunEquipped);
            if (Input.GetKeyDown(Config.FreezeAllKey)) SetFrozen(!frozen);
            if (Input.GetKeyDown(Config.KillAllKey)) KillAll();
            if (Input.GetKeyDown(Config.FlyKey)) SetFly(!fly);
            if (Input.GetKeyDown(Config.TeleportKey)) TeleportToCrosshair();
            if (Input.GetKeyDown(Config.SnowKey)) xmas.SetSnow(!xmas.Snow);
            if (Input.GetKeyDown(Config.DumpKey)) Dump();
            if (Input.GetKeyDown(Config.ChristmasKey)) xmas.SetForceDecorations(!xmas.ForceDecorations);
            if (Input.GetKeyDown(Config.ResetAllKey)) ResetAll();
        }

        void KeepImmunity()
        {
            if (!ImmunityPatch.Enabled) return;

            // this is so scene change or the like doesn't change anything by adding a flag
            Component p = GameApi.GetPlayer();
            if (p != null && !GameApi.IsImmune(p)) GameApi.SetImmune(p, true);
        }

        void SlowTick()
        {
            if (frozen) FreezeNew();
            if (permaStun) StunEnemies(2f, false);
            if (pacify) PacifyNew();
            if (infEnergy) ApplyInfiniteEnergy();
            if (speedOn) ApplySpeed(false);
            if (xmas != null) xmas.SlowTick();
        }

        // ------------------------------------------------------------------ cleanup

        void OnDestroy()
        {
            // Put back everything we changed, each step on its own so one failure can't skip the rest.
            Safe("unfreeze", () => UnfreezeAll());
            Safe("restore AI", () => RestorePacified());
            Safe("restore energy", RestoreInfiniteEnergy);
            Safe("restore speed", RestoreSpeed);
            Safe("restore immunity", DisableImmunityAndPatch);
            Safe("remove gun", DestroyGun);
            if (xmas != null) Safe("remove christmas", xmas.Dispose);
            if (timeScaleTouched) Time.timeScale = 1f;

            Gfx.Cleanup();
            DestroyGuiResources();

            if (menuOpen)
            {
                // for devs don't touch, ensures mouse unlocks, above ensures gun cleanly deletes it's self, also reduces lag
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void DisableImmunityAndPatch()
        {
            if (ImmunityPatch.Enabled)
            {
                Component player = GameApi.GetPlayer();
                if (player != null) GameApi.SetImmune(player, false);
                ImmunityPatch.Enabled = false;
            }
            ImmunityPatch.Uninstall();
        }

        // ------------------------------------------------------------------ toggles

        void Say(string message)
        {
            status = message;
            statusUntil = Time.unscaledTime + 3.5f;
            Debug.Log("[CDDZTrainer] " + message);
        }

        void SetMenu(bool open)
        {
            menuOpen = open;
            if (!open)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void SetImmunity(bool on)
        {
            // essentially uses in game immune flag then fallbacks to a harmony patch that blocks Character.Kill on the player
            bool patched = !on || ImmunityPatch.Install();
            ImmunityPatch.Enabled = on;

            Component player = GameApi.GetPlayer();
            bool flagged = (player != null) && GameApi.SetImmune(player, on);

            if (on && !flagged && !patched)
            {
                ImmunityPatch.Enabled = false;
                Say("Immunity unavailable: " + ImmunityPatch.Status);
                return;
            }
            Say("Immunity " + (on ? "ON" : "OFF") + ((on && !patched) ? " (basic mode)" : ""));
        }

        void SetRapid(bool on)
        {
            rapidFire = on;
            Say("Rapid fire " + (on ? "ON (hold " + Config.FireKey + ")" : "OFF"));
        }

        void SetGun(bool on)
        {
            gunEquipped = on;
            if (on)
            {
                EnsureGun();
                Say("Gun spawned/enabled. Press " + Config.FireKey + " to fire");
            }
            else
            {
                DestroyGun();
                Say("Gun put away/disabled");
            }
        }

        void SetAirJump(bool on)
        {
            airJump = on;
            if (on) fly = false;
            Say("Air Jump " + (on ? "ON (press Space in the air)" : "OFF"));
        }

        void SetFly(bool on)
        {
            fly = on;
            if (on) airJump = false;
            Say("Fly " + (on ? "ON (hold Space = up, hold Left Ctrl = down)" : "OFF"));
        }

        void SetInfiniteEnergy(bool on)
        {
            infEnergy = on;
            if (on) ApplyInfiniteEnergy(); else RestoreInfiniteEnergy();
            Say("Infinite energy " + (on ? "ON" : "OFF"));
        }

        void SetSpeed(bool on)
        {
            speedOn = on;
            if (on) ApplySpeed(true); else RestoreSpeed();
            Say("Speed boost " + (on ? "ON (x" + speedMult.ToString("0.0") + ")" : "OFF"));
        }

        void SetTimeScale(float value)
        {
            timeScale = value;
            timeScaleTouched = Mathf.Abs(value - 1f) > 0.001f;
            Time.timeScale = value;
        }

        // todo list from the original file is done: TriggerJump takes a Vector3 (see GameApi.Jump),
        // stun / perma stun are below, and the extra tabs are filled in the GUI file.

        // un-needed/no longer needed, but it dumps api info which can be easier, remove this or expand it, idc
        void Dump()
        {
            string path = GameApi.DumpApiInfo();
            Say("API info written to " + path);
        }

        void ResetAll()
        {
            if (ImmunityPatch.Enabled) SetImmunity(false);
            if (gunEquipped) SetGun(false);
            if (frozen) SetFrozen(false);
            if (permaStun) SetPermaStun(false);
            if (pacify) SetPacify(false);
            if (infEnergy) SetInfiniteEnergy(false);
            if (speedOn) SetSpeed(false);
            rapidFire = false;
            airJump = false;
            fly = false;
            SetTimeScale(1f);
            xmas.AllOff();
            Say("Every mod is OFF");
        }

        // ------------------------------------------------------------------ movement mods

        void HandleMovementMods()
        {
            if (!airJump && !fly) return;

            Component player = GameApi.GetPlayer();
            if (player == null) return;

            if (fly)
            {
                float vy = 0f;
                if (Input.GetKey(KeyCode.Space)) vy = flySpeed;
                else if (Input.GetKey(KeyCode.LeftControl)) vy = -flySpeed;

                Vector3 v = GameApi.GetVelocity(player);
                v.y = vy;
                GameApi.Call(player, "SetVelocity", v);
                return;
            }

            if (Input.GetKeyDown(KeyCode.Space) && Time.unscaledTime >= nextAirJump)
            {
                nextAirJump = Time.unscaledTime + 0.15f;
                GameApi.Jump(player, jumpPower);
            }
        }

        void ApplySpeed(bool force)
        {
            Component player = GameApi.GetPlayer();
            if (player == null) return;

            if (player != speedPlayer)
            {
                speedPlayer = player;
                speedApplied = -1f;
                object result;
                speedOriginal = (GameApi.TryCall(player, "GetBaseMoveSpeed", out result) && result is float) ? (float)result : -1f;
            }
            if (speedOriginal <= 0f) return;

            if (force || Mathf.Abs(speedApplied - speedMult) > 0.001f)
            {
                speedApplied = speedMult;
                GameApi.Call(player, "OverrideBaseMoveSpeed", speedOriginal * speedMult);
            }
        }

        void RestoreSpeed()
        {
            if (speedPlayer != null && speedOriginal > 0f) GameApi.Call(speedPlayer, "OverrideBaseMoveSpeed", speedOriginal);
            speedPlayer = null;
            speedApplied = -1f;
        }

        void ApplyInfiniteEnergy()
        {
            Component player = GameApi.GetPlayer();
            if (player == null) return;

            object source;
            if (!GameApi.TryCall(player, "GetEnergySource", out source) || source == null) return;

            if (!object.ReferenceEquals(source, infSource))
            {
                infSource = source;
                infPrevious = GameApi.GetBool(source, "HasInfiniteEnergy", false);
            }
            GameApi.SetField(source, "HasInfiniteEnergy", true);
        }

        void RestoreInfiniteEnergy()
        {
            UnityEngine.Object alive = infSource as UnityEngine.Object;
            if (alive != null) GameApi.SetField(infSource, "HasInfiniteEnergy", infPrevious);
            infSource = null;
        }

        void TeleportToCrosshair()
        {
            Component player = GameApi.GetPlayer();
            Vector3 point;
            if (player == null || !TryGetAimPoint(out point))
            {
                Say("Teleport: nothing under the crosshair");
                return;
            }
            Say(GameApi.Teleport(player, point + new Vector3(0f, 1.5f, 0f)) ? "Teleported" : "Teleport failed (see menu footer)");
        }

        bool TryGetAimPoint(out Vector3 point)
        {
            point = Vector3.zero;
            Camera cam = GameApi.GetCamera();
            if (cam == null) return false;

            Component player = GameApi.GetPlayer();
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            RaycastHit[] hits = Physics.RaycastAll(ray, Config.Range);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit hit in hits)
            {
                Component character = GameApi.GetCharacterFrom(hit.collider);
                if (character != null && player != null && character == player) continue;
                if (character == null && hit.collider.isTrigger) continue;
                point = hit.point;
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ robot mods

        List<Component> LivingEnemies(out Component player)
        {
            player = GameApi.GetPlayer();
            List<Component> result = new List<Component>();
            foreach (Component c in GameApi.GetEnemies(player))
            {
                if (c != null && GameApi.IsAlive(c)) result.Add(c);
            }
            return result;
        }

        void SetFrozen(bool on)
        {
            frozen = on;
            if (on) Say("Froze " + FreezeNew() + " enemy robot(s)");
            else Say("Unfroze " + UnfreezeAll() + " enemy robot(s)");
        }

        /// <summary>Freezes robots we have not frozen yet. Only robots listed in frozenList get restored.</summary>
        int FreezeNew()
        {
            Component player;
            int count = 0;
            foreach (Component c in LivingEnemies(out player))
            {
                if (frozenList.Contains(c)) continue;
                if (GameApi.Call(c, "SetMovementSimulationDisabled", true))
                {
                    frozenList.Add(c);
                    count++;
                }
            }
            return count;
        }

        int UnfreezeAll()
        {
            int count = 0;
            foreach (Component c in frozenList)
            {
                if (c == null) continue;
                if (GameApi.Call(c, "SetMovementSimulationDisabled", false)) count++;
            }
            frozenList.Clear();
            return count;
        }

        void SetPacify(bool on)
        {
            pacify = on;
            if (on) Say("Switched off the AI of " + PacifyNew() + " robot(s)");
            else Say("AI restored on " + RestorePacified() + " robot(s)");
        }

        int PacifyNew()
        {
            Component player;
            int count = 0;
            foreach (Component c in LivingEnemies(out player))
            {
                if (pacifiedList.Contains(c)) continue;

                object enabled;
                if (!GameApi.TryCall(c, "IsAIEnabled", out enabled) || !(enabled is bool) || !(bool)enabled) continue;

                if (GameApi.Call(c, "DisableAI"))
                {
                    pacifiedList.Add(c);
                    count++;
                }
            }
            return count;
        }

        int RestorePacified()
        {
            int count = 0;
            foreach (Component c in pacifiedList)
            {
                if (c == null) continue;
                if (GameApi.Call(c, "EnableAI")) count++;
            }
            pacifiedList.Clear();
            return count;
        }

        void StunEnemies(float seconds, bool announce)
        {
            Component player;
            int count = 0;
            foreach (Component c in LivingEnemies(out player))
            {
                if (GameApi.Stun(c, seconds)) count++;
            }
            if (announce) Say("Stunned " + count + " enemy robot(s) for " + seconds.ToString("0") + "s");
        }

        void SetPermaStun(bool on)
        {
            permaStun = on;
            // SetStunned(float) takes a duration: we keep refreshing a short stun instead of one huge value,
            // so switching this off lets robots recover on their own after ~2 seconds.
            if (on) StunEnemies(2f, false);
            Say("Permanent stun " + (on ? "ON" : "OFF"));
        }

        void MakeAllJump()
        {
            Component player;
            int count = 0;
            foreach (Component c in LivingEnemies(out player))
            {
                if (GameApi.Jump(c, 14f)) count++;
            }
            Say("Made " + count + " enemy robot(s) jump");
        }

        void LaunchAllIntoSpace()
        {
            Component player;
            int count = 0;
            foreach (Component c in LivingEnemies(out player))
            {
                if (GameApi.Jump(c, 300f)) count++;
            }
            Say("Launched " + count + " enemy robot(s) into space");
        }

        void BlastAway()
        {
            Component player;
            List<Component> enemies = LivingEnemies(out player);
            if (player == null) return;

            int count = 0;
            foreach (Component c in enemies)
            {
                Vector3 dir = c.transform.position - player.transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
                dir.Normalize();
                if (GameApi.Call(c, "AddVelocity", dir * 35f + Vector3.up * 18f)) count++;
            }
            Say("Blasted " + count + " enemy robot(s) away");
        }

        void BringRobotsToMe()
        {
            Component player;
            List<Component> enemies = LivingEnemies(out player);
            if (player == null || enemies.Count == 0) return;

            Vector3 center = player.transform.position;
            int count = 0;
            for (int i = 0; i < enemies.Count; i++)
            {
                float angle = i * (Mathf.PI * 2f / enemies.Count);
                Vector3 pos = center + new Vector3(Mathf.Cos(angle) * 6f, 0.5f, Mathf.Sin(angle) * 6f);
                if (GameApi.Teleport(enemies[i], pos)) count++;
            }
            Say("Brought " + count + " enemy robot(s) to you");
        }

        void KillAll()
        {
            Component player;
            int killed = 0;
            foreach (Component c in LivingEnemies(out player))
            {
                Vector3 where = c.transform.position;
                if (GameApi.KillCharacter(c, player))
                {
                    killed++;
                    xmas.DropPresent(where);
                }
            }
            Say("Killed " + killed + " enemy robot(s)");
        }

        // ------------------------------------------------------------------ gun

        void GunFrame()
        {
            EnsureGun();
            HandleFiring();
        }

        void EnsureGun()
        {
            bool candy = xmas != null && xmas.CandyGun;
            if (gun != null && gunIsCandy != candy) DestroyGun();   // rebuild when the style changed
            if (gun != null) return;

            Camera cam = GameApi.GetCamera();
            if (cam == null) return;

            gun = new GameObject("CDDZTrainer_Gun");
            gunIsCandy = candy;
            gun.transform.SetParent(cam.transform, false);
            gun.transform.localPosition = new Vector3(0.32f, -0.28f, 0.7f);
            gun.transform.localRotation = Quaternion.identity;

            Transform t = gun.transform;
            if (candy)
            {
                Color red = new Color(0.85f, 0.08f, 0.1f);
                Color white = new Color(0.97f, 0.97f, 0.97f);
                Color green = new Color(0.1f, 0.7f, 0.25f);
                AddPart(t, new Vector3(0f, 0f, 0.15f), new Vector3(0.12f, 0.14f, 0.45f), red);      // body
                for (int i = 0; i < 4; i++)
                    AddPart(t, new Vector3(0f, 0f, -0.04f + i * 0.14f), new Vector3(0.125f, 0.145f, 0.06f), white); // candy stripes
                AddPart(t, new Vector3(0f, 0.02f, 0.5f), new Vector3(0.06f, 0.06f, 0.4f), white);   // barrel
                AddPart(t, new Vector3(0f, 0.02f, 0.42f), new Vector3(0.07f, 0.07f, 0.05f), red);
                AddPart(t, new Vector3(0f, 0.02f, 0.58f), new Vector3(0.07f, 0.07f, 0.05f), red);
                AddPart(t, new Vector3(0f, -0.14f, 0.05f), new Vector3(0.08f, 0.2f, 0.1f), green);  // grip
                AddPart(t, new Vector3(0f, 0.08f, 0.2f), new Vector3(0.03f, 0.03f, 0.3f), new Color(1f, 0.85f, 0.3f)); // gold strip
            }
            else
            {
                Color metal = new Color(0.25f, 0.27f, 0.3f);
                Color glow = new Color(0.1f, 0.9f, 1f);
                AddPart(t, new Vector3(0f, 0f, 0.15f), new Vector3(0.12f, 0.14f, 0.45f), metal);   // body
                AddPart(t, new Vector3(0f, 0.02f, 0.5f), new Vector3(0.06f, 0.06f, 0.4f), metal);  // barrel
                AddPart(t, new Vector3(0f, -0.14f, 0.05f), new Vector3(0.08f, 0.2f, 0.1f), metal); // grip
                AddPart(t, new Vector3(0f, 0.08f, 0.2f), new Vector3(0.03f, 0.03f, 0.3f), glow);   // energy strip
            }
        }

        void DestroyGun()
        {
            if (gun != null)
            {
                UnityEngine.Object.Destroy(gun);
                gun = null;
            }
        }

        void HandleFiring()
        {
            if (menuOpen) return;

            bool wantFire = rapidFire ? Input.GetKey(Config.FireKey) : Input.GetKeyDown(Config.FireKey);
            if (!wantFire || Time.time < nextFire) return;

            nextFire = Time.time + (rapidFire ? Config.RapidFireInterval : Config.NormalFireInterval);
            Fire();
        }

        void Fire()
        {
            Camera cam = GameApi.GetCamera();
            if (cam == null) return;

            Component player = GameApi.GetPlayer();
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            Vector3 muzzle = (gun != null)
                ? gun.transform.TransformPoint(new Vector3(0f, 0.03f, 0.72f))
                : cam.transform.position + cam.transform.forward;

            Vector3 end = ray.origin + ray.direction * 150f;

            RaycastHit[] hits = Physics.RaycastAll(ray, Config.Range);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit hit in hits)
            {
                Component character = GameApi.GetCharacterFrom(hit.collider);

                // Never shoot ourselves; ignore trigger volumes that aren't robots.
                if (character != null && player != null && character == player) continue;
                if (character == null && hit.collider.isTrigger) continue;

                end = hit.point;
                if (character != null && GameApi.IsAlive(character))
                {
                    if (GameApi.KillCharacter(character, player))
                    {
                        SpawnFlash(hit.point);
                        xmas.DropPresent(hit.point);
                    }
                }
                break;
            }

            SpawnTracer(muzzle, end);
        }

        // ------------------------------------------------------------------ gun visuals

        static void AddPart(Transform parent, Vector3 localPos, Vector3 scale, Color color)
        {
            Gfx.Part(PrimitiveType.Cube, parent, localPos, scale, color);
        }

        void SpawnTracer(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            float length = delta.magnitude;
            if (length < 0.05f) return;

            Color color = new Color(0.2f, 0.95f, 1f);
            if (xmas != null && xmas.CandyGun)
            {
                Color[] candy = { new Color(1f, 0.15f, 0.15f), new Color(1f, 1f, 1f), new Color(0.2f, 1f, 0.35f) };
                color = candy[shotCount % candy.Length];
            }
            shotCount++;

            GameObject tracer = Gfx.Part(PrimitiveType.Cube, null, from + delta * 0.5f, new Vector3(0.04f, 0.04f, length), color);
            tracer.transform.rotation = Quaternion.LookRotation(delta);
            UnityEngine.Object.Destroy(tracer, 0.06f);
        }

        void SpawnFlash(Vector3 point)
        {
            Color color = (xmas != null && xmas.CandyGun) ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.75f, 0.2f);
            GameObject flash = Gfx.Part(PrimitiveType.Sphere, null, point, Vector3.one * 0.8f, color);
            UnityEngine.Object.Destroy(flash, 0.12f);
        }
    }
}