using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JustRow
{
    [InitializeOnLoad]
    public static class RowingSetup
    {
        const string ScenePath="Assets/JustRow/Rowing.unity";
        static RowingSetup() { EditorApplication.delayCall += FirstSetup; }
        static void FirstSetup()
        {
            if(EditorApplication.isCompiling || EditorApplication.isUpdating) {EditorApplication.delayCall+=FirstSetup; return;}
            if(!File.Exists(ScenePath)) CreateScene();
        }
        [MenuItem("Just Row/Create rowing scene")]
        public static void CreateScene()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Just Row - playground").AddComponent<RowingPlayground>();
            PlayerSettings.productName="그냥 저어";
            PlayerSettings.companyName="Pposirak";
            PlayerSettings.defaultScreenWidth=1100;PlayerSettings.defaultScreenHeight=700;
            PlayerSettings.runInBackground=true;
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),ScenePath);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            AssetDatabase.SaveAssets();
            Verify();
            Debug.Log("JUST_ROW_READY: scene created. Press Play to row.");
        }
        [MenuItem("Just Row/Verify rowing rules")]
        public static void Verify()
        {
            float s=0,t=0;RowingMotion.Stroke(ref s,ref t,1,1);
            if(s<=0 || t!=0)throw new Exception("Matched strokes must move straight.");
            s=t=0;RowingMotion.Stroke(ref s,ref t,1,0);
            if(s<=0 || t<=0)throw new Exception("Left stroke must turn right.");
            s=t=0;RowingMotion.Stroke(ref s,ref t,0,1);
            if(s<=0 || t>=0)throw new Exception("Right stroke must turn left.");
            for(int i=0;i<100;i++)RowingMotion.Stroke(ref s,ref t,1,0);
            if(s>7 || Mathf.Abs(t)>85)throw new Exception("Speed limits failed.");
            Directory.CreateDirectory("Evidence");
            File.WriteAllText("Evidence/rowing-rules.txt","PASS: matched strokes, left steering, right steering, speed and turn caps.\n");
            Debug.Log("JUST_ROW_TESTS_PASS");
        }
    }
}
