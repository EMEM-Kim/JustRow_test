using System.Collections.Generic;
using UnityEngine;

namespace JustRow
{
    public static class RowingMotion
    {
        public static void Stroke(ref float speed, ref float turn, int left, int right)
        {
            speed = Mathf.Min(7f, speed + (left + right) * 1.15f);
            turn = Mathf.Clamp(turn + (left - right) * 32f, -85f, 85f);
        }
    }

    public class RowingPlayground : MonoBehaviour
    {
        Transform boat;
        Camera view;
        float cameraHeading;
        Vector3 cameraAnchor;
        readonly List<Transform> paddles = new List<Transform>();
        readonly List<RowingCharacter> rowers = new List<RowingCharacter>();
        readonly List<Vector3> rocks = new List<Vector3>();
        readonly List<Material> materials = new List<Material>();
        readonly float[] strokeTime = { -10f, -10f };
        readonly float[] readyAt = { 0f, 0f };
        float speed, turn, heading, elapsed, bumpUntil;
        int strokes, bumps;
        bool finished;
        public bool Dead {get;private set;}
        public bool AutoPlay {get;private set;}
        float nextAutoStroke;
        public void ToggleAutoPlay(){if(!finished && !Dead){AutoPlay=!AutoPlay;nextAutoStroke=0;}}
        GUIStyle title, label, small, button;
        const float FinishZ = 110f;

        void Start()
        {
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadows = ShadowQuality.Disable;
            RenderSettings.fog = false;
            var water = Mat(new Color(.18f, .59f, .65f));
            var sand = Mat(new Color(.84f, .78f, .56f));
            var wood = Mat(new Color(.43f, .24f, .12f));
            var rim = Mat(new Color(.66f, .40f, .19f));
            var dark = Mat(new Color(.22f, .25f, .27f));
            var white = Mat(new Color(.94f, .91f, .78f));
            Shape("Flat water", PrimitiveType.Cube, new Vector3(0,-.32f,55), new Vector3(100,.4f,190), water);
            var scenery=new GameObject("CC0 island scenery").AddComponent<RowingScenery>();
            scenery.Build();
            for (int i=0;i<22;i++)
            {
                float x = (i%2==0 ? -1 : 1) * (3f + (i%4)*1.8f);
                Shape("Water dash", PrimitiveType.Cube, new Vector3(x,-.105f,i*6-10), new Vector3(.07f,.015f,1.1f), white);
            }
            boat = new GameObject("Boat - two seated rowers").transform;
            Shape("Hull", PrimitiveType.Cube, new Vector3(0,.25f,0), new Vector3(2.05f,.45f,3.7f), wood, boat);
            Shape("Floor", PrimitiveType.Cube, new Vector3(0,.51f,0), new Vector3(1.65f,.08f,3.35f), rim, boat);
            Shape("Bow", PrimitiveType.Cube, new Vector3(0,.38f,1.95f), new Vector3(1.3f,.5f,.7f), rim, boat);
            for(int side=-1;side<=1;side+=2)
            {
                Shape("Gunwale", PrimitiveType.Cube, new Vector3(side*.96f,.64f,0), new Vector3(.17f,.38f,3.8f), rim,boat);
                var person=new GameObject(side<0?"Left rower":"Right rower");
                  person.transform.SetParent(boat,false);person.transform.localPosition=new Vector3(side*.56f,0,1.8f);
                var character=person.AddComponent<RowingCharacter>();character.Build(side);rowers.Add(character);
                var pivot = new GameObject(side<0 ? "Left oar" : "Right oar").transform;
                pivot.SetParent(boat,false); pivot.localPosition = new Vector3(side*.9f,.8f,.15f);
                Shape("Oar shaft",PrimitiveType.Cube,new Vector3(side*.5f,0,0),new Vector3(2f,.09f,.11f),rim,pivot);
                Shape("Oar blade",PrimitiveType.Cube,new Vector3(side*1.6f,-.1f,0),new Vector3(.6f,.12f,.43f),white,pivot);
                paddles.Add(pivot);
                character.Oar=pivot;
            }
            foreach(var p in new [] {new Vector3(-4,0,19),new Vector3(3,0,31),new Vector3(-2,0,46),new Vector3(5,0,61),new Vector3(-5,0,76),new Vector3(2,0,89)})
            {
                var rock=new Vector3(p.x*.4f,p.y,p.z);
                rocks.Add(rock);
                scenery.Place("rocks-"+(rocks.Count%2==0?"b":"a"),rock+Vector3.down*.13f,1.5f,rocks.Count*39,false);
            }
            boat.localScale=Vector3.one*1.12f;
            for(int side=-1;side<=1;side+=2)
                Shape("Finish post",PrimitiveType.Cube,new Vector3(side*6.5f,2,FinishZ),new Vector3(.25f,4,.25f),rim);
            Shape("Finish banner",PrimitiveType.Cube,new Vector3(0,3.8f,FinishZ),new Vector3(13,.65f,.12f),white);
            Shape("Finish line",PrimitiveType.Cube,new Vector3(0,-.08f,FinishZ),new Vector3(13,.025f,.25f),white);
            var cam = new GameObject("Follow camera");
            view = cam.AddComponent<Camera>(); cam.tag = "MainCamera";
            view.orthographic = false; view.fieldOfView = 55f;
            view.clearFlags = CameraClearFlags.SolidColor; view.backgroundColor = new Color(.68f,.84f,.91f);
            view.nearClipPlane=.1f; view.farClipPlane=180;
            ResetBoat();
        }

        Material Mat(Color color)
        {
            var m = new Material(Shader.Find("Unlit/Color")); m.color = color;
            materials.Add(m); return m;
        }

        Transform Shape(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material mat, Transform parent=null)
        {
            var obj=GameObject.CreatePrimitive(type); obj.name=name;
            obj.transform.SetParent(parent,false); obj.transform.localPosition=position; obj.transform.localScale=scale;
            obj.GetComponent<Renderer>().sharedMaterial=mat;
            Destroy(obj.GetComponent<Collider>());
            return obj.transform;
        }

        void Update()
        {
            if(Input.GetKeyDown(KeyCode.R)) ResetBoat();
            if(Input.GetKeyDown(KeyCode.KeypadMultiply))ToggleAutoPlay();
            if(finished || Dead){AnimateRowers();return;}
            elapsed += Time.deltaTime;
            bool both=Input.GetKeyDown(KeyCode.Space);
            if(AutoPlay)DriveAutoPlay();
            else Stroke((both || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)),
                   (both || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)));
            float dt=Time.deltaTime;
            speed *= Mathf.Exp(-.42f*dt); turn *= Mathf.Exp(-2.5f*dt);
            heading += turn*dt;
            boat.rotation=Quaternion.Euler(0,heading,0);
            Vector3 next=boat.position + boat.forward*speed*dt;
            if(TouchesBank(next)){Die();AnimateRowers();return;}
            bool hit=next.z < -8f;
            foreach(var p in rocks)
                if(new Vector2(next.x-p.x,next.z-p.z).sqrMagnitude < 4f) hit=true;
            if(hit)
            {
                if(Time.time>bumpUntil) { bumps++; bumpUntil=Time.time+.65f; }
                // Reject penetrating movement; reverse speed to let the boat escape.
                speed=-Mathf.Max(1.8f,Mathf.Abs(speed)*.55f);
            }
            else boat.position=next;
            boat.position=new Vector3(boat.position.x,Mathf.Sin(Time.time*2.2f)*.035f,boat.position.z);
            if(boat.position.z>=FinishZ) { finished=true;AutoPlay=false; speed=turn=0; }
            AnimateRowers();
        }

        void DriveAutoPlay()
        {
            // The fixed course has a clear lane to the left of every rock.
            // Cheat steering assists heading; propulsion still uses actual strokes/collisions.
            float dx=-4.6f-boat.position.x;
            float desired=Mathf.Atan2(dx,8f)*Mathf.Rad2Deg;
            heading=Mathf.MoveTowardsAngle(heading,desired,90f*Time.deltaTime);turn=0;
            if(Time.time>=nextAutoStroke){Stroke(true,true);nextAutoStroke=Time.time+.48f;}
            speed=Mathf.Min(speed,5.5f);
        }

        void AnimateRowers()
        {
            for(int i=0;i<2;i++)
            {
                float t=(Time.time-strokeTime[i])/.46f;
                float angle=t>=0 && t<1 ? Mathf.Sin(t*Mathf.PI)*52 : 0;
                paddles[i].localRotation=Quaternion.Euler(0,(i==0 ? 1 : -1)*angle,-(i==0?1:-1)*12);
                rowers[i].Pose(t>=0 && t<1?t:0);
            }
        }

        public void Stroke(bool left, bool right)
        {
            if(finished || Dead) return;
            int l=left && Time.time>=readyAt[0] ? 1:0;
            int r=right && Time.time>=readyAt[1] ? 1:0;
            RowingMotion.Stroke(ref speed,ref turn,l,r);
            if(l==1) {strokeTime[0]=Time.time;readyAt[0]=Time.time+.22f;}
            if(r==1) {strokeTime[1]=Time.time;readyAt[1]=Time.time+.22f;}
            strokes+=l+r;
        }

        void LateUpdate()
        {
            if(!boat || !view) return;
            // Follow the boat's heading without inheriting its small water bob.
            float blend=1f-Mathf.Exp(-6f*Time.deltaTime);
            cameraHeading=Mathf.LerpAngle(cameraHeading,heading,blend);
            var anchor=new Vector3(boat.position.x,0,boat.position.z);
            cameraAnchor=Vector3.Lerp(cameraAnchor,anchor,1f-Mathf.Exp(-10f*Time.deltaTime));
            PlaceCamera();
        }

        void PlaceCamera()
        {
            var facing=Quaternion.Euler(0,cameraHeading,0);
            view.transform.position=cameraAnchor+facing*new Vector3(0,3.7f,-5.9f);
            var lookAt=cameraAnchor+facing*new Vector3(0,1.35f,1.3f);
            view.transform.rotation=Quaternion.LookRotation(lookAt-view.transform.position,Vector3.up);
        }

        void ResetBoat()
        {
            boat.position=Vector3.zero;boat.rotation=Quaternion.identity;
            speed=turn=heading=elapsed=0;strokes=bumps=0;finished=false;bumpUntil=0;
            AutoPlay=false;Dead=false;nextAutoStroke=0;
            for(int i=0;i<2;i++) {strokeTime[i]=-10;readyAt[i]=0;}
            cameraHeading=0;cameraAnchor=Vector3.zero;
            if(view) PlaceCamera();
            AnimateRowers();
        }

        void OnGUI()
        {
            if(title==null)
            {
                title=new GUIStyle(GUI.skin.label){fontSize=30,fontStyle=FontStyle.Bold};
                label=new GUIStyle(GUI.skin.label){fontSize=18};
                small=new GUIStyle(GUI.skin.label){fontSize=14};
                button=new GUIStyle(GUI.skin.button){fontSize=18};
            }
            float scale=Mathf.Min(Screen.width/1100f,Screen.height/700f);
            GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(scale,scale,1));
            float w=Screen.width/scale, h=Screen.height/scale;
            var navy=new Color(.08f,.20f,.23f,.94f);
            var cream=new Color(1f,.97f,.87f);
            title.normal.textColor=label.normal.textColor=small.normal.textColor=cream;
            Panel(new Rect(24,24,260,87),navy);
            GUI.Label(new Rect(42,30,230,40),"JUST ROW",title);
            GUI.Label(new Rect(43,76,235,24),"TWO OARS. ONE LITTLE ADVENTURE.",small);
            float progress=Mathf.Clamp01(boat?boat.position.z/FinishZ:0);
            Panel(new Rect(w-275,24,251,87),navy);
            GUI.Label(new Rect(w-255,34,230,28),$"{progress*100:0}%  /  {elapsed:0.0}s",label);
            Panel(new Rect(w-255,76,211,6),new Color(.28f,.40f,.42f));
            Panel(new Rect(w-255,76,211*progress,6),new Color(1f,.70f,.31f));
            Panel(new Rect(w/2-300,h-111,600,88),navy);
            for(int i=0;i<2;i++)
            {
                float x=w/2+(i==0?-282:68);
                var color=i==0?new Color(.94f,.48f,.22f):new Color(.32f,.56f,.85f);
                if(Time.time-strokeTime[i]<.22f)color=cream;
                Panel(new Rect(x,h-95,214,42),color);
                string text=i==0?"A / LEFT  -  ROW":"D / RIGHT  -  ROW";
                if(GUI.Button(new Rect(x,h-95,214,42),text,new GUIStyle(label){alignment=TextAnchor.MiddleCenter}))Stroke(i==0,i==1);
            }
            GUI.Label(new Rect(w/2-65,h-91,132,30),"SPACE",new GUIStyle(label){alignment=TextAnchor.MiddleCenter});
            GUI.Label(new Rect(w/2-75,h-68,152,24),"ROW TOGETHER",new GUIStyle(small){alignment=TextAnchor.MiddleCenter});
            GUI.Label(new Rect(w/2-280,h-48,560,24),"Tap in rhythm   /   R: restart   /   Num *: auto play",new GUIStyle(small){alignment=TextAnchor.MiddleCenter});
            if(AutoPlay)GUI.Label(new Rect(30,122,450,30),"AUTO PLAY ON  -  Num * to stop",label);
            if(Time.time<bumpUntil) GUI.Label(new Rect(w/2-70,170,200,40),"BONK!",title);
            if(finished || Dead)
            {
                Panel(new Rect(w/2-190,h/2-95,380,175),navy);
                GUI.Label(new Rect(w/2-160,h/2-80,330,40),Dead?"GAME OVER":"YOU ROWED IT!",title);
                GUI.Label(new Rect(w/2-160,h/2-32,330,30),Dead?"You hit the riverbank!":$"{elapsed:0.0}s / {strokes} strokes / {bumps} bumps",label);
                if(GUI.Button(new Rect(w/2-140,h/2+12,280,42),"ROW AGAIN  [R]",button)) ResetBoat();
            }
        }

        void Panel(Rect rect,Color color)
        {
            var old=GUI.color;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;
        }

        void OnDestroy() {foreach(var mat in materials) if(mat) Destroy(mat);}

        bool TouchesBank(Vector3 position)
        {
            // Check the rotated hull footprint against the same edges drawn by the shore mesh.
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
            {
                var corner=position+boat.rotation*new Vector3(x*1.03f*1.12f,0,z*2.3f*1.12f);
                if(Mathf.Abs(corner.x)>=RowingScenery.BankWidth(corner.z))return true;
            }
            return false;
        }
        void Die(){Dead=true;AutoPlay=false;speed=turn=0;}
    }
}
