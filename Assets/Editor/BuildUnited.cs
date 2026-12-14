using UnityEditor;
using UnityEditor.Build.Reporting;
public static class BuildUnited
{
    public static void Run()
    {
        VerifyUnited.Run();
        var report = BuildPipeline.BuildPlayer(EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
            "../Windows-United/" + PlayerSettings.productName + ".exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception(report.summary.result.ToString());
    }
}
