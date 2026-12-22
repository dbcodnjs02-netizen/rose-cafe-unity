using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RoseCafe.Editor
{
    /// <summary>음료 여섯 가지의 작은 모형과 그림을 만든다. 모형은 점장이 나를 때 손에 들고, 그림은 주문 말풍선과 메뉴에 쓴다.</summary>
    static class DrinkBuilder
    {
        static readonly Dictionary<string, int> Levels = new Dictionary<string, int> { ["americano"] = 1, ["latte"] = 1, ["barley"] = 2, ["yuja"] = 3, ["cocoa"] = 4, ["chamomile"] = 5 };
        static Color C(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        static Material Mat(string name, Color c)
        {
            var path = ProjectBuilder.Root + "Materials/Drink_" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", .15f); EditorUtility.SetDirty(m);
            return m;
        }

        static void Part(Transform p, PrimitiveType type, Vector3 pos, Vector3 size, Material mat, Vector3 turn = default)
        {
            var g = GameObject.CreatePrimitive(type); Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = size; g.transform.localRotation = Quaternion.Euler(turn);
            g.GetComponent<Renderer>().sharedMaterial = mat;
        }

        /// <summary>지름 d, 높이 h인 컵. 음료는 테두리보다 살짝 낮게 보이도록 위에 얇게 얹는다.</summary>
        static void Cup(Transform t, float d, float h, Material body, Material drink, bool handle)
        {
            Part(t, PrimitiveType.Cylinder, new Vector3(0, .012f + h / 2, 0), new Vector3(d, h / 2, d), body);
            Part(t, PrimitiveType.Cylinder, new Vector3(0, .012f + h, 0), new Vector3(d * .86f, .003f, d * .86f), drink);
            if (!handle) return;
            float x = d / 2 + .018f, y = .012f + h * .55f;
            Part(t, PrimitiveType.Cube, new Vector3(x + .012f, y, 0), new Vector3(.014f, h * .5f, .02f), body);
            Part(t, PrimitiveType.Cube, new Vector3(x - .004f, y + h * .22f, 0), new Vector3(.036f, .014f, .02f), body);
            Part(t, PrimitiveType.Cube, new Vector3(x - .004f, y - h * .22f, 0), new Vector3(.036f, .014f, .02f), body);
        }

        static void Saucer(Transform t, Material m) => Part(t, PrimitiveType.Cylinder, new Vector3(0, .006f, 0), new Vector3(.2f, .006f, .2f), m);

        public static void Build(GameCatalog catalog)
        {
            Material white = Mat("White", C("#fdf6ea")), foam = Mat("Foam", C("#fff3df"));
            var old = catalog.drinks.ToDictionary(d => d.id, d => d.unlockLevel);
            catalog.drinks = new List<DrinkArt>();
            foreach (var d in CafeMenu.Drinks)
            {
                var root = new GameObject("Drink_" + d.id); var t = root.transform; var liquid = Mat(d.id, d.color);
                float top;
                switch (d.id)
                {
                    case "americano":
                        Saucer(t, white); Cup(t, .13f, .1f, white, liquid, true); break;
                    case "latte": // 하트 거품
                        Saucer(t, Mat("Mint", C("#8fd0bb"))); Cup(t, .14f, .09f, Mat("Mint", C("#8fd0bb")), liquid, true); top = .106f;
                        Part(t, PrimitiveType.Cylinder, new Vector3(-.016f, top, .012f), new Vector3(.042f, .003f, .042f), foam);
                        Part(t, PrimitiveType.Cylinder, new Vector3(.016f, top, .012f), new Vector3(.042f, .003f, .042f), foam);
                        Part(t, PrimitiveType.Cube, new Vector3(0, top, -.004f), new Vector3(.04f, .006f, .04f), foam, new Vector3(0, 45, 0)); break;
                    case "yuja": // 유리잔과 유자 조각
                        Cup(t, .12f, .14f, Mat("YujaGlass", C("#ffe08a")), liquid, true); top = .158f;
                        Part(t, PrimitiveType.Cylinder, new Vector3(.02f, top, 0), new Vector3(.07f, .004f, .07f), Mat("Peel", C("#ffc93c")));
                        Part(t, PrimitiveType.Cylinder, new Vector3(.02f, top + .003f, 0), new Vector3(.054f, .004f, .054f), Mat("Pulp", C("#fff0a8"))); break;
                    case "cocoa": // 마시멜로
                        Cup(t, .14f, .12f, Mat("Pink", C("#f2a3a0")), liquid, true); top = .142f;
                        Part(t, PrimitiveType.Cube, new Vector3(-.024f, top, .016f), new Vector3(.036f, .026f, .036f), foam, new Vector3(0, 20, 0));
                        Part(t, PrimitiveType.Cube, new Vector3(.024f, top, .008f), new Vector3(.034f, .026f, .034f), foam, new Vector3(0, 55, 0));
                        Part(t, PrimitiveType.Cube, new Vector3(0, top, -.03f), new Vector3(.034f, .026f, .034f), foam, new Vector3(0, 5, 0)); break;
                    case "chamomile": // 꽃 한 송이
                        Saucer(t, white); Cup(t, .15f, .08f, white, liquid, true); top = .097f;
                        for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; Part(t, PrimitiveType.Cylinder, new Vector3(Mathf.Cos(a) * .024f, top, Mathf.Sin(a) * .024f), new Vector3(.024f, .003f, .024f), foam); }
                        Part(t, PrimitiveType.Cylinder, new Vector3(0, top + .003f, 0), new Vector3(.026f, .005f, .026f), Mat("Peel", C("#ffc93c"))); break;
                    default: // 보리차: 손잡이 없는 유리잔
                        Cup(t, .11f, .16f, Mat("BarleyGlass", C("#d9ae72")), liquid, false);
                        Part(t, PrimitiveType.Cylinder, new Vector3(0, .02f, 0), new Vector3(.115f, .012f, .115f), white); break;
                }
                var prefab = ProjectBuilder.SavePrefab(root, "Props/Drink_" + d.id);
                catalog.drinks.Add(new DrinkArt { id = d.id, model = prefab, icon = ProjectBuilder.RenderIcon(prefab, "Drink_" + d.id), unlockLevel = old.TryGetValue(d.id, out var l) ? l : Levels[d.id] });
            }
            EditorUtility.SetDirty(catalog);
        }
    }
}
