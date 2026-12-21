using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RoseCafe.Editor
{
    /// <summary>
    /// 브라우저에서 플레이하는 WebGL 빌드를 Builds/WebGL에 만든다.
    /// 압축 파일을 브라우저가 직접 풀게(decompression fallback) 해서, 서버 헤더 설정 없이 어느 정적 호스팅에도 올릴 수 있다.
    ///   Unity.exe -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod RoseCafe.Editor.WebBuilder.Build
    /// </summary>
    public static class WebBuilder
    {
        public const string Output = "Builds/WebGL";

        [MenuItem("Rose Cafe/웹(WebGL) 빌드")]
        public static void Build()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.nameFilesAsHashes = true; // 새로 배포하면 브라우저가 옛 파일을 쓰지 않는다
            PlayerSettings.WebGL.template = "APPLICATION:Default";

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (Directory.Exists(Output)) Directory.Delete(Output, true);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes, locationPathName = Output, target = BuildTarget.WebGL, options = BuildOptions.None,
            });
            var s = report.summary;
            long bytes = Directory.Exists(Output) ? new DirectoryInfo(Output).GetFiles("*", SearchOption.AllDirectories).Sum(f => f.Length) : 0;
            Debug.Log($"[RoseCafe] WebGL 빌드 {s.result}: {bytes / 1048576f:0.0} MB, 오류 {s.totalErrors}개, {s.totalTime.TotalSeconds:0}초");
            if (s.result != BuildResult.Succeeded) throw new BuildFailedException("WebGL 빌드 실패: " + s.result);

            // 세이브(persistentDataPath)가 브라우저 저장소(IndexedDB)에 바로 남도록 한다
            var index = Path.Combine(Output, "index.html");
            var html = File.ReadAllText(index);
            const string off = "// config.autoSyncPersistentDataPath = true;";
            if (!html.Contains(off)) throw new BuildFailedException("index.html에서 autoSyncPersistentDataPath 줄을 찾지 못했다 (템플릿이 바뀌었나?)");
            html = html.Replace(off, "config.autoSyncPersistentDataPath = true;");
            html = html.Replace("<html lang=\"en-us\">", "<html lang=\"ko\">");
            File.WriteAllText(index, html);
        }
    }
}
