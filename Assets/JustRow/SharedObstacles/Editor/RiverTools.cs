using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
namespace JustRow {
[CustomEditor(typeof(RiverObstacle)),CanEditMultipleObjects]
class RiverInspector:Editor {
    public override void OnInspectorGUI(){
        serializedObject.Update();
        var h=(RiverObstacle)target;
        EditorGUILayout.LabelField(h.kind.ToString(),EditorStyles.boldLabel);
        void Field(string key,string label){EditorGUILayout.PropertyField(serializedObject.FindProperty("config").FindPropertyRelative(key),new GUIContent(label));}
        switch(h.kind){
            case RiverKind.ZigzagRocks: Field("count","개수");Field("spacing","간격 (m)");Field("rightFirst","오른쪽부터");Field("offset","좌우 거리 (m)");Field("radius","반지름 (m)");break;
            case RiverKind.TimedGate: Field("openSec","개방 시간 (초)");Field("closedSec","닫힘 시간 (초)");Field("warningSec","경고 시간 (초)");break;
            case RiverKind.RotatingLog: Field("degreesPerSec","회전 속도 (도/초)");Field("clockwise","시계 방향");Field("logLength","길이 (m)");break;
            case RiverKind.NarrowPass: Field("width","통로 폭 (m)");Field("length","길이 (m)");break;
            case RiverKind.WaterfallLanding: Field("heading","착수 방향 (도)");Field("tolerance","허용 각도 (도)");break;
        }
        if(serializedObject.ApplyModifiedProperties())SceneView.RepaintAll();
        EditorGUILayout.HelpBox("RiverDemo 아래에 배치 · 위치 X/Z만 변경 · 수문과 폭포는 X=0",MessageType.Info);
    }
}
[CustomEditor(typeof(RiverDemo))]
class RiverMapInspector:Editor{
    public override void OnInspectorGUI(){
        DrawDefaultInspector();
        if(GUILayout.Button("맵 검사 및 내보내기"))RiverTools.Export((RiverDemo)target);
    }
}
public static class RiverTools {
    const string folder="Assets/JustRow/Resources/SharedObstacles/";
    const string scene="Assets/JustRow/SharedObstacles/ObstacleDemo.unity";
    [MenuItem("Just Row/Obstacles/Open Demo")]
    static void Open(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(scene);}
    [MenuItem("Just Row/Obstacles/Export Active Map")]
    static void Active(){var root=Object.FindFirstObjectByType<RiverDemo>();if(!root)throw new System.Exception("RiverDemo root missing");Export(root);}
    public static void Export(RiverDemo root){
        var sc=root.gameObject.scene;
        if(sc.isDirty||string.IsNullOrEmpty(sc.path))throw new System.Exception("Save scene first (Ctrl+S)");
        var json=JsonUtility.ToJson(root.Collect(),true);
        Directory.CreateDirectory("NetworkLab/maps");
        File.WriteAllText("NetworkLab/maps/"+root.mapId+".mjs","export default "+json+";\n");
        Debug.Log("Exported NetworkLab/maps/"+root.mapId+".mjs");
    }
    public static void CreateDemo(){
        Directory.CreateDirectory(folder);AssetDatabase.Refresh();
        var sc=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("RiverDemo").AddComponent<RiverDemo>();
        var pos=new[]{18f,74f,108f,144f,180f};
        foreach(RiverKind k in System.Enum.GetValues(typeof(RiverKind))){
            string path=folder+k+".prefab";
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(!prefab){
                var o=new GameObject(k.ToString());o.AddComponent<RiverObstacle>().kind=k;
                prefab=PrefabUtility.SaveAsPrefabAsset(o,path);Object.DestroyImmediate(o);
            }
            if(!File.Exists(scene)){
                var placed=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root.transform);
                placed.transform.position=new Vector3(k==RiverKind.RotatingLog?1.8f:0,0,pos[(int)k]);
            }
        }
        if(!File.Exists(scene))EditorSceneManager.SaveScene(sc,scene);
        EditorSceneManager.OpenScene(scene);
        Active();AssetDatabase.SaveAssets();
        Debug.Log("ROW_OBSTACLES_READY");
    }
    public static void Build(){CreateDemo();PredictionBuild.Run();}
}
}
