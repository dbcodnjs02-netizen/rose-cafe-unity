using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace RoseCafe.Tests
{
    /// <summary>기본 손님 토끼 셋: 메시와 동작은 함께 쓰고 털만 다른지, 비율대로 나오는지</summary>
    public class RabbitTests
    {
        static readonly string[] Names = { "Chestnut", "Pebble", "Vanilla" };
        static GameObject Prefab(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/RoseCafe/Prefabs/Characters/Rabbit_{n}.prefab");

        [Test] public void 세_토끼는_메시와_동작을_함께_쓰고_털_텍스처만_다르다()
        {
            var bodies = Names.Select(n => Prefab(n).GetComponent<AnimalBody>()).ToList();
            Assert.AreEqual(1, bodies.Select(b => b.Body.sharedMesh).Distinct().Count());
            Assert.AreEqual(1, bodies.Select(b => b.Animator.runtimeAnimatorController).Distinct().Count());
            Assert.AreEqual(1, bodies.Select(b => b.Body.sharedMaterials[1]).Distinct().Count(), "수염 재질");
            for (int i = 0; i < 3; i++)
            {
                var coat = bodies[i].Body.sharedMaterials[0];
                Assert.AreEqual("Universal Render Pipeline/Lit", coat.shader.name);
                Assert.AreEqual("Rabbit_" + Names[i], coat.GetTexture("_BaseMap").name);
            }
            Assert.AreEqual(1348 + 912, (bodies[0].Body.sharedMesh.GetIndexCount(0) + bodies[0].Body.sharedMesh.GetIndexCount(1)) / 3, "원본 674 사각면 + 수염");
            Assert.AreEqual(0, bodies[0].GetComponentsInChildren<Collider>(true).Length, "손님은 칸으로 움직여 충돌체가 없다");
        }

        [Test] public void 동작_여덟_가지가_모두_연결되어_있고_시작_끝에서_바닥에_선다()
        {
            var ctrl = (AnimatorController)Prefab("Vanilla").GetComponent<AnimalBody>().Animator.runtimeAnimatorController;
            var states = ctrl.layers[0].stateMachine.states.Select(s => s.state).ToDictionary(s => s.name, s => (AnimationClip)s.motion);
            CollectionAssert.AreEquivalent(new[] { "Idle", "Walk", "Wait", "Sit", "Order", "Happy", "Leave", "Disappointed", "Trait" }, states.Keys);
            states.Remove("Trait"); // 단골의 고유 동작 자리. 토끼는 쓰지 않는다
            foreach (var kv in states)
            {
                Assert.AreEqual(kv.Key, kv.Value.name); Assert.Greater(kv.Value.length, .5f);
                Assert.AreEqual(!new[] { "Order", "Happy", "Leave", "Disappointed" }.Contains(kv.Key), kv.Value.isLooping, kv.Key);
            }
            var go = Object.Instantiate(Prefab("Pebble"));
            try
            {
                var mesh = new Mesh(); var skin = go.GetComponent<AnimalBody>().Body;
                skin.BakeMesh(mesh, true);
                var ys = mesh.vertices.Select(v => skin.transform.TransformPoint(v)).ToList();
                Assert.AreEqual(0, ys.Min(v => v.y), .003f, "발바닥이 피벗 높이");
                Assert.AreEqual(.9f, ys.Max(v => v.y), .01f, "키");
                Assert.AreEqual(0, (ys.Min(v => v.x) + ys.Max(v => v.x)) / 2, .02f, "좌우 가운데");
                var bones = go.GetComponentsInChildren<Transform>().ToLookup(t => t.name);
                Assert.Greater(bones["Head"].First().position.z, bones["Tail"].First().position.z, "+Z를 본다");
                foreach (var n in new[] { "Ear.L", "Ear.R", "EarTip.L", "EarTip.R", "Arm.L", "Arm.R", "Foot.L", "Foot.R", "Chest", "Hips" }) Assert.AreEqual(1, bones[n].Count(), n);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void 비율이_같으면_똑같이_나오고_비율을_바꾸면_따라간다()
        {
            var list = Names.Select(n => new CustomerVariant { name = n, prefab = Prefab(n), weight = 1 }).ToList();
            Dictionary<string, int> Roll(int n)
            {
                var r = new System.Random(7); var c = Names.ToDictionary(x => x, _ => 0);
                for (int i = 0; i < n; i++) c[CustomerVariant.Pick(list, r.NextDouble()).name]++;
                return c;
            }
            foreach (var v in Roll(30000).Values) Assert.AreEqual(10000, v, 300);
            list[0].weight = 2; list[1].weight = 0;
            var after = Roll(30000);
            Assert.AreEqual(20000, after["Chestnut"], 300); Assert.AreEqual(0, after["Pebble"]);
            Assert.AreEqual("Vanilla", CustomerVariant.Pick(list, 1).name);
            foreach (var v in list) v.weight = 0;
            Assert.IsNull(CustomerVariant.Pick(list, .5));
        }
    }
}
