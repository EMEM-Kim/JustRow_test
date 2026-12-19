using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;
namespace JustRow {
public sealed class RiverDemo:MonoBehaviour {
    public float finish=200,halfWidth=9;
    public string mapId="demo";
#if UNITY_EDITOR
    public RiverMap Collect(){
        if(!System.Text.RegularExpressions.Regex.IsMatch(mapId??"","^[a-z][a-z0-9_-]{0,30}$")||new[]{"legacy","tutorial","chapter1","chapter2","constructor","prototype"}.Contains(mapId))throw new Exception("Use a new map ID (lowercase).");
        if(finish<32||finish>280||finish%4!=0||halfWidth<5||halfWidth>18)throw new Exception("Finish: 32..280 (multiple of 4), half width: 5..18");
        var items=new List<RiverSpec>();float last=3;
        foreach(var h in GetComponentsInChildren<RiverObstacle>().Where(h=>h.enabled).OrderBy(h=>h.transform.position.z)){
            var s=JsonUtility.FromJson<RiverSpec>(JsonUtility.ToJson(h.config));var t=h.transform;
            s.type=h.kind.ToString();s.x=t.position.x;s.z=t.position.z;
            s.id=UnityEditor.GlobalObjectId.GetGlobalObjectIdSlow(h).ToString();
            void Check(bool ok,string why){if(!ok){UnityEditor.Selection.activeObject=h.gameObject;throw new Exception(h.name+" @ "+s.z+"m : "+why);}}
            Check(t.lossyScale==Vector3.one&&Quaternion.Angle(t.rotation,Quaternion.identity)<.01f&&Mathf.Abs(t.position.y)<.01f,"Use X/Z only, scale 1 and rotation 0");
            float before=0,after=0;
            switch(h.kind){
                case RiverKind.ZigzagRocks:
                    Check(s.count>=1&&s.count<=32&&s.radius>=.25f&&s.spacing>=2*s.radius+1&&s.offset>=0&&Mathf.Abs(s.x)+s.offset+s.radius<halfWidth,"Check count, spacing and banks");
                    before=s.radius;after=s.radius+s.spacing*(s.count-1);break;
                case RiverKind.TimedGate:
                    Check(s.x==0&&s.openSec>=1&&s.closedSec>=.25f&&s.warningSec>=0&&s.warningSec<=s.openSec,"Center gate at X=0 and check timing");before=after=.25f;break;
                case RiverKind.RotatingLog:
                    Check(s.logLength>=2&&Mathf.Abs(s.x)+s.logLength/2<halfWidth&&s.logLength/2+2.7f<halfWidth+Mathf.Abs(s.x)&&s.degreesPerSec>0&&s.degreesPerSec<=180,"Check rotation speed and clearance");before=after=s.logLength/2+.3f;break;
                case RiverKind.NarrowPass:
                    Check(s.width>=3&&Mathf.Abs(s.x)+s.width/2<halfWidth&&s.length>=3,"Check passage width and length");before=after=s.length/2;break;
                case RiverKind.WaterfallLanding:
                    Check(s.x==0&&Mathf.Abs(s.heading)<=180&&s.tolerance>=0&&s.tolerance<=180,"Center landing at X=0 and check angles");before=6;after=1;break;
            }
            Check(s.z-before>last&&s.z+after<finish-4,"Overlapping obstacles, start or finish");
            Check(!items.Any(x=>x.id==s.id),"Save scene before exporting duplicate IDs");
            last=s.z+after;items.Add(s);
        }
        return new RiverMap{finish=finish,halfWidth=halfWidth,mapId=mapId,obstacles=items.ToArray()};
    }
    void OnDrawGizmos(){
        if(Application.isPlaying)return;
        Gizmos.color=new Color(.1f,.6f,.8f,.4f);Gizmos.DrawCube(new Vector3(0,-.2f,finish/2),new Vector3(2*halfWidth,.15f,finish));
        Gizmos.color=Color.red;
        foreach(int side in new[]{-1,1})Gizmos.DrawLine(Vector3.right*side*halfWidth,new Vector3(side*halfWidth,0,finish));
        Gizmos.color=Color.green;Gizmos.DrawWireCube(Vector3.zero,new Vector3(2.3f,1,7.1f));
        UnityEditor.Handles.Label(Vector3.zero,"START   A + L   /   NUM * AUTO");
        UnityEditor.Handles.Label(Vector3.forward*finish,"FINISH");
    }
    System.Diagnostics.Process sim;
    OnlineRace race;
    readonly System.Collections.Concurrent.ConcurrentQueue<string> packets=new System.Collections.Concurrent.ConcurrentQueue<string>();
    void Start(){
        var map=Collect();
        var info=new System.Diagnostics.ProcessStartInfo("node","NetworkLab/editor-demo.mjs"){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,
            StandardOutputEncoding=System.Text.Encoding.UTF8,WorkingDirectory=System.IO.Path.GetDirectoryName(Application.dataPath)};
        sim=new System.Diagnostics.Process{StartInfo=info};
        sim.OutputDataReceived+=(s,e)=>{if(e.Data!=null)packets.Enqueue(e.Data);};
        sim.Start();sim.BeginOutputReadLine();sim.StandardInput.WriteLine(JsonUtility.ToJson(map));
        race=new GameObject("OnlineRace").AddComponent<OnlineRace>();
        race.editorDemo=true;
    }
    void Update(){
        if(!race||sim==null||!race.EditorReady)return;
        if(sim.HasExited){enabled=false;Debug.LogError("Demo simulation exited. Check node and NetworkLab.");return;}
        if(Input.GetKeyDown(KeyCode.KeypadMultiply))sim.StandardInput.WriteLine("auto");
        if(Input.GetKeyDown(KeyCode.R))sim.StandardInput.WriteLine("reset");
        if(Input.GetKeyDown(KeyCode.A))sim.StandardInput.WriteLine("left");
        if(Input.GetKeyDown(KeyCode.L))sim.StandardInput.WriteLine("right");
        while(packets.TryDequeue(out var p))race.OnNetwork(p);
    }
    void OnDestroy(){
        if(sim==null)return;
        try{sim.StandardInput.Close();}finally{sim.Dispose();}
    }
#endif
}
}
