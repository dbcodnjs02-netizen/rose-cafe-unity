using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace RoseCafe.Editor
{
    /// <summary>
    /// Blender에서 내보낸 모델(Data/SceneLayout.json)로 재질, 프리팹, 데이터, 씬을 만든다.
    /// 이미 있는 에셋은 같은 파일에 덮어써 GUID가 유지된다. 손으로 고친 프리팹과 씬도 덮어쓰므로 처음 세팅이나 배경 교체 때만 쓴다.
    /// </summary>
    public static class ProjectBuilder
    {
        public const string Root = "Assets/RoseCafe/";
        const string ScenePath = Root + "Scenes/Main.unity";
        static Layout layout;
        static Material palette, water, glints, overlay;

        [System.Serializable] class Layout { public CameraInfo camera; public Item[] shops; public Item[] props; public Item[] korea; public Piece[] pieces; }
        [System.Serializable] class CameraInfo { public float elevation, azimuth; }
        [System.Serializable] class Item { public string id; public float[] pos; public float yaw; public Vector3 Position => new Vector3(pos[0], pos[1], pos[2]); }
        [System.Serializable] class Piece { public string id, folder; }

        [MenuItem("Rose Cafe/처음부터 다시 만들기 (프리팹·씬 덮어쓰기)")]
        static void BuildFromMenu()
        {
            if (EditorUtility.DisplayDialog("Rose Cafe", "프리팹, 데이터, Main 씬을 처음 상태로 덮어씁니다. 직접 고친 내용은 사라집니다.", "다시 만들기", "취소")) BuildAll();
        }

        [MenuItem("Rose Cafe/세이브 지우기")]
        static void DeleteSave() { new SaveService().Delete(); Debug.Log("세이브를 지웠습니다: " + SaveService.DefaultPath); }

        public static void BuildAll()
        {
            layout = JsonUtility.FromJson<Layout>(File.ReadAllText(Root + "Data/SceneLayout.json"));
            foreach (var d in new[] { "Prefabs/Shops", "Prefabs/Props", "Prefabs/Korea", "Prefabs/Cafe", "Prefabs/Environment", "Prefabs/Furniture", "Prefabs/Blocks", "Prefabs/UI", "Prefabs/Characters", "Data/Furniture", "Data/Shops", "Settings", "UI/Icons" })
                Directory.CreateDirectory(Root + d);
            AssetDatabase.Refresh();
            ImportSettings();
            PipelineSettings();
            Materials();
            var shops = BuildShops();
            BuildSimple("Props", layout.props.Select(p => p.id).Distinct());
            BuildSimple("Korea", layout.korea.Select(p => p.id).Distinct());
            foreach (var g in layout.pieces.GroupBy(p => p.folder)) BuildSimple(g.Key, g.Select(p => p.id));
            var furniture = BuildFurniture();
            var block = BuildBlock(shops);
            var catalog = BuildCatalog(shops, furniture, block);
            var pip = CharacterBuilder.BuildPip();
            var rabbits = AnimalBuilder.BuildRabbits();
            RegularDataBuilder.Build(catalog, AnimalBuilder.BuildRegulars());
            DrinkBuilder.Build(catalog);
            var hud = HudBuilder.Build();
            BuildScene(catalog, block, hud, pip, rabbits);
            PlayerConfig();
            AssetDatabase.SaveAssets();
            Debug.Log("[RoseCafe] 프로젝트 구성 완료");
        }

        // ------------------------------------------------------------ 가져오기 설정
        static void ImportSettings()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Root + "Models" }))
            {
                if (CharacterBuilder.IsCharacterModel(AssetDatabase.GUIDToAssetPath(guid))) continue; // 캐릭터는 동작이 있어 따로 가져온다
                var m = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                m.materialImportMode = ModelImporterMaterialImportMode.None;
                m.importAnimation = m.importCameras = m.importLights = m.importBlendShapes = false;
                m.animationType = ModelImporterAnimationType.None;
                m.importNormals = ModelImporterNormals.Import;
                m.importTangents = ModelImporterTangents.None;
                m.meshCompression = ModelImporterMeshCompression.Off; // 팔레트 UV가 어긋나지 않게
                m.isReadable = false;
                m.SaveAndReimport();
            }
            var t = (TextureImporter)AssetImporter.GetAtPath(Root + "Textures/Palette.png");
            t.filterMode = FilterMode.Point; t.mipmapEnabled = false; t.wrapMode = TextureWrapMode.Clamp;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.SaveAndReimport();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "UI/Sprites" })) SpriteImport(AssetDatabase.GUIDToAssetPath(guid));
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "UI/Story" })) StoryImport(AssetDatabase.GUIDToAssetPath(guid));
        }

        internal static void SpriteImport(string path)
        {
            var s = (TextureImporter)AssetImporter.GetAtPath(path);
            s.textureType = TextureImporterType.Sprite; s.spriteImportMode = SpriteImportMode.Single; s.mipmapEnabled = true; s.alphaIsTransparency = true;
            if (path.EndsWith("/Round.png")) s.spriteBorder = new Vector4(42, 42, 42, 42);
            s.SaveAndReimport();
        }

        /// <summary>책 속 그림: 화면에 크게 쓰므로 밉맵 없이, 휴대폰에서도 2048 이하</summary>
        static void StoryImport(string path)
        {
            var s = (TextureImporter)AssetImporter.GetAtPath(path);
            s.textureType = TextureImporterType.Sprite; s.spriteImportMode = SpriteImportMode.Single; s.mipmapEnabled = false; s.alphaIsTransparency = true;
            s.filterMode = FilterMode.Bilinear; s.maxTextureSize = 2048; s.npotScale = TextureImporterNPOTScale.None;
            s.spritePivot = new Vector2(.5f, 0); s.textureCompression = TextureImporterCompression.CompressedHQ;
            s.SaveAndReimport();
        }

        static StoryArt BuildStoryArt()
        {
            var art = Asset<StoryArt>("Data/Books/StoryArt.asset");
            art.backgrounds.Clear(); art.cast.Clear();
            foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { Root + "UI/Story" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var name = System.IO.Path.GetFileNameWithoutExtension(path);
                var e = new StoryArt.Entry { sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path) };
                if (name.StartsWith("bg_")) { e.id = name.Substring(3); art.backgrounds.Add(e); }
                else if (name.StartsWith("cast_")) { e.id = name.Substring(5); art.cast.Add(e); }
            }
            art.backgrounds.Sort((a, b) => string.CompareOrdinal(a.id, b.id)); art.cast.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            return art;
        }

        internal static T Asset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(Root + path);
            if (!a) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, Root + path); }
            EditorUtility.SetDirty(a);
            return a;
        }

        // ------------------------------------------------------------ URP
        static void PipelineSettings()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Root + "Settings/MobileRenderer.asset");
            if (!renderer)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                AssetDatabase.CreateAsset(renderer, Root + "Settings/MobileRenderer.asset");
            }
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Root + "Settings/MobileURP.asset");
            if (!urp) { urp = UniversalRenderPipelineAsset.Create(renderer); AssetDatabase.CreateAsset(urp, Root + "Settings/MobileURP.asset"); }
            urp.supportsHDR = false;
            urp.msaaSampleCount = 4;
            urp.renderScale = 1f;
            urp.supportsCameraDepthTexture = false;
            urp.supportsCameraOpaqueTexture = false;
            urp.shadowDistance = 85f;
            urp.shadowCascadeCount = 1;
            urp.mainLightShadowmapResolution = 2048;
            urp.useSRPBatcher = true;
            var so = new SerializedObject(urp);
            so.FindProperty("m_SoftShadowsSupported").boolValue = true;
            so.FindProperty("m_SoftShadowQuality").intValue = (int)SoftShadowQuality.Medium;
            so.FindProperty("m_AdditionalLightsRenderingMode").intValue = (int)LightRenderingMode.Disabled;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urp);
            GraphicsSettings.defaultRenderPipeline = urp;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = urp; QualitySettings.vSyncCount = 0; }
            QualitySettings.SetQualityLevel(current, false);
        }

        static Material Mat(string name, string shader)
        {
            var path = Root + "Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find(shader);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Materials()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/Palette.png");
            palette = Mat("Palette", "Universal Render Pipeline/Simple Lit");
            palette.SetTexture("_BaseMap", tex);
            palette.SetColor("_BaseColor", Color.white);
            palette.SetFloat("_SpecularHighlights", 0); palette.SetFloat("_Smoothness", 0);
            palette.SetColor("_SpecColor", Color.black);
            palette.DisableKeyword("_SPECGLOSSMAP"); palette.DisableKeyword("_SPECULAR_COLOR");
            palette.enableInstancing = true;
            water = Mat("River", "RoseCafe/River Water"); water.SetTexture("_BaseMap", tex);
            glints = Mat("RiverGlints", "RoseCafe/River Water"); glints.SetTexture("_BaseMap", tex); glints.SetFloat("_Strength", 0); glints.SetFloat("_Bob", .018f);
            overlay = Mat("GridOverlay", "RoseCafe/Grid Overlay");
        }

        // ------------------------------------------------------------ 프리팹
        static GameObject Model(string folder, string name, Transform parent, bool still = true)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}Models/{folder}/{name}.fbx");
            if (!asset) throw new FileNotFoundException($"모델이 없습니다: {folder}/{name}");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.name = "Model";
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterial = name == "Env_Water" ? water : name == "Env_WaterGlints" || r.name == "Swells" ? glints : palette;
                bool flat = name.StartsWith("Env_Water") || r.name == "Swells";
                r.shadowCastingMode = flat ? ShadowCastingMode.Off : ShadowCastingMode.On;
                r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            if (still) foreach (var t in go.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        internal static GameObject SavePrefab(GameObject go, string path)
        {
            var p = PrefabUtility.SaveAsPrefabAsset(go, Root + "Prefabs/" + path + ".prefab");
            Object.DestroyImmediate(go);
            return p;
        }

        static void BuildSimple(string folder, IEnumerable<string> ids)
        {
            foreach (var id in ids) { var go = new GameObject(id); Model(folder, id, go.transform, id != "Yacht"); SavePrefab(go, folder + "/" + id); }
        }

        static GameObject LoadPrefab(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/" + path + ".prefab");

        static List<ShopDefinition> BuildShops()
        {
            var names = new Dictionary<string, string> { ["Bistro"] = "레스토랑", ["Florist"] = "꽃집", ["Gelateria"] = "아이스크림 가게", ["CoffeeShop"] = "커피숍" };
            var list = new List<ShopDefinition>();
            foreach (var s in layout.shops)
            {
                var go = new GameObject("Shop_" + s.id);
                Model("Shops", "Shop_" + s.id, go.transform);
                var d = Asset<ShopDefinition>($"Data/Shops/{s.id}.asset");
                d.id = s.id.ToLowerInvariant(); d.displayName = names[s.id];
                d.prefab = SavePrefab(go, "Shops/Shop_" + s.id);
                list.Add(d);
            }
            return list;
        }

        static List<FurnitureDefinition> BuildFurniture()
        {
            // id, 모델, 이름, 종류, 칸, 처음 개수, 가격, 열리는 레벨, 그때 가질 수 있는 수, 레벨마다 늘어나는 수, 최대
            var rows = new[] {
                ("table", "Furn_Table", "테이블", FurnitureCategory.Table, new Vector2Int(1, 1), 0, 120, 2, 1, 1, 4),
                ("chair", "Furn_Chair", "의자", FurnitureCategory.Seat, new Vector2Int(1, 1), 2, 60, 1, 2, 1, 7),
                ("counter", "Furn_Counter", "카운터", FurnitureCategory.Counter, new Vector2Int(3, 1), 1, 300, 1, 1, 0, 1),
                ("coffee_machine", "Furn_CoffeeMachine", "커피머신", FurnitureCategory.Machine, new Vector2Int(1, 1), 1, 450, 1, 1, 0, 1),
            };
            var list = new List<FurnitureDefinition>();
            foreach (var (id, model, title, category, size, stock, price, open, limit, grow, max) in rows)
            {
                var go = new GameObject(model);
                go.AddComponent<PlacedFurniture>();
                Model("Furniture", model, go.transform, false);
                var d = Asset<FurnitureDefinition>($"Data/Furniture/{id}.asset");
                d.id = id; d.displayName = title; d.category = category; d.size = size; d.startingStock = stock; d.price = price; d.needsAccess = true;
                d.unlockLevel = open; d.baseLimit = limit; d.limitPerLevel = grow; d.maxOwned = max;
                d.prefab = SavePrefab(go, "Furniture/" + model);
                d.icon = RenderIcon(d.prefab, id);
                list.Add(d);
            }
            return list;
        }

        /// <summary>게임과 같은 각도로 가구 아이콘을 찍는다.</summary>
        internal static Sprite RenderIcon(GameObject prefab, string id)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var path = $"{Root}UI/Icons/{id}.png";
            var rt = new RenderTexture(256, 256, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            try
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var all = go.GetComponentsInChildren<Renderer>(); var b = all[0].bounds; foreach (var r in all) b.Encapsulate(r.bounds);
                var light = new GameObject("Light").AddComponent<Light>(); SceneManager.MoveGameObjectToScene(light.gameObject, scene);
                light.type = LightType.Directional; light.intensity = 1.25f; light.transform.rotation = Quaternion.Euler(48, -18, 0);
                var cam = new GameObject("Cam").AddComponent<Camera>(); SceneManager.MoveGameObjectToScene(cam.gameObject, scene);
                cam.scene = scene; cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear;
                cam.transform.rotation = Quaternion.Euler(32, -45, 0);
                cam.transform.position = b.center - cam.transform.forward * 10; cam.orthographicSize = b.extents.magnitude * .92f;
                cam.targetTexture = rt; cam.Render();
                var old = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(256, 256, TextureFormat.RGBA32, false); tex.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
                RenderTexture.active = old;
                File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); rt.Release(); Object.DestroyImmediate(rt); }
            AssetDatabase.ImportAsset(path); SpriteImport(path);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static GameObject Put(string prefab, Transform parent, Vector3 pos, float yaw = 0)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(LoadPrefab(prefab), parent);
            go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return go;
        }

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); return t;
        }

        static MapBlockDefinition BuildBlock(List<ShopDefinition> shops)
        {
            var root = new GameObject("Block_Riverside");
            var block = root.AddComponent<MapBlock>();
            var ground = Group("Ground", root.transform);
            foreach (var p in layout.pieces.Where(p => p.folder == "Environment")) Put("Environment/" + p.id, ground, Vector3.zero);
            var lots = Group("Building Lots", root.transform);
            for (int i = 0; i < layout.shops.Length; i++)
            {
                var lot = Group("Lot_" + (i + 1), lots).gameObject.AddComponent<BuildingLot>();
                lot.transform.localPosition = layout.shops[i].Position;
                lot.transform.localRotation = Quaternion.Euler(0, layout.shops[i].yaw, 0);
                lot.SetShop(shops[i]);
            }
            var props = Group("Props", root.transform);
            foreach (var p in layout.props) Put("Props/" + p.id, props, p.Position, p.yaw);
            // 한국 도시 소품과 뒷골목. 이 묶음을 끄면 원래 유럽풍 배경만 남는다
            var korea = Group("Korean City", root.transform);
            foreach (var p in layout.korea) Put("Korea/" + p.id, korea, p.Position, p.yaw);
            block.CollectLots();
            var d = Asset<MapBlockDefinition>("Data/Block_Riverside.asset");
            d.id = "riverside"; d.coordinate = Vector2Int.zero; d.unlockedAtStart = true;
            d.cameraBounds = Rect.MinMaxRect(-9f, -10f, 17f, 9f);
            d.prefab = SavePrefab(root, "Blocks/Block_Riverside");
            return d;
        }

        /// <summary>Data/Books/*.json (Tools/export_books.cjs가 북카페 타이쿤에서 옮긴 것)을 BookDefinition 에셋으로 만든다</summary>
        static List<BookDefinition> BuildBooks()
        {
            var books = new List<BookDefinition>();
            foreach (var id in new[] { "unsu", "oz", "alice", "pride", "holmes", "frank", "socrates" })
            {
                var json = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + $"Data/Books/{id}.json");
                if (!json) throw new System.Exception($"책 데이터 없음: {id}.json");
                var b = Asset<BookDefinition>($"Data/Books/{id}.asset");
                JsonUtility.FromJsonOverwrite(json.text, b);
                b.name = id;
                books.Add(b);
            }
            return books;
        }

        static GameCatalog BuildCatalog(List<ShopDefinition> shops, List<FurnitureDefinition> furniture, MapBlockDefinition block)
        {
            var shell = new GameObject("Cafe_13py");
            foreach (var p in layout.pieces.Where(p => p.folder == "Cafe")) Put("Cafe/" + p.id, shell.transform, Vector3.zero);
            var l = Asset<CafeLayoutDefinition>("Data/Cafe_13py.asset");
            l.shellPrefab = SavePrefab(shell, "Cafe/Cafe_13py");
            l.id = "cafe_13py"; l.level = 1; l.areaPyeong = 13; l.cellSize = .68f;
            l.origin = new Vector3(.05218f, 0, -6.17218f); // 바닥 6.904 x 6.224m에서 테두리 5.2cm를 뺀 곳
            l.zones = new List<ZoneRect> {
                new ZoneRect(GridZone.Terrace, 0, -3, 13, 12),
                new ZoneRect(GridZone.Wall, -1, 0, 1, 10), new ZoneRect(GridZone.Wall, 0, 9, 11, 1),
                new ZoneRect(GridZone.Stairs, 1, 10, 12, 2), new ZoneRect(GridZone.Stairs, 12, 4, 2, 2),
                new ZoneRect(GridZone.Floor, 0, 0, 10, 9), new ZoneRect(GridZone.Entrance, 9, 4, 1, 2) };
            var start = Asset<PlayerStartData>("Data/PlayerStart.asset");
            var c = Asset<GameCatalog>("Data/GameCatalog.asset");
            c.playerStart = start; c.layouts = new List<CafeLayoutDefinition> { l }; c.furniture = furniture; c.shops = shops; c.books = BuildBooks(); c.storyArt = BuildStoryArt();
            c.blocks = new List<MapBlockDefinition> { block };
            return c;
        }

        // ------------------------------------------------------------ 씬
        public static void Set(Object target, params (string name, object value)[] fields)
        {
            var so = new SerializedObject(target);
            foreach (var (name, value) in fields)
            {
                var p = so.FindProperty(name);
                if (p == null) throw new System.Exception($"{target.GetType().Name}.{name} 없음");
                switch (value)
                {
                    case Object o: p.objectReferenceValue = o; break;
                    case float f: p.floatValue = f; break;
                    case Vector3 v: p.vector3Value = v; break;
                    case Rect r: p.rectValue = r; break;
                    default: throw new System.Exception("지원하지 않는 값: " + name);
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildScene(GameCatalog catalog, MapBlockDefinition blockDefinition, GameObject hudPrefab, GameObject pip, List<GameObject> rabbits)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // 배경
            var worldGo = new GameObject("World");
            var world = worldGo.AddComponent<WorldMap>();
            var block = (GameObject)PrefabUtility.InstantiatePrefab(blockDefinition.prefab, worldGo.transform);
            Set(world, ("homeDefinition", blockDefinition), ("homeBlock", block.GetComponent<MapBlock>()));
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(worldGo.transform);
            sun.type = LightType.Directional; sun.color = new Color(1f, .955f, .87f); sun.intensity = 1.12f;
            sun.shadows = LightShadows.Soft; sun.shadowStrength = .42f; sun.shadowBias = .04f; sun.shadowNormalBias = .4f;
            sun.transform.rotation = Quaternion.Euler(50f, -78f, 0);
            RenderSettings.sun = sun;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.66f, .70f, .74f);
            RenderSettings.ambientEquatorColor = new Color(.60f, .58f, .56f);
            RenderSettings.ambientGroundColor = new Color(.48f, .43f, .39f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.fog = false;

            // 매장
            var cafe = new GameObject("Player Cafe");
            var shell = Group("Shell", cafe.transform);
            PrefabUtility.InstantiatePrefab(catalog.layouts[0].shellPrefab, shell);
            var furnitureRoot = Group("Furniture", cafe.transform);
            var room = cafe.AddComponent<CafeRoom>();
            Set(room, ("furnitureRoot", furnitureRoot), ("shellRoot", shell));
            var viewGo = Group("Grid View", cafe.transform).gameObject;
            var view = viewGo.AddComponent<GridView>();
            Set(view, ("gridMesh", OverlayMesh("Cells", viewGo.transform, 0)), ("footprintMesh", OverlayMesh("Footprint", viewGo.transform, 1)));

            // 카메라와 조작
            var systems = new GameObject("Systems");
            var pointer = systems.AddComponent<PointerInput>();
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.925f, .90f, .845f);
            cam.nearClipPlane = .3f; cam.farClipPlane = 100f; cam.allowHDR = false;
            camGo.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = false; data.renderShadows = true;
            var rig = camGo.AddComponent<IsoCameraController>();
            Set(rig, ("cam", cam), ("pointer", pointer), ("elevation", layout.camera.elevation), ("azimuth", layout.camera.azimuth), ("bounds", blockDefinition.cameraBounds));
            rig.ResetView();

            var decorate = systems.AddComponent<DecorateController>();
            Set(decorate, ("room", room), ("view", view), ("cameraRig", rig), ("pointer", pointer));
            var hud = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
            var events = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            var (avatar, studio, customers) = CharacterBuilder.PlaceInScene(pip, rabbits, room, decorate);
            var root = systems.AddComponent<GameRoot>();
            Set(root, ("catalog", catalog), ("room", room), ("world", world), ("cameraRig", rig), ("decorate", decorate), ("hud", hud.GetComponent<HudView>()),
                ("avatar", avatar), ("studio", studio), ("customers", customers));

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static MeshFilter OverlayMesh(string name, Transform parent, int order)
        {
            var go = Group(name, parent).gameObject;
            var f = go.AddComponent<MeshFilter>(); var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = overlay; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.sortingOrder = order;
            go.SetActive(false);
            return f;
        }

        static void PlayerConfig()
        {
            PlayerSettings.companyName = "RoseCafe"; PlayerSettings.productName = "Rose Cafe";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.rosecafe.game");
            PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.resizableWindow = true;
            // 새 Input System만 사용
            var ps = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
            var handler = ps.FindProperty("activeInputHandler");
            if (handler != null && handler.intValue != 1) { handler.intValue = 1; ps.ApplyModifiedPropertiesWithoutUndo(); }
        }
    }
}
