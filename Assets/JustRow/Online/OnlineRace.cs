using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace JustRow {
public sealed class OnlineRace : MonoBehaviour {
    [Serializable] public class BoatState { public SongCue song; public float leftPower,rightPower; public int id,left,right,obstacleHits,quizIndex,impacts; public bool gateOpen; public int[] seats; public float x,z,heading,speed,finishTime,impactX,impactZ,turn,current,rowPulse,bounceX,bounceZ; public bool dead,finished,arriving; }
    [Serializable] public class ObstacleState { public int id; public float x,z,radius; }
    [Serializable] public class RiverPoint { public float x,z,width; }
    [Serializable] public class QuizState { public int id,answer; public float z; public string[] options; }
    [Serializable] public class SongCue { public int id; public float start,until; }
    [Serializable] public class SongPoint { public int side; public float z; }
    [Serializable] public class CourseState { public string chapter; public float finish; public RiverPoint[] points; public QuizState[] quizzes; public RiverSpec[] features; public SongPoint[] songs; }
    readonly List<Transform> notes=new List<Transform>();
    [Serializable] public class Packet { public string type,message,mode,chapter; public CourseState course; public int slot,boat,side,capacity,members,tick,collisions,winner,seq; public float time,ms; public bool running,auto; public BoatState[] boats; public ObstacleState[] obstacles; }
    [Serializable] public class NamePoint {public int slot,camera;public float x,y;public bool visible;}
    [Serializable] public class NameFrame {public int wrecksDone;public NamePoint[] points;}
    readonly NameFrame nameFrame=new NameFrame();
    [DllImport("__Internal")] static extern void RowNamePositions(string json);
    readonly List<Transform> flowMarks=new List<Transform>();
    bool local; Camera secondView; readonly List<Transform> doors=new List<Transform>(); readonly List<Vector3> doorBases=new List<Vector3>();
    [DllImport("__Internal")] static extern int RowNetLocal();
    Transform courseRoot;string builtChapter;bool longBoat;int previousHits;float hitUntil;
    readonly List<Mesh> rockMeshes=new List<Mesh>();
    [DllImport("__Internal")] static extern void RowNetConnect(string receiver);
    [DllImport("__Internal")] static extern void RowNetSend(string json);
    [DllImport("__Internal")] static extern int RowNetCoop();
    [DllImport("__Internal")] static extern int RowNetPlayers();
    readonly BoatWreck[] wrecks=new BoatWreck[2];
    Transform[] boats=new Transform[2];
    RowingCharacter[,] rowers=new RowingCharacter[2,4];
    int[] impactCounts=new int[2];float[] impactTimes=new[]{-10f,-10f};
    int[,] counts=new int[2,4]; readonly StrokeCycle[,] strokes=new StrokeCycle[2,4];

    // Gameplay already accepted the input. Only pace the visible recovery.
    public struct StrokeCycle {
        public float Phase { get; private set; }
        bool active, queued;
        float speed;
        public void Trigger(){
            if(active){queued=true;return;}
            active=true;
            speed=1f;
        }
        public float Advance(float dt){
            if(!active)return 0;
            dt=Mathf.Min(dt,1f/30f);
            speed=Mathf.MoveTowards(speed,queued?2.1f:1f,dt*(queued?9f:1.5f));
            Phase+=dt*speed/.46f;
            if(Phase>=1f){
                active=queued;
                queued=false;
                Phase=active?Phase-1f:0f;
            }
            return Phase;
        }
    }
    bool coop;int boatCount=2,seatCount=2;
    readonly List<Material> materials=new List<Material>();
    readonly List<Packet> frames=new List<Packet>();
    Camera view;Packet state;int slot=-1,ownBoat,ownSide=-1,seq;
    readonly float[] cameraAnchors=new float[2];
    readonly float[] cameraVelocities=new float[2];
    readonly bool[] cameraReady=new bool[2];
    float receivedAt,rtt,ack,fps;string error="Connecting..."; GUIStyle text,title;
    readonly List<RiverObstacle> riverFeatures=new List<RiverObstacle>();
#if UNITY_EDITOR
    public bool editorDemo;
    public bool EditorReady {get;private set;}
#endif
    void Start(){
#if UNITY_EDITOR
        if(editorDemo)coop=local=true;
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
        coop=RowNetCoop()==1;local=RowNetLocal()==1;
#endif
        boatCount=coop?1:2;seatCount=2;
#if UNITY_WEBGL && !UNITY_EDITOR
        if(coop)seatCount=RowNetPlayers();
#endif
        longBoat=coop&&seatCount==4;
        nameFrame.points=new NamePoint[boatCount*seatCount*(local&&!coop?2:1)];
        for(int k=0;k<nameFrame.points.Length;k++)nameFrame.points[k]=new NamePoint();
        Application.runInBackground=true;Application.targetFrameRate=60;QualitySettings.vSyncCount=0;QualitySettings.antiAliasing=0;QualitySettings.anisotropicFiltering=AnisotropicFiltering.Disable;
        // One short-range shadow map per view. Keep the motion streaks out of it.
        QualitySettings.pixelLightCount=1;
        QualitySettings.shadows=ShadowQuality.HardOnly;
        QualitySettings.shadowDistance=24f;
        QualitySettings.shadowCascades=1;
        QualitySettings.shadowResolution=ShadowResolution.Medium;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.63f,.65f,.72f);
        var sun=new GameObject("Morning sun").AddComponent<Light>();
        sun.type=LightType.Directional;sun.shadows=LightShadows.Hard;sun.intensity=.54f;
        sun.shadowStrength=.76f;sun.shadowBias=.045f;sun.shadowNormalBias=.28f;
        sun.shadowCustomResolution=1024;
        RenderSettings.sun=sun;
        sun.transform.rotation=Quaternion.Euler(49,66,0);
        ink=Lit(new Color(.15f,.10f,.26f));
        var water=Lit(new Color(.18f,.59f,.65f));var white=Lit(new Color(.94f,.91f,.78f));
        Prop("Water","Water",new Vector3(0,-.14f,270),new Vector3(140,.04f,680),null,water).GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        for(int i=0;i<boatCount;i++){
            boats[i]=new GameObject(i==0?"Orange boat":"Blue boat").transform;
            var team=Lit(coop?new Color(.12f,.75f,.52f):i==0?new Color(.96f,.46f,.16f):new Color(.2f,.48f,.95f));
            var log=Prop("Log","Hull",new Vector3(0,.04f,0),new Vector3(longBoat?5.6f:3.9f,1.17f,2.08f),boats[i]);
            log.localRotation=Quaternion.Euler(0,90,0);
            for(int j=0;j<seatCount;j++){
                int side=j%2==0?-1:1;
                var person=new GameObject("Rower "+(j+1));person.transform.SetParent(boats[i],false);
                float z=longBoat?1.95f-j*1.24f:1.04f-j*1.55f;
                person.transform.localPosition=new Vector3(side*.49f,0,z);
                var c=person.AddComponent<RowingCharacter>();c.Build(side,coop?j:i*2+j);rowers[i,j]=c;
                var oar=new GameObject("Oar").transform;oar.SetParent(boats[i],false);
                Prop("Log","Oar shaft",new Vector3(side*.5f,0,0),new Vector3(2,.09f,.11f),oar,team);
                Prop("Plank","Oar blade",new Vector3(side*1.6f,-.1f,0),new Vector3(.6f,.12f,.43f),oar,white);c.Oar=oar;strokes[i,j]=default;
            }
            wrecks[i]=new BoatWreck(boats[i]);
            boats[i].localScale=Vector3.one*1.12f;boats[i].position=new Vector3(coop?0:i==0?-1.65f:1.65f,0,0);
        }
        view=new GameObject("Online follow camera").AddComponent<Camera>();view.fieldOfView=local&&!coop?56f:49f;view.farClipPlane=80;var cullDistances=new float[32];cullDistances[18]=45;cullDistances[19]=65;view.layerCullDistances=cullDistances;view.layerCullSpherical=true;view.backgroundColor=new Color(.68f,.84f,.91f);view.clearFlags=CameraClearFlags.SolidColor;
        view.transform.position=new Vector3(0,5,-8);
        if(local&&!coop){view.rect=new Rect(0,0,.5f,1);secondView=new GameObject("Local blue camera").AddComponent<Camera>();secondView.CopyFrom(view);secondView.rect=new Rect(.5f,0,.5f,1);}
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLInput.captureAllKeyboardInput=false;
        RowNetConnect(gameObject.name);
#else
        error="Open the Web build to connect. No offline fallback.";
#if UNITY_EDITOR
        EditorReady=true;
#endif
#endif
    }
    public void OnNetwork(string json){
        var m=JsonUtility.FromJson<Packet>(json);
        if(m.type=="welcome"){slot=m.slot;ownBoat=m.boat;ownSide=m.side;error="";}
        if(m.type=="error"){error=m.message;prediction.Clear();}
        if(m.type=="pong")rtt=m.ms;
        if(m.type=="ack"){ack=m.ms;prediction.Acknowledge(m.seq);}
        if(m.type!="state")return;
        if(builtChapter!=m.chapter&&m.obstacles!=null){BuildCourse(m);builtChapter=m.chapter;frames.Clear();previousHits=0;hitUntil=0;}
        if(m.boats==null||m.boats.Length!=boatCount){error="Room mode mismatch - return to lobby";return;}
        if(state!=null&&(m.tick<state.tick||m.chapter!=state.chapter)){frames.Clear();Array.Clear(cameraReady,0,cameraReady.Length);for(int i=0;i<boatCount;i++)for(int j=0;j<seatCount;j++){counts[i,j]=0;strokes[i,j]=default;}}
        if(state!=null)for(int i=0;i<boatCount;i++)if(state.boats[i].dead&&!m.boats[i].dead){
            frames.Clear();cameraReady[i]=false;impactTimes[i]=-10;
            for(int j=0;j<seatCount;j++)strokes[i,j]=default;
        }
        int hits=m.boats[ownBoat].obstacleHits;if(hits>previousHits)hitUntil=Time.time+1.2f;previousHits=hits;
        for(int i=0;i<boatCount;i++){
            if(m.boats[i].impacts>impactCounts[i])impactTimes[i]=Time.time;
            if(m.boats[i].impacts<impactCounts[i])impactTimes[i]=-10;
            impactCounts[i]=m.boats[i].impacts;
        }
        if(!Manual(m)||!Manual(state)||m.tick<state.tick||m.chapter!=state.chapter)prediction.Clear();
        if(Manual(m))prediction.Sync(m.boats[ownBoat],ownSide,longBoat,Time.realtimeSinceStartup);
        state=m;receivedAt=Time.realtimeSinceStartup;frames.Add(m);if(frames.Count>8)frames.RemoveAt(0);
        for(int i=0;i<boatCount;i++)for(int j=0;j<seatCount;j++){int count=coop?m.boats[i].seats[j]:j==0?m.boats[i].left:m.boats[i].right;if(count!=counts[i,j]){
            if(count>counts[i,j]&&(!Manual(m)||i!=ownBoat||j!=MySeat))strokes[i,j].Trigger();
            counts[i,j]=count;
        }}
    }
    public void Send(string message){
#if UNITY_WEBGL && !UNITY_EDITOR
        RowNetSend(message);
#endif
    }
    readonly RowPrediction prediction=new RowPrediction();
    int MySeat=>coop?slot:ownSide;
    bool Manual(Packet p)=>!local&&slot>=0&&p!=null&&p.running&&!p.auto&&!p.boats[ownBoat].dead&&!p.boats[ownBoat].finished&&!p.boats[ownBoat].arriving;
    public void RowButton(string unused){Stroke(2);}
    void Stroke(int side){
        if(!Manual(state))return;
        if(prediction.Push(Time.realtimeSinceStartup,++seq))strokes[ownBoat,MySeat].Trigger();
        else return;
        Send("{\"type\":\"input\",\"side\":"+side+",\"seq\":"+seq+"}");
    }
    void Update(){
        if(state!=null&&state.course!=null){
            // Visual foam travels toward the camera independently of boat/current physics.
            float length=state.course.finish+48,flowSpeed=state.running?16f:4f;
            for(int k=0;k<flowMarks.Count;k++){var mark=flowMarks[k];var pos=mark.localPosition;
                pos.z=-24+Mathf.Repeat(pos.z+24-Time.deltaTime*flowSpeed,length);
                var pts=state.course.points;int index=Mathf.Clamp(Mathf.FloorToInt((pos.z-pts[0].z)/4),0,pts.Length-2);
                var a=pts[index];var b=pts[index+1];float t=Mathf.Clamp01((pos.z-a.z)/(b.z-a.z));
                pos.x=Mathf.Lerp(a.x,b.x,t)+((k%7)-3)/3f*(Mathf.Lerp(a.width,b.width,t)-1.3f);mark.localPosition=pos;
            }
        }
        fps=Mathf.Lerp(fps,1/Mathf.Max(.001f,Time.unscaledDeltaTime),.05f);
        if(!local){
        if(Input.GetKeyDown(KeyCode.Space))Stroke(2);
        if(Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.LeftArrow))Stroke(0);
        if(Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.RightArrow))Stroke(1);
        if(Input.GetKeyDown(KeyCode.KeypadMultiply)&&slot==0)Send("{\"type\":\"start\",\"auto\":true}");
        }
        if(state!=null&&frames.Count>0){
            float target=state.time+(Time.realtimeSinceStartup-receivedAt)-.1f;
            Packet a=frames[0],b=frames[frames.Count-1];
            for(int i=1;i<frames.Count;i++)if(frames[i].time>=target){a=frames[i-1];b=frames[i];break;}
            float t=b.time>a.time?Mathf.Clamp01((target-a.time)/(b.time-a.time)):1;
            for(int i=0;i<boatCount;i++){
                var x=a.boats[i];var y=b.boats[i];
                if(i==ownBoat&&!local&&!state.auto){
                    var pose=prediction.Active?prediction.Advance(Time.realtimeSinceStartup):new Vector3(state.boats[i].x,state.boats[i].heading,state.boats[i].z);
                    boats[i].position=new Vector3(pose.x,0,pose.z);
                    boats[i].rotation=Quaternion.Euler(0,pose.y,0);
                    continue;
                }
                boats[i].position=new Vector3(Mathf.Lerp(x.x,y.x,t),0,Mathf.Lerp(x.z,y.z,t));
                boats[i].rotation=Quaternion.Euler(0,Mathf.LerpAngle(x.heading,y.heading,t),0);
            }
        }
        if(state!=null&&state.course!=null&&state.course.quizzes!=null){
            for(int g=0;g<state.course.quizzes.Length;g++)for(int lane=0;lane<2;lane++){
                int k=g*2+lane;if(k>=doors.Count)continue;bool open=false;
                foreach(var boat in state.boats)if((boat.quizIndex>g||boat.quizIndex==g&&boat.gateOpen)&&lane==state.course.quizzes[g].answer)open=true;
                doors[k].localPosition=Vector3.Lerp(doors[k].localPosition,doorBases[k]+Vector3.up*(open?5:0),1-Mathf.Exp(-6*Time.deltaTime));
            }
        }
        if(state!=null&&riverFeatures.Count>0){
            foreach(var feature in riverFeatures){
                feature.Show(state.time);
                if(feature.kind!=RiverKind.WaterfallLanding)continue;
                for(int i=0;i<boatCount;i++){
                    var boat=boats[i];float u=boat.position.z-feature.config.z;
                    if(u<-6||u>1)continue;
                    float lift=u<0?.6f*Mathf.Sin(Mathf.PI*(u+6)/6):-.14f*Mathf.Sin(Mathf.PI*u);
                    boat.position+=Vector3.up*lift;
                    boat.localRotation*=Quaternion.Euler(-lift*10,0,0);
                }
            }
        }
        if(state!=null)for(int n=0;n<notes.Count;n++){
            var singer=notes[n].parent;
            var root=singer.parent;
            BoatState target=null;
            foreach(var b in state.boats){
                if(b.song==null||b.song.id!=n||b.dead||b.finished)continue;
                if(target==null||b.id==ownBoat)target=b;
            }
            if(target==null){singer.gameObject.SetActive(false);continue;}
            singer.gameObject.SetActive(true);
            float t=state.time-target.song.start;
            float lead=target.song.until-target.song.start>3?1f:2.5f;
            float u=t+lead;
            // Flight ends before even the short warning expires.
            float jump=Mathf.Clamp01((u-.12f)/.71f);
            float fall=1-Mathf.SmoothStep(0,1,(target.song.until-state.time)/.55f);
            float land=Mathf.Max(0,u-.83f);
            float recoil=Mathf.Sin(land*22)*Mathf.Exp(-land*7);
            float giggle=t<0?0:Mathf.Sin(t*31)*Mathf.Clamp01(1-t/1.12f);
            float side=Mathf.Sign(root.position.x);
            var launch=new Vector3(-side*1.7f,-2.15f,-1.65f);
            // Seat the hips on the near rim. The curled fin stays outside the rock.
            Vector3 look=root.position-new Vector3(target.x,0,target.z);
            look.y=0;
            if(look.sqrMagnitude<.001f)look=Vector3.forward;
            var perch=Vector3.up*.88f-look.normalized*.38f;
            var position=Vector3.Lerp(launch,perch,jump);
            position.y+=5.65f*jump*(1-jump)+.045f*Mathf.Abs(recoil);
            // Push clear of the ledge before diving below the surface.
            position-=look.normalized*(1.5f*Mathf.SmoothStep(0,1,fall*2));
            position.y+=.19f*Mathf.Sin(fall*Mathf.PI)-3.6f*fall*fall;
            singer.localPosition=position;
            singer.rotation=Quaternion.LookRotation(look)*Quaternion.Euler(-10*(1-jump)+5*recoil+3*giggle,0,2*giggle);
            // Orange Cheer arm envelope, accelerated into a surprise attack.
            int key=Mathf.Clamp(Mathf.FloorToInt((u-.12f)*30),0,cheer.Length-1);
            float reach=Mathf.InverseLerp(.14f,.67f,cheer[key]);
            float lift=jump<.54f?Mathf.Max(reach,Mathf.SmoothStep(0,1,jump/.54f)):1-.48f*(1-reach)*Mathf.SmoothStep(0,1,(jump-.82f)/.18f);
            PoseSiren(n,Mathf.Lerp(lift,.35f,Mathf.Clamp01(land*5))*(1-fall));
            notes[n].localPosition=new Vector3(1.55f,3.4f+.21f*Mathf.Sin(u*6),0);
            notes[n].gameObject.SetActive(t>=0);
        }
        nameFrame.wrecksDone=0;
        for(int i=0;i<boatCount;i++){
            bool dead=state!=null&&state.boats[i].dead;
            wrecks[i].Step(dead);
            if(wrecks[i].Settled)nameFrame.wrecksDone|=1<<i;
            if(dead)continue;
            for(int j=0;j<seatCount;j++){
                rowers[i,j].Pose(strokes[i,j].Advance(Time.deltaTime));
            }
        }
        if(state!=null)for(int i=0;i<boatCount;i++){
            var boat=state.boats[i];if(boat.dead||boat.finished)continue;
            float roll=0;
            for(int seat=0;seat<seatCount;seat++){
                float phase=strokes[i,seat].Phase*(.46f/.34f);
                if(phase<0||phase>1)continue;
                float kick=Mathf.Sin(Mathf.PI*phase)*(2f/seatCount);
                roll+=(seat%2==0?-1:1)*kick;
            }
            float hitPhase=(Time.time-impactTimes[i])/.65f;
            float settle=hitPhase>=0&&hitPhase<1?Mathf.Sin(hitPhase*Mathf.PI*4)*Mathf.Exp(-4*hitPhase):0;
            float yaw=boats[i].eulerAngles.y,a=yaw*Mathf.Deg2Rad;
            float side=boat.impactX*Mathf.Cos(a)-boat.impactZ*Mathf.Sin(a);
            boats[i].rotation=Quaternion.Euler(-boats[i].position.y*10,yaw,roll*1.5f-settle*side*2);
        }
    }
    void FollowStableCamera(Camera cam,int index,int boatIndex){
        // Follow horizontal travel only: rowing bob, collision tilt and boat yaw
        // must never rotate or raise the camera. Keep a constant lens/angle.
        var target=boats[boatIndex].position;
        if(!cameraReady[index]||Mathf.Abs(target.x-cameraAnchors[index])>20){
            cameraAnchors[index]=target.x;cameraVelocities[index]=0;cameraReady[index]=true;
        }
        if(Time.deltaTime>0)cameraAnchors[index]=Mathf.SmoothDamp(cameraAnchors[index],target.x,ref cameraVelocities[index],.32f,Mathf.Infinity,Time.deltaTime);
        var offset=secondView?new Vector3(0,6.6f,-10):longBoat?new Vector3(0,5.85f,-8.15f):new Vector3(0,4.65f,-6.35f);
        var aim=new Vector3(0,1,secondView?2.5f:longBoat?.45f:1.32f);
        // Fixed depth keeps the hull at the same screen height even during braking.
        cam.transform.SetPositionAndRotation(new Vector3(cameraAnchors[index],0,target.z)+offset,Quaternion.LookRotation(aim-offset,Vector3.up));
    }
    void LateUpdate(){
        FollowStableCamera(view,0,ownBoat);
        if(secondView)FollowStableCamera(secondView,1,1);
#if UNITY_WEBGL && !UNITY_EDITOR
        if(state==null||nameFrame.points==null)return;
        int index=0;
        for(int c=0;c<(secondView?2:1);c++){
            Camera cam=c==0?view:secondView;
            for(int boat=0;boat<boatCount;boat++)for(int seat=0;seat<seatCount;seat++){
                var pos=cam.WorldToViewportPoint(rowers[boat,seat].NameAnchor);var item=nameFrame.points[index++];
                item.slot=coop?seat:boat*2+seat;item.camera=c;
                item.x=cam.rect.x+pos.x*cam.rect.width;item.y=1-(cam.rect.y+pos.y*cam.rect.height);
                item.visible=!state.boats[boat].dead&&pos.z>0&&pos.z<45&&pos.x>.03f&&pos.x<.97f&&pos.y>.03f&&pos.y<.97f;
            }
        }
        RowNamePositions(JsonUtility.ToJson(nameFrame));
#endif
    }
    void OnGUI(){
#if UNITY_WEBGL && !UNITY_EDITOR
        if(!Debug.isDebugBuild)return;
#endif
        if(text==null){text=new GUIStyle(GUI.skin.label){fontSize=16};title=new GUIStyle(text){fontSize=21,fontStyle=FontStyle.Bold};}
        float s=Mathf.Min(Screen.width/800f,Screen.height/560f);GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));float w=Screen.width/s,h=Screen.height/s;
#if UNITY_EDITOR
        if(editorDemo){
            GUI.Box(new Rect(12,12,w-24,80),"");
            GUI.Label(new Rect(24,17,w-48,30),"OBSTACLE RUN    /    A + L paddle     * auto     R restart",title);
            if(state!=null)GUI.Label(new Rect(24,50,w-48,30),$"{state.boats[0].z:F1} / {state.course.finish} m    {state.time:F1}s   "+(state.boats[0].dead?"WRECK":state.winner==0?"FINISH":state.auto?"AUTO":"MANUAL"),text);
            return;
        }
#endif
        GUI.Box(new Rect(12,12,w-24,98),"");
        GUI.Label(new Rect(24,17,w-48,28),coop?"JUST ROW / "+seatCount+" PLAYER CO-OP":"JUST ROW / PVP RACE",title);
        GUI.Label(new Rect(24,46,w-48,24),"Player "+(slot+1)+"  /  "+(coop?(slot<2?"FRONT SEAT":"REAR SEAT"):ownBoat==0?"ORANGE":"BLUE")+"  /  "+(ownSide<0?"Both oars: A / D / Space":ownSide==0?"LEFT OAR: Space":"RIGHT OAR: Space"),text);
        GUI.Label(new Rect(24,72,w-48,24),$"RTT {rtt:0}ms   Input ACK {ack:0}ms   FPS {fps:0}   Interpolation 100ms",text);
        if(state!=null){
            GUI.Label(new Rect(20,115,w-40,30),$"Connected {state.members}/{state.capacity}  |  Boat collisions {state.collisions}  |  {state.time:0.0}s",text);
            if(state.winner!=-1)GUI.Label(new Rect(20,150,w-40,30),coop?"CHAPTER COMPLETE / TEAM SUCCESS!":state.winner==-2?"CHAPTER COMPLETE / DRAW":"CHAPTER COMPLETE / "+(state.winner==0?"ORANGE":"BLUE")+" WINS",title);
            if(state.boats[ownBoat].dead)GUI.Label(new Rect(20,185,w-40,30),"RIVERBANK HIT / restart the chapter",title);
            else if(Time.time<hitUntil)GUI.Label(new Rect(20,185,w-40,30),"ROCK HIT! / Paddle to recover",title);
        }
        if(error!="")GUI.Label(new Rect(20,220,w-40,45),error,text);
        if(slot==0){if(GUI.Button(new Rect(20,h-105,220,38),"Start / restart chapter"))Send("{\"type\":\"start\",\"auto\":false}");if(GUI.Button(new Rect(250,h-105,260,38),"Auto demo [Num *]"))Send("{\"type\":\"start\",\"auto\":true}");}
        if(ownSide>=0){if(GUI.Button(new Rect(20,h-55,300,40),"ROW YOUR OAR [Space]"))Stroke(2);}
        else{if(GUI.Button(new Rect(20,h-55,150,40),"LEFT [A]"))Stroke(0);if(GUI.Button(new Rect(180,h-55,150,40),"TOGETHER [Space]"))Stroke(2);if(GUI.Button(new Rect(340,h-55,150,40),"RIGHT [D]"))Stroke(1);}
    }
    Material Lit(Color c){var m=new Material(Shader.Find("Legacy Shaders/Diffuse"));m.color=c;materials.Add(m);return m;}
    Material ink,cenji;
    readonly System.Collections.Generic.Dictionary<string,Mesh> imported=new System.Collections.Generic.Dictionary<string,Mesh>();
    Transform Prop(string id,string label,Vector3 pos,Vector3 size,Transform parent,Material tint=null){
        if(!cenji){
            cenji=Lit(Color.white);
            cenji.mainTexture=Resources.Load<Texture2D>("Cenji/Colors");
            cenji.mainTexture.filterMode=FilterMode.Point;
        }
        if(!imported.TryGetValue(id,out var mesh)){
            var source=Resources.Load<GameObject>("Cenji/"+id);
            mesh=source.GetComponentInChildren<MeshFilter>().sharedMesh;
            imported.Add(id,mesh);
        }
        var obj=new GameObject(label);
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=pos;
        obj.transform.localScale=size;
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial=tint?tint:cenji;
        return obj.transform;
    }
    Transform Shape(string name,Vector3 p,Vector3 s,Material m,Transform parent=null,PrimitiveType primitive=PrimitiveType.Cube){
        var o=GameObject.CreatePrimitive(primitive);o.name=name;
        if(name=="Tree trunk"||name=="Low poly canopy")o.layer=18;
        o.transform.SetParent(parent,false);o.transform.localPosition=p;o.transform.localScale=s;
        var renderer=o.GetComponent<Renderer>();
        renderer.sharedMaterial=m;
        if(name=="Water"||name=="Current streak"||name=="Finish")
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        Destroy(o.GetComponent<Collider>());
        return o.transform;
    }
    readonly List<Mesh> mermaids=new List<Mesh>();
    Vector3[][] poses,poseNormals;
    Vector3[] positions,directions;
    float[] cheer;
    void PoseSiren(int n,float amount){
        float frame=Mathf.Clamp01(amount)*3;
        int k=Mathf.Min(2,(int)frame);
        for(int i=0;i<positions.Length;i++){
            positions[i]=Vector3.LerpUnclamped(poses[k][i],poses[k+1][i],frame-k);
            directions[i]=Vector3.LerpUnclamped(poseNormals[k][i],poseNormals[k+1][i],frame-k);
        }
        mermaids[n].vertices=positions;
        mermaids[n].normals=directions;
    }
    // Indexed poses from Evidence/mermaid-jump.py. No per-frame rig or animation controller.
    void Sirens(SongPoint[] songs){
        var bytes=Resources.Load<TextAsset>("Siren/Mermaid").bytes;
        int[] triangles;Vector2[] uv;
        using(var data=new System.IO.BinaryReader(new System.IO.MemoryStream(bytes))){
            int count=data.ReadInt32();
            triangles=new int[data.ReadInt32()];cheer=new float[data.ReadInt32()];
            positions=new Vector3[count];directions=new Vector3[count];uv=new Vector2[count];
            poses=new Vector3[4][];poseNormals=new Vector3[4][];
            for(int k=0;k<4;k++)poses[k]=new Vector3[count];
            for(int i=0;i<cheer.Length;i++)cheer[i]=data.ReadSingle();
            for(int i=0;i<triangles.Length;i++)triangles[i]=data.ReadUInt16();
            for(int i=0;i<count;i++){
                uv[i]=new Vector2(data.ReadSingle(),data.ReadSingle());
                for(int k=0;k<4;k++)poses[k][i]=new Vector3(data.ReadSingle(),data.ReadSingle(),data.ReadSingle());
            }
        }
        var scales=Lit(Color.white);
        scales.mainTexture=Resources.Load<Texture2D>("Siren/Scales");
        foreach(var song in songs){
            float side=song.side==0?-1:1;
            var root=new GameObject("Siren").transform;root.SetParent(courseRoot,false);
            root.localPosition=new Vector3(side*6.7f,0,song.z+12);
            var ledge=Prop("Rock","Siren rock",Vector3.zero,Vector3.one,root);
            var filter=ledge.GetComponent<MeshFilter>();
            var stone=Instantiate(filter.sharedMesh);
            var points=stone.vertices;
            for(int i=0;i<points.Length;i++){
                var point=points[i];
                float height=Mathf.Min(.62f,point.y*1.95f);
                Vector2 radial=Vector2.ClampMagnitude(new Vector2(point.x,point.z)*1.82f,.79f);
                points[i]=new Vector3(radial.x,height,radial.y);
            }
            stone.vertices=points;stone.RecalculateNormals();stone.RecalculateBounds();
            filter.sharedMesh=stone;rockMeshes.Add(stone);
            var mesh=new Mesh{name="Mermaid"};
            mesh.MarkDynamic();
            mesh.vertices=poses[0];mesh.uv=uv;mesh.triangles=triangles;
            if(mermaids.Count==0)for(int k=0;k<4;k++){
                mesh.vertices=poses[k];mesh.RecalculateNormals();poseNormals[k]=mesh.normals;
            }
            mesh.bounds=new Bounds(Vector3.zero,Vector3.one*9);
            mermaids.Add(mesh);rockMeshes.Add(mesh);
            var singer=new GameObject("Mermaid").transform;singer.SetParent(root,false);singer.localScale=Vector3.one*.62f;
            singer.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            singer.gameObject.AddComponent<MeshRenderer>().sharedMaterial=scales;
            singer.gameObject.SetActive(false);
            var note=new GameObject("Song").transform;note.SetParent(singer,false);notes.Add(note);
            Shape("Note head",Vector3.zero,new Vector3(.48f,.34f,.28f),ink,note,PrimitiveType.Sphere);
            Shape("Stem",new Vector3(.17f,.38f,0),new Vector3(.13f,.8f,.12f),ink,note);
            Shape("Flag",new Vector3(.36f,.7f,0),new Vector3(.46f,.2f,.12f),ink,note);
        }
    }
    void BuildCourse(Packet packet){
        notes.Clear();mermaids.Clear();
        doors.Clear();doorBases.Clear();flowMarks.Clear();
        if(courseRoot)Destroy(courseRoot.gameObject);
        foreach(var mesh in rockMeshes)Destroy(mesh);rockMeshes.Clear();
        courseRoot=new GameObject("Course "+packet.chapter).transform;
        var white=Lit(new Color(.94f,.91f,.78f));
        float finish=packet.course!=null?packet.course.finish:110,finishX=0,finishWidth=6.5f;
        if(packet.course==null){
            var scenery=new GameObject("Island scenery");scenery.transform.SetParent(courseRoot,false);scenery.AddComponent<RowingScenery>().Build();
        }else{
            bool tutorial=packet.chapter=="tutorial";
            var sand=Lit(tutorial?new Color(.91f,.82f,.60f):new Color(.64f,.66f,.51f));
            var grass=Lit(tutorial?new Color(.39f,.62f,.39f):new Color(.20f,.42f,.32f));
            var forest=Lit(Color.white);
            forest.mainTexture=Resources.Load<Texture2D>("KayForest/forest_texture");
            var names=new[]{"Tree_1_A","Tree_2_B","Tree_3_A","Tree_4_C","Bush_2_B","Bush_4_A","Grass_1_A"};
            var props=new GameObject[names.Length];
            for(int n=0;n<names.Length;n++)props[n]=Resources.Load<GameObject>("KayForest/"+names[n]+"_Color1");
            void Plant(int id,float x,float z,float height,float yaw){
                var obj=Instantiate(props[id],courseRoot);
                obj.transform.localRotation=Quaternion.Euler(0,yaw,0)*obj.transform.localRotation;
                var parts=obj.GetComponentsInChildren<Renderer>();
                var bounds=parts[0].bounds;
                foreach(var part in parts){
                    part.sharedMaterial=forest;
                    part.gameObject.layer=18;
                    bounds.Encapsulate(part.bounds);
                }
                float scale=height/Mathf.Max(.001f,bounds.size.y);
                obj.transform.localScale*=scale;
                obj.transform.position=new Vector3(x,.085f,z)-(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)-obj.transform.position)*scale;
            }
            var pts=packet.course.points;
            var warning=Lit(new Color(1,.69f,.13f));
            for(int side=-1;side<=1;side+=2){
                Shore(pts,side,0,2,.02f,sand);Shore(pts,side,2,40,.12f,grass);
                BankWall(pts,side,warning);
                var random=new System.Random((side+2)*137+(tutorial?1:packet.chapter=="chapter2"?2:3));
                float Jitter()=> (float)random.NextDouble();
                for(int i=0;i<pts.Length;i++){
                    var p=pts[i];
                    float Bank(float extra)=>p.x+side*(p.width+extra);
                    if(i%2==0)Plant(tutorial?random.Next(2):random.Next(4),Bank(5+Jitter()*3),p.z,3.7f+Jitter()*3,360*Jitter());
                    if(!tutorial)Plant(random.Next(4),Bank(10+Jitter()*6),p.z,5+Jitter()*5,360*Jitter());
                    Plant(4+random.Next(2),Bank(2.95f+Jitter()),p.z,.55f+Jitter()*.7f,360*Jitter());
                    Plant(6,Bank(2.35f+Jitter()),p.z+1.6f,.3f+Jitter()*.38f,360*Jitter());
                }
            }
            foreach(var p in pts)if(Mathf.Abs(p.z-finish)<.1f){finishX=p.x;finishWidth=p.width;}
        }
        Prop("Plank","Finish",new Vector3(finishX,-.08f,finish),new Vector3(finishWidth*2,.025f,.4f),courseRoot,white);
        for(int i=-1;i<=1;i+=2)Prop("Lamp","Post",new Vector3(finishX+i*finishWidth,2,finish),new Vector3(1.4f,4.3f,.62f),courseRoot).localRotation=Quaternion.Euler(0,i<0?180:0,0);
        Prop("Plank","Banner",new Vector3(finishX,3.8f,finish),new Vector3(finishWidth*2,.65f,.12f),courseRoot,white);
        riverFeatures.Clear();
        if(packet.course?.features!=null)foreach(var data in packet.course.features){
            if(data.type=="ZigzagRocks")continue;
            var prefab=Resources.Load<GameObject>("SharedObstacles/"+data.type);
            if(!prefab){Debug.LogError("Missing river obstacle "+data.type);continue;}
            var feature=Instantiate(prefab,courseRoot).GetComponent<RiverObstacle>();
            feature.Create(data,packet.course.points[0].width);
            riverFeatures.Add(feature);
        }
        if(packet.course?.songs?.Length>0)Sirens(packet.course.songs);
        BuildRocks(packet.obstacles);
        if(packet.course!=null&&packet.course.quizzes!=null){
            var stone=Lit(new Color(.96f,.87f,.65f));var purple=Lit(new Color(.51f,.20f,.80f));var pink=Lit(new Color(.93f,.25f,.51f));
            foreach(var q in packet.course.quizzes){
                foreach(float x in new[]{-8.4f,0,8.4f})Prop("Pillar","Stone pillar",new Vector3(x,2.6f,q.z),new Vector3(x==0?2.6f:1.4f,5.2f,1),courseRoot);
                Prop("Slab","Stone lintel",new Vector3(0,5.2f,q.z),new Vector3(18,1,1.6f),courseRoot);
                for(int lane=0;lane<2;lane++){
                    float x=lane==0?-4.5f:4.5f;
                    var door=Prop("Fence","Quiz door "+q.id+" "+lane,new Vector3(x,2.2f,q.z),new Vector3(6.4f,4.4f,.35f),courseRoot,lane==0?purple:pink);doors.Add(door);doorBases.Add(door.localPosition);
                    var sign=new GameObject("Answer sign");sign.transform.SetParent(courseRoot,false);sign.transform.localPosition=new Vector3(x,5.3f,q.z-.9f);sign.transform.localRotation=Quaternion.identity;
                    var label=sign.AddComponent<TextMesh>();label.text=(lane+1)+"  "+q.options[lane];label.fontSize=64;label.characterSize=.12f;label.anchor=TextAnchor.MiddleCenter;label.color=new Color(.27f,.19f,.38f);
                }
            }

        }
        int count=Mathf.Max(84,Mathf.RoundToInt((finish+48)/3));
        if(packet.course!=null)for(int i=0;i<count;i++)flowMarks.Add(Shape("Current streak",new Vector3(0,-.095f,-24+i*(finish+48)/count),new Vector3(.07f+(i%3)*.025f,.02f,1.1f+(i%4)*.35f),white,courseRoot));
    }
    void BankWall(RiverPoint[] pts,int side,Material warning){
        // The water-facing edge is exactly the piecewise-linear server boundary.
        var vertices=new Vector3[pts.Length*4];
        var faces=new List<int>();var caps=new List<int>();
        for(int i=0;i<pts.Length;i++){
            var p=pts[i];int k=i*4;
            var edge=new Vector3(p.x+side*p.width,-.18f,p.z);
            vertices[k]=edge;vertices[k+1]=edge+Vector3.up*.42f;
            vertices[k+2]=vertices[k+1]+Vector3.right*(side*.22f);
            vertices[k+3]=vertices[k+2]-Vector3.up*.42f;
            if(i==0)continue;
            for(int j=0;j<3;j++){
                int v=k+j;
                var indices=j==1?caps:faces;
                if(side>0)indices.AddRange(new[]{v-4,v,v-3,v-3,v,v+1});
                else indices.AddRange(new[]{v-4,v-3,v,v-3,v+1,v});
            }
        }
        var wall=new GameObject("River boundary");wall.transform.SetParent(courseRoot,false);
        var mesh=new Mesh{vertices=vertices,subMeshCount=2};mesh.SetTriangles(faces,0);mesh.SetTriangles(caps,1);
        mesh.RecalculateBounds();mesh.RecalculateNormals();rockMeshes.Add(mesh);
        wall.AddComponent<MeshFilter>().sharedMesh=mesh;
        wall.AddComponent<MeshRenderer>().sharedMaterials=new[]{ink,warning};
        var boundary=wall.AddComponent<PepijnWillekens.EasyWallColliderUnity.EasyWallCollider>();
        boundary.enabled=false; // No edit-mode regeneration for a server-authored route.
        boundary.radius=.1f;boundary.heigth=1;boundary.depth=.2f;boundary.loop=false;
        var line=new List<Vector2>();
        foreach(var p in pts)line.Add(new Vector2(p.x+side*(p.width+boundary.radius),p.z));
        boundary.MakeAllEdgeColliders(line);
        boundary.MakeAllCornerColliders(line);
    }
    void Shore(RiverPoint[] pts,int side,float offset,float width,float y,Material material){
        var verts=new Vector3[pts.Length*2];var tris=new int[(pts.Length-1)*6];
        for(int i=0;i<pts.Length;i++){
            var p=pts[i];verts[i*2]=new Vector3(p.x+side*(p.width+offset),y,p.z);verts[i*2+1]=new Vector3(p.x+side*(p.width+offset+width),y,p.z);
            if(i==pts.Length-1)continue;int a=i*2,k=i*6;
            if(side>0){tris[k]=a;tris[k+1]=a+2;tris[k+2]=a+1;tris[k+3]=a+1;tris[k+4]=a+2;tris[k+5]=a+3;}
            else{tris[k]=a;tris[k+1]=a+1;tris[k+2]=a+2;tris[k+3]=a+1;tris[k+4]=a+3;tris[k+5]=a+2;}
        }
        var mesh=new Mesh();mesh.vertices=verts;mesh.triangles=tris;mesh.RecalculateNormals();mesh.RecalculateBounds();rockMeshes.Add(mesh);
        var obj=new GameObject("Riverbank");obj.transform.SetParent(courseRoot,false);obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=material;
    }
    void BuildRocks(ObstacleState[] rocks){
        foreach(var rock in rocks){
            float d=2*rock.radius;
            Prop("Rock","River rock "+rock.id,new Vector3(rock.x,.44f,rock.z),new Vector3(d,1.75f,d),courseRoot).gameObject.layer=19;
        }
    }
    void OnDestroy(){foreach(var w in wrecks)w?.Dispose();foreach(var m in materials)Destroy(m);foreach(var mesh in rockMeshes)Destroy(mesh);}
}}
