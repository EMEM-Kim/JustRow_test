using System;
using System.IO;
using UnityEngine;
namespace JustRow {
public static class PredictionBuild {
    public static void Run(){
        CheckCamera();
        string report="";
        foreach(bool four in new[]{false,true})foreach(int side in new[]{0,1}){
            var p=new RowPrediction();
            var b=new OnlineRace.BoatState();
            p.Sync(b,side,four,0);
            if(!p.Push(0,1)||p.Push(.1f,2))throw new Exception("Stroke cooldown failed");
            var early=p.Advance(1f/60);
            if(early.z<=0||early.y*(side==0?1:-1)<=0)throw new Exception("First frame missing");
            report+=$"fourCoop={four}, side={side}, 16.7ms: z={early.z:F5}, heading={early.y:F4}\n";
            p.Sync(b,side,four,.067f);
            var before=p.Advance(.13f);
            p.Acknowledge(1);
            p.Sync(b,side,four,.13f);
            if((p.Advance(.13f)-before).magnitude>.001f)throw new Exception("Correction snapped");
            for(int i=1;i<=12;i++)p.Sync(b,side,four,.13f+i/15f);
            if(p.Advance(.94f).magnitude>.001f)throw new Exception("Rejected stroke drift");
            b.speed=4;b.z=2;p.Sync(b,side,four,1);
            if(p.Advance(2).z>2.73f)throw new Exception("Unbounded extrapolation");
            b.impacts++;b.z=1;p.Sync(b,side,four,2);
            if(p.Advance(2).z!=1)throw new Exception("Contact correction failed");
            p.Clear();if(p.Push(2,3))throw new Exception("Inactive stroke");
        }
        Directory.CreateDirectory("Evidence");
        File.WriteAllText("Evidence/row-prediction.txt",report);
        RowingLeanBuild.Run();
    }
    static void CheckCamera(){
        var root=new GameObject("Camera check");
        var race=root.AddComponent<OnlineRace>();
        var camera=root.AddComponent<Camera>();
        camera.pixelRect=new Rect(0,0,1280,720);
        var boat=new GameObject("Hull reference").transform;
        var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        var type=typeof(OnlineRace);
        type.GetField("boats",flags).SetValue(race,new[]{boat,boat});
        var follow=type.GetMethod("FollowStableCamera",flags);
        foreach(int mode in new[]{0,1,2}){
            type.GetField("longBoat",flags).SetValue(race,mode==1);
            type.GetField("secondView",flags).SetValue(race,mode==2?camera:null);
            float start=0;
            foreach(float z in new[]{0f,.3f,7f,56f,55.2f,128f,240.1f,0f}){
                boat.position=new Vector3(Mathf.Sin(z)*3,0,z);
                follow.Invoke(race,new object[]{camera,mode==2?1:0,0});
                float y=camera.WorldToViewportPoint(boat.position).y;
                if(start==0)start=y;
                if(!float.IsFinite(y)||Mathf.Abs(y-start)>.0001f)throw new Exception("Camera vertical drift");
            }
        }
        UnityEngine.Object.DestroyImmediate(boat.gameObject);
        UnityEngine.Object.DestroyImmediate(root);
        Debug.Log("PASS fixed screen height: standard, long boat, split view");
    }
}
}
