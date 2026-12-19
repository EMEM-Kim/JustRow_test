using System.Linq;
using UnityEngine;
using FIMSpace.FProceduralAnimation;
using MagicaCloth2;

namespace JustRow {
    public sealed partial class RowingCharacter {
        LegsAnimator legs;
        Mesh springMesh;
        MagicaCloth cloth, fabric;
        float priorPhase, remaining;
        const float SettleSeconds=.52f;
        bool fabricActive;
        readonly Vector3[] travel=new Vector3[2];
        readonly Vector3[] centers=new Vector3[2];
        readonly Transform[] anchors=new Transform[2];
        readonly Transform[] tips=new Transform[2];
        static readonly Vector3 TipRest=new Vector3(0,-.09f,-.28f);
        // Limit secondary motion when a boat teleports or repeated strokes stack.
        void LimitTravel(){
            if(!cloth || !cloth.IsValid())return;
            for(int i=0;i<2;i++){
                centers[i]=hips.TransformPoint(home[i])+transform.TransformVector(TipRest);
                var target=anchors[i].position+transform.TransformVector(TipRest);
                var follow=Vector3.ClampMagnitude(transform.InverseTransformVector(tips[i].position-target),.085f);
                travel[i]=transform.InverseTransformVector(target-centers[i])+follow;
            }
            // The torso already supplies the common heave. Keep only the opposing
            // vertical movement from the two tips, preserving their lateral inertia.
            float lift=Mathf.Clamp((travel[1].y-travel[0].y)*.5f,-.185f,.185f);
            for(int i=0;i<2;i++){
                var planar=Vector3.ClampMagnitude(new Vector3(travel[i].x,0,travel[i].z),.109f);
                planar.y=i==0?-lift:lift;
                tips[i].position=centers[i]+transform.TransformVector(planar)*Mathf.SmoothStep(0,1,remaining/SettleSeconds);
            }
        }
        void OnEnable(){if(Application.isPlaying)MagicaManager.OnPostSimulation+=LimitTravel;}
        void OnDisable(){MagicaManager.OnPostSimulation-=LimitTravel;}
        readonly Vector3[] home=new Vector3[2];
        readonly Vector3[] lag=new Vector3[2];
        readonly Vector3[] velocity=new Vector3[2];

        // A pair of damped anchors tracks the reversal of the torso. The tips are
        // simulated by Magica and receive a single impulse at each change of direction.
        void Recoil(float phase, Vector3 shift, float dt){
            bool catchPull=phase>=.13f && (priorPhase<.13f || phase<priorPhase);
            bool release=phase>=.54f && priorPhase<.54f;
            priorPhase=phase;
            if(cloth && cloth.IsValid() && (catchPull||release)){
                Vector3 kick=release?new Vector3(side*.45f,-.8f,.4f):new Vector3(-side*.6f,1,-.7f);
                if(fabric && fabric.IsValid())fabric.AddForce(transform.TransformDirection(kick),release?1.07f:1.32f);
                cloth.AddForce(transform.TransformDirection(kick),release?1.55f:1.9f);
            }
            dt=Mathf.Min(dt,.09f);
            bool stroking=phase>0 && phase<1;
            remaining=stroking?SettleSeconds:Mathf.Max(0,remaining-dt);
            // Once the last stroke has settled, neither boat drift nor turning may
            // excite a passenger who has not pressed their paddle key.
            if(fabric && fabric.IsValid() && fabricActive!=(remaining>0)){
                fabricActive=remaining>0;
                fabric.SerializeData.blendWeight=fabricActive?1:0;
                fabric.SetParameterChange();
                fabric.ResetCloth();
            }
            if(remaining<=0){
                for(int i=0;i<2;i++){
                    velocity[i]=lag[i]=Vector3.zero;
                    anchors[i].localPosition=home[i];
                }
                return;
            }
            int n=Mathf.Max(1,Mathf.CeilToInt(dt*120));
            float h=dt/n;
            for(int i=0;i<2;i++){
                float lateral=i==0?-1f:1f;
                float frequency=19f+lateral*side*2f;
                // Drive the roll from the lateral weight transfer, not a free-running cycle.
                var target=new Vector3(shift.x,shift.x*lateral*1.65f,shift.z);
                if(catchPull)velocity[i]+=new Vector3(.28f*lateral,.69f*side*lateral,-.36f);
                if(release)velocity[i]+=new Vector3(-.38f*lateral,-.92f*side*lateral,.41f);
                for(int k=0;k<n;k++){
                    velocity[i]+=((target-lag[i])*(frequency*frequency)-velocity[i]*8.8f)*h;
                    lag[i]+=velocity[i]*h;
                }
                var offset=(lag[i]-target)*1.55f;
                // The outside hip rises on the catch and drops on the return.
                offset.y=offset.y*.69f+target.y*3.65f*Mathf.Cos(phase*Mathf.PI);
                offset=Vector3.ClampMagnitude(offset,.202f)*Mathf.SmoothStep(0,1,remaining/SettleSeconds);
                anchors[i].position=hips.TransformPoint(home[i])+transform.TransformVector(offset);
            }
        }
        readonly Vector3[] ankles=new Vector3[2];
        readonly Quaternion[] soles=new Quaternion[2];

        void ConfigureLowerBody(){
            var skin=model.GetComponentInChildren<SkinnedMeshRenderer>();
            springMesh=Instantiate(skin.sharedMesh);
            var rig=skin.bones.ToList();
            var bind=springMesh.bindposes.ToList();
            var roots=new Transform[2];
            int first=rig.Count;
            for(int i=0;i<2;i++){
                var root=anchors[i]=new GameObject("Hip spring "+i).transform;
                root.SetParent(hips,true);
                root.SetPositionAndRotation(hips.position+transform.TransformVector(new Vector3(i==0?-.21f:.21f,.04f,-.06f)),transform.rotation);
                home[i]=root.localPosition;
                roots[i]=new GameObject("Spring pivot "+i).transform;
                roots[i].SetParent(root,false);
                var tip=tips[i]=new GameObject("Hip tip "+i).transform;
                tip.SetParent(roots[i],false);
                tip.localPosition=TipRest;
                rig.Add(tip);
                bind.Add(tip.worldToLocalMatrix*skin.transform.localToWorldMatrix);
            }
            var vertices=springMesh.vertices;
            // The flat-colour FBX has no UVs. Project the cloth panel in bind space
            // for Magica's tangent directions, leaving authored UVs untouched.
            var panelUV=springMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)
                ? null : new Vector2[vertices.Length];
            var weights=springMesh.boneWeights;
            var panel=new VertexAttribute[vertices.Length];
            for(int j=0;j<vertices.Length;j++){
                var v=transform.InverseTransformVector(skin.transform.TransformPoint(vertices[j])-hips.position);
                if(panelUV!=null)panelUV[j]=new Vector2(.5f+v.x*.25f,.4f+v.y*.25f);
                var delta=new Vector3((Mathf.Abs(v.x)-.21f)/.36f,(v.y-.055f)/.39f,(v.z+.36f)/.455f);
                // A pinned border follows the skin. Only the interior of the rear panel flutters.
                // Fade the response across the crease. The lower edge follows the
                // skeleton with just 12% of the extra spring influence and no free cloth.
                float upper=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.115f,.055f,v.y));
                panel[j]=upper>.5f && delta.sqrMagnitude<.65f ? VertexAttribute.Move :
                    delta.sqrMagnitude<1.55f ? VertexAttribute.Fixed : VertexAttribute.Invalid;
                float w=.94f*Mathf.Lerp(.12f,1f,upper)*Mathf.SmoothStep(0,1,1-delta.sqrMagnitude)*Mathf.Clamp01(Mathf.Abs(v.x)/.09f);
                if(w<.001f)continue;
                var b=weights[j];
                float f=(1-w)/(b.weight0+b.weight1+b.weight2);
                b.weight0*=f;b.weight1*=f;b.weight2*=f;
                b.boneIndex3=first+(v.x<0?0:1);b.weight3=w;weights[j]=b;
            }
            if(panelUV!=null)springMesh.uv=panelUV;
            springMesh.bindposes=bind.ToArray();springMesh.boneWeights=weights;
            skin.bones=rig.ToArray();skin.sharedMesh=springMesh;skin.quality=SkinQuality.Bone4;
            if(!Application.isPlaying)return;
            var host=new GameObject("Hip dynamics");
            host.SetActive(false);host.transform.SetParent(transform,false);
            cloth=host.AddComponent<MagicaCloth>();
            var data=cloth.SerializeData;
            data.clothType=ClothProcess.ClothType.BoneSpring;
            data.rootBones.AddRange(roots);
            data.updateMode=ClothUpdateMode.Normal;
            data.cullingSettings.cameraCullingMode=CullingSettings.CameraCullingMode.Off;
            data.gravity=0;
            data.inertiaConstraint.worldInertia=0f;
            data.inertiaConstraint.localInertia=.88f;
            data.springConstraint.limitDistance=.09f;
            data.springConstraint.springPower=.041f;
            cloth.OnBuildComplete+=(c,ok)=>Debug.Log("ThumbBuddy spring built="+ok);
            IsolateCloth(data);
            host.SetActive(true);
            var panelHost=new GameObject("Rear fabric");
            panelHost.SetActive(false);panelHost.transform.SetParent(transform,false);
            fabric=panelHost.AddComponent<MagicaCloth>();
            var panelData=fabric.SerializeData;
            panelData.clothType=ClothProcess.ClothType.MeshCloth;
            panelData.sourceRenderers.Add(skin);
            panelData.updateMode=ClothUpdateMode.Normal;
            panelData.animationPoseRatio=.84f;
            panelData.blendWeight=0;
            panelData.gravity=.65f;
            panelData.inertiaConstraint.worldInertia=0;
            panelData.motionConstraint.useMaxDistance=true;
            panelData.motionConstraint.maxDistance=new CurveSerializeData(.055f);
            panelData.cullingSettings.cameraCullingMode=CullingSettings.CameraCullingMode.Off;
            IsolateCloth(panelData);
            fabric.GetSerializeData2().vertexAttributeList.Add(panel);
            fabric.OnBuildComplete+=(c,ok)=>Debug.Log("ThumbBuddy fabric built="+ok);
            panelHost.SetActive(true);
            var deck=new GameObject("Ankle reference").transform;
            deck.SetParent(transform,false);
            deck.localPosition=Vector3.up*.54f;
            legs=gameObject.AddComponent<LegsAnimator>();
            legs.Hips=hips;legs.UseGluing=false;legs.User_HipsBlend=0;
            legs.RaycastStyle=LegsAnimator.ERaycastStyle.NoRaycasting;
            for(int i=0;i<2;i++){
                var leg=new LegsAnimator.Leg{BoneStart=limbs[i,0],BoneMid=limbs[i,1],BoneEnd=limbs[i,2],
                    BoneFeet=Bone((i==0?"Left":"Right")+"ToeBase"),OppositeLegIndex=1-i,
                    Side=i==0?LegsAnimator.ELegSide.Left:LegsAnimator.ELegSide.Right};
                legs.Legs.Add(leg);
            }
            legs.Legs_RefreshLegsOwner();
            legs.Initialize_BaseTransform(deck);
            legs.Finders_RefreshAllLegsAnkleAxes();
        }

        static void IsolateCloth(ClothSerializeData data){
            data.colliderCollisionConstraint.mode=ColliderCollisionConstraint.Mode.None;
            data.selfCollisionConstraint.selfMode=SelfCollisionConstraint.SelfCollisionMode.None;
            data.selfCollisionConstraint.syncMode=SelfCollisionConstraint.SelfCollisionMode.None;
        }
        void Balance(float phase){
            // Capture the unbent stance before shifting the pelvis. Targets move with the boat.
            for(int i=0;i<2;i++){
                ankles[i]=limbs[i,2].position;
                soles[i]=limbs[i,2].rotation;
            }
            float drive=Mathf.Sin(Mathf.PI*Mathf.Clamp01(phase));
            var shift=new Vector3(side*.058f*drive,-.065f*drive,-.063f*drive);
            model.position+=transform.TransformVector(shift+Vector3.down*.014f);
            Recoil(phase,shift,Application.isPlaying?Time.deltaTime:1f/104f);
            for(int i=0;i<2;i++){
                if(!legs || !legs.LegsInitialized)
                    Reach(limbs[i,0],limbs[i,1],limbs[i,2],ankles[i]);
                limbs[i,2].rotation=soles[i];
                if(legs && legs.LegsInitialized)legs.User_OverwriteIKCoords(i,ankles[i],soles[i]);
            }
        }
    }
}
