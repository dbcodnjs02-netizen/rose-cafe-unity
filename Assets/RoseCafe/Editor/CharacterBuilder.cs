using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RoseCafe.Editor
{
    /// <summary>
    /// 내 캐릭터 Pip: Tools/export_pip.py가 만든 Pip.fbx를 가져와 재질, 동작(Idle·Walk), 프리팹을 만든다.
    /// 그리고 씬에 매장 안을 걷는 캐릭터와 화면 밖 촬영장을 놓는다.
    /// </summary>
    static class CharacterBuilder
    {
        const string Dir = ProjectBuilder.Root + "Models/Characters/";
        public const float Height = .95f; // 매장 탁자와 견준 키 (m)

        [System.Serializable] class PipMat { public string name; public bool texture; public float[] color; public float roughness; }
        [System.Serializable] class PipInfo { public List<PipMat> materials; }
        [System.Serializable] class LookColor { public string name; public float[] color; }
        [System.Serializable] class PipLook { public List<LookColor> colors; }

        public static bool IsCharacterModel(string path) => path.Replace('\\', '/').Contains("/Models/Characters/");

        public static GameObject BuildPip()
        {
            var fbx = Dir + "Pip.fbx";
            var info = JsonUtility.FromJson<PipInfo>(File.ReadAllText(Dir + "Pip.json"));
            // Blender 화면 색(AgX)을 구운 아틀라스와 색 (Tools/pip_look.py). Unity는 Pip에 톤매핑을 하지 않는다.
            var shownColors = JsonUtility.FromJson<PipLook>(File.ReadAllText(Dir + "Pip_Look.json"));
            foreach (var pm in info.materials)
            {
                var shown = shownColors.colors.Find(l => l.name == pm.name);
                if (!pm.texture && shown == null) throw new System.Exception("Pip_Look.json에 색이 없다: " + pm.name);
                if (shown != null) pm.color = shown.color;
            }
            var atlasImporter = (TextureImporter)AssetImporter.GetAtPath(Dir + "Pip_Atlas_Look.png");
            atlasImporter.maxTextureSize = 2048; atlasImporter.mipmapEnabled = true; atlasImporter.sRGBTexture = true; atlasImporter.SaveAndReimport();
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "Pip_Atlas_Look.png");

            var m = (ModelImporter)AssetImporter.GetAtPath(fbx);
            m.animationType = ModelImporterAnimationType.Generic;
            m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            m.importAnimation = true; m.importBlendShapes = true; m.importCameras = m.importLights = false;
            m.importNormals = ModelImporterNormals.Import; m.meshCompression = ModelImporterMeshCompression.Off;
            m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            m.optimizeGameObjects = false;
            Directory.CreateDirectory(Dir + "Materials");
            foreach (var pm in info.materials) m.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pm.name), Material(pm, atlas));
            m.SaveAndReimport();
            var clips = m.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.loopTime = true;
                c.name = c.takeName.Contains("Idle") ? "Idle" : c.takeName.Contains("Walk") ? "Walk" : c.takeName;
            }
            m.clipAnimations = clips;
            m.SaveAndReimport();

            var all = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToList();
            var idle = all.First(c => c.name == "Idle"); var walk = all.First(c => c.name == "Walk");
            var ctrlPath = Dir + "Pip.controller";
            AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Walking", AnimatorControllerParameterType.Bool);
            var sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = idle;
            var sWalk = sm.AddState("Walk"); sWalk.motion = walk;
            sm.defaultState = sIdle;
            var go = sIdle.AddTransition(sWalk); go.hasExitTime = false; go.duration = .12f; go.AddCondition(AnimatorConditionMode.If, 0, "Walking");
            var stop = sWalk.AddTransition(sIdle); stop.hasExitTime = false; stop.duration = .15f; stop.AddCondition(AnimatorConditionMode.IfNot, 0, "Walking");

            // 프리팹: Pip(PipAppearance) > Model(FBX, 크기와 방향 맞춤)
            var root = new GameObject("Pip");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            model.name = "Model";
            model.transform.SetParent(root.transform, false);
            var anim = model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl; anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                r.updateWhenOffscreen = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                r.shadowCastingMode = ShadowCastingMode.On;
            }
            // 키를 맞추고, 얼굴(눈)이 +Z를 보게 돌린다
            var b = Bounds(model);
            model.transform.localScale *= Height / Mathf.Max(.01f, b.size.y);
            b = Bounds(model);
            var eyes = model.GetComponentsInChildren<Renderer>(true).First(r => r.name.StartsWith("E00"));
            var face = eyes.bounds.center - b.center; face.y = 0;
            model.transform.rotation = Quaternion.FromToRotation(face.normalized, Vector3.forward) * model.transform.rotation;
            b = Bounds(model);
            model.transform.position += new Vector3(-b.center.x, -b.min.y, -b.center.z);
            var look = root.AddComponent<PipAppearance>();
            ProjectBuilder.Set(look, ("animator", anim));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, ProjectBuilder.Root + "Prefabs/Characters/Pip.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static Material Material(PipMat pm, Texture2D atlas)
        {
            var safe = string.Concat(pm.name.Select(ch => char.IsLetterOrDigit(ch) ? ch : '_'));
            var path = Dir + "Materials/" + safe + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!mat) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            var c = pm.color != null && pm.color.Length >= 3 ? new Color(pm.color[0], pm.color[1], pm.color[2]) : Color.white; // 이미 sRGB 화면 색
            mat.SetColor("_BaseColor", pm.texture ? Color.white : c);
            mat.SetTexture("_BaseMap", pm.texture ? atlas : null);
            mat.SetFloat("_Smoothness", Mathf.Clamp01((1 - pm.roughness) * .55f));
            mat.SetFloat("_Metallic", 0);
            mat.SetFloat("_EnvironmentReflections", 0);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>씬: 매장을 걷는 내 캐릭터와 화면 밖 촬영장</summary>
        /// <summary>점장이 나를 때 손에 드는 컵. 음료 색은 PlayerAvatar.Carry가 바꾼다.</summary>
        static (GameObject cup, Renderer drink) Cup(Transform parent)
        {
            Material Mat(string name, Color c)
            {
                var path = ProjectBuilder.Root + "Materials/" + name + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
                m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", .2f); EditorUtility.SetDirty(m);
                return m;
            }
            Renderer Part(string name, Transform p, Vector3 pos, Vector3 size, Material mat)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>());
                g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = size;
                var r = g.GetComponent<Renderer>(); r.sharedMaterial = mat; return r;
            }
            var cup = new GameObject("Cup"); cup.transform.SetParent(parent, false); cup.transform.localPosition = new Vector3(0, .36f, .25f);
            var white = Mat("Cup", new Color(.99f, .96f, .90f));
            Part("Saucer", cup.transform, Vector3.zero, new Vector3(.19f, .006f, .19f), white);
            Part("Body", cup.transform, new Vector3(0, .05f, 0), new Vector3(.125f, .045f, .125f), white);
            var drink = Part("Drink", cup.transform, new Vector3(0, .093f, 0), new Vector3(.105f, .004f, .105f), Mat("CupDrink", Color.white));
            cup.SetActive(false);
            return (cup, drink);
        }

        public static (PlayerAvatar avatar, AvatarStudio studio, CustomerManager customers) PlaceInScene(GameObject pip, List<GameObject> rabbits, CafeRoom room, DecorateController decorate)
        {
            var avatarGo = new GameObject("Player Avatar");
            var body = (GameObject)PrefabUtility.InstantiatePrefab(pip, avatarGo.transform);
            var avatar = avatarGo.AddComponent<PlayerAvatar>();
            ProjectBuilder.Set(avatar, ("room", room), ("decorate", decorate), ("appearance", body.GetComponent<PipAppearance>()));
            var (cup, drink) = Cup(avatarGo.transform);
            ProjectBuilder.Set(avatar, ("cup", cup), ("cupDrink", drink));

            var studioGo = new GameObject("Avatar Studio");
            studioGo.transform.position = new Vector3(0, -80, 0);
            var sitter = (GameObject)PrefabUtility.InstantiatePrefab(pip, studioGo.transform);
            sitter.name = "Sitter";
            var camGo = new GameObject("Studio Camera");
            camGo.transform.SetParent(studioGo.transform, false);
            camGo.transform.localPosition = new Vector3(0, Height * .5f, 6); camGo.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = Height * .55f; cam.nearClipPlane = .1f; cam.farClipPlane = 20;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0); cam.allowHDR = false; cam.allowMSAA = true;
            cam.depth = -10; cam.enabled = false;
            var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = false; data.renderShadows = false;
            var studio = studioGo.AddComponent<AvatarStudio>();
            ProjectBuilder.Set(studio, ("model", sitter.GetComponent<PipAppearance>()), ("cam", cam));
            // 손님: 기본 손님은 토끼 셋(같은 비율), 단골은 Pip
            var customersGo = new GameObject("Customers");
            var customers = customersGo.AddComponent<CustomerManager>();
            ProjectBuilder.Set(customers, ("room", room), ("decorate", decorate), ("pipPrefab", pip));
            var so = new SerializedObject(customers); var guests = so.FindProperty("guests");
            guests.arraySize = rabbits.Count;
            for (int i = 0; i < rabbits.Count; i++)
            {
                var g = guests.GetArrayElementAtIndex(i);
                g.FindPropertyRelative("name").stringValue = AnimalBuilder.Names[i];
                g.FindPropertyRelative("prefab").objectReferenceValue = rabbits[i];
                g.FindPropertyRelative("weight").floatValue = 1;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return (avatar, studio, customers);
        }
    }
}
