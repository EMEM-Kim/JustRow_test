using UnityEngine;
namespace JustRow.Banner
{
    public class BannerSequence : MonoBehaviour
    {
        [System.Serializable] public class Sample
        {
            public Quaternion rotation;
            public float[] muscles;
        }
        public Animator[] actors=new Animator[4];
        public Sample[] turn, poses;
        public AnimationCurve[] heights=new AnimationCurve[4];
        public const float Duration=6;
        HumanPoseHandler[] handlers;
        HumanPose pose;
        public System.Action<int,HumanPose> record;
        public void Prepare()
        {
            Release();
            handlers=new HumanPoseHandler[4];
            pose=new HumanPose{muscles=new float[HumanTrait.MuscleCount]};
            for(int i=0;i<4;i++){
                var a=actors[i];
                a.Rebind();
                handlers[i]=new HumanPoseHandler(a.avatar,a.transform);
            }
        }
        public void Release(){
            if(handlers==null)return;
            foreach(var h in handlers)h?.Dispose();
            handlers=null;
        }
        public static int Slot(int i)=>i;
        static readonly float[] Facing={13,22,34,41};
        static float Ease(float u)=>Mathf.SmoothStep(0,1,u);
        public void SampleAt(float time)
        {
            for(int i=0;i<4;i++){
                int slot=Slot(i);
                float t=Mathf.Clamp01(time-slot-.2f);
                float cycle=2*Ease(t/.69f);
                float step=Ease(t/.18f)*(1-Ease((t-.47f)/.4f));
                float strike=Ease((t-.54f)/.43f);
                float accent=Mathf.Sin(Mathf.PI*strike);
                float frame=Mathf.Repeat(cycle,1)*(turn.Length-1);
                int k=Mathf.Min((int)frame,turn.Length-2);
                float w=frame-k;
                var a=turn[k];var b=turn[k+1];var end=poses[i];
                // Keep one foot planted. Retarget the assigned pose through the torso, arms and free leg.
                System.Array.Clear(pose.muscles,0,pose.muscles.Length);
                void Set(string name,float value){
                    int j=System.Array.IndexOf(HumanTrait.MuscleName,name);
                    pose.muscles[j]=value;
                }
                foreach(var side in new[]{"Left","Right"}){

                    Set(side+" Upper Leg Front-Back",.29f);
                    Set(side+" Foot Up-Down",.21f);
                    Set(side+" Upper Leg In-Out",-.05f);
                    Set(side+" Lower Leg Stretch",.96f);
                    Set(side+" Arm Down-Up",-.74f);
                    Set(side+" Forearm Stretch",.78f);
                }
                for(int j=0;j<55;j++){
                    float idle=pose.muscles[j];
                    float target=idle;
                    if(j>=37)target=end.muscles[j];
                    if(j<15)target=end.muscles[j]*(i==3?.24f:.36f);
                    if(j>=21&&j<37&&((j<29)==(i==2||i==3)))
                        target=Mathf.Lerp(idle,end.muscles[j],i==3?.50f:.75f);
                    float walking=Mathf.Lerp(a.muscles[j],b.muscles[j],w);
                    pose.muscles[j]=Mathf.Lerp(Mathf.Lerp(idle,target,strike),walking,step);
                }
                void Gesture(string name,float target){
                    int j=System.Array.IndexOf(HumanTrait.MuscleName,name);
                    pose.muscles[j]=Mathf.Lerp(pose.muscles[j],target,strike);
                }
                float tilt=0,pitch=0,lift=0;
                switch(i){
                    case 0: // Dynamic: spring up into a wide, off-balance landing.
                        tilt=-8; pitch=9;
                        lift=.15f*accent;
                        Gesture("Left Arm Down-Up",.33f+accent*.5f);
                        Gesture("Right Arm Down-Up",.12f);
                        Gesture("Right Upper Leg In-Out",.35f);
                        break;
                    case 1: // Standing: a dip, then a high salute.
                        tilt=4; pitch=18*accent;
                        Gesture("Right Arm Down-Up",.97f);
                        Gesture("Right Forearm Stretch",.68f-.7f*accent);
                        Gesture("Right Arm Front-Back",.08f);
                        Gesture("Left Arm Down-Up",-.64f);
                        break;
                    case 2: // Standing: kick up a heel, hands together.
                        tilt=6; pitch=-6;
                        Gesture("Left Lower Leg Stretch",-.44f);
                        Gesture("Left Upper Leg In-Out",.35f);
                        Gesture("Right Forearm Stretch",-.55f);
                        Gesture("Left Forearm Stretch",-.52f);
                        lift=.06f*accent;
                        break;
                    case 3: // Laying: adapt the reclining gesture for the upright lineup.
                        tilt=-10; pitch=-13-12*accent;
                        Gesture("Left Arm Down-Up",.84f);
                        Gesture("Right Arm Down-Up",.68f);
                        Gesture("Left Upper Leg Front-Back",.65f);
                        Gesture("Left Lower Leg Stretch",.45f);
                        break;
                }
                var body=Quaternion.Euler(-15,0,0)*Quaternion.Slerp(a.rotation,b.rotation,w);
                float yaw=180+90*cycle+Facing[i]*Ease((t-.43f)/.48f);
                pose.bodyRotation=Quaternion.Euler(0,yaw,0)*Quaternion.Slerp(Quaternion.identity,body,step)*Quaternion.Euler(pitch*strike,0,tilt*strike);
                pose.bodyPosition=Vector3.up;
                actors[i].transform.localPosition=new Vector3(2.49f-1.66f*slot,0,0);
                if(heights[i]!=null)pose.bodyPosition+=Vector3.up*(heights[i].Evaluate(time)+lift)/actors[i].humanScale;
                record?.Invoke(i,pose);
                handlers[i].SetHumanPose(ref pose);
            }
        }
    }
}









