using UnityEngine;
using System.Collections.Generic;
namespace JustRow {
public enum RiverKind { ZigzagRocks, TimedGate, RotatingLog, NarrowPass, WaterfallLanding }
[System.Serializable] public class RiverSpec {
    public string id,type;
    public float x,z;
    public int count=4;
    public float spacing=12,offset=3.8f,radius=1,openSec=4,closedSec=2,warningSec=1,
        degreesPerSec=45,logLength=6,width=7,length=16,heading=0,tolerance=15;
    public bool rightFirst,clockwise=true;
}
[System.Serializable] public class RiverMap {
    public int schemaVersion=1;
    public string mapId="demo";
    public float finish=200,halfWidth=9;
    public RiverSpec[] obstacles;
}
[DisallowMultipleComponent]
public class RiverObstacle:MonoBehaviour {
    [HideInInspector] public RiverKind kind;
    public RiverSpec config=new RiverSpec();
    Transform arm,gate,fall;
    Renderer signal;
    Material red,gold,green;
    readonly List<Material> owned=new List<Material>();
    Material Paint(string hex){
        ColorUtility.TryParseHtmlString("#"+hex,out var c);
        var mat=new Material(Shader.Find("Legacy Shaders/Diffuse")){color=c};
        owned.Add(mat);return mat;
    }
    void OnDestroy(){foreach(var m in owned)if(m)Destroy(m);}
    Transform Piece(string label,Vector3 p,Vector3 size,Material mat,Transform parent=null,PrimitiveType type=PrimitiveType.Cube){
        var o=GameObject.CreatePrimitive(type);o.name=label;
        o.transform.SetParent(parent?parent:transform,false);
        o.transform.localPosition=p;o.transform.localScale=size;
        if(o.TryGetComponent<Collider>(out var col)){col.enabled=false;Destroy(col);}
        o.GetComponent<Renderer>().sharedMaterial=mat;return o.transform;
    }
    Transform Pivot(string label){
        var t=new GameObject(label).transform;t.SetParent(transform,false);return t;
    }
    public void Create(RiverSpec s,float bank){
        config=s;
        transform.localPosition=new Vector3(s.x,0,s.z);
        var wood=Paint("965236");var cream=Paint("FFF2C4");var ocean=Paint("15608B");
        gold=Paint("FFB421");red=Paint("F43750");green=Paint("1DE881");
        if(kind==RiverKind.TimedGate){
            foreach(int side in new[]{-1,1}){
                float x=side*(bank-.16f);
                Piece("Tower",new Vector3(x,2.65f,0),new Vector3(.65f,5.6f,.92f),ocean);
                Piece("Cap",new Vector3(x,5.55f,0),new Vector3(.92f,.4f,1.1f),gold);
            }
            Piece("Lintel",new Vector3(0,5,0),new Vector3(bank*2,.46f,.65f),ocean);
            signal=Piece("Signal",new Vector3(0,4.95f,-.42f),new Vector3(3,.6f,.34f),green).GetComponent<Renderer>();
            gate=Pivot("Lock");
            for(int i=0;i<3;i++)Piece("Beam",new Vector3(0,.36f+i*.83f,0),new Vector3(bank*2,.78f,.5f),i==1?cream:red,gate);
            for(int i=-4;i<=4;i++)Piece("Warning",new Vector3(i*bank/5,1.19f,-.27f),new Vector3(.56f,.78f,.06f),red,gate).localRotation=Quaternion.Euler(0,0,-24);
        }else if(kind==RiverKind.RotatingLog){
            arm=Pivot("Rotor");arm.localPosition=Vector3.up*.46f;
            Piece("Log",Vector3.zero,new Vector3(.6f,s.logLength*.5f,.6f),wood,arm,PrimitiveType.Cylinder).localRotation=Quaternion.Euler(0,0,90);
            foreach(int side in new[]{-1,1}){
                for(int i=0;i<2;i++)Piece("Band",new Vector3(side*(s.logLength*.5f-.17f-.3f*i),0,0),new Vector3(.68f,.13f,.68f),i==0?gold:cream,arm,PrimitiveType.Cylinder).localRotation=Quaternion.Euler(0,0,90);
            }
            Piece("Axle",new Vector3(0,.54f,0),new Vector3(.6f,.68f,.6f),red,null,PrimitiveType.Cylinder);
        }else if(kind==RiverKind.NarrowPass){
            foreach(int side in new[]{-1,1}){
                float end=side*bank-s.x,edge=side*s.width*.5f;
                Piece("Pier",new Vector3((end+edge)*.5f,.28f,0),new Vector3(Mathf.Abs(end-edge),.78f,s.length),ocean);
                Piece("Rail",new Vector3(edge+side*.15f,.74f,0),new Vector3(.3f,.2f,s.length),cream);
                int n=Mathf.CeilToInt(s.length/3);
                for(int i=0;i<=n;i++)Piece("Guide",new Vector3(edge+side*.25f,.7f,s.length*(i/(float)n-.5f)),new Vector3(.48f,.62f,.48f),gold,null,PrimitiveType.Cylinder);
            }
        }else if(kind==RiverKind.WaterfallLanding){
            var water=Paint("2ACCE1");
            var foam=Paint("D8FFFF");
            Piece("Landing line",new Vector3(0,.001f,0),new Vector3(bank*2,.05f,.34f),foam);
            fall=Pivot("Rapids");
            for(int i=-9;i<=9;i++){
                var p=Piece("Cascade",new Vector3(i*bank/10f,.02f,-3.1f),new Vector3(bank*.097f,.07f,5.9f),i%2==0?water:foam,fall);
                p.localRotation=Quaternion.Euler(4,0,0);
                Piece("Spray",new Vector3(i*bank/10f,.06f,.35f*Mathf.Sin(i*4)),new Vector3(1,.32f,.72f),foam,fall,PrimitiveType.Sphere);
            }
            var arrow=Pivot("Aim");arrow.localRotation=Quaternion.Euler(0,s.heading,0);
            foreach(int side in new[]{-1,1})Piece("Arrow",new Vector3(side*.62f,.21f,0),new Vector3(.35f,.1f,2.2f),gold,arrow).localRotation=Quaternion.Euler(0,-side*37,0);
        }
        Show(0);
    }
    public void Show(float time){
        if(arm)arm.localRotation=Quaternion.Euler(0,time*config.degreesPerSec*(config.clockwise?1:-1),0);
        if(gate){
            float phase=Mathf.Repeat(time,config.openSec+config.closedSec);
            bool up=phase<config.openSec;
            gate.localPosition=Vector3.up*(up?4.1f:0);
            signal.sharedMaterial=!up?red:phase>=config.openSec-config.warningSec?gold:green;
        }
        if(fall)fall.localPosition=Vector3.up*(.05f*Mathf.Sin(time*9));
    }
#if UNITY_EDITOR
    void OnDrawGizmos(){
        if(Application.isPlaying)return;
        var s=config;var p=transform.position;
        Gizmos.color=new Color(1,.6f,.1f,.85f);
        if(kind==RiverKind.ZigzagRocks){
            for(int i=0;i<Mathf.Clamp(s.count,1,32);i++)Gizmos.DrawSphere(p+new Vector3((s.rightFirst?1:-1)*(i%2==0?1:-1)*s.offset,0,i*s.spacing),s.radius);
        }else if(kind==RiverKind.RotatingLog){
            Gizmos.DrawCube(p,new Vector3(s.logLength,.6f,.6f));
            UnityEditor.Handles.DrawWireDisc(p,Vector3.up,s.logLength*.5f);
        }else if(kind==RiverKind.NarrowPass){
            Gizmos.color=Color.cyan;
            for(int side=-1;side<=1;side+=2)Gizmos.DrawCube(p+Vector3.right*side*(s.width*.5f+.2f),new Vector3(.4f,.7f,s.length));
        }else{
            var map=GetComponentInParent<RiverDemo>();
            Gizmos.color=kind==RiverKind.TimedGate?Color.yellow:Color.cyan;
            Gizmos.DrawCube(p,new Vector3(map?map.halfWidth*2:18,.6f,.5f));
            if(kind==RiverKind.WaterfallLanding)Gizmos.DrawRay(p,Quaternion.Euler(0,s.heading,0)*Vector3.forward*4);
        }
        UnityEditor.Handles.Label(p+Vector3.up*1.5f,kind.ToString());
    }
#endif
}
}
