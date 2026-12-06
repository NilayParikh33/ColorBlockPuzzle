using System;
using System.Collections.Generic;
using System.IO;
using PrismBlocks.Audio;
using PrismBlocks.Configuration;
using PrismBlocks.Core;
using PrismBlocks.Feedback;
using PrismBlocks.Gameplay;
using PrismBlocks.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PrismBlocks.EditorTools
{
    /// <summary>
    /// Menu: Prism Blocks ▸ Build Game Scene.
    /// Generates art, sounds, mode/theme/sound assets and a fully wired scene with splash, main menu,
    /// game (Classic + Prism), pause/settings and game over. Safe to re-run: existing mode configs keep
    /// their tuning; generated art/sounds are only created when missing.
    /// </summary>
    public static class PrismSceneBuilder
    {
        private const string ArtFolder = "Assets/Art/Generated";
        private const string AudioFolder = "Assets/Audio/PrismBlocks";
        private const string DataFolder = "Assets/ScriptableObjects";
        private const string SceneFolder = "Assets/Scenes";
        private const string ScenePath = SceneFolder + "/PrismBlocks.unity";
        private const string OldClassicScenePath = SceneFolder + "/Classic.unity";
        private const string ThemePath = DataFolder + "/BoardTheme_Prism.asset";
        private const string ClassicModePath = DataFolder + "/Mode_Classic.asset";
        private const string PrismModePath = DataFolder + "/Mode_Prism.asset";
        private const string SoundBankPath = DataFolder + "/SoundBank.asset";

        private static readonly Vector2 Reference = new Vector2(1080f, 1920f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        private static TMP_FontAsset _font;
        private static BoardTheme _theme;

        [MenuItem("Prism Blocks/Build Game Scene", priority = 0)]
        public static void BuildGameScene()
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                EditorUtility.DisplayDialog("Prism Blocks",
                    "TextMesh Pro essentials are missing.\n\nRun: Window ▸ TextMeshPro ▸ Import TMP Essential Resources, then build the scene again.",
                    "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder(ArtFolder);
            EnsureFolder(AudioFolder);
            EnsureFolder(DataFolder);
            EnsureFolder(SceneFolder);

            _font = TMP_Settings.defaultFontAsset;
            _theme = LoadOrCreateTheme();
            GameConfig classic = LoadOrCreateMode(ClassicModePath, "classic", "Classic", GameRules.CreateDefault());
            GameConfig prism = LoadOrCreateMode(PrismModePath, "prism", "Prism Mode", GameRules.CreatePrismMode());
            SoundBank sounds = LoadOrCreateSoundBank();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Opening a new scene can unload assets loaded before it; re-load by path so links are valid.
            _theme = AssetDatabase.LoadAssetAtPath<BoardTheme>(ThemePath);
            classic = AssetDatabase.LoadAssetAtPath<GameConfig>(ClassicModePath);
            prism = AssetDatabase.LoadAssetAtPath<GameConfig>(PrismModePath);
            sounds = AssetDatabase.LoadAssetAtPath<SoundBank>(SoundBankPath);
            CreateCamera();
            CreateEventSystem();
            RectTransform canvas = CreateCanvas();

            Image background = CreateImage("Background", canvas, null, _theme.BackgroundColor);
            Stretch(background.rectTransform);
            background.raycastTarget = false;

            // ------------------------------------------------ game screen
            RectTransform gameScreen = CreateRect("GameScreen", canvas);
            Stretch(gameScreen);
            RectTransform safe = CreateRect("SafeArea", gameScreen);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            RectTransform header = CreateRect("Header", safe);
            Button pauseButton = CreatePillButton("PauseButton", header, "II", 44, Color.white, _theme.TextColor, new Vector2(110f, 110f));
            Place(pauseButton.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -10f), new Vector2(110f, 110f));

            Image bestPill = CreateImage("BestPill", header, _theme.PanelSprite, _theme.PillColor);
            bestPill.type = Image.Type.Sliced;
            bestPill.raycastTarget = false;
            Place(bestPill.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0f, -10f), new Vector2(270f, 110f));
            TMP_Text bestLabel = CreateText("BestLabel", bestPill.rectTransform, "BEST", 26, _theme.SubtleTextColor, TextAlignmentOptions.Center, true);
            Place(bestLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(250f, 34f));
            TMP_Text bestValue = CreateText("BestValue", bestPill.rectTransform, "0", 46, _theme.TextColor, TextAlignmentOptions.Center, true);
            Place(bestValue.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(250f, 60f));

            TMP_Text score = CreateText("Score", header, "0", 150, _theme.TextColor, TextAlignmentOptions.Center, true);
            Place(score.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -205f), new Vector2(900f, 180f));

            PrismMeterView meter = BuildPrismMeter(safe);

            Image boardImage = CreateImage("Board", safe, _theme.PanelSprite, _theme.BoardColor);
            boardImage.type = Image.Type.Sliced;
            boardImage.pixelsPerUnitMultiplier = 1.4f;
            boardImage.raycastTarget = false;
            boardImage.rectTransform.sizeDelta = new Vector2(980f, 980f);
            BoardView boardView = boardImage.gameObject.AddComponent<BoardView>();
            SetRef(boardView, "cellRoot", boardImage.rectTransform);

            BoardFxView boardFx = BuildBoardFx(safe);

            TMP_Text feedback = CreateText("Feedback", safe, "Great!", 110, Color.white, TextAlignmentOptions.Center, true);
            feedback.richText = true;
            feedback.enableAutoSizing = true;
            feedback.fontSizeMin = 40f;
            feedback.fontSizeMax = 110f;

            RectTransform tray = CreateRect("Tray", safe);
            var slots = new TraySlot[3];
            for (int i = 0; i < 3; i++)
            {
                Image hit = CreateImage($"Slot{i}", tray, null, new Color(1f, 1f, 1f, 0f)); // invisible touch area
                hit.raycastTarget = true;
                RectTransform r = hit.rectTransform;
                r.anchorMin = new Vector2(0.5f, 0f);
                r.anchorMax = new Vector2(0.5f, 1f);
                r.pivot = Center;
                r.anchoredPosition = new Vector2((i - 1) * 346f, 0f);
                r.sizeDelta = new Vector2(336f, 0f);
                slots[i] = hit.gameObject.AddComponent<TraySlot>();
                SetInt(slots[i], "slotIndex", i);
            }

            LayoutController layout = safe.gameObject.AddComponent<LayoutController>();
            SetRef(layout, "header", header);
            SetRef(layout, "meter", meter.GetComponent<RectTransform>());
            SetRef(layout, "board", boardImage.rectTransform);
            SetRef(layout, "boardFx", boardFx.GetComponent<RectTransform>());
            SetRef(layout, "feedback", feedback.rectTransform);
            SetRef(layout, "tray", tray);

            HudView hud = safe.gameObject.AddComponent<HudView>();
            SetRef(hud, "scoreText", score);
            SetRef(hud, "bestText", bestValue);
            SetRef(hud, "feedbackText", feedback);

            // ------------------------------------------------ overlays (order = draw order)
            RectTransform particlesRect = CreateRect("Particles", canvas);
            Stretch(particlesRect);
            UIParticleBurst particles = particlesRect.gameObject.AddComponent<UIParticleBurst>();

            RectTransform dragLayer = CreateRect("DragLayer", canvas);
            Stretch(dragLayer);

            GameOverView gameOver = BuildGameOver(canvas);
            MainMenuView menu = BuildMainMenu(canvas);
            PauseMenuView pause = BuildPauseMenu(canvas);
            SplashView splash = BuildSplash(canvas);

            // ------------------------------------------------ controllers & services
            var appGo = new GameObject("App");
            AudioService audioService = appGo.AddComponent<AudioService>();
            SetRef(audioService, "bank", sounds);

            PieceDragController drag = appGo.AddComponent<PieceDragController>();
            SetRef(drag, "board", boardView);
            SetRef(drag, "dragLayer", dragLayer);

            GameController game = appGo.AddComponent<GameController>();
            SetRef(game, "theme", _theme);
            SetRef(game, "boardView", boardView);
            SetArray(game, "traySlots", slots);
            SetRef(game, "dragController", drag);
            SetRef(game, "hud", hud);
            SetRef(game, "gameOverView", gameOver);
            SetRef(game, "prismMeter", meter);
            SetRef(game, "boardFx", boardFx);
            SetRef(game, "layout", layout);
            SetRef(game, "particles", particles);
            SetRef(game, "audioService", audioService);

            AppController app = appGo.AddComponent<AppController>();
            SetRef(app, "prismMode", prism);
            SetRef(app, "classicMode", classic);
            SetRef(app, "game", game);
            SetRef(app, "splash", splash);
            SetRef(app, "menu", menu);
            SetRef(app, "pauseMenu", pause);
            SetRef(app, "pauseButton", pauseButton);
            SetRef(app, "audioService", audioService);

            bool complete = ValidateSceneReferences();
            EditorSceneManager.SaveScene(scene, ScenePath);
            if (!complete) Debug.LogWarning("[PrismBlocks] Scene saved with missing references listed above; the game uses built-in defaults for missing modes.");
            RegisterSceneAsOnlyGameScene(ScenePath);

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.productName = "Prism Blocks";
            AssetDatabase.SaveAssets();

            Debug.Log("[PrismBlocks] Game scene built at " + ScenePath + ". Set the Game view to 1080x2400 (portrait) and press Play.");
        }

        // ================================================================== screens

        private static PrismMeterView BuildPrismMeter(RectTransform parent)
        {
            RectTransform root = CreateRect("PrismMeter", parent);
            root.sizeDelta = new Vector2(660f, 64f);

            Image glow = CreateImage("Glow", root, _theme.GlowSprite, Color.white);
            glow.type = Image.Type.Sliced;
            glow.raycastTarget = false;
            StretchWithMargin(glow.rectTransform, -34f);

            Image outline = CreateImage("ArmedOutline", root, _theme.PanelSprite, Color.white);
            outline.type = Image.Type.Sliced;
            outline.pixelsPerUnitMultiplier = 1.25f;
            outline.raycastTarget = false;
            StretchWithMargin(outline.rectTransform, -6f);

            Image track = CreateImage("Track", root, _theme.PanelSprite, new Color32(0xD9, 0xDD, 0xE5, 0xFF));
            track.type = Image.Type.Sliced;
            track.pixelsPerUnitMultiplier = 1.3f;
            track.raycastTarget = true;
            Stretch(track.rectTransform);
            Mask mask = track.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;

            Image fill = CreateImage("Fill", track.rectTransform, _theme.RainbowSprite, Color.white);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0f;
            fill.raycastTarget = false;
            Stretch(fill.rectTransform);

            TMP_Text label = CreateText("Label", root, "PRISM 0%", 26, _theme.SubtleTextColor, TextAlignmentOptions.Center, true);
            Stretch(label.rectTransform);

            Button button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = track;
            button.transition = Selectable.Transition.None;

            PrismMeterView view = root.gameObject.AddComponent<PrismMeterView>();
            SetRef(view, "fill", fill);
            SetRef(view, "label", label);
            SetRef(view, "glow", glow);
            SetRef(view, "armedOutline", outline);
            SetRef(view, "button", button);
            return view;
        }

        private static BoardFxView BuildBoardFx(RectTransform parent)
        {
            RectTransform root = CreateRect("BoardFx", parent);
            root.sizeDelta = new Vector2(980f, 980f);

            Image axis = CreateImage("MirrorAxis", root, null, new Color(1f, 1f, 1f, 0.5f));
            axis.raycastTarget = false;
            RectTransform a = axis.rectTransform;
            a.anchorMin = new Vector2(0.5f, 0f);
            a.anchorMax = new Vector2(0.5f, 1f);
            a.pivot = Center;
            a.sizeDelta = new Vector2(6f, -40f);
            a.anchoredPosition = Vector2.zero;

            Image beam = CreateImage("Beam", root, _theme.BeamSprite, Color.white);
            beam.raycastTarget = false;
            RectTransform b = beam.rectTransform;
            b.anchorMin = new Vector2(0.5f, 0f);
            b.anchorMax = new Vector2(0.5f, 1f);
            b.pivot = Center;
            b.sizeDelta = new Vector2(60f, 0f);
            b.anchoredPosition = Vector2.zero;

            BoardFxView view = root.gameObject.AddComponent<BoardFxView>();
            SetRef(view, "axis", axis);
            SetRef(view, "beam", beam);
            return view;
        }

        private static GameOverView BuildGameOver(RectTransform canvas)
        {
            RectTransform root = CreateRect("GameOver", canvas);
            Stretch(root);
            root.gameObject.AddComponent<CanvasGroup>();

            Image dim = CreateImage("Dim", root, null, new Color(0.08f, 0.09f, 0.12f, 0.62f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            RectTransform c = CreateCard(root, "Card", new Vector2(820f, 1060f), new Vector2(0f, 30f));
            TMP_Text title = CreateText("Title", c, "NO MORE MOVES", 42, _theme.SubtleTextColor, TextAlignmentOptions.Center, true);
            Place(title.rectTransform, Center, Center, new Vector2(0f, 420f), new Vector2(760f, 60f));
            TMP_Text label = CreateText("ScoreLabel", c, "SCORE", 38, _theme.SubtleTextColor, TextAlignmentOptions.Center, false);
            Place(label.rectTransform, Center, Center, new Vector2(0f, 300f), new Vector2(600f, 50f));
            TMP_Text scoreValue = CreateText("ScoreValue", c, "0", 150, _theme.TextColor, TextAlignmentOptions.Center, true);
            Place(scoreValue.rectTransform, Center, Center, new Vector2(0f, 180f), new Vector2(760f, 180f));
            TMP_Text newBest = CreateText("NewBest", c, "NEW BEST!", 50, _theme.AccentColor, TextAlignmentOptions.Center, true);
            Place(newBest.rectTransform, Center, Center, new Vector2(0f, 50f), new Vector2(600f, 70f));
            TMP_Text bestValue = CreateText("BestValue", c, "BEST 0", 40, _theme.SubtleTextColor, TextAlignmentOptions.Center, true);
            Place(bestValue.rectTransform, Center, Center, new Vector2(0f, -40f), new Vector2(600f, 60f));

            Button again = CreatePillButton("PlayAgain", c, "PLAY AGAIN", 58, _theme.AccentColor, Color.white, new Vector2(620f, 160f));
            Place(again.GetComponent<RectTransform>(), Center, Center, new Vector2(0f, -210f), new Vector2(620f, 160f));
            Button home = CreatePillButton("Home", c, "HOME", 44, _theme.PillColor, _theme.TextColor, new Vector2(620f, 120f));
            Place(home.GetComponent<RectTransform>(), Center, Center, new Vector2(0f, -380f), new Vector2(620f, 120f));

            GameOverView view = root.gameObject.AddComponent<GameOverView>();
            SetRef(view, "scoreText", scoreValue);
            SetRef(view, "bestText", bestValue);
            SetRef(view, "newBestBadge", newBest.gameObject);
            SetRef(view, "playAgainButton", again);
            SetRef(view, "homeButton", home);
            SetRef(view, "titleText", title);
            SetRef(view, "card", c);
            return view;
        }

        private static MainMenuView BuildMainMenu(RectTransform canvas)
        {
            RectTransform root = CreateRect("MainMenu", canvas);
            Stretch(root);
            root.gameObject.AddComponent<CanvasGroup>();
            Image bg = CreateImage("Background", root, null, _theme.BackgroundColor);
            Stretch(bg.rectTransform);
            bg.raycastTarget = true;

            RectTransform safe = CreateRect("SafeArea", root);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            Button settings = CreatePillButton("SettingsButton", safe, "SETTINGS", 28, _theme.PillColor, _theme.SubtleTextColor, new Vector2(230f, 90f));
            Place(settings.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-50f, -50f), new Vector2(230f, 90f));

            BuildLogo(safe, new Vector2(0.5f, 0.78f), 1f);

            var decor = new List<RectTransform>();
            for (int i = 0; i < 7; i++)
            {
                Image block = CreateImage($"Decor{i}", safe, _theme.BlockSprite, _theme.GetBlockColor(i + 1));
                block.raycastTarget = false;
                float y = -Mathf.Abs(i - 3) * 22f;
                Place(block.rectTransform, new Vector2(0.5f, 0.6f), Center, new Vector2((i - 3) * 118f, y), new Vector2(100f, 100f));
                decor.Add(block.rectTransform);
            }

            Button prismBtn = CreatePillButton("PlayPrism", safe, "PLAY PRISM", 60, _theme.AccentColor, Color.white, new Vector2(740f, 170f));
            Place(prismBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.42f), Center, Vector2.zero, new Vector2(740f, 170f));
            TMP_Text prismBest = CreateText("PrismBest", safe, "Best 0", 34, _theme.SubtleTextColor, TextAlignmentOptions.Center, true);
            Place(prismBest.rectTransform, new Vector2(0.5f, 0.42f), Center, new Vector2(0f, -125f), new Vector2(600f, 50f));

            Button classicBtn = CreatePillButton("PlayClassic", safe, "CLASSIC", 52, Color.white, _theme.TextColor, new Vector2(740f, 150f));
            Place(classicBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.26f), Center, Vector2.zero, new Vector2(740f, 150f));
            TMP_Text classicBest = CreateText("ClassicBest", safe, "Best 0", 34, _theme.SubtleTextColor, TextAlignmentOptions.Center, true);
            Place(classicBest.rectTransform, new Vector2(0.5f, 0.26f), Center, new Vector2(0f, -115f), new Vector2(600f, 50f));

            TMP_Text tagline = CreateText("Tagline", safe, "Clear lines. Bend the light.", 32, _theme.SubtleTextColor, TextAlignmentOptions.Center, false);
            Place(tagline.rectTransform, new Vector2(0.5f, 0.08f), Center, Vector2.zero, new Vector2(900f, 50f));

            MainMenuView view = root.gameObject.AddComponent<MainMenuView>();
            SetRef(view, "prismButton", prismBtn);
            SetRef(view, "prismButtonLabel", prismBtn.GetComponentInChildren<TMP_Text>());
            SetRef(view, "prismBestText", prismBest);
            SetRef(view, "classicButton", classicBtn);
            SetRef(view, "classicButtonLabel", classicBtn.GetComponentInChildren<TMP_Text>());
            SetRef(view, "classicBestText", classicBest);
            SetRef(view, "settingsButton", settings);
            SetArray(view, "decorBlocks", decor.ToArray());
            return view;
        }

        private static PauseMenuView BuildPauseMenu(RectTransform canvas)
        {
            RectTransform root = CreateRect("PauseMenu", canvas);
            Stretch(root);
            root.gameObject.AddComponent<CanvasGroup>();
            Image dim = CreateImage("Dim", root, null, new Color(0.08f, 0.09f, 0.12f, 0.62f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            RectTransform card = CreateCard(root, "Card", new Vector2(760f, 1000f), Vector2.zero);
            TMP_Text title = CreateText("Title", card, "PAUSED", 64, _theme.TextColor, TextAlignmentOptions.Center, true);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(700f, 90f));

            RectTransform list = CreateRect("Buttons", card);
            list.anchorMin = Vector2.zero;
            list.anchorMax = Vector2.one;
            list.offsetMin = new Vector2(0f, 40f);
            list.offsetMax = new Vector2(0f, -190f);
            VerticalLayoutGroup group = list.gameObject.AddComponent<VerticalLayoutGroup>();
            group.spacing = 26f;
            group.childAlignment = TextAnchor.UpperCenter;
            group.childControlWidth = false;
            group.childControlHeight = false;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = false;

            Button resume = CreatePillButton("Resume", list, "RESUME", 56, _theme.AccentColor, Color.white, new Vector2(600f, 140f));
            Button restart = CreatePillButton("Restart", list, "RESTART", 44, _theme.PillColor, _theme.TextColor, new Vector2(600f, 120f));
            Button home = CreatePillButton("Home", list, "HOME", 44, _theme.PillColor, _theme.TextColor, new Vector2(600f, 120f));
            Button sound = CreatePillButton("Sound", list, "SOUND: ON", 40, Color.white, _theme.SubtleTextColor, new Vector2(600f, 110f));
            Button haptics = CreatePillButton("Vibration", list, "VIBRATION: ON", 40, Color.white, _theme.SubtleTextColor, new Vector2(600f, 110f));
            foreach (Button b in new[] { sound, haptics })
            {
                Outline o = b.gameObject.AddComponent<Outline>();
                o.effectColor = _theme.PillColor;
                o.effectDistance = new Vector2(3f, -3f);
            }

            PauseMenuView view = root.gameObject.AddComponent<PauseMenuView>();
            SetRef(view, "titleText", title);
            SetRef(view, "resumeButton", resume);
            SetRef(view, "resumeLabel", resume.GetComponentInChildren<TMP_Text>());
            SetRef(view, "restartButton", restart);
            SetRef(view, "homeButton", home);
            SetRef(view, "soundButton", sound);
            SetRef(view, "soundLabel", sound.GetComponentInChildren<TMP_Text>());
            SetRef(view, "hapticsButton", haptics);
            SetRef(view, "hapticsLabel", haptics.GetComponentInChildren<TMP_Text>());
            return view;
        }

        private static SplashView BuildSplash(RectTransform canvas)
        {
            RectTransform root = CreateRect("Splash", canvas);
            Stretch(root);
            root.gameObject.AddComponent<CanvasGroup>();
            Image bg = CreateImage("Background", root, null, _theme.BackgroundColor);
            Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            Button skip = bg.gameObject.AddComponent<Button>();
            skip.transition = Selectable.Transition.None;

            RectTransform logo = BuildLogo(root, new Vector2(0.5f, 0.55f), 1.05f);
            for (int i = 0; i < 7; i++)
            {
                Image block = CreateImage($"Block{i}", logo, _theme.BlockSprite, _theme.GetBlockColor(i + 1));
                block.raycastTarget = false;
                Place(block.rectTransform, Center, Center, new Vector2((i - 3) * 84f, -260f), new Vector2(72f, 72f));
            }

            SplashView view = root.gameObject.AddComponent<SplashView>();
            SetRef(view, "logo", logo);
            SetRef(view, "skipButton", skip);
            return view;
        }

        /// <summary>"PRISM" in the seven prism colors over "BLOCKS" in charcoal.</summary>
        private static RectTransform BuildLogo(RectTransform parent, Vector2 anchor, float scale)
        {
            RectTransform logo = CreateRect("Logo", parent);
            Place(logo, anchor, Center, Vector2.zero, new Vector2(1000f, 420f));
            logo.localScale = new Vector3(scale, scale, 1f);

            const string word = "PRISM";
            int[] palette = { 1, 2, 3, 5, 7 };
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < word.Length; i++)
            {
                sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(_theme.GetBlockColor(palette[i]))).Append('>')
                  .Append(word[i]).Append("</color>");
            }
            TMP_Text prism = CreateText("Prism", logo, sb.ToString(), 190, Color.white, TextAlignmentOptions.Center, true);
            prism.richText = true;
            prism.characterSpacing = 6f;
            Place(prism.rectTransform, Center, Center, new Vector2(0f, 80f), new Vector2(1000f, 220f));
            TMP_Text blocks = CreateText("Blocks", logo, "BLOCKS", 96, _theme.TextColor, TextAlignmentOptions.Center, true);
            blocks.characterSpacing = 28f;
            Place(blocks.rectTransform, Center, Center, new Vector2(0f, -80f), new Vector2(1000f, 120f));
            return logo;
        }

        // ================================================================== assets

        private static BoardTheme LoadOrCreateTheme()
        {
            BoardTheme theme = LoadOrCreate<BoardTheme>(ThemePath);
            if (!theme.HasAllSprites)
            {
                var rainbow = new Color[theme.BlockColorCount];
                for (int i = 0; i < rainbow.Length; i++) rainbow[i] = theme.GetBlockColor(i + 1);

                Sprite block = ProceduralSpriteGenerator.CreateBlockSprite(ArtFolder + "/Block.png");
                Sprite cell = ProceduralSpriteGenerator.CreateRoundedSprite(ArtFolder + "/Cell.png", 64, 11f, 0);
                Sprite panel = ProceduralSpriteGenerator.CreateRoundedSprite(ArtFolder + "/Panel.png", 128, 40f, 44);
                Sprite glow = ProceduralSpriteGenerator.CreateGlowSprite(ArtFolder + "/Glow.png");
                Sprite beam = ProceduralSpriteGenerator.CreateBeamSprite(ArtFolder + "/Beam.png");
                Sprite gradient = ProceduralSpriteGenerator.CreateGradientSprite(ArtFolder + "/Rainbow.png", rainbow);
                Sprite particle = ProceduralSpriteGenerator.CreateRoundedSprite(ArtFolder + "/Particle.png", 32, 7f, 0);
                theme.SetSprites(block, cell, panel, glow, beam, gradient, particle);
                EditorUtility.SetDirty(theme);
                AssetDatabase.SaveAssets();
            }
            return theme;
        }

        private static GameConfig LoadOrCreateMode(string path, string id, string displayName, GameRules rules)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameConfig>(path);
            if (existing != null)
            {
                if (existing.UpgradeAssetIfLegacy())
                {
                    EditorUtility.SetDirty(existing);
                    AssetDatabase.SaveAssets();
                    Debug.Log($"[PrismBlocks] Upgraded '{path}' to the new scoring (80 per line, ×10 difficulty thresholds).");
                }
                return existing; // keep designer tuning
            }
            RemoveBrokenAsset<GameConfig>(path);
            var created = ScriptableObject.CreateInstance<GameConfig>();
            created.Configure(id, displayName, rules);
            AssetDatabase.CreateAsset(created, path);
            return LoadPersisted<GameConfig>(path);
        }

        private static SoundBank LoadOrCreateSoundBank()
        {
            SoundBank bank = LoadOrCreate<SoundBank>(SoundBankPath);
            bool complete = true;
            foreach (Sfx sfx in Enum.GetValues(typeof(Sfx)))
            {
                if (bank.Get(sfx) == null) complete = false;
            }
            if (complete) return bank;

            string[] names = ProceduralAudioGenerator.Names;
            var clips = new AudioClip[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string path = $"{AudioFolder}/{names[i]}.wav";
                File.WriteAllBytes(path, ProceduralAudioGenerator.ToWav(ProceduralAudioGenerator.Generate(names[i])));
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            bank.SetClips(clips);
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            return bank;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            RemoveBrokenAsset<T>(path);
            var created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, path);
            return LoadPersisted<T>(path);
        }

        /// <summary>
        /// A file can exist at the path yet not load as T: e.g. a Phase 1 asset whose script reference broke when
        /// the Scripts folder was deleted and re-imported (scripts get new GUIDs). Such a file is replaced.
        /// </summary>
        private static void RemoveBrokenAsset<T>(string path) where T : Object
        {
            if (!File.Exists(path)) return;
            Debug.LogWarning($"[PrismBlocks] '{path}' exists but cannot be loaded as {typeof(T).Name} (broken script reference). Recreating it.");
            AssetDatabase.DeleteAsset(path);
        }

        /// <summary>Writes the new asset to disk and re-loads it, so scene references point at the saved asset.</summary>
        private static T LoadPersisted<T>(string path) where T : Object
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
                throw new InvalidOperationException($"[PrismBlocks] Could not create '{path}'. Check the Console for import errors above this one.");
            return asset;
        }

        /// <summary>
        /// Checks every object reference on every Prism Blocks component in the scene. Returns false (and logs each
        /// missing field) instead of saving a scene that would fail at Play.
        /// </summary>
        private static bool ValidateSceneReferences()
        {
            var missing = new List<string>();
            foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (mb == null || mb.GetType().Namespace == null || !mb.GetType().Namespace.StartsWith("PrismBlocks")) continue;
                var so = new SerializedObject(mb);
                SerializedProperty it = so.GetIterator();
                while (it.NextVisible(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference || it.name == "m_Script") continue;
                    if (it.objectReferenceValue == null) missing.Add($"{mb.gameObject.name} ▸ {mb.GetType().Name}.{it.propertyPath}");
                }
            }
            if (missing.Count == 0) return true;
            Debug.LogError("[PrismBlocks] Scene build incomplete. Missing references:\n" + string.Join("\n", missing));
            EditorUtility.DisplayDialog("Prism Blocks", $"Scene saved, but {missing.Count} reference(s) could not be linked. The game will still run. Please send the red Console messages to your developer.", "OK");
            return false;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Makes our scene build scene #0 and drops the Phase 1 Classic scene from the build.</summary>
        private static void RegisterSceneAsOnlyGameScene(string path)
        {
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(path, true) };
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (s.path != path && s.path != OldClassicScenePath) scenes.Add(s);
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ================================================================== scene primitives

        private static void CreateCamera()
        {
            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            go.tag = "MainCamera";
            var cam = go.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = _theme.BackgroundColor;
            go.transform.position = new Vector3(0f, 0f, -10f);
        }

        private static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
            // New Input System projects need InputSystemUIInputModule; StandaloneInputModule throws there.
            Type inputSystemModule = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSystemModule != null) go.AddComponent(inputSystemModule);
            else go.AddComponent<StandaloneInputModule>();
        }

        private static RectTransform CreateCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = LayerMask.NameToLayer("UI");
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Reference;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return (RectTransform)go.transform;
        }

        private static RectTransform CreateCard(RectTransform parent, string name, Vector2 size, Vector2 position)
        {
            Image card = CreateImage(name, parent, _theme.PanelSprite, Color.white);
            card.type = Image.Type.Sliced;
            card.raycastTarget = true;
            Place(card.rectTransform, Center, Center, position, size);
            return card.rectTransform;
        }

        private static Button CreatePillButton(string name, Transform parent, string label, float fontSize, Color fill, Color textColor, Vector2 size)
        {
            Image img = CreateImage(name, parent, _theme.PanelSprite, fill);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.2f;
            img.rectTransform.sizeDelta = size;
            Button button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            TMP_Text text = CreateText("Label", img.rectTransform, label, fontSize, textColor, TextAlignmentOptions.Center, true);
            Stretch(text.rectTransform);
            return button;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
        {
            RectTransform rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return img;
        }

        private static TMP_Text CreateText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align, bool bold)
        {
            RectTransform rt = CreateRect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (_font != null) t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.raycastTarget = false;
            return t;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = Center;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void StretchWithMargin(RectTransform rt, float margin)
        {
            Stretch(rt);
            rt.offsetMin = new Vector2(margin, margin);
            rt.offsetMax = new Vector2(-margin, -margin);
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        private static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) throw new InvalidOperationException($"{target.GetType().Name} has no serialized field '{field}'.");
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            so.Update();
            if (value != null && so.FindProperty(field).objectReferenceValue != value)
            {
                Debug.LogError($"[PrismBlocks] Could not link {target.GetType().Name}.{field} to '{value.name}'. " +
                               $"Value type: {value.GetType().AssemblyQualifiedName}. Field expects: {p.type}. " +
                               "This usually means a duplicate copy of the script exists in the project.");
            }
            else if (value == null)
            {
                Debug.LogError($"[PrismBlocks] {target.GetType().Name}.{field}: the asset to link is missing (null).");
            }
        }

        private static void SetInt(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) throw new InvalidOperationException($"{target.GetType().Name} has no serialized field '{field}'.");
            p.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null || !p.isArray) throw new InvalidOperationException($"{target.GetType().Name} has no serialized array '{field}'.");
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
