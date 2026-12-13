#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using FindCucumber.Core;
using FindCucumber.Data;
using FindCucumber.Gameplay;
using FindCucumber.UI;

namespace FindCucumber.EditorTools
{
    [InitializeOnLoad]
    public static class FindCucumberAutoSetup
    {
        private const string RootPath = "Assets/_Project";
        private const string MainMenuScenePath = RootPath + "/Scenes/MainMenu.unity";
        private const string GameplayScenePath = RootPath + "/Scenes/Gameplay.unity";
        private const string V2MarkerPath = RootPath + "/Data/Levels/Level03_Village.asset";

        // Warm cozy palette
        private static readonly Color BgCream = new Color(0.98f, 0.95f, 0.89f, 1f);
        private static readonly Color CardCream = new Color(1.00f, 0.98f, 0.94f, 1f);
        private static readonly Color PanelWarm = new Color(0.94f, 0.89f, 0.80f, 0.97f);
        private static readonly Color InkDark = new Color(0.20f, 0.14f, 0.10f, 1f);
        private static readonly Color InkMuted = new Color(0.42f, 0.36f, 0.31f, 1f);
        private static readonly Color AccentGreen = new Color(0.32f, 0.68f, 0.36f, 1f);
        private static readonly Color AccentGold = new Color(0.96f, 0.76f, 0.24f, 1f);
        private static readonly Color AccentCoral = new Color(0.86f, 0.42f, 0.34f, 1f);
        private static readonly Color AccentBlue = new Color(0.30f, 0.60f, 0.82f, 1f);

        static FindCucumberAutoSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if ((!File.Exists(MainMenuScenePath) || !File.Exists(V2MarkerPath)) &&
                    !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    Debug.Log("[FindCucumber] Running automatic v2 project setup (3 levels, 50 items each, gallery menu)...");
                    SetupEntireProject();
                }
            };
        }

        [MenuItem("Find Cucumber/1. Build & Setup Entire Game")]
        public static void SetupEntireProject()
        {
            EnsureFolders();
            ConfigureProjectSettings();
            ConfigureArtImporters();
            ConfigureAudioImporters();
            AssetDatabase.Refresh();

            var mats = CreateMaterials();
            var items = CreateItemDefinitions();
            var levels = CreateLevelDefinitions(items);

            BuildGameplayScene(levels, mats);
            BuildMainMenuScene(levels, mats);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(GameplayScenePath, true),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(MainMenuScenePath);
            Debug.Log("[FindCucumber] Setup v2 complete! 3 flat 2D levels (50 items + 1 Cucumber each), Gallery Menu, Coins & Hint rules ready!");
        }

        [MenuItem("Find Cucumber/2. Open Main Menu Scene")]
        public static void OpenMainMenu()
        {
            if (File.Exists(MainMenuScenePath)) EditorSceneManager.OpenScene(MainMenuScenePath);
        }

        [MenuItem("Find Cucumber/3. Open Gameplay Scene")]
        public static void OpenGameplay()
        {
            if (File.Exists(GameplayScenePath)) EditorSceneManager.OpenScene(GameplayScenePath);
        }

        [MenuItem("Find Cucumber/4. Reset Save Progress")]
        public static void ResetSaveProgress()
        {
            string savePath = Path.Combine(Application.persistentDataPath, "find_cucumber_save.json");
            if (File.Exists(savePath))
            {
                File.Delete(savePath);
                Debug.Log("[FindCucumber] Save file deleted! Next play starts fresh.");
            }
            else
            {
                Debug.Log("[FindCucumber] No save file found to reset.");
            }
        }

        [MenuItem("Find Cucumber/5. Add +500 Test Coins")]
        public static void AddTestCoins()
        {
            SaveService.Load();
            SaveService.AddCoins(500);
            Debug.Log($"[FindCucumber] Added 500 test coins! Total coins: {SaveService.Data.coins}");
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                RootPath + "/Materials",
                RootPath + "/Data",
                RootPath + "/Data/Items",
                RootPath + "/Data/Levels",
                RootPath + "/Scenes",
                RootPath + "/Prefabs"
            };
            foreach (var f in folders)
            {
                if (!AssetDatabase.IsValidFolder(f))
                {
                    string parent = Path.GetDirectoryName(f).Replace("\\", "/");
                    string name = Path.GetFileName(f);
                    AssetDatabase.CreateFolder(parent, name);
                }
            }
        }

        private static void ConfigureProjectSettings()
        {
            PlayerSettings.companyName = "FindCucumberStudio";
            PlayerSettings.productName = "Find Cucumber";
            PlayerSettings.bundleVersion = "0.2.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.findcucumber.game");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
        }

        private static void ConfigureArtImporters()
        {
            ConfigureSpritesInFolder(RootPath + "/Art/Backgrounds", 100f, 2048);
            ConfigureSpritesInFolder(RootPath + "/Art/Items", 360f, 512);
            ConfigureSpritesInFolder(RootPath + "/Art/UI", 100f, 512);

            var roundedImporter = AssetImporter.GetAtPath(RootPath + "/Art/UI/ui_rounded_rect.png") as TextureImporter;
            if (roundedImporter != null)
            {
                roundedImporter.textureType = TextureImporterType.Sprite;
                roundedImporter.spriteImportMode = SpriteImportMode.Single;
                roundedImporter.spriteBorder = new Vector4(28, 28, 28, 28);
                roundedImporter.alphaIsTransparency = true;
                roundedImporter.mipmapEnabled = false;
                roundedImporter.SaveAndReimport();
            }
        }

        private static void ConfigureSpritesInFolder(string folder, float ppu, int maxSize)
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;

                bool changed = false;
                if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
                if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; changed = true; }
                if (Mathf.Abs(imp.spritePixelsPerUnit - ppu) > 0.1f) { imp.spritePixelsPerUnit = ppu; changed = true; }
                if (imp.maxTextureSize != maxSize) { imp.maxTextureSize = maxSize; changed = true; }
                if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; changed = true; }
                if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
                if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }

                if (changed) imp.SaveAndReimport();
            }
        }

        private static void ConfigureAudioImporters()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { RootPath + "/Audio/Music" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) continue;
                var settings = imp.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.75f;
                imp.defaultSampleSettings = settings;
                imp.SaveAndReimport();
            }
        }

        private static (Material itemMat, Material bgMat) CreateMaterials()
        {
            Material itemMat = CreateOrLoadMaterial(
                RootPath + "/Materials/Mat_ColorizeItem.mat",
                "Custom/FindCucumber/ColorizeItem");

            Material bgMat = CreateOrLoadMaterial(
                RootPath + "/Materials/Mat_ColorizeBackground.mat",
                "Custom/FindCucumber/ColorizeBackground");

            return (itemMat, bgMat);
        }

        private static Material CreateOrLoadMaterial(string path, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError($"[FindCucumber] Shader not found: {shaderName}");
                shader = Shader.Find("Sprites/Default");
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static Dictionary<string, ItemDefinition> CreateItemDefinitions()
        {
            var defs = new Dictionary<string, ItemDefinition>();

            void Add(string id, string ru, string en, string spriteFile, bool isKey = false)
            {
                string path = $"{RootPath}/Data/Items/Item_{id}.asset";
                var def = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (def == null)
                {
                    def = ScriptableObject.CreateInstance<ItemDefinition>();
                    AssetDatabase.CreateAsset(def, path);
                }
                def.id = id;
                def.nameRu = ru;
                def.nameEn = en;
                def.isCucumberKey = isKey;
                def.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{RootPath}/Art/Items/{spriteFile}");
                EditorUtility.SetDirty(def);
                defs[id] = def;
            }

            // Key Cucumber
            Add("cucumber", "Огурец", "Cucumber", "item_cucumber.png", isKey: true);

            // LEVEL 1: 19th-Century Old Quarter (12 themed types)
            Add("top_hat", "Цилиндр", "Top Hat", "item_top_hat.png");
            Add("cane", "Трость", "Walking Cane", "item_cane.png");
            Add("pocket_watch", "Часы", "Pocket Watch", "item_pocket_watch.png");
            Add("gas_lantern", "Фонарь", "Gas Lantern", "item_gas_lantern.png");
            Add("parasol", "Зонт", "Parasol", "item_parasol.png");
            Add("teapot", "Чайник", "Teapot", "item_teapot.png");
            Add("brass_key", "Ключ", "Brass Key", "item_brass_key.png");
            Add("letter", "Письмо", "Sealed Letter", "item_letter.png");
            Add("newspaper", "Газета", "Newspaper", "item_newspaper.png");
            Add("coffee_cup", "Чашка кофе", "Coffee Cup", "item_coffee_cup.png");
            Add("old_book", "Книга", "Old Book", "item_old_book.png");
            Add("candle", "Свеча", "Candle", "item_candle.png");

            // LEVEL 2: Seaside Town (12 themed types)
            Add("anchor", "Якорь", "Anchor", "item_anchor.png");
            Add("ship_wheel", "Штурвал", "Ship Wheel", "item_ship_wheel.png");
            Add("lifebuoy", "Круг", "Lifebuoy", "item_lifebuoy.png");
            Add("spyglass", "Подзорная труба", "Spyglass", "item_spyglass.png");
            Add("compass", "Компас", "Compass", "item_compass.png");
            Add("crab", "Краб", "Crab", "item_crab.png");
            Add("seagull", "Чайка", "Seagull", "item_seagull.png");
            Add("starfish", "Морская звезда", "Starfish", "item_starfish.png");
            Add("shell", "Ракушка", "Seashell", "item_shell.png");
            Add("bottle", "Бутылка", "Message Bottle", "item_bottle.png");
            Add("fish", "Рыбка", "Fish", "item_fish.png");
            Add("rope_coil", "Канат", "Rope Coil", "item_rope_coil.png");

            // LEVEL 3: Village Street (12 themed types)
            Add("watering_can", "Лейка", "Watering Can", "item_watering_can.png");
            Add("straw_hat", "Шляпа", "Straw Hat", "item_straw_hat.png");
            Add("basket", "Корзина", "Basket", "item_basket.png");
            Add("pumpkin", "Тыква", "Pumpkin", "item_pumpkin.png");
            Add("chicken", "Курица", "Farm Hen", "item_chicken.png");
            Add("cat", "Кот", "Tabby Cat", "item_cat.png");
            Add("horseshoe", "Подкова", "Horseshoe", "item_horseshoe.png");
            Add("snail", "Улитка", "Snail", "item_snail.png");
            Add("sunflower", "Подсолнух", "Sunflower", "item_sunflower.png");
            Add("jam_jar", "Варенье", "Jam Jar", "item_jam_jar.png");
            Add("apple", "Яблоко", "Apple", "item_apple.png");
            Add("carrot", "Морковка", "Carrot", "item_carrot.png");

            return defs;
        }

        private static List<LevelDefinition> CreateLevelDefinitions(Dictionary<string, ItemDefinition> items)
        {
            // Exact item distribution per level: 5x3 + 2x4 + 3x5 + 2x6 = 50 items + 1 Key Cucumber!

            var lvl1 = Build50ItemLevel(
                RootPath + "/Data/Levels/Level01_OldQuarter.asset",
                levelId: "level_01", levelIndex: 0,
                titleRu: "1. Старый квартал", titleEn: "1. Old Quarter",
                unlockTarget: "level_02",
                bgFile: "bg_level1_old_quarter.png",
                musicFile: "music_level1_old_quarter.wav",
                seed: 1885,
                cucumber: items["cucumber"],
                counts: new (ItemDefinition, int)[]
                {
                    // 5 types x 3
                    (items["top_hat"], 3), (items["cane"], 3), (items["pocket_watch"], 3), (items["gas_lantern"], 3), (items["parasol"], 3),
                    // 2 types x 4
                    (items["teapot"], 4), (items["brass_key"], 4),
                    // 3 types x 5
                    (items["letter"], 5), (items["newspaper"], 5), (items["coffee_cup"], 5),
                    // 2 types x 6
                    (items["old_book"], 6), (items["candle"], 6),
                });

            var lvl2 = Build50ItemLevel(
                RootPath + "/Data/Levels/Level02_Seaside.asset",
                levelId: "level_02", levelIndex: 1,
                titleRu: "2. Прибрежный городок", titleEn: "2. Seaside Town",
                unlockTarget: "level_03",
                bgFile: "bg_level2_seaside.png",
                musicFile: "music_level2_seaside.wav",
                seed: 2026,
                cucumber: items["cucumber"],
                counts: new (ItemDefinition, int)[]
                {
                    // 5 types x 3
                    (items["anchor"], 3), (items["ship_wheel"], 3), (items["lifebuoy"], 3), (items["spyglass"], 3), (items["compass"], 3),
                    // 2 types x 4
                    (items["crab"], 4), (items["seagull"], 4),
                    // 3 types x 5
                    (items["starfish"], 5), (items["shell"], 5), (items["bottle"], 5),
                    // 2 types x 6
                    (items["fish"], 6), (items["rope_coil"], 6),
                });

            var lvl3 = Build50ItemLevel(
                RootPath + "/Data/Levels/Level03_Village.asset",
                levelId: "level_03", levelIndex: 2,
                titleRu: "3. Деревенская улочка", titleEn: "3. Village Street",
                unlockTarget: "",
                bgFile: "bg_level3_village.png",
                musicFile: "music_level3_village.wav",
                seed: 3030,
                cucumber: items["cucumber"],
                counts: new (ItemDefinition, int)[]
                {
                    // 5 types x 3
                    (items["watering_can"], 3), (items["straw_hat"], 3), (items["basket"], 3), (items["pumpkin"], 3), (items["chicken"], 3),
                    // 2 types x 4
                    (items["cat"], 4), (items["horseshoe"], 4),
                    // 3 types x 5
                    (items["snail"], 5), (items["sunflower"], 5), (items["jam_jar"], 5),
                    // 2 types x 6
                    (items["apple"], 6), (items["carrot"], 6),
                });

            return new List<LevelDefinition> { lvl1, lvl2, lvl3 };
        }

        private static LevelDefinition Build50ItemLevel(
            string assetPath,
            string levelId,
            int levelIndex,
            string titleRu,
            string titleEn,
            string unlockTarget,
            string bgFile,
            string musicFile,
            int seed,
            ItemDefinition cucumber,
            (ItemDefinition def, int count)[] counts)
        {
            var lvl = AssetDatabase.LoadAssetAtPath<LevelDefinition>(assetPath);
            if (lvl == null)
            {
                lvl = ScriptableObject.CreateInstance<LevelDefinition>();
                AssetDatabase.CreateAsset(lvl, assetPath);
            }

            lvl.levelId = levelId;
            lvl.levelIndex = levelIndex;
            lvl.titleRu = titleRu;
            lvl.titleEn = titleEn;
            lvl.unlockTargetLevelId = unlockTarget;
            lvl.backgroundSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{RootPath}/Art/Backgrounds/{bgFile}");
            lvl.musicClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{RootPath}/Audio/Music/{musicFile}");
            lvl.maxZoom = 3.8f;

            // Build 56 non-overlapping stratified anchor cells across the flat 2D street & facades (7 cols x 8 rows, y in 0.04..0.81)
            var rng = new System.Random(seed);
            var spots = new List<Vector2>();
            const int cols = 7;
            const int rows = 8;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    float baseX = Mathf.Lerp(0.06f, 0.94f, (c + 0.5f) / cols);
                    float baseY = Mathf.Lerp(0.05f, 0.80f, (r + 0.5f) / rows);
                    float jx = ((float)rng.NextDouble() - 0.5f) * 0.065f;
                    float jy = ((float)rng.NextDouble() - 0.5f) * 0.045f;
                    spots.Add(new Vector2(Mathf.Clamp(baseX + jx, 0.04f, 0.96f), Mathf.Clamp(baseY + jy, 0.04f, 0.81f)));
                }
            }

            // Deterministic shuffle of anchor cells so items distribute evenly across floors & street
            for (int i = spots.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (spots[i], spots[j]) = (spots[j], spots[i]);
            }

            lvl.placements = new List<ItemPlacement>();
            int spotIdx = 0;

            // 1 Key Cucumber placed cleanly in the scene
            lvl.placements.Add(new ItemPlacement
            {
                instanceId = $"{levelId}_cucumber",
                item = cucumber,
                normalizedPosition = spots[spotIdx++],
                scale = 0.72f,
                rotationZ = (float)(rng.NextDouble() * 18.0 - 9.0),
                sortingOrder = 12
            });

            // All 50 regular themed items
            foreach (var (def, count) in counts)
            {
                for (int k = 1; k <= count; k++)
                {
                    Vector2 pos = spots[spotIdx % spots.Count];
                    spotIdx++;
                    float sc = 0.58f + (float)rng.NextDouble() * 0.16f;
                    float rot = (float)(rng.NextDouble() * 24.0 - 12.0);
                    lvl.placements.Add(new ItemPlacement
                    {
                        instanceId = $"{levelId}_{def.id}_{k}",
                        item = def,
                        normalizedPosition = pos,
                        scale = sc,
                        rotationZ = rot,
                        sortingOrder = 6 + (k % 3)
                    });
                }
            }

            EditorUtility.SetDirty(lvl);
            return lvl;
        }

        // ==================== SHARED ASSETS ====================

        private class SharedAssets
        {
            public Font fontRegular;
            public Font fontBold;
            public Sprite roundedRect;
            public Sprite circle;
            public Sprite hintRing;
            public Sprite iconHint;
            public Sprite iconSettings;
            public Sprite iconLock;
            public Sprite iconStar;
            public Sprite iconHand;
            public Sprite iconCheck;
            public Sprite iconCucumber;
            public Sprite iconPlayTriangle;
            public Sprite iconCoin;
            public Sprite iconAd;
        }

        private static SharedAssets LoadSharedAssets()
        {
            return new SharedAssets
            {
                fontRegular = AssetDatabase.LoadAssetAtPath<Font>(RootPath + "/Fonts/Roboto-Medium.ttf"),
                fontBold = AssetDatabase.LoadAssetAtPath<Font>(RootPath + "/Fonts/Roboto-Bold.ttf"),
                roundedRect = AssetDatabase.LoadAssetAtPath<Sprite>(RootPath + "/Art/UI/ui_rounded_rect.png"),
                circle = AssetDatabase.LoadAssetAtPath<Sprite>(RootPath + "/Art/UI/ui_circle.png"),
                hintRing = AssetDatabase.LoadAssetAtPath<Sprite>(RootPath + "/Art/UI/ui_hint_ring.png"),
                iconHint = AssetDatabase.LoadAssetAtPath<Sprite>(RootPath + "/Art/UI/icon_hint.png"),
                iconSettings = AssetDatabase.LoadAssetAtPath<Sprite>(RootPath + "/Art/UI/icon_settings.png"),
                iconLock = AssetDatabase.LoadAssetAtPath<Sprite>(RootPath + "/Art/UI/icon_lock.png"),
                iconStar = AssetDatabase.LoadAssetAtPath<Sprite>(RootPath + "/Art/UI/icon_star.png"),
                iconHand = AssetDatabase.LoadAssetAtPath<Sprite>(RootPath + "/Art/UI/icon_hand.png"),
                iconCheck = AssetDatabase.LoadAssetAtPath<Sprite>(RootPath + "/Art/UI/icon_check.png"),
                iconCucumber = AssetDatabase.LoadAssetAtPath<Sprite>(RootPath + "/Art/Items/item_cucumber.png"),
                iconPlayTriangle = AssetDatabase.LoadAssetAtPath<Sprite>(RootPath + "/Art/UI/icon_play_triangle.png"),
                iconCoin = AssetDatabase.LoadAssetAtPath<Sprite>(RootPath + "/Art/UI/icon_coin.png"),
                iconAd = AssetDatabase.LoadAssetAtPath<Sprite>(RootPath + "/Art/UI/icon_ad.png"),
            };
        }

        private static void CreateBootstrapSystems(List<LevelDefinition> levels, (Material itemMat, Material bgMat) mats, SharedAssets a)
        {
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            gm.levels = new List<LevelDefinition>(levels);
            gm.uiFontRegular = a.fontRegular;
            gm.uiFontBold = a.fontBold;
            gm.uiRoundedRect = a.roundedRect;
            gm.uiCircle = a.circle;
            gm.uiHintRing = a.hintRing;
            gm.iconHint = a.iconHint;
            gm.iconSettings = a.iconSettings;
            gm.iconLock = a.iconLock;
            gm.iconStar = a.iconStar;
            gm.iconHand = a.iconHand;
            gm.iconCheck = a.iconCheck;
            gm.iconCucumber = a.iconCucumber;
            gm.iconPlayTriangle = a.iconPlayTriangle;
            gm.iconCoin = a.iconCoin;
            gm.iconAd = a.iconAd;
            gm.itemColorizeMaterial = mats.itemMat;
            gm.backgroundColorizeMaterial = mats.bgMat;

            var audioGo = new GameObject("AudioService");
            var audio = audioGo.AddComponent<AudioService>();
            audio.menuMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(RootPath + "/Audio/Music/music_level1_old_quarter.wav");
            audio.sfxItemFound = AssetDatabase.LoadAssetAtPath<AudioClip>(RootPath + "/Audio/SFX/sfx_item_found.wav");
            audio.sfxCategoryComplete = AssetDatabase.LoadAssetAtPath<AudioClip>(RootPath + "/Audio/SFX/sfx_category_complete.wav");
            audio.sfxCucumberUnlock = AssetDatabase.LoadAssetAtPath<AudioClip>(RootPath + "/Audio/SFX/sfx_cucumber_unlock.wav");
            audio.sfxLevelComplete = AssetDatabase.LoadAssetAtPath<AudioClip>(RootPath + "/Audio/SFX/sfx_level_complete.wav");
            audio.sfxHint = AssetDatabase.LoadAssetAtPath<AudioClip>(RootPath + "/Audio/SFX/sfx_hint.wav");
            audio.sfxMiss = AssetDatabase.LoadAssetAtPath<AudioClip>(RootPath + "/Audio/SFX/sfx_miss.wav");
            audio.sfxUiClick = AssetDatabase.LoadAssetAtPath<AudioClip>(RootPath + "/Audio/SFX/sfx_ui_click.wav");
            audio.sfxCardSelect = AssetDatabase.LoadAssetAtPath<AudioClip>(RootPath + "/Audio/SFX/sfx_card_select.wav");
            audio.sfxCoin = AssetDatabase.LoadAssetAtPath<AudioClip>(RootPath + "/Audio/SFX/sfx_coin.wav");
        }

        // ==================== SCENE 1: MAIN MENU (2x2 SQUARE GALLERY) ====================

        private static void BuildMainMenuScene(List<LevelDefinition> levels, (Material itemMat, Material bgMat) mats)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var a = LoadSharedAssets();

            CreateCamera(BgCream);
            CreateEventSystem();
            CreateBootstrapSystems(levels, mats, a);

            var canvas = CreateCanvas("MainMenuCanvas");
            var safe = CreateSafeArea(canvas.transform);

            var bgImg = CreatePanel(canvas.transform, "Backdrop", BgCream, null);
            StretchFull(bgImg.rectTransform);
            bgImg.transform.SetAsFirstSibling();

            var menuCtrl = canvas.gameObject.AddComponent<MainMenuController>();

            // --- HEADER ---
            var header = CreateRect(safe, "Header");
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.anchoredPosition = new Vector2(0f, -20f);
            header.sizeDelta = new Vector2(-48f, 172f);

            var headerBg = CreateRoundedPanel(header, "HeaderCard", CardCream, a.roundedRect);
            StretchFull(headerBg.rectTransform);

            // Mascot Cucumber
            var mascotImg = CreateImage(header, "MascotIcon", a.iconCucumber);
            mascotImg.preserveAspect = true;
            mascotImg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            mascotImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            mascotImg.rectTransform.anchoredPosition = new Vector2(70f, 0f);
            mascotImg.rectTransform.sizeDelta = new Vector2(114f, 114f);

            // Title
            menuCtrl.gameTitleText = CreateText(header, "Title", "Find Cucumber", a.fontBold, 44, InkDark, TextAnchor.MiddleLeft);
            menuCtrl.gameTitleText.resizeTextForBestFit = true;
            menuCtrl.gameTitleText.resizeTextMinSize = 26;
            menuCtrl.gameTitleText.resizeTextMaxSize = 44;
            menuCtrl.gameTitleText.rectTransform.anchorMin = new Vector2(0f, 0.12f);
            menuCtrl.gameTitleText.rectTransform.anchorMax = new Vector2(1f, 0.88f);
            menuCtrl.gameTitleText.rectTransform.offsetMin = new Vector2(138f, 0f);
            menuCtrl.gameTitleText.rectTransform.offsetMax = new Vector2(-398f, 0f);

            // Coins Pill
            var coinPill = CreateRoundedPanel(header, "CoinsPill", new Color(1.00f, 0.94f, 0.74f, 1f), a.roundedRect);
            coinPill.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            coinPill.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            coinPill.rectTransform.anchoredPosition = new Vector2(-296f, 0f);
            coinPill.rectTransform.sizeDelta = new Vector2(174f, 82f);

            var coinIc = CreateImage(coinPill.transform, "CoinIcon", a.iconCoin);
            coinIc.preserveAspect = true;
            coinIc.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            coinIc.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            coinIc.rectTransform.anchoredPosition = new Vector2(38f, 0f);
            coinIc.rectTransform.sizeDelta = new Vector2(54f, 54f);

            menuCtrl.coinsText = CreateText(coinPill.transform, "CoinsVal", "0", a.fontBold, 34, InkDark, TextAnchor.MiddleLeft);
            menuCtrl.coinsText.rectTransform.anchorMin = new Vector2(0f, 0f);
            menuCtrl.coinsText.rectTransform.anchorMax = new Vector2(1f, 1f);
            menuCtrl.coinsText.rectTransform.offsetMin = new Vector2(72f, 0f);
            menuCtrl.coinsText.rectTransform.offsetMax = new Vector2(-10f, 0f);

            // Quick RU/EN button
            var (langBtn, langTxt) = CreateRoundedButton(header, "LangBtn", "RU", a.roundedRect, a.fontBold, 28, PanelWarm, InkDark);
            var langRt = langBtn.GetComponent<RectTransform>();
            langRt.anchorMin = new Vector2(1f, 0.5f);
            langRt.anchorMax = new Vector2(1f, 0.5f);
            langRt.anchoredPosition = new Vector2(-152f, 0f);
            langRt.sizeDelta = new Vector2(84f, 84f);
            menuCtrl.quickLangButton = langBtn;
            menuCtrl.quickLangText = langTxt;

            // Settings button
            var gearBtn = CreateIconButton(header, "SettingsBtn", a.circle, a.iconSettings, PanelWarm, 84f);
            var gearRt = gearBtn.GetComponent<RectTransform>();
            gearRt.anchorMin = new Vector2(1f, 0.5f);
            gearRt.anchorMax = new Vector2(1f, 0.5f);
            gearRt.anchoredPosition = new Vector2(-56f, 0f);
            menuCtrl.settingsButton = gearBtn;

            // --- GALLERY GRID (2x2 SQUARE LEVEL TILES!) ---
            var gridContainer = CreateRect(safe, "GalleryGrid");
            gridContainer.anchorMin = new Vector2(0f, 0f);
            gridContainer.anchorMax = new Vector2(1f, 1f);
            gridContainer.offsetMin = new Vector2(36f, 60f);
            gridContainer.offsetMax = new Vector2(-36f, -226f);

            var grid = gridContainer.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(480f, 560f);
            grid.spacing = new Vector2(32f, 36f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperCenter;

            menuCtrl.levelTiles = new List<GalleryTileUI>
            {
                BuildGallerySquareTile(gridContainer, 0, a),
                BuildGallerySquareTile(gridContainer, 1, a),
                BuildGallerySquareTile(gridContainer, 2, a)
            };

            // 4th Square Tile: "4. В разработке"
            var devTile = CreateRoundedPanel(gridContainer, "Tile_InDevelopment", new Color(0.91f, 0.87f, 0.81f, 1f), a.roundedRect);
            var devInner = CreateRoundedPanel(devTile.transform, "InnerSquare", new Color(0.85f, 0.81f, 0.75f, 1f), a.roundedRect);
            devInner.rectTransform.anchorMin = new Vector2(0.05f, 0.20f);
            devInner.rectTransform.anchorMax = new Vector2(0.95f, 0.95f);
            devInner.rectTransform.offsetMin = Vector2.zero;
            devInner.rectTransform.offsetMax = Vector2.zero;

            menuCtrl.inDevSubText = CreateText(devInner.transform, "Sub", "Скоро!", a.fontBold, 42, InkMuted, TextAnchor.MiddleCenter);
            StretchFull(menuCtrl.inDevSubText.rectTransform);

            menuCtrl.inDevTitleText = CreateText(devTile.transform, "Title", "4. В разработке", a.fontBold, 31, InkMuted, TextAnchor.MiddleCenter);
            menuCtrl.inDevTitleText.resizeTextForBestFit = true;
            menuCtrl.inDevTitleText.resizeTextMinSize = 20;
            menuCtrl.inDevTitleText.resizeTextMaxSize = 32;
            menuCtrl.inDevTitleText.rectTransform.anchorMin = new Vector2(0.05f, 0.02f);
            menuCtrl.inDevTitleText.rectTransform.anchorMax = new Vector2(0.95f, 0.19f);
            menuCtrl.inDevTitleText.rectTransform.offsetMin = Vector2.zero;
            menuCtrl.inDevTitleText.rectTransform.offsetMax = Vector2.zero;

            // Toast + Popups
            menuCtrl.toastBanner = BuildToastBanner(safe, a, -210f);
            menuCtrl.unlockLevelPopup = BuildUnlockLevelPopup(canvas.transform, a);
            menuCtrl.settingsPopup = BuildSettingsPopup(canvas.transform, a);

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static GalleryTileUI BuildGallerySquareTile(Transform parent, int levelIndex, SharedAssets a)
        {
            var cardImg = CreateRoundedPanel(parent, $"GalleryTile_{levelIndex + 1}", CardCream, a.roundedRect);
            var btn = cardImg.gameObject.AddComponent<Button>();
            btn.targetGraphic = cardImg;

            var tile = new GalleryTileUI
            {
                levelIndex = levelIndex,
                tileButton = btn
            };

            // Square picture frame inside tile
            var picMask = CreateRoundedPanel(cardImg.transform, "SquareFrame", PanelWarm, a.roundedRect);
            picMask.rectTransform.anchorMin = new Vector2(0.05f, 0.20f);
            picMask.rectTransform.anchorMax = new Vector2(0.95f, 0.95f);
            picMask.rectTransform.offsetMin = Vector2.zero;
            picMask.rectTransform.offsetMax = Vector2.zero;
            var mask = picMask.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;

            var thumb = CreateImage(picMask.transform, "LevelImage", null);
            // Center-crop square preview nicely
            thumb.rectTransform.anchorMin = new Vector2(0f, -0.18f);
            thumb.rectTransform.anchorMax = new Vector2(1f, 1.18f);
            thumb.rectTransform.offsetMin = Vector2.zero;
            thumb.rectTransform.offsetMax = Vector2.zero;
            thumb.preserveAspect = false;
            tile.thumbnailImage = thumb;

            // Play Triangle Icon centered over image!
            var playTri = CreateImage(picMask.transform, "PlayTriangle", a.iconPlayTriangle);
            playTri.preserveAspect = true;
            playTri.raycastTarget = false;
            playTri.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            playTri.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            playTri.rectTransform.sizeDelta = new Vector2(146f, 146f);
            tile.playTriangleOverlay = playTri;

            // Top-right progress badge (e.g., 12/50)
            var progPill = CreateRoundedPanel(picMask.transform, "ProgressPill", new Color(0.16f, 0.12f, 0.09f, 0.82f), a.roundedRect);
            progPill.rectTransform.anchorMin = new Vector2(0.54f, 0.84f);
            progPill.rectTransform.anchorMax = new Vector2(0.96f, 0.96f);
            progPill.rectTransform.offsetMin = Vector2.zero;
            progPill.rectTransform.offsetMax = Vector2.zero;

            tile.progressBadgeText = CreateText(progPill.transform, "ProgTxt", "0/50", a.fontBold, 24, Color.white, TextAnchor.MiddleCenter);
            StretchFull(tile.progressBadgeText.rectTransform);

            // Lock overlay (when locked: padlock + 500 coins pill)
            var lockOv = CreatePanel(picMask.transform, "LockOverlay", new Color(0.14f, 0.11f, 0.08f, 0.72f), null);
            StretchFull(lockOv.rectTransform);

            var lockIc = CreateImage(lockOv.transform, "LockIcon", a.iconLock);
            lockIc.preserveAspect = true;
            lockIc.rectTransform.anchorMin = new Vector2(0.5f, 0.58f);
            lockIc.rectTransform.anchorMax = new Vector2(0.5f, 0.58f);
            lockIc.rectTransform.sizeDelta = new Vector2(118f, 118f);

            var pricePill = CreateRoundedPanel(lockOv.transform, "PricePill", AccentGold, a.roundedRect);
            pricePill.rectTransform.anchorMin = new Vector2(0.18f, 0.14f);
            pricePill.rectTransform.anchorMax = new Vector2(0.82f, 0.34f);
            pricePill.rectTransform.offsetMin = Vector2.zero;
            pricePill.rectTransform.offsetMax = Vector2.zero;

            var pCoin = CreateImage(pricePill.transform, "Coin", a.iconCoin);
            pCoin.preserveAspect = true;
            pCoin.rectTransform.anchorMin = new Vector2(0.08f, 0.14f);
            pCoin.rectTransform.anchorMax = new Vector2(0.36f, 0.86f);
            pCoin.rectTransform.offsetMin = Vector2.zero;
            pCoin.rectTransform.offsetMax = Vector2.zero;

            tile.lockPriceText = CreateText(pricePill.transform, "PriceTxt", "500", a.fontBold, 34, InkDark, TextAnchor.MiddleCenter);
            tile.lockPriceText.rectTransform.anchorMin = new Vector2(0.34f, 0f);
            tile.lockPriceText.rectTransform.anchorMax = new Vector2(0.94f, 1f);
            tile.lockPriceText.rectTransform.offsetMin = Vector2.zero;
            tile.lockPriceText.rectTransform.offsetMax = Vector2.zero;

            tile.lockOverlay = lockOv.gameObject;
            lockOv.gameObject.SetActive(false);

            // Level Name Caption at Bottom of Square Tile
            tile.titleText = CreateText(cardImg.transform, "LevelTitle", $"Level {levelIndex + 1}", a.fontBold, 31, InkDark, TextAnchor.MiddleCenter);
            tile.titleText.resizeTextForBestFit = true;
            tile.titleText.resizeTextMinSize = 20;
            tile.titleText.resizeTextMaxSize = 32;
            tile.titleText.rectTransform.anchorMin = new Vector2(0.05f, 0.02f);
            tile.titleText.rectTransform.anchorMax = new Vector2(0.95f, 0.19f);
            tile.titleText.rectTransform.offsetMin = Vector2.zero;
            tile.titleText.rectTransform.offsetMax = Vector2.zero;

            return tile;
        }

        // ==================== SCENE 2: GAMEPLAY ====================

        private static void BuildGameplayScene(List<LevelDefinition> levels, (Material itemMat, Material bgMat) mats)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var a = LoadSharedAssets();

            var cam = CreateCamera(new Color(0.94f, 0.90f, 0.83f, 1f));
            var camCtrl = cam.gameObject.AddComponent<CameraController2D>();
            camCtrl.bottomHudWorldMargin = 2.8f;
            camCtrl.topHudWorldMargin = 1.6f;

            CreateEventSystem();
            CreateBootstrapSystems(levels, mats, a);

            var bgGo = new GameObject("SceneBackground");
            bgGo.AddComponent<SpriteRenderer>();
            var bgCtrl = bgGo.AddComponent<ColorizeBackgroundController>();

            var hintGo = new GameObject("HintSystem");
            var hintCtrl = hintGo.AddComponent<HintController>();

            var lvlGo = new GameObject("LevelController");
            var lvlCtrl = lvlGo.AddComponent<LevelController>();
            lvlCtrl.cameraController = camCtrl;
            lvlCtrl.backgroundController = bgCtrl;
            lvlCtrl.hintController = hintCtrl;

            var canvas = CreateCanvas("GameplayCanvas");
            var safe = CreateSafeArea(canvas.transform);

            // --- TOP BAR: Left = Title + Progress + Cucumber Badge | Right = Coins + Settings ---
            var topBar = CreateRoundedPanel(safe, "TopBar", PanelWarm, a.roundedRect);
            topBar.rectTransform.anchorMin = new Vector2(0f, 1f);
            topBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            topBar.rectTransform.pivot = new Vector2(0.5f, 1f);
            topBar.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            topBar.rectTransform.sizeDelta = new Vector2(-32f, 118f);

            var hud = canvas.gameObject.AddComponent<GameplayHUD>();

            // Level Title (top left)
            hud.levelTitleText = CreateText(topBar.transform, "LevelTitle", "1. Старый квартал", a.fontBold, 32, InkDark, TextAnchor.MiddleLeft);
            hud.levelTitleText.resizeTextForBestFit = true;
            hud.levelTitleText.resizeTextMinSize = 20;
            hud.levelTitleText.resizeTextMaxSize = 32;
            hud.levelTitleText.rectTransform.anchorMin = new Vector2(0f, 0.48f);
            hud.levelTitleText.rectTransform.anchorMax = new Vector2(0.50f, 0.94f);
            hud.levelTitleText.rectTransform.offsetMin = new Vector2(24f, 0f);
            hud.levelTitleText.rectTransform.offsetMax = Vector2.zero;

            // Progress counter (bottom left)
            hud.overallProgressText = CreateText(topBar.transform, "ProgressText", "0/50", a.fontBold, 28, AccentGreen, TextAnchor.MiddleLeft);
            hud.overallProgressText.rectTransform.anchorMin = new Vector2(0f, 0.06f);
            hud.overallProgressText.rectTransform.anchorMax = new Vector2(0.32f, 0.50f);
            hud.overallProgressText.rectTransform.offsetMin = new Vector2(24f, 0f);
            hud.overallProgressText.rectTransform.offsetMax = Vector2.zero;

            // Key Cucumber Status Badge (middle)
            var cucBadge = CreateRoundedPanel(topBar.transform, "CucumberBadge", CardCream, a.roundedRect);
            cucBadge.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            cucBadge.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            cucBadge.rectTransform.anchoredPosition = new Vector2(-378f, 0f);
            cucBadge.rectTransform.sizeDelta = new Vector2(88f, 88f);
            hud.cucumberBadgeBg = cucBadge;

            var cucIcon = CreateImage(cucBadge.transform, "CucumberIcon", a.iconCucumber);
            cucIcon.preserveAspect = true;
            cucIcon.rectTransform.anchorMin = new Vector2(0.10f, 0.10f);
            cucIcon.rectTransform.anchorMax = new Vector2(0.90f, 0.90f);
            cucIcon.rectTransform.offsetMin = Vector2.zero;
            cucIcon.rectTransform.offsetMax = Vector2.zero;
            hud.cucumberBadgeIcon = cucIcon;

            var cucCheck = CreateImage(cucBadge.transform, "CucumberCheck", a.iconCheck);
            cucCheck.preserveAspect = true;
            cucCheck.rectTransform.anchorMin = new Vector2(1f, 0f);
            cucCheck.rectTransform.anchorMax = new Vector2(1f, 0f);
            cucCheck.rectTransform.anchoredPosition = new Vector2(-6f, 6f);
            cucCheck.rectTransform.sizeDelta = new Vector2(36f, 36f);
            hud.cucumberBadgeCheck = cucCheck;

            // TOP RIGHT: Coins Pill!
            var coinPill = CreateRoundedPanel(topBar.transform, "CoinsPill", new Color(1.00f, 0.94f, 0.74f, 1f), a.roundedRect);
            coinPill.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            coinPill.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            coinPill.rectTransform.anchoredPosition = new Vector2(-224f, 0f);
            coinPill.rectTransform.sizeDelta = new Vector2(182f, 84f);

            var topCoinIcon = CreateImage(coinPill.transform, "CoinIcon", a.iconCoin);
            topCoinIcon.preserveAspect = true;
            topCoinIcon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            topCoinIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            topCoinIcon.rectTransform.anchoredPosition = new Vector2(36f, 0f);
            topCoinIcon.rectTransform.sizeDelta = new Vector2(54f, 54f);

            hud.coinsCountText = CreateText(coinPill.transform, "CoinsCount", "0", a.fontBold, 34, InkDark, TextAnchor.MiddleLeft);
            hud.coinsCountText.rectTransform.anchorMin = new Vector2(0f, 0f);
            hud.coinsCountText.rectTransform.anchorMax = new Vector2(1f, 1f);
            hud.coinsCountText.rectTransform.offsetMin = new Vector2(70f, 0f);
            hud.coinsCountText.rectTransform.offsetMax = new Vector2(-10f, 0f);

            // TOP RIGHT: Settings Gear Button!
            var topSettingsBtn = CreateIconButton(topBar.transform, "SettingsButton", a.circle, a.iconSettings, CardCream, 88f);
            var setRt = topSettingsBtn.GetComponent<RectTransform>();
            setRt.anchorMin = new Vector2(1f, 0.5f);
            setRt.anchorMax = new Vector2(1f, 0.5f);
            setRt.anchoredPosition = new Vector2(-64f, 0f);
            hud.settingsButton = topSettingsBtn;

            // --- BOTTOM BAR: [3 Search Item Slots] | [Hint Magnifying Glass on Right] ---
            var bottomBar = CreateRoundedPanel(safe, "BottomSearchBar", PanelWarm, a.roundedRect);
            bottomBar.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottomBar.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottomBar.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottomBar.rectTransform.anchoredPosition = new Vector2(0f, 16f);
            bottomBar.rectTransform.sizeDelta = new Vector2(-32f, 224f);

            var hlg = bottomBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(18, 18, 18, 18);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            // 3 Active Item Slots
            hud.itemSlots = new List<BottomItemSlotUI>();
            for (int i = 0; i < 3; i++)
            {
                var slotPanel = CreateRoundedPanel(bottomBar.transform, $"SearchSlot_{i + 1}", CardCream, a.roundedRect);
                var slotLe = slotPanel.gameObject.AddComponent<LayoutElement>();
                slotLe.flexibleWidth = 1f;
                var slotBtn = slotPanel.gameObject.AddComponent<Button>();
                slotBtn.targetGraphic = slotPanel;

                var itemIcon = CreateImage(slotPanel.transform, "Icon", null);
                itemIcon.preserveAspect = true;
                itemIcon.rectTransform.anchorMin = new Vector2(0.14f, 0.34f);
                itemIcon.rectTransform.anchorMax = new Vector2(0.86f, 0.94f);
                itemIcon.rectTransform.offsetMin = Vector2.zero;
                itemIcon.rectTransform.offsetMax = Vector2.zero;

                var checkIcon = CreateImage(slotPanel.transform, "CheckIcon", a.iconCheck);
                checkIcon.preserveAspect = true;
                checkIcon.rectTransform.anchorMin = new Vector2(0.24f, 0.36f);
                checkIcon.rectTransform.anchorMax = new Vector2(0.76f, 0.90f);
                checkIcon.rectTransform.offsetMin = Vector2.zero;
                checkIcon.rectTransform.offsetMax = Vector2.zero;
                checkIcon.gameObject.SetActive(false);

                var nameTxt = CreateText(slotPanel.transform, "ItemName", "Предмет", a.fontBold, 24, InkDark, TextAnchor.MiddleCenter);
                nameTxt.resizeTextForBestFit = true;
                nameTxt.resizeTextMinSize = 15;
                nameTxt.resizeTextMaxSize = 25;
                nameTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.16f);
                nameTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.35f);
                nameTxt.rectTransform.offsetMin = Vector2.zero;
                nameTxt.rectTransform.offsetMax = Vector2.zero;

                var countTxt = CreateText(slotPanel.transform, "Count", "0/3", a.fontBold, 26, AccentGreen, TextAnchor.MiddleCenter);
                countTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.02f);
                countTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.18f);
                countTxt.rectTransform.offsetMin = Vector2.zero;
                countTxt.rectTransform.offsetMax = Vector2.zero;

                hud.itemSlots.Add(new BottomItemSlotUI
                {
                    button = slotBtn,
                    background = slotPanel,
                    itemIcon = itemIcon,
                    checkIcon = checkIcon,
                    nameText = nameTxt,
                    countText = countTxt
                });
            }

            // Right: Hint Magnifying Glass Button with Countdown / Count Pill
            var hintBg = CreateRoundedPanel(bottomBar.transform, "HintButton", new Color(0.84f, 0.81f, 0.76f, 1f), a.roundedRect);
            var hintLe = hintBg.gameObject.AddComponent<LayoutElement>();
            hintLe.preferredWidth = 176f;
            hintLe.minWidth = 156f;
            var hintBtn = hintBg.gameObject.AddComponent<Button>();
            hintBtn.targetGraphic = hintBg;

            var hintIc = CreateImage(hintBg.transform, "HintIcon", a.iconHint);
            hintIc.preserveAspect = true;
            hintIc.raycastTarget = false;
            hintIc.rectTransform.anchorMin = new Vector2(0.16f, 0.30f);
            hintIc.rectTransform.anchorMax = new Vector2(0.84f, 0.92f);
            hintIc.rectTransform.offsetMin = Vector2.zero;
            hintIc.rectTransform.offsetMax = Vector2.zero;

            var hintBadge = CreateRoundedPanel(hintBg.transform, "HintBadge", AccentCoral, a.roundedRect);
            hintBadge.rectTransform.anchorMin = new Vector2(0.10f, 0.05f);
            hintBadge.rectTransform.anchorMax = new Vector2(0.90f, 0.31f);
            hintBadge.rectTransform.offsetMin = Vector2.zero;
            hintBadge.rectTransform.offsetMax = Vector2.zero;

            var hintCountTxt = CreateText(hintBadge.transform, "HintTimerOrCount", "0:60", a.fontBold, 28, Color.white, TextAnchor.MiddleCenter);
            StretchFull(hintCountTxt.rectTransform);

            hud.hintButton = hintBtn;
            hud.hintButtonBg = hintBg;
            hud.hintIcon = hintIc;
            hud.hintCountText = hintCountTxt;
            hud.hintButtonRect = hintBg.rectTransform;

            // --- TOAST, TUTORIAL, POPUPS ---
            var toastComp = BuildToastBanner(safe, a, -150f);
            var tutCtrl = BuildTutorialUI(safe, a);
            var cardPopup = BuildCardSelectionPopup(canvas.transform, a);
            var extraHintPopup = BuildExtraHintPopup(canvas.transform, a);
            var settingsPopup = BuildSettingsPopup(canvas.transform, a);
            var victoryPopup = BuildVictoryPopup(canvas.transform, a);

            lvlCtrl.hud = hud;
            lvlCtrl.cardSelectionPopup = cardPopup;
            lvlCtrl.extraHintPopup = extraHintPopup;
            lvlCtrl.settingsPopup = settingsPopup;
            lvlCtrl.victoryPopup = victoryPopup;
            lvlCtrl.toastBanner = toastComp;
            lvlCtrl.tutorialController = tutCtrl;

            EditorSceneManager.SaveScene(scene, GameplayScenePath);
        }

        // ==================== POPUPS ====================

        private static ToastBanner BuildToastBanner(Transform parent, SharedAssets a, float yOffset)
        {
            var toastPanel = CreateRoundedPanel(parent, "ToastBanner", new Color(0.22f, 0.17f, 0.14f, 0.92f), a.roundedRect);
            toastPanel.rectTransform.anchorMin = new Vector2(0.06f, 1f);
            toastPanel.rectTransform.anchorMax = new Vector2(0.94f, 1f);
            toastPanel.rectTransform.pivot = new Vector2(0.5f, 1f);
            toastPanel.rectTransform.anchoredPosition = new Vector2(0f, yOffset);
            toastPanel.rectTransform.sizeDelta = new Vector2(0f, 92f);
            var toastCg = toastPanel.gameObject.AddComponent<CanvasGroup>();
            var toastTxt = CreateText(toastPanel.transform, "ToastText", "", a.fontBold, 29, Color.white, TextAnchor.MiddleCenter);
            toastTxt.resizeTextForBestFit = true;
            toastTxt.resizeTextMinSize = 18;
            toastTxt.resizeTextMaxSize = 31;
            toastTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.08f);
            toastTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.92f);
            toastTxt.rectTransform.offsetMin = Vector2.zero;
            toastTxt.rectTransform.offsetMax = Vector2.zero;

            var comp = toastPanel.gameObject.AddComponent<ToastBanner>();
            comp.canvasGroup = toastCg;
            comp.backgroundImage = toastPanel;
            comp.messageText = toastTxt;
            return comp;
        }

        private static UnlockLevelPopup BuildUnlockLevelPopup(Transform canvasTransform, SharedAssets a)
        {
            var dim = CreatePanel(canvasTransform, "UnlockLevelPopup", new Color(0.10f, 0.08f, 0.06f, 0.72f), null);
            StretchFull(dim.rectTransform);

            var dialog = CreateRoundedPanel(dim.transform, "UnlockDialog", BgCream, a.roundedRect);
            dialog.rectTransform.anchorMin = new Vector2(0.08f, 0.28f);
            dialog.rectTransform.anchorMax = new Vector2(0.92f, 0.72f);
            dialog.rectTransform.offsetMin = Vector2.zero;
            dialog.rectTransform.offsetMax = Vector2.zero;

            var vlg = dialog.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(44, 44, 42, 42);
            vlg.spacing = 24f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var popup = dim.gameObject.AddComponent<UnlockLevelPopup>();
            popup.root = dim.gameObject;

            var lockIc = CreateImage(dialog.transform, "LockIcon", a.iconLock);
            lockIc.preserveAspect = true;
            AddLayoutHeight(lockIc.gameObject, 108f);

            popup.titleText = CreateText(dialog.transform, "Title", "Уровень закрыт", a.fontBold, 42, InkDark, TextAnchor.MiddleCenter);
            AddLayoutHeight(popup.titleText.gameObject, 110f);

            popup.descText = CreateText(dialog.transform, "Desc", "", a.fontRegular, 30, InkMuted, TextAnchor.MiddleCenter);
            popup.descText.resizeTextForBestFit = true;
            popup.descText.resizeTextMinSize = 20;
            popup.descText.resizeTextMaxSize = 31;
            AddLayoutHeight(popup.descText.gameObject, 130f);

            var spacer = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
            spacer.transform.SetParent(dialog.transform, false);
            spacer.GetComponent<LayoutElement>().flexibleHeight = 1f;

            (popup.buyButton, popup.buyButtonText) =
                CreateRoundedButton(dialog.transform, "BuyBtn", "Открыть за 500", a.roundedRect, a.fontBold, 36, AccentGold, InkDark);
            AddLayoutHeight(popup.buyButton.gameObject, 102f);

            (popup.cancelButton, popup.cancelButtonText) =
                CreateRoundedButton(dialog.transform, "CancelBtn", "Отмена", a.roundedRect, a.fontBold, 32, PanelWarm, InkDark);
            AddLayoutHeight(popup.cancelButton.gameObject, 88f);

            dim.gameObject.SetActive(false);
            return popup;
        }

        private static ExtraHintPopup BuildExtraHintPopup(Transform canvasTransform, SharedAssets a)
        {
            var dim = CreatePanel(canvasTransform, "ExtraHintPopup", new Color(0.10f, 0.08f, 0.06f, 0.72f), null);
            StretchFull(dim.rectTransform);

            var dialog = CreateRoundedPanel(dim.transform, "ExtraHintDialog", BgCream, a.roundedRect);
            dialog.rectTransform.anchorMin = new Vector2(0.08f, 0.25f);
            dialog.rectTransform.anchorMax = new Vector2(0.92f, 0.75f);
            dialog.rectTransform.offsetMin = Vector2.zero;
            dialog.rectTransform.offsetMax = Vector2.zero;

            var vlg = dialog.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(44, 44, 42, 42);
            vlg.spacing = 22f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var popup = dim.gameObject.AddComponent<ExtraHintPopup>();
            popup.root = dim.gameObject;

            var hintIc = CreateImage(dialog.transform, "HintIcon", a.iconHint);
            hintIc.preserveAspect = true;
            AddLayoutHeight(hintIc.gameObject, 110f);

            popup.titleText = CreateText(dialog.transform, "Title", "Подсказки закончились", a.fontBold, 40, InkDark, TextAnchor.MiddleCenter);
            popup.titleText.resizeTextForBestFit = true;
            popup.titleText.resizeTextMinSize = 24;
            popup.titleText.resizeTextMaxSize = 40;
            AddLayoutHeight(popup.titleText.gameObject, 78f);

            popup.subtitleText = CreateText(dialog.transform, "Sub", "", a.fontRegular, 29, InkMuted, TextAnchor.MiddleCenter);
            popup.subtitleText.resizeTextForBestFit = true;
            popup.subtitleText.resizeTextMinSize = 19;
            popup.subtitleText.resizeTextMaxSize = 30;
            AddLayoutHeight(popup.subtitleText.gameObject, 112f);

            var spacer = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
            spacer.transform.SetParent(dialog.transform, false);
            spacer.GetComponent<LayoutElement>().flexibleHeight = 1f;

            (popup.buyCoinsButton, popup.buyCoinsText) =
                CreateRoundedButton(dialog.transform, "BuyCoinsBtn", "Купить за 50 монет", a.roundedRect, a.fontBold, 34, AccentGold, InkDark);
            AddLayoutHeight(popup.buyCoinsButton.gameObject, 98f);

            (popup.watchAdButton, popup.watchAdText) =
                CreateRoundedButton(dialog.transform, "WatchAdBtn", "Смотреть рекламу", a.roundedRect, a.fontBold, 32, AccentBlue, Color.white);
            AddLayoutHeight(popup.watchAdButton.gameObject, 94f);

            (popup.cancelButton, popup.cancelText) =
                CreateRoundedButton(dialog.transform, "CancelBtn", "Отмена", a.roundedRect, a.fontBold, 30, PanelWarm, InkDark);
            AddLayoutHeight(popup.cancelButton.gameObject, 84f);

            dim.gameObject.SetActive(false);
            return popup;
        }

        private static VictoryPopup BuildVictoryPopup(Transform canvasTransform, SharedAssets a)
        {
            // NO STARS! Just "Поздравляем! Вы нашли все предметы", 50 coins badge, and "Продолжить" -> MainMenu!
            var dim = CreatePanel(canvasTransform, "VictoryPopup", new Color(0.10f, 0.08f, 0.06f, 0.74f), null);
            StretchFull(dim.rectTransform);

            var dialog = CreateRoundedPanel(dim.transform, "VictoryDialog", BgCream, a.roundedRect);
            dialog.rectTransform.anchorMin = new Vector2(0.08f, 0.28f);
            dialog.rectTransform.anchorMax = new Vector2(0.92f, 0.72f);
            dialog.rectTransform.offsetMin = Vector2.zero;
            dialog.rectTransform.offsetMax = Vector2.zero;

            var vlg = dialog.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(44, 44, 48, 44);
            vlg.spacing = 28f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var popup = dim.gameObject.AddComponent<VictoryPopup>();
            popup.root = dim.gameObject;

            popup.titleText = CreateText(dialog.transform, "Title", "Поздравляем! Вы нашли все предметы", a.fontBold, 44, AccentGreen, TextAnchor.MiddleCenter);
            popup.titleText.resizeTextForBestFit = true;
            popup.titleText.resizeTextMinSize = 26;
            popup.titleText.resizeTextMaxSize = 46;
            AddLayoutHeight(popup.titleText.gameObject, 146f);

            // Big Golden Coin Reward Pill (+50)
            var rewardPill = CreateRoundedPanel(dialog.transform, "CoinsRewardPill", new Color(1.00f, 0.94f, 0.72f, 1f), a.roundedRect);
            AddLayoutHeight(rewardPill.gameObject, 134f);

            var cIc = CreateImage(rewardPill.transform, "CoinIcon", a.iconCoin);
            cIc.preserveAspect = true;
            cIc.rectTransform.anchorMin = new Vector2(0.24f, 0.14f);
            cIc.rectTransform.anchorMax = new Vector2(0.46f, 0.86f);
            cIc.rectTransform.offsetMin = Vector2.zero;
            cIc.rectTransform.offsetMax = Vector2.zero;

            popup.coinsRewardText = CreateText(rewardPill.transform, "CoinsVal", "+50", a.fontBold, 58, InkDark, TextAnchor.MiddleLeft);
            popup.coinsRewardText.rectTransform.anchorMin = new Vector2(0.49f, 0f);
            popup.coinsRewardText.rectTransform.anchorMax = new Vector2(0.88f, 1f);
            popup.coinsRewardText.rectTransform.offsetMin = Vector2.zero;
            popup.coinsRewardText.rectTransform.offsetMax = Vector2.zero;

            var spacer = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
            spacer.transform.SetParent(dialog.transform, false);
            spacer.GetComponent<LayoutElement>().flexibleHeight = 1f;

            // Single "Продолжить" button -> returns to Main Menu
            (popup.continueButton, popup.continueButtonText) =
                CreateRoundedButton(dialog.transform, "ContinueBtn", "Продолжить", a.roundedRect, a.fontBold, 40, AccentGreen, Color.white);
            AddLayoutHeight(popup.continueButton.gameObject, 114f);

            dim.gameObject.SetActive(false);
            return popup;
        }

        private static TutorialController BuildTutorialUI(Transform parent, SharedAssets a)
        {
            var tutGo = new GameObject("TutorialController");
            tutGo.transform.SetParent(parent, false);
            var ctrl = tutGo.AddComponent<TutorialController>();

            var banner = CreateRoundedPanel(parent, "TutorialBanner", new Color(0.20f, 0.34f, 0.24f, 0.95f), a.roundedRect);
            banner.rectTransform.anchorMin = new Vector2(0.05f, 1f);
            banner.rectTransform.anchorMax = new Vector2(0.95f, 1f);
            banner.rectTransform.pivot = new Vector2(0.5f, 1f);
            banner.rectTransform.anchoredPosition = new Vector2(0f, -150f);
            banner.rectTransform.sizeDelta = new Vector2(0f, 196f);

            var instr = CreateText(banner.transform, "Instruction", "", a.fontBold, 31, Color.white, TextAnchor.MiddleCenter);
            instr.resizeTextForBestFit = true;
            instr.resizeTextMinSize = 20;
            instr.resizeTextMaxSize = 32;
            instr.rectTransform.anchorMin = new Vector2(0.05f, 0.42f);
            instr.rectTransform.anchorMax = new Vector2(0.95f, 0.94f);
            instr.rectTransform.offsetMin = Vector2.zero;
            instr.rectTransform.offsetMax = Vector2.zero;

            var (okBtn, okTxt) = CreateRoundedButton(banner.transform, "GotItBtn", "Понятно", a.roundedRect, a.fontBold, 28, AccentGold, InkDark);
            var okRt = okBtn.GetComponent<RectTransform>();
            okRt.anchorMin = new Vector2(0.54f, 0.08f);
            okRt.anchorMax = new Vector2(0.94f, 0.38f);
            okRt.offsetMin = Vector2.zero;
            okRt.offsetMax = Vector2.zero;

            var (skipBtn, skipTxt) = CreateRoundedButton(banner.transform, "SkipBtn", "Пропустить", a.roundedRect, a.fontRegular, 26, new Color(1f, 1f, 1f, 0.18f), Color.white);
            var skipRt = skipBtn.GetComponent<RectTransform>();
            skipRt.anchorMin = new Vector2(0.06f, 0.08f);
            skipRt.anchorMax = new Vector2(0.46f, 0.38f);
            skipRt.offsetMin = Vector2.zero;
            skipRt.offsetMax = Vector2.zero;

            var handImg = CreateImage(parent, "TutorialHandPointer", a.iconHand);
            handImg.raycastTarget = false;
            handImg.preserveAspect = true;
            handImg.rectTransform.sizeDelta = new Vector2(124f, 124f);
            handImg.gameObject.SetActive(false);

            banner.gameObject.SetActive(false);

            ctrl.bannerRoot = banner.gameObject;
            ctrl.instructionText = instr;
            ctrl.actionButton = okBtn;
            ctrl.actionButtonText = okTxt;
            ctrl.skipButton = skipBtn;
            ctrl.skipButtonText = skipTxt;
            ctrl.handPointer = handImg.rectTransform;
            return ctrl;
        }

        private static CardSelectionPopup BuildCardSelectionPopup(Transform canvasTransform, SharedAssets a)
        {
            var dim = CreatePanel(canvasTransform, "CardSelectionPopup", new Color(0.10f, 0.08f, 0.06f, 0.72f), null);
            StretchFull(dim.rectTransform);

            var panel = CreateRoundedPanel(dim.transform, "CardDialog", BgCream, a.roundedRect);
            panel.rectTransform.anchorMin = new Vector2(0.04f, 0.27f);
            panel.rectTransform.anchorMax = new Vector2(0.96f, 0.73f);
            panel.rectTransform.offsetMin = Vector2.zero;
            panel.rectTransform.offsetMax = Vector2.zero;

            var title = CreateText(panel.transform, "Title", "Отлично! Все предметы найдены!", a.fontBold, 40, AccentGreen, TextAnchor.MiddleCenter);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 24;
            title.resizeTextMaxSize = 42;
            title.rectTransform.anchorMin = new Vector2(0.05f, 0.80f);
            title.rectTransform.anchorMax = new Vector2(0.95f, 0.95f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            var sub = CreateText(panel.transform, "Subtitle", "Выбери следующий предмет для поиска:", a.fontRegular, 30, InkMuted, TextAnchor.MiddleCenter);
            sub.resizeTextForBestFit = true;
            sub.resizeTextMinSize = 20;
            sub.resizeTextMaxSize = 32;
            sub.rectTransform.anchorMin = new Vector2(0.05f, 0.68f);
            sub.rectTransform.anchorMax = new Vector2(0.95f, 0.81f);
            sub.rectTransform.offsetMin = Vector2.zero;
            sub.rectTransform.offsetMax = Vector2.zero;

            var row = CreateRect(panel.transform, "CardsRow");
            row.anchorMin = new Vector2(0.04f, 0.08f);
            row.anchorMax = new Vector2(0.96f, 0.65f);
            row.offsetMin = Vector2.zero;
            row.offsetMax = Vector2.zero;

            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 22f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            var popup = dim.gameObject.AddComponent<CardSelectionPopup>();
            popup.root = dim.gameObject;
            popup.titleText = title;
            popup.subtitleText = sub;
            popup.cards = new List<CardSlotUI>();

            for (int i = 0; i < 3; i++)
            {
                var cardBg = CreateRoundedPanel(row, $"ChoiceCard_{i + 1}", CardCream, a.roundedRect);
                var btn = cardBg.gameObject.AddComponent<Button>();
                btn.targetGraphic = cardBg;

                var countPill = CreateRoundedPanel(cardBg.transform, "CountPill", AccentGold, a.roundedRect);
                countPill.rectTransform.anchorMin = new Vector2(0.55f, 0.82f);
                countPill.rectTransform.anchorMax = new Vector2(0.94f, 0.95f);
                countPill.rectTransform.offsetMin = Vector2.zero;
                countPill.rectTransform.offsetMax = Vector2.zero;

                var countTxt = CreateText(countPill.transform, "CountTxt", "×3", a.fontBold, 28, InkDark, TextAnchor.MiddleCenter);
                StretchFull(countTxt.rectTransform);

                var icon = CreateImage(cardBg.transform, "ItemIcon", null);
                icon.preserveAspect = true;
                icon.rectTransform.anchorMin = new Vector2(0.12f, 0.28f);
                icon.rectTransform.anchorMax = new Vector2(0.88f, 0.80f);
                icon.rectTransform.offsetMin = Vector2.zero;
                icon.rectTransform.offsetMax = Vector2.zero;

                var nameTxt = CreateText(cardBg.transform, "ItemName", "Предмет", a.fontBold, 30, InkDark, TextAnchor.MiddleCenter);
                nameTxt.resizeTextForBestFit = true;
                nameTxt.resizeTextMinSize = 18;
                nameTxt.resizeTextMaxSize = 32;
                nameTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.05f);
                nameTxt.rectTransform.anchorMax = new Vector2(0.94f, 0.26f);
                nameTxt.rectTransform.offsetMin = Vector2.zero;
                nameTxt.rectTransform.offsetMax = Vector2.zero;

                popup.cards.Add(new CardSlotUI
                {
                    cardRoot = cardBg.gameObject,
                    button = btn,
                    itemIcon = icon,
                    itemNameText = nameTxt,
                    countBadgeText = countTxt
                });
            }

            dim.gameObject.SetActive(false);
            return popup;
        }

        private static SettingsPopup BuildSettingsPopup(Transform canvasTransform, SharedAssets a)
        {
            var dim = CreatePanel(canvasTransform, "SettingsPopup", new Color(0.10f, 0.08f, 0.06f, 0.72f), null);
            StretchFull(dim.rectTransform);

            var dialog = CreateRoundedPanel(dim.transform, "SettingsDialog", BgCream, a.roundedRect);
            dialog.rectTransform.anchorMin = new Vector2(0.08f, 0.20f);
            dialog.rectTransform.anchorMax = new Vector2(0.92f, 0.80f);
            dialog.rectTransform.offsetMin = Vector2.zero;
            dialog.rectTransform.offsetMax = Vector2.zero;

            var vlg = dialog.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(44, 44, 44, 44);
            vlg.spacing = 24f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var popup = dim.gameObject.AddComponent<SettingsPopup>();
            popup.root = dim.gameObject;

            popup.titleText = CreateText(dialog.transform, "Title", "Настройки", a.fontBold, 48, InkDark, TextAnchor.MiddleCenter);
            AddLayoutHeight(popup.titleText.gameObject, 74f);

            (popup.musicLabel, popup.musicToggleBtn, popup.musicToggleText, popup.musicToggleBg) =
                CreateSettingRow(dialog.transform, "MusicRow", "Музыка", "ВКЛ", a);

            (popup.sfxLabel, popup.sfxToggleBtn, popup.sfxToggleText, popup.sfxToggleBg) =
                CreateSettingRow(dialog.transform, "SfxRow", "Звуки", "ВКЛ", a);

            var langRow = CreateSettingRow(dialog.transform, "LangRow", "Язык", "Русский (RU)", a);
            popup.languageLabel = langRow.label;
            popup.languageToggleBtn = langRow.btn;
            popup.languageToggleText = langRow.btnTxt;
            langRow.btnBg.color = AccentBlue;

            var spacer = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
            spacer.transform.SetParent(dialog.transform, false);
            spacer.GetComponent<LayoutElement>().flexibleHeight = 1f;

            (popup.resumeOrCloseBtn, popup.resumeOrCloseText) =
                CreateRoundedButton(dialog.transform, "ResumeBtn", "Продолжить", a.roundedRect, a.fontBold, 36, AccentGreen, Color.white);
            AddLayoutHeight(popup.resumeOrCloseBtn.gameObject, 98f);

            (popup.restartLevelBtn, popup.restartLevelText) =
                CreateRoundedButton(dialog.transform, "RestartBtn", "Начать уровень заново", a.roundedRect, a.fontBold, 32, AccentGold, InkDark);
            AddLayoutHeight(popup.restartLevelBtn.gameObject, 90f);

            (popup.mainMenuBtn, popup.mainMenuText) =
                CreateRoundedButton(dialog.transform, "MainMenuBtn", "В главное меню", a.roundedRect, a.fontBold, 32, AccentCoral, Color.white);
            AddLayoutHeight(popup.mainMenuBtn.gameObject, 90f);

            dim.gameObject.SetActive(false);
            return popup;
        }

        private static (Text label, Button btn, Text btnTxt, Image btnBg) CreateSettingRow(Transform parent, string name, string labelStr, string btnStr, SharedAssets a)
        {
            var row = CreateRoundedPanel(parent, name, CardCream, a.roundedRect);
            AddLayoutHeight(row.gameObject, 104f);

            var lbl = CreateText(row.transform, "Label", labelStr, a.fontBold, 34, InkDark, TextAnchor.MiddleLeft);
            lbl.rectTransform.anchorMin = new Vector2(0.05f, 0f);
            lbl.rectTransform.anchorMax = new Vector2(0.54f, 1f);
            lbl.rectTransform.offsetMin = Vector2.zero;
            lbl.rectTransform.offsetMax = Vector2.zero;

            var (btn, btnTxt) = CreateRoundedButton(row.transform, "ToggleBtn", btnStr, a.roundedRect, a.fontBold, 30, AccentGreen, Color.white);
            var rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.56f, 0.14f);
            rt.anchorMax = new Vector2(0.96f, 0.86f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            return (lbl, btn, btnTxt, btn.GetComponent<Image>());
        }

        // ==================== UI BUILDER HELPERS ====================

        private static Camera CreateCamera(Color bgColor)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, 0f, -10f);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.backgroundColor = bgColor;
            cam.clearFlags = CameraClearFlags.SolidColor;
            go.AddComponent<AudioListener>();
            return cam;
        }

        private static void CreateEventSystem()
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();
        }

        private static Canvas CreateCanvas(string name)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static RectTransform CreateSafeArea(Transform parent)
        {
            var go = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaFitter));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            StretchFull(rt);
            return rt;
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static Image CreatePanel(Transform parent, string name, Color color, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.sprite = sprite;
            return img;
        }

        private static Image CreateRoundedPanel(Transform parent, string name, Color color, Sprite roundedRect)
        {
            var img = CreatePanel(parent, name, color, roundedRect);
            img.type = Image.Type.Sliced;
            return img;
        }

        private static Image CreateImage(Transform parent, string name, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = Color.white;
            return img;
        }

        private static Text CreateText(Transform parent, string name, string content, Font font, int size, Color color, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            txt.text = content;
            txt.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = size;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private static (Button btn, Text txt) CreateRoundedButton(Transform parent, string name, string label, Sprite roundedRect, Font font, int fontSize, Color bgColor, Color textColor)
        {
            var img = CreateRoundedPanel(parent, name, bgColor, roundedRect);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            var txt = CreateText(img.transform, "Label", label, font, fontSize, textColor, TextAnchor.MiddleCenter);
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 18;
            txt.resizeTextMaxSize = fontSize;
            txt.rectTransform.anchorMin = new Vector2(0.06f, 0.08f);
            txt.rectTransform.anchorMax = new Vector2(0.94f, 0.92f);
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;

            return (btn, txt);
        }

        private static Button CreateIconButton(Transform parent, string name, Sprite bgSprite, Sprite iconSprite, Color bgColor, float size)
        {
            var img = CreatePanel(parent, name, bgColor, bgSprite);
            img.type = bgSprite != null && bgSprite.border.sqrMagnitude > 0.1f ? Image.Type.Sliced : Image.Type.Simple;
            img.rectTransform.sizeDelta = new Vector2(size, size);

            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            var icon = CreateImage(img.transform, "Icon", iconSprite);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.rectTransform.anchorMin = new Vector2(0.16f, 0.16f);
            icon.rectTransform.anchorMax = new Vector2(0.84f, 0.84f);
            icon.rectTransform.offsetMin = Vector2.zero;
            icon.rectTransform.offsetMax = Vector2.zero;

            return btn;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void AddLayoutHeight(GameObject go, float height)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
        }
    }
}
#endif
