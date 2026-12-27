using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace CDDZTrainer
{
    /// <summary>
    /// The menu: a dark window with a header, a tab column on the left, a scrollable page on the right
    /// and a status bar at the bottom. Three themes (Dark, Christmas, Image). Styles are built once per
    /// theme change and the background image is only loaded when the selection changes.
    /// </summary>
    public partial class TrainerBehaviour
    {
        const float HeaderH = 34f;
        const float FooterH = 24f;
        const float SideW = 132f;

        static readonly string[] tabNames = { "Player", "Combat", "Robots", "Christmas", "Settings", "Credits" };
        static readonly string[] themeNames = { "Dark", "Christmas", "Image" };

        static readonly string[] imageFiles = { "icon.png", "icon2.png", "icon3.png", "icon4.png" };
        static readonly string[] imageNames = { "Miku Uno", "Wifiskeleton Cat", "Hot Miku", "Kawaii Depreso Miku" };

        Rect window = new Rect(60f, 60f, 640f, 450f);
        int currentTab;
        Vector2 scroll;

        int theme;               // 0 = Dark, 1 = Christmas, 2 = Image
        float uiScale = 1f;
        int imageIndex;
        bool transparentImage = true;

        Texture2D bgTexture;
        int loadedImageIndex = -1;

        bool stylesBuilt;
        bool stylesDirty = true;
        readonly List<Texture2D> styleTextures = new List<Texture2D>();

        Color cBg, cPanel, cHeader, cAccent, cAccent2, cText, cDim, cBtn, cBtnHover, cOff;
        GUIStyle sWindow, sTitle, sTab, sTabOn, sButton, sLabel, sDim, sHint, sSection, sClose, sSlider, sThumb;

        // ------------------------------------------------------------------ settings (saved)

        void LoadPrefs()
        {
            try
            {
                theme = Mathf.Clamp(PlayerPrefs.GetInt("CDDZTrainer.theme", 0), 0, themeNames.Length - 1);
                uiScale = Mathf.Clamp(PlayerPrefs.GetFloat("CDDZTrainer.scale", 1f), 0.7f, 1.8f);
                imageIndex = Mathf.Clamp(PlayerPrefs.GetInt("CDDZTrainer.image", 0), 0, imageFiles.Length - 1);
                transparentImage = PlayerPrefs.GetInt("CDDZTrainer.transparent", 1) == 1;
            }
            catch (Exception e)
            {
                Debug.Log("[CDDZTrainer] could not load settings: " + e.Message);
            }
        }

        void SavePrefs()
        {
            try
            {
                PlayerPrefs.SetInt("CDDZTrainer.theme", theme);
                PlayerPrefs.SetFloat("CDDZTrainer.scale", uiScale);
                PlayerPrefs.SetInt("CDDZTrainer.image", imageIndex);
                PlayerPrefs.SetInt("CDDZTrainer.transparent", transparentImage ? 1 : 0);
                PlayerPrefs.Save();
            }
            catch (Exception e)
            {
                Debug.Log("[CDDZTrainer] could not save settings: " + e.Message);
            }
        }

        void SetTheme(int value)
        {
            theme = value;
            stylesDirty = true;
            SavePrefs();
        }

        void ResetSettings()
        {
            theme = 0;
            uiScale = 1f;
            imageIndex = 0;
            transparentImage = true;
            window = new Rect(60f, 60f, 640f, 450f);
            stylesDirty = true;
            SavePrefs();
            Say("Menu settings reset");
        }

        // ------------------------------------------------------------------ resources

        Texture2D MakeTex(Color c)
        {
            Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.SetPixels(new Color[] { c, c, c, c });
            t.Apply();
            t.hideFlags = HideFlags.HideAndDontSave;
            styleTextures.Add(t);
            return t;
        }

        void DestroyStyleTextures()
        {
            foreach (Texture2D t in styleTextures)
            {
                if (t != null) UnityEngine.Object.Destroy(t);
            }
            styleTextures.Clear();
        }

        void DestroyGuiResources()
        {
            DestroyStyleTextures();
            if (bgTexture != null) UnityEngine.Object.Destroy(bgTexture);
            bgTexture = null;
            loadedImageIndex = -1;
        }

        /// <summary>Loads the menu image only when the selected image changes (no per-frame pixel work).</summary>
        void LoadBgImage()
        {
            if (bgTexture != null && loadedImageIndex == imageIndex) return;
            loadedImageIndex = imageIndex;      // set first so a missing file is not retried every frame

            try
            {
                string dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                string path = Path.Combine(Path.Combine(dir, "Images"), imageFiles[imageIndex]);
                if (!File.Exists(path)) path = Path.Combine(Path.Combine(dir, "Images"), "icon.png");
                if (!File.Exists(path)) return;

                if (bgTexture == null) bgTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                bgTexture.LoadImage(File.ReadAllBytes(path));
            }
            catch (Exception e)
            {
                GameApi.Report("Menu image failed: " + e.GetBaseException().Message);
            }
        }

        void ApplyThemeColors()
        {
            if (theme == 1)         // Christmas
            {
                cBg = new Color(0.045f, 0.085f, 0.065f, 0.97f);
                cPanel = new Color(0.065f, 0.12f, 0.09f, 1f);
                cHeader = new Color(0.42f, 0.05f, 0.08f, 1f);
                cAccent = new Color(0.88f, 0.16f, 0.2f, 1f);
                cAccent2 = new Color(1f, 0.82f, 0.3f, 1f);
                cText = new Color(0.96f, 0.97f, 0.94f, 1f);
                cDim = new Color(0.62f, 0.74f, 0.67f, 1f);
                cBtn = new Color(0.11f, 0.21f, 0.15f, 1f);
                cBtnHover = new Color(0.17f, 0.31f, 0.22f, 1f);
                cOff = new Color(0.2f, 0.3f, 0.24f, 1f);
            }
            else if (theme == 2)    // Image
            {
                cBg = new Color(0.05f, 0.05f, 0.08f, 1f);
                cPanel = new Color(0.04f, 0.04f, 0.07f, 0.55f);
                cHeader = new Color(0.04f, 0.04f, 0.08f, 0.85f);
                cAccent = new Color(0.25f, 0.85f, 1f, 1f);
                cAccent2 = new Color(1f, 0.45f, 0.8f, 1f);
                cText = Color.white;
                cDim = new Color(0.75f, 0.8f, 0.9f, 1f);
                cBtn = new Color(0.06f, 0.07f, 0.12f, 0.75f);
                cBtnHover = new Color(0.12f, 0.16f, 0.26f, 0.9f);
                cOff = new Color(0.25f, 0.27f, 0.34f, 1f);
            }
            else                    // Dark
            {
                cBg = new Color(0.075f, 0.075f, 0.1f, 0.97f);
                cPanel = new Color(0.1f, 0.1f, 0.14f, 1f);
                cHeader = new Color(0.13f, 0.105f, 0.19f, 1f);
                cAccent = new Color(0.62f, 0.36f, 1f, 1f);
                cAccent2 = new Color(1f, 0.45f, 0.75f, 1f);
                cText = new Color(0.93f, 0.93f, 0.96f, 1f);
                cDim = new Color(0.6f, 0.6f, 0.7f, 1f);
                cBtn = new Color(0.15f, 0.15f, 0.21f, 1f);
                cBtnHover = new Color(0.22f, 0.2f, 0.32f, 1f);
                cOff = new Color(0.26f, 0.26f, 0.33f, 1f);
            }
        }

        void SetStyleStates(GUIStyle s, Texture2D normal, Texture2D hover, Texture2D active, Color text)
        {
            s.normal.background = normal;
            s.hover.background = hover;
            s.active.background = active;
            s.focused.background = normal;
            s.onNormal.background = normal;
            s.onHover.background = hover;
            s.onActive.background = active;
            s.onFocused.background = normal;

            s.normal.textColor = text;
            s.hover.textColor = text;
            s.active.textColor = text;
            s.focused.textColor = text;
            s.onNormal.textColor = text;
            s.onHover.textColor = text;
            s.onActive.textColor = text;
            s.onFocused.textColor = text;
        }

        void BuildStyles()
        {
            DestroyStyleTextures();
            ApplyThemeColors();

            Texture2D tBtn = MakeTex(cBtn);
            Texture2D tHover = MakeTex(cBtnHover);
            Texture2D tAccent = MakeTex(cAccent);
            Texture2D tPanel = MakeTex(new Color(cAccent.r, cAccent.g, cAccent.b, 0.22f));

            sWindow = new GUIStyle();
            sWindow.normal.background = null;

            sTitle = new GUIStyle(GUI.skin.label);
            sTitle.fontSize = 15;
            sTitle.fontStyle = FontStyle.Bold;
            sTitle.alignment = TextAnchor.MiddleLeft;
            sTitle.normal.textColor = cText;

            sLabel = new GUIStyle(GUI.skin.label);
            sLabel.fontSize = 13;
            sLabel.wordWrap = true;
            sLabel.alignment = TextAnchor.MiddleLeft;
            sLabel.normal.textColor = cText;

            sDim = new GUIStyle(sLabel);
            sDim.normal.textColor = cDim;

            sHint = new GUIStyle(sDim);
            sHint.alignment = TextAnchor.MiddleRight;
            sHint.fontSize = 11;
            sHint.wordWrap = false;

            sSection = new GUIStyle(sLabel);
            sSection.fontSize = 12;
            sSection.fontStyle = FontStyle.Bold;
            sSection.normal.textColor = cAccent2;

            sButton = new GUIStyle(GUI.skin.button);
            SetStyleStates(sButton, tBtn, tHover, tAccent, cText);
            sButton.border = new RectOffset(0, 0, 0, 0);
            sButton.margin = new RectOffset(3, 3, 3, 3);
            sButton.padding = new RectOffset(10, 10, 4, 4);
            sButton.fontSize = 13;
            sButton.alignment = TextAnchor.MiddleCenter;

            sTab = new GUIStyle(sButton);
            SetStyleStates(sTab, null, tBtn, tHover, cText);
            sTab.alignment = TextAnchor.MiddleLeft;
            sTab.padding = new RectOffset(16, 6, 4, 4);

            sTabOn = new GUIStyle(sTab);
            SetStyleStates(sTabOn, tPanel, tPanel, tPanel, Color.white);
            sTabOn.fontStyle = FontStyle.Bold;

            sClose = new GUIStyle(sButton);
            sClose.fontStyle = FontStyle.Bold;

            sSlider = new GUIStyle(GUI.skin.horizontalSlider);
            sSlider.normal.background = tBtn;
            sSlider.hover.background = tBtn;
            sSlider.active.background = tBtn;
            sSlider.focused.background = tBtn;
            sSlider.border = new RectOffset(0, 0, 0, 0);
            sSlider.fixedHeight = 6f;
            sSlider.margin = new RectOffset(4, 4, 10, 10);

            sThumb = new GUIStyle(GUI.skin.horizontalSliderThumb);
            sThumb.normal.background = tAccent;
            sThumb.hover.background = tAccent;
            sThumb.active.background = tAccent;
            sThumb.focused.background = tAccent;
            sThumb.border = new RectOffset(0, 0, 0, 0);
            sThumb.overflow = new RectOffset(0, 0, 0, 0);
            sThumb.fixedWidth = 12f;
            sThumb.fixedHeight = 16f;

            stylesBuilt = true;
            stylesDirty = false;
        }

        // ------------------------------------------------------------------ small drawing helpers

        static void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void Section(string text)
        {
            GUILayout.Space(8f);
            GUILayout.Label(text.ToUpper(), sSection);
            Rect line = GUILayoutUtility.GetRect(1f, 2f, GUILayout.ExpandWidth(true));
            Fill(line, new Color(cAccent.r, cAccent.g, cAccent.b, 0.7f));
            GUILayout.Space(3f);
        }

        bool Btn(string text)
        {
            return GUILayout.Button(text, sButton, GUILayout.Height(28f));
        }

        void Note(string text)
        {
            GUILayout.Label(text, sDim);
        }

        /// <summary>A switch row. Returns the new value; compare with the old one to react to a click.</summary>
        bool Tgl(bool value, string label, string hint)
        {
            Rect r = GUILayoutUtility.GetRect(10f, 27f, GUILayout.ExpandWidth(true));

            if (Event.current.type == EventType.Repaint)
            {
                if (r.Contains(Event.current.mousePosition)) Fill(r, cBtn);
                Rect track = new Rect(r.x + 6f, r.y + 6f, 34f, 15f);
                Fill(track, value ? cAccent : cOff);
                Fill(new Rect(value ? track.x + 20f : track.x + 2f, track.y + 2f, 12f, 11f), Color.white);
            }

            GUI.Label(new Rect(r.x + 50f, r.y + 3f, r.width - 50f, 22f), label, sLabel);
            if (!string.IsNullOrEmpty(hint)) GUI.Label(new Rect(r.x, r.y + 3f, r.width - 8f, 22f), hint, sHint);

            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) value = !value;
            return value;
        }

        float Slide(string label, float value, float min, float max, string format)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, sLabel, GUILayout.Width(150f));
            float v = GUILayout.HorizontalSlider(value, min, max, sSlider, sThumb, GUILayout.ExpandWidth(true));
            GUILayout.Label(v.ToString(format), sDim, GUILayout.Width(46f));
            GUILayout.EndHorizontal();
            return v;
        }

        // ------------------------------------------------------------------ OnGUI

        void OnGUI()
        {
            if (!stylesBuilt || stylesDirty) BuildStyles();

            Matrix4x4 oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(uiScale, uiScale, 1f));

            if (Time.unscaledTime < statusUntil) DrawStatusToast();

            if (menuOpen)
            {
                if (theme == 2) LoadBgImage();

                window = GUI.Window(0x7C0DE, window, DrawWindow, GUIContent.none, sWindow);

                float maxX = Screen.width / uiScale - 80f;
                float maxY = Screen.height / uiScale - 40f;
                window.x = Mathf.Clamp(window.x, 80f - window.width, maxX);
                window.y = Mathf.Clamp(window.y, 0f, maxY);
            }

            GUI.matrix = oldMatrix;
        }

        void DrawStatusToast()
        {
            string text = "[EyeTrainer] " + status;
            float y = Screen.height / uiScale - 40f;
            Rect r = new Rect(21f, y + 1f, 900f, 30f);

            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(r, text, sLabel);
            GUI.color = old;
            GUI.Label(new Rect(20f, y, 900f, 30f), text, sLabel);
        }

        // ------------------------------------------------------------------ window

        void DrawWindow(int id)
        {
            float W = window.width;
            float H = window.height;
            float t = Time.unscaledTime;

            // backdrop
            Fill(new Rect(0f, 0f, W, H), cBg);
            if (theme == 2 && bgTexture != null)
            {
                GUI.DrawTexture(new Rect(0f, 0f, W, H), bgTexture, ScaleMode.ScaleAndCrop);
                Fill(new Rect(0f, 0f, W, H), new Color(0.02f, 0.02f, 0.05f, transparentImage ? 0.45f : 0.78f));
            }
            Fill(new Rect(0f, HeaderH, SideW, H - HeaderH - FooterH), cPanel);

            if (theme == 1) DrawSnowInMenu(W, H, t);

            // header
            Fill(new Rect(0f, 0f, W, HeaderH), cHeader);
            Fill(new Rect(0f, HeaderH - 2f, W, 2f), cAccent);
            if (theme == 1)
            {
                for (float x = 0f; x < W; x += 16f)     // candy cane stripe
                {
                    bool even = ((int)(x / 16f) % 2) == 0;
                    Fill(new Rect(x, HeaderH - 5f, 8f, 3f), even ? Color.white : cAccent);
                    Fill(new Rect(x + 8f, HeaderH - 5f, 8f, 3f), even ? cAccent : Color.white);
                }
            }

            string title = (theme == 1) ? "Merry Christmas - EyeCantSee's Trainer" : "EyeCantSee's Clone Drone Trainer";
            GUI.Label(new Rect(14f, 4f, W - 190f, 26f), title, sTitle);
            GUI.Label(new Rect(W - 190f, 4f, 150f, 26f), "v" + Config.Version, sHint);
            if (GUI.Button(new Rect(W - 34f, 5f, 28f, 24f), "X", sClose)) SetMenu(false);

            // tab column
            for (int i = 0; i < tabNames.Length; i++)
            {
                Rect r = new Rect(6f, HeaderH + 10f + i * 34f, SideW - 12f, 30f);
                bool active = (i == currentTab);
                if (active) Fill(new Rect(r.x - 6f, r.y, 3f, r.height), cAccent);
                if (GUI.Button(r, tabNames[i], active ? sTabOn : sTab)) { currentTab = i; scroll = Vector2.zero; }
            }
            GUI.Label(new Rect(8f, H - FooterH - 44f, SideW - 12f, 40f), Config.MenuKey + " = close\nEnd = all off", sDim);

            // page
            GUILayout.BeginArea(new Rect(SideW + 12f, HeaderH + 8f, W - SideW - 24f, H - HeaderH - FooterH - 14f));
            scroll = GUILayout.BeginScrollView(scroll);
            switch (currentTab)
            {
                case 0: DrawPlayerTab(); break;
                case 1: DrawCombatTab(); break;
                case 2: DrawRobotsTab(); break;
                case 3: DrawChristmasTab(); break;
                case 4: DrawSettingsTab(); break;
                default: DrawCreditsTab(); break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            // footer
            Fill(new Rect(0f, H - FooterH, W, FooterH), cHeader);
            string foot = (Time.unscaledTime < statusUntil) ? status : "Ready";
            GUI.Label(new Rect(10f, H - FooterH, W * 0.62f, FooterH), foot, sDim);
            if (!string.IsNullOrEmpty(GameApi.LastProblem))
            {
                string problem = GameApi.LastProblem;
                if (problem.Length > 60) problem = problem.Substring(0, 60) + "...";
                GUI.Label(new Rect(W * 0.5f, H - FooterH, W * 0.5f - 10f, FooterH), problem, sHint);
            }

            // only the header drags the window (declared last so it never swallows button clicks)
            GUI.DragWindow(new Rect(0f, 0f, W - 40f, HeaderH));
        }

        void DrawSnowInMenu(float W, float H, float t)
        {
            Texture2D flake = Gfx.FlakeTexture();
            Color old = GUI.color;
            for (int i = 0; i < 34; i++)
            {
                float speed = 18f + (i % 5) * 7f;
                float x = (i * 53.7f + Mathf.Sin(t * 0.7f + i) * 10f) % W;
                float y = (t * speed + i * 41f) % H;
                float s = 3f + (i % 4);
                GUI.color = new Color(1f, 1f, 1f, 0.55f);
                GUI.DrawTexture(new Rect(x, y, s, s), flake);
            }
            GUI.color = old;
        }

        // ------------------------------------------------------------------ tabs

        void DrawPlayerTab()
        {
            Section("Survival");
            bool imm = Tgl(ImmunityPatch.Enabled, "Immunity", "[" + Config.ImmunityKey + "]");
            if (imm != ImmunityPatch.Enabled) SetImmunity(imm);
            Note("Immunity patch: " + ImmunityPatch.Status);

            bool ie = Tgl(infEnergy, "Infinite energy", null);
            if (ie != infEnergy) SetInfiniteEnergy(ie);

            Section("Movement");
            bool aj = Tgl(airJump, "Air jump", "press Space in the air");
            if (aj != airJump) SetAirJump(aj);
            if (airJump) jumpPower = Slide("Jump power", jumpPower, 6f, 40f, "0");

            bool fl = Tgl(fly, "Fly", "[" + Config.FlyKey + "]  Space up / Ctrl down");
            if (fl != fly) SetFly(fl);
            if (fly) flySpeed = Slide("Fly speed", flySpeed, 4f, 40f, "0");

            bool sp = Tgl(speedOn, "Speed boost", null);
            if (sp != speedOn) SetSpeed(sp);
            if (speedOn) speedMult = Slide("Speed multiplier", speedMult, 1f, 6f, "0.0");

            if (Btn("Teleport to crosshair  [" + Config.TeleportKey + "]")) TeleportToCrosshair();

            Section("World");
            float ts = Slide("Time scale", timeScale, 0.1f, 3f, "0.00");
            if (Mathf.Abs(ts - timeScale) > 0.001f) SetTimeScale(ts);
            if (Btn("Reset time scale")) SetTimeScale(1f);
        }

        void DrawCombatTab()
        {
            Section("Custom gun");
            bool g = Tgl(gunEquipped, "Custom gun", "[" + Config.GunKey + "]  fire [" + Config.FireKey + "]");
            if (g != gunEquipped) SetGun(g);

            bool rf = Tgl(rapidFire, "Rapid fire", "[" + Config.RapidFireKey + "]  hold fire");
            if (rf != rapidFire) SetRapid(rf);

            Note("The candy cane gun skin is in the Christmas tab.");

            Section("Quick actions");
            if (Btn("Kill all other robots  [" + Config.KillAllKey + "]")) KillAll();
        }

        void DrawRobotsTab()
        {
            Section("Toggles");
            bool fe = Tgl(frozen, "Freeze all other robots", "[" + Config.FreezeAllKey + "]");
            if (fe != frozen) SetFrozen(fe);

            bool ps = Tgl(permaStun, "Permanent stun", null);
            if (ps != permaStun) SetPermaStun(ps);

            bool pa = Tgl(pacify, "Switch off robot AI", null);
            if (pa != pacify) SetPacify(pa);

            Section("Actions");
            if (Btn("Stun robots (5 seconds)")) StunEnemies(5f, true);
            if (Btn("Make robots jump")) MakeAllJump();
            if (Btn("Launch robots into space")) LaunchAllIntoSpace();
            if (Btn("Blast robots away from me")) BlastAway();
            if (Btn("Bring robots to me")) BringRobotsToMe();
            if (Btn("Kill all other robots  [" + Config.KillAllKey + "]")) KillAll();
            Note("Everything here only touches the game's enemy list. If that lookup fails, nothing happens.");
        }

        void DrawChristmasTab()
        {
            Section("Force Christmas");
            bool fd = Tgl(xmas.ForceDecorations, "Christmas decorations", "[" + Config.ChristmasKey + "]");
            if (fd != xmas.ForceDecorations) xmas.SetForceDecorations(fd);
            if (xmas.ForceDecorations && Btn("Re-apply to this scene")) xmas.ReapplyDecorations();
            Note(xmas.Info);

            Section("Atmosphere");
            bool sn = Tgl(xmas.Snow, "Snow", "[" + Config.SnowKey + "]");
            if (sn != xmas.Snow) xmas.SetSnow(sn);
            if (xmas.Snow) xmas.SnowAmount = Slide("Snow amount", xmas.SnowAmount, 0.05f, 1f, "0.00");

            bool fg = Tgl(xmas.WinterFog, "Winter fog", null);
            if (fg != xmas.WinterFog) xmas.SetFog(fg);

            bool li = Tgl(xmas.Lights, "Festive lights", "red / green / gold / blue");
            if (li != xmas.Lights) xmas.SetLights(li);

            Section("Fun");
            bool ha = Tgl(xmas.Hats, "Santa hats on robots", null);
            if (ha != xmas.Hats) xmas.SetHats(ha);

            bool has = Tgl(xmas.HatsSelf, "Santa hats on self", null);
            if (has != xmas.HatsSelf) xmas.SetHatsSelf(has);

            bool pr = Tgl(xmas.PresentDrops, "Present drops", "walk over gifts = energy");
            if (pr != xmas.PresentDrops) xmas.SetPresents(pr);

            bool cg = Tgl(xmas.CandyGun, "Candy cane gun", null);
            if (cg != xmas.CandyGun) xmas.SetCandyGun(cg);

            Section("Everything");
            GUILayout.BeginHorizontal();
            if (Btn("Full Christmas")) { xmas.AllOn(); if (theme != 1) SetTheme(1); }
            if (Btn("Cancel Christmas")) xmas.AllOff();
            GUILayout.EndHorizontal();
        }

        void DrawSettingsTab()
        {
            Section("Theme");
            GUILayout.BeginHorizontal();
            for (int i = 0; i < themeNames.Length; i++)
            {
                if (GUILayout.Button((theme == i ? "> " : "") + themeNames[i], sButton, GUILayout.Height(28f))) SetTheme(i);
            }
            GUILayout.EndHorizontal();

            if (theme == 2)
            {
                if (Btn("Change image (" + (imageIndex + 1) + " / " + imageNames[imageIndex] + ")"))
                {
                    imageIndex = (imageIndex + 1) % imageFiles.Length;
                    SavePrefs();
                    Say("Image: " + imageNames[imageIndex]);
                }
                bool tr = Tgl(transparentImage, "Transparent image", null);
                if (tr != transparentImage) { transparentImage = tr; SavePrefs(); }
            }

            Section("Size");
            GUILayout.BeginHorizontal();
            GUILayout.Label("UI scale: " + uiScale.ToString("0.0"), sLabel, GUILayout.Width(150f));
            if (GUILayout.Button("-", sButton, GUILayout.Width(40f), GUILayout.Height(26f)))
            {
                uiScale = Mathf.Max(0.7f, Mathf.Round((uiScale - 0.1f) * 10f) / 10f);
                SavePrefs();
            }
            if (GUILayout.Button("+", sButton, GUILayout.Width(40f), GUILayout.Height(26f)))
            {
                uiScale = Mathf.Min(1.8f, Mathf.Round((uiScale + 0.1f) * 10f) / 10f);
                SavePrefs();
            }
            GUILayout.EndHorizontal();

            Section("Tools");
            if (Btn("Turn every mod off  [" + Config.ResetAllKey + "]")) ResetAll();
            if (Btn("Reset menu settings")) ResetSettings();
            if (Btn("Write API info to file  [" + Config.DumpKey + "]")) Dump();
        }

        void DrawCreditsTab()
        {
            Section("Credits");
            GUILayout.Label("Welcome to EyeCantSee's Trainer!", sLabel);
            GUILayout.Label("Trainer made by: EyeCantSee (eyecantsee0466_ on Discord)", sLabel);
            GUILayout.Label("Background image switcher suggestion by: EyeCantSee", sLabel);
            GUILayout.Space(6f);
            Note("Christmas edition: forced seasonal decorations, snow, festive lights, Santa hats, present drops and the candy cane gun.");
            GUILayout.Space(6f);
            if (Btn("Show credits on screen"))
            {
                Say("Menu/Trainer Made By: EyeCantSee (eyecantsee0466_ On Discord)");
            }
        }
    }
}