using UnityEngine;
using UnityEditor.SceneManagement;
namespace JustRow {
public static class StrokeCheck {
 public static void Run(){
  EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
  for(int seat=0;seat<2;seat++){
   int side=seat==0?-1:1;
   var row=new GameObject("test").AddComponent<RowingCharacter>();
   row.Build(side,seat);
   var oar=new GameObject("Oar").transform;row.Oar=oar;
   new GameObject("Oar shaft").transform.SetParent(oar);
   var blade=new GameObject("Oar blade").transform;blade.SetParent(oar);
   foreach(float roll in new[]{0f,1.5f,-1.5f}){
    row.transform.rotation=Quaternion.Euler(0,0,roll);
    Vector3 prev=Vector3.zero;float peak=0,at=0,grip=0,repeat=0;int flips=0;
    for(int k=0;k<=276;k++){
     row.Pose(k/276f);
     float d=Vector3.Distance(blade.position,prev);
     if(k>0&&d>peak){peak=d;at=k/276f;}
     if(Mathf.Sign(blade.position.x)!=side)flips++;
     grip=Mathf.Max(grip,row.GripError);
     prev=blade.position;
    }
    var cycle=new OnlineRace.StrokeCycle();
    float maxStep=0;
    for(int frame=0;frame<160;frame++){
     bool press=frame<112&&frame%14==0;
     if(press)cycle.Trigger();
     row.Pose(cycle.Advance(1f/60));
     float step=Vector3.Distance(prev,blade.position);
     maxStep=Mathf.Max(maxStep,step);
     if(press)repeat=Mathf.Max(repeat,step);
     prev=blade.position;
     grip=Mathf.Max(grip,row.GripError);
    }
    Debug.Log($"ROW_SAMPLE seat={seat} roll={roll} peak={peak:F4} at={at:F3} flips={flips} grip={grip:F4} press={repeat:F3} maxStep={maxStep:F3}");
    if(flips!=0||grip>.01f||peak>.09f||maxStep>=2f||cycle.Phase!=0)
     throw new System.Exception("Stroke continuity failed");
   }
   Object.DestroyImmediate(row.gameObject);Object.DestroyImmediate(oar.gameObject);
  }
 }
}
}
