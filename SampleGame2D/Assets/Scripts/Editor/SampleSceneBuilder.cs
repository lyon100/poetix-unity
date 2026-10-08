using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using Poetix;
using Poetix.UI;
using Poetix.Generated;
using SampleGame2D.Audio;
using SampleGame2D.Gameplay;
using SampleGame2D.Interaction;
using SampleGame2D.UI;

namespace SampleGame2D.Editor
{
    /// <summary>
    /// Programmatically constructs the complete 2D Side-Scroller Sample Scene with 1 click.
    /// Menu: Tools > Poetix > Samples > Build The Forsaken Outpost Scene
    /// </summary>
    public static class SampleSceneBuilder
    {
        [MenuItem("Tools/SampleGame2D/Development/Build The Forsaken Outpost Scene", false, 53)]
        public static void BuildScene()
        {
            // 1. Generate & Slice Sprite Sheets, Soundtrack & SFX
            SpriteSheetGenerator.GenerateAllSheets();
            SoundtrackGenerator.GenerateSoundtrack();
            SFXGenerator.GenerateAllSFX();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Load sprites
            var allHeroSprites = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Sprites/hero_sheet.png").OfType<Sprite>().ToArray();
            var allKaelSprites = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Sprites/kael_campfire_sheet.png").OfType<Sprite>().ToArray();
            var allVarekSprites = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Sprites/varek_forge_sheet.png").OfType<Sprite>().ToArray();
            var allGuardSprites = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Sprites/guardian_gate_sheet.png").OfType<Sprite>().ToArray();

            var groundSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/pixel_stone_ground.png") ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/gothic_stone_platform.png");
            var dialFrameSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/dialogue_frame.png") ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/dialogue_box.png");
            var portFrameSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/portrait_frame.png") ?? dialFrameSprite;
            var bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Backgrounds/pixel_background.png") ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Backgrounds/dark_fantasy_background.jpg");

            // High-Res Painterly Dialogue Portraits
            var kaelPortrait = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/kael_portrait.jpg") ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/kael_portrait.png");
            var varekPortrait = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/varek_portrait.jpg") ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/varek_portrait.png");
            var guardianPortrait = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/guardian_portrait.jpg") ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/guardian_portrait.png");

            // Audio Assets (Soundtrack & SFX)
            var musicClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/peaceful_ruins_theme.wav") ?? AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/dark_ruins_theme.wav");
            var sfxOpen = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/dialogue_open.wav");
            var sfxClose = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/dialogue_close.wav");
            var sfxNext = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/dialogue_next.wav");
            var sfxHover = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/choice_hover.wav");
            var sfxGold = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/gold_change.wav");
            var sfxItem = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/item_received.wav");
            var sfxBlip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/typewriter_blip.wav");

            var storyAsset = AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Story/sample_adventure.story");

            if (storyAsset == null)
            {
                AssetDatabase.ImportAsset("Assets/Story/sample_adventure.story", ImportAssetOptions.ForceUpdate);
                storyAsset = AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Story/sample_adventure.story");
            }

            // 1. Camera & Audio Listener
            var camObj = new GameObject("Main Camera");
            var cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 3.2f;
            cam.backgroundColor = new Color(0.05f, 0.07f, 0.11f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camObj.AddComponent<AudioListener>();

            camObj.transform.position = new Vector3(0, 1.2f, -10f);
            var camFollow = camObj.AddComponent<CameraFollow2D>();

            // Dedicated BGM Manager GameObject (Plays only during runtime)
            var bgmObj = new GameObject("BGM_Manager");
            var bgmCtrl = bgmObj.AddComponent<BGMController>();
            SerializedObject bgmSo = new SerializedObject(bgmCtrl);
            bgmSo.FindProperty("musicClip").objectReferenceValue = musicClip;
            bgmSo.FindProperty("volume").floatValue = 0.50f;
            bgmSo.ApplyModifiedProperties();

            // Dedicated SFX Manager GameObject
            var sfxObj = new GameObject("SFX_Manager");
            var sfxMgr = sfxObj.AddComponent<AudioSFXManager>();
            SerializedObject sfxSo = new SerializedObject(sfxMgr);
            sfxSo.FindProperty("dialogueOpenClip").objectReferenceValue = sfxOpen;
            sfxSo.FindProperty("dialogueCloseClip").objectReferenceValue = sfxClose;
            sfxSo.FindProperty("dialogueNextClip").objectReferenceValue = sfxNext;
            sfxSo.FindProperty("choiceHoverClip").objectReferenceValue = sfxHover;
            sfxSo.FindProperty("typewriterBlipClip").objectReferenceValue = sfxBlip;
            sfxSo.FindProperty("goldChangeClip").objectReferenceValue = sfxGold;
            sfxSo.FindProperty("itemReceivedClip").objectReferenceValue = sfxItem;
            sfxSo.ApplyModifiedProperties();

            if (bgSprite != null)
            {
                var bgObj = new GameObject("BackgroundParallax");
                bgObj.transform.position = new Vector3(0f, 3.2f, 5f);
                var bgSr = bgObj.AddComponent<SpriteRenderer>();
                bgSr.sprite = bgSprite;
                bgSr.sortingOrder = -50;
                bgObj.transform.localScale = new Vector3(2.5f, 2.5f, 1f);

                var parallax = bgObj.AddComponent<ParallaxBackground2D>();
                SerializedObject pSo = new SerializedObject(parallax);
                pSo.FindProperty("targetCamera").objectReferenceValue = cam;
                pSo.FindProperty("parallaxFactorX").floatValue = 0.85f;
                pSo.FindProperty("parallaxFactorY").floatValue = 0.25f;
                pSo.ApplyModifiedProperties();
            }

            // 2. Ground Platform (Extends deeply past screen bottom)
            var levelObj = new GameObject("Environment");

            var groundObj = new GameObject("GroundPlatform");
            groundObj.transform.parent = levelObj.transform;
            groundObj.transform.position = new Vector3(11f, -1.8f, 0); // Top rests at Y = 0.00
            var groundSr = groundObj.AddComponent<SpriteRenderer>();
            groundSr.sprite = groundSprite;
            groundSr.drawMode = SpriteDrawMode.Tiled;
            groundSr.size = new Vector2(46f, 3.6f);
            groundSr.sortingOrder = 0;

            var groundCol = groundObj.AddComponent<BoxCollider2D>();
            groundCol.size = new Vector2(46f, 3.6f);

            // Boundary Walls (Left/Right Invisible Barriers)
            CreateBoundaryWall(levelObj, "LeftBoundaryWall", new Vector3(-7.5f, 3f, 0), new Vector2(2f, 12f));
            CreateBoundaryWall(levelObj, "RightBoundaryWall", new Vector3(29.5f, 3f, 0), new Vector2(2f, 12f));

            // Soft Radial Ambiance Glows
            CreateAtmosphericGlow(levelObj, "CampfireGlow", new Vector3(2f, 0.45f, 0), new Color(1f, 0.55f, 0.15f, 0.32f), 4.5f);
            CreateAtmosphericGlow(levelObj, "ForgeGlow", new Vector3(12f, 0.55f, 0), new Color(1f, 0.35f, 0.08f, 0.36f), 5.0f);
            CreateAtmosphericGlow(levelObj, "GateGlow", new Vector3(22f, 0.8f, 0), new Color(0.2f, 0.8f, 1f, 0.42f), 5.5f);

            // 3. Player (With High-Detail Animated SpriteAnimator2D: Idle, Run, Jump)
            var playerObj = new GameObject("Player");
            playerObj.transform.position = new Vector3(-2f, 0.0f, 0);
            var playerSr = playerObj.AddComponent<SpriteRenderer>();
            playerSr.sprite = allHeroSprites.Length > 0 ? allHeroSprites[0] : null;
            playerSr.sortingOrder = 5;

            var playerAnimator = playerObj.AddComponent<SpriteAnimator2D>();
            if (allHeroSprites.Length >= 12)
            {
                playerAnimator.AddClip("Idle", allHeroSprites.Take(4).ToArray(), 6f, true);
                playerAnimator.AddClip("Run", allHeroSprites.Skip(4).Take(6).ToArray(), 10f, true);
                playerAnimator.AddClip("Jump", allHeroSprites.Skip(10).Take(2).ToArray(), 4f, false);
            }

            var playerRb = playerObj.AddComponent<Rigidbody2D>();
            playerRb.freezeRotation = true;
            playerRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var playerCol = playerObj.AddComponent<CapsuleCollider2D>();
            playerCol.size = new Vector2(0.8f, 1.6f);
            playerCol.offset = new Vector2(0, 0.8f);

            var groundCheckObj = new GameObject("GroundCheck");
            groundCheckObj.transform.parent = playerObj.transform;
            groundCheckObj.transform.localPosition = new Vector3(0, 0.05f, 0);

            var playerCtrl = playerObj.AddComponent<PlayerController2D>();

            // Assign Camera Follow Target
            SerializedObject camSo = new SerializedObject(camFollow);
            camSo.FindProperty("target").objectReferenceValue = playerObj.transform;
            camSo.ApplyModifiedProperties();

            // 4. NPCs (With High-Detail Animated Campfire, Forge, and Gate)
            var npcsParent = new GameObject("NPCs");

            // NPC 1: Kael (Campfire)
            CreateNPC(npcsParent, "NPC_Kael_Campfire", new Vector3(2f, 0.0f, 0), allKaelSprites, kaelPortrait,
                storyAsset, StoryBeats.KaelCampfireGreeting, "Old Hunter Kael");

            // NPC 2: Varek (Forge)
            CreateNPC(npcsParent, "NPC_Varek_Forge", new Vector3(12f, 0.0f, 0), allVarekSprites, varekPortrait,
                storyAsset, StoryBeats.VarekForgeGreeting, "Blacksmith Varek");

            // NPC 3: Guardian (Gate)
            CreateNPC(npcsParent, "NPC_Guardian_Gate", new Vector3(22f, 0.0f, 0), allGuardSprites, guardianPortrait,
                storyAsset, StoryBeats.GuardianTheCatacombsGate, "Guardian Spirit");

            // 5. Dialogue System Manager
            var managerObj = new GameObject("DialogueManager");
            var runner = managerObj.AddComponent<DialogueRunner>();
            runner.storyAsset = storyAsset;
            runner.playOnStart = false;

            // 6. UI Canvas
            var canvasObj = new GameObject("DialogueCanvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasObj.AddComponent<GraphicRaycaster>();

            // EventSystem
            var eventObj = new GameObject("EventSystem");
            eventObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
#if ENABLE_INPUT_SYSTEM
            eventObj.AddComponent<InputSystemUIInputModule>();
#else
            eventObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif

            // Top-Left Blackboard HUD
            var hudObj = new GameObject("BlackboardHUD");
            hudObj.transform.parent = canvasObj.transform;
            var hudRect = hudObj.AddComponent<RectTransform>();
            hudRect.anchorMin = new Vector2(0, 1);
            hudRect.anchorMax = new Vector2(0, 1);
            hudRect.pivot = new Vector2(0, 1);
            hudRect.anchoredPosition = new Vector2(30, -30);
            hudRect.sizeDelta = new Vector2(400, 240);

            var hudBg = hudObj.AddComponent<Image>();
            hudBg.sprite = dialFrameSprite;
            hudBg.type = Image.Type.Sliced;
            hudBg.color = Color.white;

            var hudLayout = hudObj.AddComponent<VerticalLayoutGroup>();
            hudLayout.padding = new RectOffset(24, 24, 20, 20);
            hudLayout.spacing = 10;
            hudLayout.childControlHeight = true;
            hudLayout.childControlWidth = true;
            hudLayout.childForceExpandHeight = false;

            var fitter = hudObj.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var goldText = CreateTMPLabel(hudObj, "GoldText", "<b>Gold:</b> <color=#FFD700>40</color>", 20);
            var bladeText = CreateTMPLabel(hudObj, "BladeText", "<b>Blade:</b> <color=#AAAAAA>Rusty Steel</color>", 20);
            var relicText = CreateTMPLabel(hudObj, "RelicText", "<b>Relic:</b> <color=#AAAAAA>None</color>", 20);
            var karmaText = CreateTMPLabel(hudObj, "KarmaText", "<b>Karma:</b> <color=#88FF88>+0</color>", 20);

            var hudComp = hudObj.AddComponent<BlackboardHUD>();
            SerializedObject hudSo = new SerializedObject(hudComp);
            hudSo.FindProperty("dialogueRunner").objectReferenceValue = runner;
            hudSo.FindProperty("goldLabel").objectReferenceValue = goldText;
            hudSo.FindProperty("bladeLabel").objectReferenceValue = bladeText;
            hudSo.FindProperty("relicLabel").objectReferenceValue = relicText;
            hudSo.FindProperty("karmaLabel").objectReferenceValue = karmaText;
            hudSo.ApplyModifiedProperties();

            // Bottom Dialogue Panel
            var dialPanel = new GameObject("DialoguePanel");
            dialPanel.transform.parent = canvasObj.transform;
            var panelRect = dialPanel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0);
            panelRect.anchorMax = new Vector2(0.5f, 0);
            panelRect.pivot = new Vector2(0.5f, 0);
            panelRect.anchoredPosition = new Vector2(0, 30);
            panelRect.sizeDelta = new Vector2(1200, 270);

            var panelImg = dialPanel.AddComponent<Image>();
            panelImg.sprite = dialFrameSprite;
            panelImg.type = Image.Type.Sliced;
            panelImg.color = Color.white;

            var panelBtn = dialPanel.AddComponent<Button>();
            var panelColors = panelBtn.colors;
            panelColors.highlightedColor = Color.white;
            panelColors.pressedColor = new Color(0.9f, 0.9f, 0.9f);
            panelBtn.colors = panelColors;

            // Portrait Frame Container (With gold border)
            var portContainer = new GameObject("PortraitContainer");
            portContainer.transform.parent = dialPanel.transform;
            var portContRect = portContainer.AddComponent<RectTransform>();
            portContRect.anchorMin = new Vector2(0, 0.5f);
            portContRect.anchorMax = new Vector2(0, 0.5f);
            portContRect.pivot = new Vector2(0, 0.5f);
            portContRect.anchoredPosition = new Vector2(25, 0);
            portContRect.sizeDelta = new Vector2(190, 190);

            var portBg = portContainer.AddComponent<Image>();
            portBg.sprite = portFrameSprite;
            portBg.type = Image.Type.Sliced;

            // Portrait Image inside Frame
            var portraitObj = new GameObject("PortraitImage");
            portraitObj.transform.parent = portContainer.transform;
            var portRect = portraitObj.AddComponent<RectTransform>();
            portRect.anchorMin = Vector2.zero;
            portRect.anchorMax = Vector2.one;
            portRect.offsetMin = new Vector2(10, 10);
            portRect.offsetMax = new Vector2(-10, -10);
            var portImg = portraitObj.AddComponent<Image>();
            portImg.sprite = kaelPortrait;

            // Speaker Name Header (Top right)
            var nameObj = new GameObject("SpeakerName");
            nameObj.transform.parent = dialPanel.transform;
            var nameRect = nameObj.AddComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0, 1);
            nameRect.anchorMax = new Vector2(1, 1);
            nameRect.pivot = new Vector2(0, 1);
            nameRect.offsetMin = new Vector2(245, -55);
            nameRect.offsetMax = new Vector2(-35, -18);
            var nameText = nameObj.AddComponent<TextMeshProUGUI>();
            nameText.text = "Speaker Name";
            nameText.fontSize = 27;
            nameText.fontStyle = FontStyles.Bold;
            nameText.color = new Color(1f, 0.88f, 0.45f);

            // Dialogue Body Text (Bounded right of portrait)
            var bodyObj = new GameObject("DialogueBody");
            bodyObj.transform.parent = dialPanel.transform;
            var bodyRect = bodyObj.AddComponent<RectTransform>();
            bodyRect.anchorMin = new Vector2(0, 0);
            bodyRect.anchorMax = new Vector2(1, 1);
            bodyRect.pivot = new Vector2(0, 1);
            bodyRect.offsetMin = new Vector2(245, 25);
            bodyRect.offsetMax = new Vector2(-35, -65);
            var bodyText = bodyObj.AddComponent<TextMeshProUGUI>();
            bodyText.text = "Dialogue line text appears here...";
            bodyText.fontSize = 23;
            bodyText.color = new Color(0.94f, 0.94f, 0.96f);
#if UNITY_6000_0_OR_NEWER
            bodyText.textWrappingMode = TextWrappingModes.Normal;
#else
#pragma warning disable CS0618
            bodyText.enableWordWrapping = true;
#pragma warning restore CS0618
#endif
            bodyText.overflowMode = TextOverflowModes.Ellipsis;

            // Choices Container (Placed above dialogue panel)
            var choicesObj = new GameObject("ChoicesContainer");
            choicesObj.transform.parent = dialPanel.transform;
            var choicesRect = choicesObj.AddComponent<RectTransform>();
            choicesRect.anchorMin = new Vector2(0.5f, 1);
            choicesRect.anchorMax = new Vector2(0.5f, 1);
            choicesRect.pivot = new Vector2(0.5f, 0);
            choicesRect.anchoredPosition = new Vector2(0, 18);
            choicesRect.sizeDelta = new Vector2(1200, 220);
            var choicesLayout = choicesObj.AddComponent<VerticalLayoutGroup>();
            choicesLayout.childControlHeight = false;
            choicesLayout.childControlWidth = true;
            choicesLayout.childForceExpandHeight = false;
            choicesLayout.childAlignment = TextAnchor.LowerCenter;
            choicesLayout.spacing = 10;

            // Continue Indicator (Bottom-right)
            var contObj = new GameObject("ContinueIndicator");
            contObj.transform.parent = dialPanel.transform;
            var contRect = contObj.AddComponent<RectTransform>();
            contRect.anchorMin = new Vector2(1, 0);
            contRect.anchorMax = new Vector2(1, 0);
            contRect.pivot = new Vector2(1, 0);
            contRect.anchoredPosition = new Vector2(-25, 22);
            contRect.sizeDelta = new Vector2(220, 32);
            var contText = contObj.AddComponent<TextMeshProUGUI>();
            contText.text = ">> Press Space / Click";
            contText.fontSize = 19;
            contText.alignment = TextAlignmentOptions.Right;
            contText.color = new Color(0.95f, 0.82f, 0.45f);

            // Choice Button Prefab creation
            var buttonPrefab = CreateChoiceButtonPrefab();

            // DialogueUI Component
            var dialUI = canvasObj.AddComponent<StandardDialogueUI>();
            SerializedObject dialSo = new SerializedObject(dialUI);
            dialSo.FindProperty("dialogueRunner").objectReferenceValue = runner;
            dialSo.FindProperty("dialoguePanel").objectReferenceValue = dialPanel;
            dialSo.FindProperty("speakerNameText").objectReferenceValue = nameText;
            dialSo.FindProperty("dialogueBodyText").objectReferenceValue = bodyText;
            dialSo.FindProperty("portraitImage").objectReferenceValue = portImg;
            dialSo.FindProperty("continueIndicator").objectReferenceValue = contObj;
            dialSo.FindProperty("continueButton").objectReferenceValue = panelBtn;
            dialSo.FindProperty("choicesContainer").objectReferenceValue = choicesObj.transform;
            dialSo.FindProperty("choiceButtonPrefab").objectReferenceValue = buttonPrefab;
            dialSo.FindProperty("audioConfig.dialogueOpenClip").objectReferenceValue = sfxOpen;
            dialSo.FindProperty("audioConfig.dialogueCloseClip").objectReferenceValue = sfxClose;
            dialSo.FindProperty("audioConfig.dialogueNextClip").objectReferenceValue = sfxNext;
            dialSo.FindProperty("audioConfig.choiceHoverClip").objectReferenceValue = sfxHover;
            dialSo.FindProperty("audioConfig.choiceSelectClip").objectReferenceValue = sfxNext;
            dialSo.FindProperty("audioConfig.typewriterBlipClip").objectReferenceValue = sfxBlip;
            dialSo.ApplyModifiedProperties();

            // Developer Debug HUD (F1 / Tab Drawer & F5/F9 QuickSave/QuickLoad)
            var debugHud = canvasObj.AddComponent<Poetix.UI.DeveloperDebugHUD>();
            SerializedObject debugSo = new SerializedObject(debugHud);
            debugSo.FindProperty("dialogueRunner").objectReferenceValue = runner;
            debugSo.FindProperty("dialogueUI").objectReferenceValue = dialUI;
            debugSo.ApplyModifiedProperties();

            // Top-Center Toast Notification Banner (uGUI Canvas)
            var toastBanner = new GameObject("ToastBanner");
            toastBanner.transform.parent = canvasObj.transform;
            var toastRect = toastBanner.AddComponent<RectTransform>();
            toastRect.anchorMin = new Vector2(0.5f, 1f);
            toastRect.anchorMax = new Vector2(0.5f, 1f);
            toastRect.pivot = new Vector2(0.5f, 1f);
            toastRect.anchoredPosition = new Vector2(0, -26);
            toastRect.sizeDelta = new Vector2(500, 68);

            var toastBg = toastBanner.AddComponent<Image>();
            toastBg.sprite = dialFrameSprite;
            toastBg.type = Image.Type.Sliced;
            toastBg.color = new Color(0.06f, 0.07f, 0.12f, 0.98f);

            var toastCg = toastBanner.AddComponent<CanvasGroup>();
            toastCg.alpha = 0f;

            var toastTitle = CreateTMPLabel(toastBanner, "ToastTitle", "<b>[ ITEM ACQUIRED ]</b>", 17);
            toastTitle.alignment = TextAlignmentOptions.Center;
            toastTitle.color = new Color(0f, 0.95f, 1f);
            var titleRect = toastTitle.rectTransform;
            titleRect.anchorMin = new Vector2(0, 0.5f);
            titleRect.anchorMax = new Vector2(1, 1f);
            titleRect.offsetMin = new Vector2(16, 0);
            titleRect.offsetMax = new Vector2(-16, -6);

            var toastDetail = CreateTMPLabel(toastBanner, "ToastDetail", "Reforged Blade [Tempered]", 15);
            toastDetail.alignment = TextAlignmentOptions.Center;
            toastDetail.color = Color.white;
            var detailRect = toastDetail.rectTransform;
            detailRect.anchorMin = new Vector2(0, 0f);
            detailRect.anchorMax = new Vector2(1, 0.5f);
            detailRect.offsetMin = new Vector2(16, 6);
            detailRect.offsetMax = new Vector2(-16, 0);

            toastBanner.SetActive(false);

            // Item & Variable Notification Toasts
            var toastComp = canvasObj.AddComponent<NotificationToastUI>();
            SerializedObject toastSo = new SerializedObject(toastComp);
            toastSo.FindProperty("dialogueRunner").objectReferenceValue = runner;
            toastSo.FindProperty("toastBanner").objectReferenceValue = toastBanner;
            toastSo.FindProperty("canvasGroup").objectReferenceValue = toastCg;
            toastSo.FindProperty("titleText").objectReferenceValue = toastTitle;
            toastSo.FindProperty("detailText").objectReferenceValue = toastDetail;
            toastSo.ApplyModifiedProperties();

            // Save Scene
            string scenePath = "Assets/Scenes/SampleGameScene.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"<color=#00FF00><b>[SampleSceneBuilder] Successfully built and saved {scenePath}!</b></color>");
        }

        private static GameObject CreateNPC(GameObject parent, string name, Vector3 pos, Sprite[] sprites, Sprite portrait,
            DialogueAsset story, string startingBeatName, string npcName)
        {
            var npcObj = new GameObject(name);
            npcObj.transform.parent = parent.transform;
            npcObj.transform.position = pos;

            var sr = npcObj.AddComponent<SpriteRenderer>();
            sr.sprite = (sprites != null && sprites.Length > 0) ? sprites[0] : null;
            sr.sortingOrder = 3;

            if (sprites != null && sprites.Length > 0)
            {
                var animator = npcObj.AddComponent<SpriteAnimator2D>();
                animator.AddClip("Idle", sprites, 6f, true);
            }

            var col = npcObj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.4f, 2.0f);
            col.offset = new Vector2(0, 1.0f);

            // Floating Prompt
            var promptObj = new GameObject("FloatingPrompt");
            promptObj.transform.parent = npcObj.transform;
            promptObj.transform.localPosition = new Vector3(0, 2.2f, 0);

            var tmp = promptObj.AddComponent<TextMeshPro>();
            tmp.text = "<color=#FFD700><b>[E]</b></color> <color=#FFFFFF>Talk</color>";
            tmp.fontSize = 3.2f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.sortingOrder = 12;

            promptObj.AddComponent<FloatingPrompt2D>();

            // NPC Interactable Component
            var interactable = npcObj.AddComponent<NPCInteractable2D>();
            SerializedObject so = new SerializedObject(interactable);
            so.FindProperty("storyAsset").objectReferenceValue = story;
            var beatProp = so.FindProperty("startingBeatName");
            if (beatProp != null) beatProp.stringValue = startingBeatName;
            so.FindProperty("npcName").stringValue = npcName;
            so.FindProperty("portraitSprite").objectReferenceValue = portrait;
            so.FindProperty("interactionRadius").floatValue = 2.8f;
            so.ApplyModifiedProperties();

            return npcObj;
        }

        private static void CreateBoundaryWall(GameObject parent, string name, Vector3 pos, Vector2 size)
        {
            var wallObj = new GameObject(name);
            wallObj.transform.parent = parent.transform;
            wallObj.transform.position = pos;
            var col = wallObj.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static void CreateAtmosphericGlow(GameObject parent, string name, Vector3 pos, Color color, float scale)
        {
            var glowObj = new GameObject(name);
            glowObj.transform.parent = parent.transform;
            glowObj.transform.position = pos;
            glowObj.transform.localScale = Vector3.one * scale;

            var sr = glowObj.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/radial_glow.png");
            sr.color = color;
            sr.sortingOrder = 1;
        }

        private static TMP_Text CreateTMPLabel(GameObject parent, string name, string text, float fontSize)
        {
            var obj = new GameObject(name);
            obj.transform.parent = parent.transform;
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = Color.white;
            return tmp;
        }

        private static GameObject CreateChoiceButtonPrefab()
        {
            string prefabPath = "Assets/Prefabs/ChoiceButton.prefab";
            if (!Directory.Exists("Assets/Prefabs")) Directory.CreateDirectory("Assets/Prefabs");

            var btnObj = new GameObject("ChoiceButton");
            var rect = btnObj.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(1000, 52);

            var img = btnObj.AddComponent<Image>();
            img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/choice_banner.png");
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = true;

            var btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = new Color(0.9f, 0.9f, 0.95f, 1f);
            colors.highlightedColor = new Color(1.2f, 1.15f, 0.85f, 1f);
            colors.pressedColor = new Color(0.7f, 0.75f, 0.85f, 1f);
            colors.selectedColor = colors.highlightedColor;
            btn.colors = colors;

            var textObj = new GameObject("Text");
            textObj.transform.parent = btnObj.transform;
            var textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(24, 0);
            textRect.offsetMax = new Vector2(-20, 0);

            var tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 21;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.color = new Color(0.95f, 0.95f, 0.98f);
            tmp.raycastTarget = false;

            var choiceComp = btnObj.AddComponent<Poetix.UI.DialogueChoiceButton>();
            SerializedObject so = new SerializedObject(choiceComp);
            so.FindProperty("button").objectReferenceValue = btn;
            so.FindProperty("choiceText").objectReferenceValue = tmp;
            so.ApplyModifiedProperties();

            var prefab = PrefabUtility.SaveAsPrefabAsset(btnObj, prefabPath);
            GameObject.DestroyImmediate(btnObj);
            return prefab;
        }
    }
}
