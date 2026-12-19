using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
namespace JustRow {
public static class OnlineBuild {
    public static void Build(){
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        new GameObject("OnlineRace").AddComponent<OnlineRace>();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),"Assets/JustRow/Online/OnlineRace.unity");
        PlayerSettings.productName="Just Row Online Experiment";
        PlayerSettings.runInBackground=true;PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback=false;
        PlayerSettings.WebGL.initialMemorySize=128;
        PlayerSettings.WebGL.maximumMemorySize=512;
        // Runtime-created materials must remain available after shader stripping.
        var settings=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0];
        var so=new SerializedObject(settings);var shaders=so.FindProperty("m_AlwaysIncludedShaders");
        foreach(var name in new[]{"Unlit/Color","Unlit/Texture","Legacy Shaders/Diffuse","Legacy Shaders/Specular","Legacy Shaders/Particles/Additive","Legacy Shaders/Particles/Alpha Blended"}){
            var shader=Shader.Find(name);
            if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Shader unavailable: "+name);
            bool found=false;
            for(int i=0;i<shaders.arraySize;i++)if(shaders.GetArrayElementAtIndex(i).objectReferenceValue==shader)found=true;
            if(found)continue;
            int n=shaders.arraySize;shaders.InsertArrayElementAtIndex(n);shaders.GetArrayElementAtIndex(n).objectReferenceValue=shader;
        }
        so.ApplyModifiedProperties();
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/JustRow/Online/OnlineRace.unity"},locationPathName=Environment.GetEnvironmentVariable("ROW_STAGE_WEB")=="1"?"Builds/Stage/Web":"Builds/Web",target=BuildTarget.WebGL,options=BuildOptions.None});
        Directory.CreateDirectory("Evidence");File.WriteAllText("Evidence/web-build.txt",report.summary.result+" / "+report.summary.totalSize+" bytes / "+report.summary.totalTime);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Online web build failed");
        Debug.Log("ROW_ONLINE_WEB_BUILD_SUCCESS");
    }
}}
