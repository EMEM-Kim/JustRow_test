using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace JustRow
{
    public sealed partial class RowingCharacter : MonoBehaviour
    {
        Transform model, hips, head;
        public Vector3 NameAnchor => head ? head.position+Vector3.up*1.47f+transform.right*(side*(transform.localPosition.z<0?.59f:.19f)) : transform.position+Vector3.up*2.5f;
        Transform[] bones;
        Quaternion[] rest;
        readonly System.Collections.Generic.List<Material> skins=new System.Collections.Generic.List<Material>();
        static readonly string[] Colors={"Red","Yellow","Orange","Green"};
        int side;
        public Transform Oar {get;set;}
        Transform spine;
        Vector3 spineRest;
        float breathPhase, breathRate, idleBlend;
        [System.Serializable] class MotionFrame { public Vector3[] joints; }
        [System.Serializable] class MotionData { public string[] names; public MotionFrame[] frames; }
        static MotionData paddling;
        static readonly int[] mirrorA={6,7,8,9,14,15,16},mirrorB={10,11,12,13,17,18,19};
        Transform neck, leftShoulder, rightShoulder;
        Vector3[] sampled=new Vector3[20];
        float anatomicalSign;
        readonly Vector3[] palmOffsets=new Vector3[2];
        [System.Serializable] public class GripCalibration { public Vector3 left,right; }
        public GripCalibration Calibration=>new GripCalibration{left=palmOffsets[0],right=palmOffsets[1]};
        Transform shaft,blade;
        public Vector3 Palm(int hand)=>limbs[hand,5].TransformPoint(palmOffsets[hand]);
        public float GripError
        {
            get
            {
                if(!Oar)return float.PositiveInfinity;
                float error=0;
                for(int i=0;i<2;i++){var p=Oar.InverseTransformPoint(Palm(i));error=Mathf.Max(error,new Vector2(p.y,p.z).magnitude);}
                return error;
            }
        }
        public bool UsesPaddling => paddling!=null && paddling.frames.Length>120;
        Transform[,] limbs=new Transform[2,6];
        public void Build(int seatSide,int colorIndex=-1)
        {
            side=seatSide;
            if(colorIndex<0)colorIndex=side<0?0:1;
            model=Instantiate(Resources.Load<GameObject>("ThumbBuddy/ThumbBuddy_"+Colors[colorIndex]),transform).transform;
            foreach(var a in model.GetComponentsInChildren<Animator>())a.enabled=false;
            foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>()){
                var bind=r.sharedMesh.bindposes;var rig=r.bones;
                var matrices=bind.Select(m=>r.transform.localToWorldMatrix*m.inverse).ToArray();
                foreach(var t in model.GetComponentsInChildren<Transform>()){
                    int id=System.Array.IndexOf(rig,t);
                    if(id>=0)t.SetPositionAndRotation(matrices[id].GetColumn(3),matrices[id].rotation);
                }
                r.sharedMaterials=r.sharedMaterials.Select(source=>{
                    string hex=source.name switch{
                        "Red"=>"EE363D","Yellow"=>"FFCF16","Green"=>"39BC58","Orange"=>"FF801B",
                        "White"=>"FFF9EF","Nose"=>"F37A69","Pupil"=>"24192A","Smile"=>"672837",_=>"913843"};
                    ColorUtility.TryParseHtmlString("#"+hex,out var tint);
                    var mat=new Material(Shader.Find("Legacy Shaders/Specular")){color=tint};
                    mat.SetColor("_SpecColor",new Color(.21f,.20f,.19f,1f));
                    mat.SetFloat("_Shininess",.16f);
                    skins.Add(mat);return mat;
                }).ToArray();
                r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;r.updateWhenOffscreen=true;
            }
            model.localScale*=1.28f;
            bones=model.GetComponentsInChildren<Transform>();
            rest=bones.Select(b=>b.localRotation).ToArray();
            hips=Bone("Hips");
            spine=Bone("Spine");
            spineRest=spine.localPosition;
            breathPhase=colorIndex*2.4f;
            float period=colorIndex switch {0=>3.2f,1=>4.1f,2=>3.53f,_=>3.84f};
            breathRate=2*Mathf.PI/period;
            neck=Bone("Neck");leftShoulder=Bone("LeftShoulder");rightShoulder=Bone("RightShoulder");
            if(paddling==null)paddling=JsonUtility.FromJson<MotionData>(Resources.Load<TextAsset>("RowingMotion/Paddling").text);
            head=Bone("Head");
            string[] suffix={"UpLeg","Leg","Foot","Arm","ForeArm","Hand"};
            for(int i=0;i<2;i++)for(int j=0;j<6;j++)limbs[i,j]=Bone((i==0?"Left":"Right")+suffix[j]);
            anatomicalSign=Mathf.Sign(transform.InverseTransformPoint(limbs[0,0].position).x);
            PrepareFall(colorIndex);
            for(int i=0;i<2;i++)palmOffsets[i]=FindPalmOffset(limbs[i,5]);
            foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;
            ConfigureLowerBody();
            Pose(0);
        }
        [System.Serializable] class FallJoint { public string name; public Quaternion delta; }
        [System.Serializable] class FallPose { public FallJoint[] bones; }
        [System.Serializable] class FallSet { public FallPose[] poses; }
        static FallSet falls;
        Quaternion[] launch,fall;
        public int FallIndex {get;private set;}
        void PrepareFall(int index){
            FallIndex=index;
            if(falls==null)falls=JsonUtility.FromJson<FallSet>(Resources.Load<TextAsset>("ThumbBuddy/WaterfallPoses").text);
            launch=new Quaternion[bones.Length];
            fall=(Quaternion[])rest.Clone();
            // Waterfall_Smooth armature-space deltas. Convert into the FBX bind basis.
            var rotations=bones.Select(t=>t.rotation).ToArray();
            float x=anatomicalSign;
            float z=Mathf.Sign(transform.InverseTransformVector(Bone("LeftToeBase").position-limbs[0,2].position).z);
            foreach(var joint in falls.poses[index].bones){
                int i=System.Array.FindIndex(bones,t=>t.name==joint.name);
                if(i<0)continue;
                var q=joint.delta;
                var d=new Quaternion(z*q.x,x*z*q.y,x*q.z,q.w);
                rotations[i]=transform.rotation*d*Quaternion.Inverse(transform.rotation)*rotations[i];
            }
            for(int i=0;i<bones.Length;i++){
                int parent=System.Array.IndexOf(bones,bones[i].parent);
                if(parent>=0)fall[i]=Quaternion.Inverse(rotations[parent])*rotations[i];
            }
        }
        public void BeginFall(){
            for(int i=0;i<bones.Length;i++)launch[i]=bones[i].localRotation;
            if(legs)legs.enabled=false;
            remaining=idleBlend=0;
            Recoil(0,Vector3.zero,0);
        }
        public void FallAt(float t){
            float blend=Mathf.SmoothStep(0,1,t/(.16f+.022f*FallIndex));
            for(int i=0;i<bones.Length;i++)bones[i].localRotation=Quaternion.Slerp(launch[i],fall[i],blend);
            spine.localPosition=spineRest;
        }
        public void EndFall(){if(legs)legs.enabled=true;}
        Vector3 FindPalmOffset(Transform hand)
        {
            Vector3 sum=Vector3.zero;float weight=0;
            foreach(var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh=renderer.sharedMesh;var rig=renderer.bones;
                int index=System.Array.IndexOf(rig,hand);if(index<0)continue;
                var vertices=mesh.vertices;var weights=mesh.boneWeights;
                for(int v=0;v<vertices.Length;v++)
                {
                    var w=weights[v];
                    float influence=HandWeight(rig,w.boneIndex0,w.weight0,hand)+HandWeight(rig,w.boneIndex1,w.weight1,hand)
                        +HandWeight(rig,w.boneIndex2,w.weight2,hand)+HandWeight(rig,w.boneIndex3,w.weight3,hand);
                    if(influence<.6f)continue;
                    sum+=mesh.bindposes[index].MultiplyPoint3x4(vertices[v])*influence;weight+=influence;
                }
            }
            return weight>0?sum/weight:Vector3.zero;
        }
        static float HandWeight(Transform[] rig,int index,float weight,Transform hand)
            =>weight>0 && index<rig.Length && (rig[index]==hand || rig[index].IsChildOf(hand))?weight:0;
        Transform Bone(string name)=>bones.First(b=>b.name==name || b.name=="mixamorig:"+name || b.name=="mixamorig"+name);
        void Aim(Transform b,Transform c,Vector3 direction)
        {
            b.rotation=Quaternion.FromToRotation(c.position-b.position,transform.TransformDirection(direction))*b.rotation;
        }
        public void Pose(float pull)
        {
            if(!model)return;
            for(int i=0;i<bones.Length;i++)bones[i].localRotation=rest[i];
            spine.localPosition=spineRest;
            model.localPosition=Vector3.zero;
            model.position+=transform.TransformPoint(new Vector3(0,1.08f,0))-hips.position;
            Balance(pull);
            if(UsesPaddling){PosePaddling(Mathf.Clamp01(pull));return;}
            spine.rotation=Quaternion.AngleAxis(12-pull*32,transform.right)*spine.rotation;
            for(int i=0;i<2;i++)
            {
                Aim(limbs[i,3],limbs[i,4],new Vector3(side*.5f,-.65f,.55f-pull*.3f));
                Aim(limbs[i,4],limbs[i,5],new Vector3(side*.6f,-.05f,.65f-pull*.65f));
            }
            if(Oar)for(int i=0;i<2;i++)
            {
                var target=Oar.TransformPoint(new Vector3(side*(i==0?.08f:.32f),0,0));
                Reach(limbs[i,3],limbs[i,4],limbs[i,5],target);
            }
        }
        void PosePaddling(float phase)
        {
            // One right-side stroke from the licensed Mixamo performance; recovery
            // blends back to the catch so repeated key presses have no hard seam.
            const float releasePhase=.60f;
            float frame=Mathf.Lerp(55,119,phase/releasePhase);
            int lo=Mathf.FloorToInt(frame),hi=Mathf.Min(lo+1,paddling.frames.Length-1);
            float recovery=Mathf.SmoothStep(0,1,Mathf.InverseLerp(releasePhase,1,phase));
            for(int j=0;j<sampled.Length;j++)
            {
                var p=Vector3.Lerp(paddling.frames[lo].joints[j],paddling.frames[hi].joints[j],frame-lo);
                sampled[j]=Vector3.Lerp(p,paddling.frames[55].joints[j],recovery);
            }
            // Mirror the joint labels as well as positions for the opposite seat.
            if(side*anatomicalSign<0)
            {
                for(int k=0;k<mirrorA.Length;k++)
                {int a=mirrorA[k],b=mirrorB[k];var tmp=sampled[a];sampled[a]=sampled[b];sampled[b]=tmp;}
            }
            for(int j=0;j<sampled.Length;j++)sampled[j].x*=side;
            // Add a smooth hip hinge to the captured motion, including the arms,
            // so the hands and paddle remain in the same retargeted pose.
            float forwardLean=8f+8f*(.5f+.5f*Mathf.Cos(phase*Mathf.PI*2));
            if(Application.isPlaying){
                // Only lift the torso. The paddle is fitted to both palms below.
                bool idle=phase<=0 && remaining<=0;
                idleBlend=Mathf.MoveTowards(idleBlend,idle?1f:0f,Time.deltaTime*(idle?1.8f:9f));
                float inhale=(.5f-.5f*Mathf.Cos(Time.time*breathRate+breathPhase))
                    *Mathf.SmoothStep(0,1,idleBlend);
                spine.position+=transform.TransformVector(Vector3.up*(.038f*inhale));
                forwardLean-=3.2f*inhale;
            }
            var hinge=Quaternion.AngleAxis(forwardLean,Vector3.right);
            var pivot=sampled[1];
            for(int j=2;j<=13;j++)sampled[j]=pivot+hinge*(sampled[j]-pivot);
            Vector3 up=(sampled[4]-sampled[1]).normalized;
            Vector3 lateral=(sampled[7]-sampled[11]).normalized*anatomicalSign;
            Vector3 forward=Vector3.Cross(lateral,up).normalized;
            Vector3 restUp=(neck.position-spine.position).normalized;
            Vector3 restLateral=(leftShoulder.position-rightShoulder.position).normalized*anatomicalSign;
            var restBasis=Quaternion.LookRotation(Vector3.Cross(restLateral,restUp),restUp);
            var animatedBasis=Quaternion.LookRotation(transform.TransformDirection(forward),transform.TransformDirection(up));
            spine.rotation=Quaternion.Slerp(Quaternion.identity,animatedBasis*Quaternion.Inverse(restBasis),.86f)*spine.rotation;
            for(int i=0;i<2;i++)
            {
                int arm=i==0?7:11;

                Aim(limbs[i,3],limbs[i,4],sampled[arm+1]-sampled[arm]);
                Aim(limbs[i,4],limbs[i,5],sampled[arm+2]-sampled[arm+1]);
            }
            // The paddle follows the captured two-hand grip instead of forcing
            // captured arms back onto the old horizontal procedural oar.
            if(Oar)
            {
                var a=Palm(0);var b=Palm(1);
                var lower=a.y<b.y?a:b;var upper=a.y<b.y?b:a;
                var direction=(lower-upper).normalized;
                // Rotate the whole upper body around the spine so the blade cuts the
                // water on the power stroke. The pelvis and both feet remain planted.
                const float reach=1.72f, bladeLength=.84f, overlap=.11f;
                var tip=lower+direction*((reach+bladeLength-overlap)*Oar.lossyScale.x);
                var lever=transform.InverseTransformVector(tip-spine.position);
                float pivotY=transform.InverseTransformPoint(spine.position).y;
                float radius=Mathf.Sqrt(lever.x*lever.x+lever.y*lever.y);
                float dip=Mathf.Asin(Mathf.Clamp((pivotY+.49f)/Mathf.Max(radius,.01f),0,1));
                float power=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.01f,.24f,phase))*
                    (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.57f,.86f,phase)));
                float tilt=Mathf.Clamp((dip+Mathf.Atan2(lever.y,side*lever.x))*Mathf.Rad2Deg,0,36);
                spine.rotation=Quaternion.AngleAxis(-side*tilt*power,transform.forward)*spine.rotation;
                a=Palm(0);b=Palm(1);
                lower=a.y<b.y?a:b;upper=a.y<b.y?b:a;
                direction=(lower-upper).normalized;
                Oar.position=(lower+upper)*.5f;
                Oar.rotation=transform.rotation*Quaternion.FromToRotation(Vector3.right*side,transform.InverseTransformDirection(direction));
                if(!shaft){shaft=Oar.Find("Oar shaft");blade=Oar.Find("Oar blade");}
                float separation=Vector3.Distance(a,b)/Oar.lossyScale.x;
                float start=-separation*.5f-.12f,end=separation*.5f+reach;
                shaft.localPosition=new Vector3(side*(start+end)*.5f,0,0);
                shaft.localScale=new Vector3(end-start,.09f,.09f);
                blade.localScale=new Vector3(bladeLength,.12f,.43f);
                blade.localPosition=new Vector3(side*(end+bladeLength*.5f-overlap),0,0);
            }
        }
        void Reach(Transform upper,Transform lower,Transform hand,Vector3 target)
        {
            var origin=upper.position;
            float a=Vector3.Distance(origin,lower.position),b=Vector3.Distance(lower.position,hand.position);
            var direction=target-origin;
            float distance=Mathf.Clamp(direction.magnitude,Mathf.Abs(a-b)+.001f,a+b-.001f);
            direction.Normalize();
            var pole=Vector3.ProjectOnPlane(transform.forward+transform.right*side*.4f,direction).normalized;
            float along=(a*a-b*b+distance*distance)/(2*distance);
            var elbow=origin+direction*along+pole*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            upper.rotation=Quaternion.FromToRotation(lower.position-origin,elbow-origin)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,target-lower.position)*lower.rotation;
        }
        static void Release(Object item){
            if(!item)return;
            if(Application.isPlaying)Destroy(item);else DestroyImmediate(item);
        }
        void OnDestroy(){Release(springMesh);foreach(var m in skins)Release(m);}
    }
}
