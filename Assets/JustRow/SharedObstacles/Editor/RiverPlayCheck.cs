using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Reflection;
namespace JustRow {
[InitializeOnLoad]
public static class RiverPlayCheck {
    const string Key="JustRow.TestingObstacles";
    static bool sent;
    static double start;
    static RiverPlayCheck(){
        if(SessionState.GetBool(Key,false)){
            start=EditorApplication.timeSinceStartup;
            EditorApplication.update+=Check;
        }
    }
    public static void Run(){
        EditorSceneManager.OpenScene("Assets/JustRow/SharedObstacles/ObstacleDemo.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void End(bool pass){
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Check;
        Debug.Log(pass?"PASS_OBSTACLE_SCENE":"FAIL_OBSTACLE_SCENE");
        EditorApplication.Exit(pass?0:1);
    }
    static void Check(){
        if(EditorApplication.timeSinceStartup-start>75){End(false);return;}
        if(!Application.isPlaying)return;
        var race=Object.FindFirstObjectByType<OnlineRace>();
        if(!race||!race.EditorReady)return;
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        if(!sent){
            var scene=Object.FindFirstObjectByType<RiverDemo>();
            var sim=(System.Diagnostics.Process)typeof(RiverDemo).GetField("sim",flags).GetValue(scene);
            sim.StandardInput.WriteLine("auto");sent=true;
        }
        var state=(OnlineRace.Packet)typeof(OnlineRace).GetField("state",flags).GetValue(race);
        if(state==null||state.winner!=0)return;
        var root=GameObject.Find("Course demo");
        End(root&&root.GetComponentsInChildren<RiverObstacle>().Length==4&&state.obstacles.Length==4&&state.boats[0].finished);
    }
}
}
