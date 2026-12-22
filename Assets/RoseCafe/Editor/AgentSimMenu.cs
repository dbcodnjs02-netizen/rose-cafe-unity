using System.IO;
using UnityEditor;
using UnityEngine;

namespace RoseCafe.Editor
{
    /// <summary>Bestseller 에이전트 시뮬레이션(웹 sim/compare.cjs와 같은 표)을 Docs/sim-results.md로 쓴다</summary>
    static class AgentSimMenu
    {
        [MenuItem("Rose Cafe/에이전트 시뮬레이션 결과 쓰기 (Docs/sim-results.md)")]
        public static void Write()
        {
            var md = Quiz.QuizSim.Report();
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../Docs/sim-results.md"));
            File.WriteAllText(path, md);
            Debug.Log(md + "\n→ " + path);
        }
    }
}
