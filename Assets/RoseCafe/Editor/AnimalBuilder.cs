using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace RoseCafe.Editor
{
    /// <summary>
    /// 동물 손님의 프리팹을 만든다. Customer_Base(몸 스크립트, 바닥 피벗, 말풍선 자리)를 모두가 이어받는다.
    /// 토끼: Rabbit.fbx 하나에 털 재질만 다른 변형 셋. 단골: 동물마다 FBX 하나, Animator는 토끼 것에 클립만 바꿔 끼운다(Override).
    /// FBX는 Tools/rabbit_rig.py와 Tools/regular_rig.py가 만든다.
    /// </summary>
    static class AnimalBuilder
    {
        const string Chars = ProjectBuilder.Root + "Models/Characters/", Dir = Chars + "Rabbit/", RegularDir = Chars + "Regulars/", Prefabs = ProjectBuilder.Root + "Prefabs/Characters/";
        public static readonly string[] Names = { "Chestnut", "Pebble", "Vanilla" };
        public static readonly string[] Regulars = { "Bear", "Cat", "Fox", "Wolf", "Puppy" };
        static readonly string[] Loops = { "Idle", "Walk", "Wait", "Sit" }, Acts = { "Order", "Happy", "Leave", "Disappointed" };
        /// <summary>
        /// 토끼의 귀 끝까지의 키 (m). 손님 크기 1.25를 곱하면 1.13m, 폭 0.64m로 매장 한 칸(0.68m)에 들어간다.
        /// 단골은 같은 배율을 써서 몸통과 팔다리가 토끼와 같은 크기가 된다 (볼털이 칸보다 넓은 캐릭터만 조금 줄인다).
        /// </summary>
        public const float Height = .9f;

        /// <summary>털 부분의 폭 한도 (m). 손님 크기 1.25를 곱하면 0.675m: 나란히 서도 옆 손님과 닿지 않는다.</summary>
        const float MaxWidth = .54f;
        static float Width(SkinnedMeshRenderer skin)
        {
            var mesh = new Mesh(); skin.BakeMesh(mesh, true);
            var v = mesh.vertices; var xs = mesh.GetIndices(0).Select(i => skin.transform.TransformPoint(v[i]).x).ToList();
            Object.DestroyImmediate(mesh);
            return xs.Max() - xs.Min();
        }

        [System.Serializable] class Info { public float height, walk_units_per_second; public bool whiskers; }
        static Info Read(string path) => JsonUtility.FromJson<Info>(File.ReadAllText(path));
        static float Scale => Height / Read(Dir + "Rabbit.json").height;
        static AnimatorController shared;
        static Dictionary<string, AnimationClip> sharedClips;

        static GameObject BuildBase()
        {
            var root = new GameObject("Customer_Base");
            var pivot = new GameObject("Pivot").transform; pivot.SetParent(root.transform, false);
            var anchor = new GameObject("UI Anchor").transform; anchor.SetParent(pivot, false);
            var body = root.AddComponent<AnimalBody>();
            ProjectBuilder.Set(body, ("model", pivot), ("uiAnchor", anchor));
            var p = PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "Customer_Base.prefab");
            Object.DestroyImmediate(root);
            return p;
        }

        public static List<GameObject> BuildRabbits()
        {
            var basePrefab = BuildBase();
            Directory.CreateDirectory(Dir + "Materials");
            var coats = Names.Select(n => Material(Dir, "Rabbit_" + n, Texture(Dir + "Rabbit_" + n + ".png"), Color.white)).ToList();
            var whiskers = Material(Dir, "Rabbit_Whiskers", null, new Color(.14f, .10f, .095f));
            sharedClips = Import(Dir + "Rabbit.fbx", ("RabbitCoat", coats[0]), ("RabbitWhiskers", whiskers));
            shared = Controller(sharedClips);
            var rabbit = Body(basePrefab, "Rabbit_Base", Dir + "Rabbit.fbx", Read(Dir + "Rabbit.json"), sharedClips, shared, Vector2.zero);

            var list = new List<GameObject>();
            for (int i = 0; i < Names.Length; i++)
            {
                var v = (GameObject)PrefabUtility.InstantiatePrefab(rabbit);
                v.name = "Rabbit_" + Names[i];
                v.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials = new[] { coats[i], whiskers };
                list.Add(PrefabUtility.SaveAsPrefabAsset(v, Prefabs + v.name + ".prefab"));
                Object.DestroyImmediate(v);
            }
            return list;
        }

        /// <summary>단골 프리팹 (BuildRabbits 다음에 부른다)</summary>
        public static Dictionary<string, GameObject> BuildRegulars()
        {
            Directory.CreateDirectory(RegularDir + "Materials");
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Customer_Base.prefab");
            var whiskers = AssetDatabase.LoadAssetAtPath<Material>(Dir + "Materials/Rabbit_Whiskers.mat");
            var made = new Dictionary<string, GameObject>();
            foreach (var n in Regulars)
            {
                var info = Read(RegularDir + n + ".json"); var fbx = RegularDir + n + ".fbx";
                var coat = Material(RegularDir, "Regular_" + n, Texture(RegularDir + n + ".png"), Color.white);
                var clips = info.whiskers ? Import(fbx, ("RegularCoat", coat), ("RegularWhiskers", whiskers)) : Import(fbx, ("RegularCoat", coat));
                var over = new AnimatorOverrideController(shared) { name = n };
                over.ApplyOverrides(sharedClips.Select(kv => new KeyValuePair<AnimationClip, AnimationClip>(kv.Value, clips[kv.Key])).ToList());
                var path = RegularDir + n + ".overrideController";
                AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(over, path);
                made[n] = Body(basePrefab, "Customer_" + n, fbx, info, clips, over, new Vector2(4.5f, 8));
            }
            return made;
        }

        static Dictionary<string, AnimationClip> Import(string fbx, params (string name, Material mat)[] mats)
        {
            var m = (ModelImporter)AssetImporter.GetAtPath(fbx);
            m.animationType = ModelImporterAnimationType.Generic; m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            m.importAnimation = true; m.importBlendShapes = m.importCameras = m.importLights = false;
            m.importNormals = ModelImporterNormals.Import; // 면마다 각진 원본 노멀 그대로
            m.importTangents = ModelImporterTangents.None;
            m.meshCompression = ModelImporterMeshCompression.Off; m.isReadable = false; m.optimizeGameObjects = false;
            m.animationCompression = ModelImporterAnimationCompression.Optimal;
            m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (var (name, mat) in mats) m.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), mat);
            m.SaveAndReimport();
            var takes = m.defaultClipAnimations;
            foreach (var c in takes) { c.name = c.takeName.Split('|').Last(); c.loopTime = Loops.Contains(c.name); }
            m.clipAnimations = takes;
            m.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToDictionary(c => c.name);
        }

        /// <summary>Customer_Base를 이어받아 모델, 동작, 말풍선 자리를 채운 프리팹</summary>
        static GameObject Body(GameObject basePrefab, string name, string fbx, Info info, Dictionary<string, AnimationClip> clips, RuntimeAnimatorController ctrl, Vector2 traitEvery)
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab); root.name = name;
            var pivot = root.transform.Find("Pivot");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            model.name = "Model";
            // 피벗: 두 발 사이의 바닥. 원본의 z=0이 발바닥이고 앞(-Y)이 Unity의 +Z가 된다.
            model.transform.SetParent(pivot, false);
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            float k = Scale * Mathf.Min(1, MaxWidth / (Width(skin) * Scale)); // 비율은 그대로, 칸보다 넓으면 전체를 고르게 줄인다
            model.transform.localScale *= k;
            pivot.Find("UI Anchor").localPosition = Vector3.up * (info.height * k + .03f);
            skin.updateWhenOffscreen = false; skin.lightProbeUsage = LightProbeUsage.Off; skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
            skin.shadowCastingMode = ShadowCastingMode.On; skin.skinnedMotionVectors = false; skin.quality = SkinQuality.Bone2;
            if ((Bone(model, "Foot.L").position + Bone(model, "Foot.R").position).z < 0) model.transform.localRotation = Quaternion.Euler(0, 180, 0) * model.transform.localRotation;
            var anim = model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
            // 이동은 Customer가 하므로 Root Motion은 끈다
            anim.runtimeAnimatorController = ctrl; anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            var body = root.GetComponent<AnimalBody>();
            ProjectBuilder.Set(body, ("animator", anim), ("body", skin), ("walkSpeed", info.walk_units_per_second * k));
            var so = new SerializedObject(body);
            so.FindProperty("traitEvery").vector2Value = traitEvery;
            var secs = so.FindProperty("actSeconds"); secs.arraySize = Acts.Length;
            for (int i = 0; i < Acts.Length; i++) secs.GetArrayElementAtIndex(i).floatValue = clips[Acts[i]].length;
            so.ApplyModifiedPropertiesWithoutUndo();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Prefabs + name + ".prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>도감과 추천 창에 쓰는 프로필: 모두 같은 각도, 같은 빛, 같은 배율로 찍는다. 그림자(실루엣)도 같이 만든다.</summary>
        public static (Sprite face, Sprite silhouette) Profile(GameObject prefab, string id)
        {
            const int n = 512;
            var scene = EditorSceneManager.NewPreviewScene();
            var rt = new RenderTexture(n, n, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            string face = $"{ProjectBuilder.Root}UI/Icons/Regular_{id}.png", dark = $"{ProjectBuilder.Root}UI/Icons/Regular_{id}_Silhouette.png";
            try
            {
                PrefabUtility.InstantiatePrefab(prefab, scene);
                void Lamp(float power, Vector3 angles) { var l = new GameObject("Light").AddComponent<Light>(); SceneManager.MoveGameObjectToScene(l.gameObject, scene); l.type = LightType.Directional; l.intensity = power; l.transform.rotation = Quaternion.Euler(angles); }
                Lamp(1.0f, new Vector3(38, 150, 0)); Lamp(.45f, new Vector3(15, 215, 0));
                var cam = new GameObject("Cam").AddComponent<Camera>(); SceneManager.MoveGameObjectToScene(cam.gameObject, scene);
                cam.scene = scene; cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear;
                cam.transform.rotation = Quaternion.Euler(6, 205, 0);
                cam.transform.position = new Vector3(0, .44f, 0) - cam.transform.forward * 10; cam.orthographicSize = .47f;
                cam.targetTexture = rt; cam.Render();
                var old = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false); tex.ReadPixels(new Rect(0, 0, n, n), 0, 0); RenderTexture.active = old;
                File.WriteAllBytes(face, tex.EncodeToPNG());
                var px = tex.GetPixels32();
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(150, 122, 106, px[i].a);
                tex.SetPixels32(px); File.WriteAllBytes(dark, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); rt.Release(); Object.DestroyImmediate(rt); }
            foreach (var p in new[] { face, dark }) { AssetDatabase.ImportAsset(p); ProjectBuilder.SpriteImport(p); }
            return (AssetDatabase.LoadAssetAtPath<Sprite>(face), AssetDatabase.LoadAssetAtPath<Sprite>(dark));
        }

        static Transform Bone(GameObject go, string name) => go.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

        static AnimatorController Controller(Dictionary<string, AnimationClip> clips)
        {
            var path = Dir + "Rabbit.controller";
            AssetDatabase.DeleteAsset(path);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            foreach (var b in new[] { "Walking", "Waiting", "Sitting" }) ctrl.AddParameter(b, AnimatorControllerParameterType.Bool);
            var sm = ctrl.layers[0].stateMachine;
            var states = new Dictionary<string, AnimatorState>();
            foreach (var n in new[] { "Idle", "Walk", "Wait", "Sit" }) { states[n] = sm.AddState(n); states[n].motion = clips[n]; }
            sm.defaultState = states["Idle"];
            // 앉기 > 걷기 > 기다리기 > Idle
            var when = new Dictionary<string, (string, bool)[]> {
                ["Sit"] = new[] { ("Sitting", true) }, ["Walk"] = new[] { ("Sitting", false), ("Walking", true) },
                ["Wait"] = new[] { ("Sitting", false), ("Walking", false), ("Waiting", true) }, ["Idle"] = new[] { ("Sitting", false), ("Walking", false), ("Waiting", false) } };
            foreach (var from in states) foreach (var to in states)
            {
                if (from.Key == to.Key) continue;
                var t = from.Value.AddTransition(to.Value); t.hasExitTime = false; t.duration = .14f;
                foreach (var (p, on) in when[to.Key]) t.AddCondition(on ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, p);
            }
            // Trait(고유 동작)은 단골만 클립이 있다. 토끼에는 재생하지 않지만 자리를 채워 둔다.
            clips["Trait"] = clips.TryGetValue("Trait", out var own) ? own : TraitSlot();
            foreach (var n in Acts.Append("Trait"))
            {
                ctrl.AddParameter(n, AnimatorControllerParameterType.Trigger);
                var s = sm.AddState(n); s.motion = clips[n];
                var go = sm.AddAnyStateTransition(s); go.hasExitTime = false; go.duration = .08f; go.canTransitionToSelf = false; go.AddCondition(AnimatorConditionMode.If, 0, n);
                var back = s.AddTransition(states[n == "Order" || n == "Trait" ? "Wait" : "Idle"]); back.hasExitTime = true; back.exitTime = .94f; back.hasFixedDuration = true; back.duration = .1f;
                // 고유 동작 중에 음료가 나오면 바로 움직인다
                if (n == "Trait") { var go2 = s.AddTransition(states["Walk"]); go2.hasExitTime = false; go2.duration = .14f; go2.AddCondition(AnimatorConditionMode.If, 0, "Walking"); }
            }
            return ctrl;
        }

        /// <summary>토끼 컨트롤러에서 단골의 고유 동작으로 바꿔 끼울 빈 클립</summary>
        static AnimationClip TraitSlot()
        {
            var path = Dir + "TraitSlot.anim";
            var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (!c) { c = new AnimationClip { name = "Trait" }; AssetDatabase.CreateAsset(c, path); }
            return c;
        }

        static Texture2D Texture(string path)
        {
            var t = (TextureImporter)AssetImporter.GetAtPath(path);
            // 2048 그대로 쓴다. 웹은 내려받는 크기와 메모리 때문에 1024 (화면에서 손님은 150px쯤이다)
            t.maxTextureSize = 2048; t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "WebGL", overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.Automatic, textureCompression = TextureImporterCompression.CompressedHQ });
            t.mipmapEnabled = true; t.sRGBTexture = true; t.wrapMode = TextureWrapMode.Clamp;
            t.textureCompression = TextureImporterCompression.CompressedHQ; t.isReadable = false;
            t.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Material(string dir, string name, Texture2D tex, Color color)
        {
            var path = dir + "Materials/" + name + ".mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", tex); mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", .08f); mat.SetFloat("_Metallic", 0); mat.SetFloat("_EnvironmentReflections", 0);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
