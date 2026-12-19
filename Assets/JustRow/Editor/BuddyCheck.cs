using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Linq;
using MagicaCloth2;
using FIMSpace.FProceduralAnimation;
namespace JustRow {
[InitializeOnLoad]
public static class BuddyCheck {
    const string Key="JustRow.BuddyCheck";
    static RowingCharacter player;
    static int frame,simulations,waiting;
    static float peak, ankleError,idle,active,settled;
    static Vector3 rest,foot,origin;
    static Transform anchor,tip,ankle,other,hips;
    static float centerY,imbalance,low,high;
    static int flips,sign;
    static BuddyCheck(){
        if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;
    }
    public static void Run(){
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick(){
        if(!EditorApplication.isPlaying || !Application.isPlaying)return;
        try {
            if(!player){
                Time.captureFramerate=60;
                player=new GameObject("Test rower").AddComponent<RowingCharacter>();
                player.Build(-1);
                var rig=player.GetComponentsInChildren<Transform>();
                anchor=rig.First(t=>t.name=="Hip spring 0");
                tip=rig.First(t=>t.name=="Hip tip 0");
                other=rig.First(t=>t.name=="Hip tip 1");
                hips=rig.First(t=>t.name.EndsWith(":Hips"));
                centerY=.04f-.09f; // pivot height plus rest tip height, relative to the hips
                ankle=rig.First(t=>t.name.EndsWith(":LeftFoot"));
                var skin=player.GetComponentInChildren<SkinnedMeshRenderer>();
                var mesh=skin.sharedMesh;
                var vertices=mesh.vertices;var weights=mesh.boneWeights;
                int first=mesh.bindposes.Length-2;
                float top=0,bottom=0;
                for(int i=0;i<weights.Length;i++){
                    var w=weights[i];
                    float strength=(w.boneIndex0>=first?w.weight0:0)+(w.boneIndex1>=first?w.weight1:0)+
                        (w.boneIndex2>=first?w.weight2:0)+(w.boneIndex3>=first?w.weight3:0);
                    float height=skin.transform.TransformPoint(vertices[i]).y-hips.position.y;
                    if(height>=.055f)top=Mathf.Max(top,strength);
                    if(height<=-.115f)bottom=Mathf.Max(bottom,strength);
                }
                Debug.Log($"PANEL weights upper={top} lower={bottom}");
                if(top<=bottom||bottom>.142f)throw new System.Exception("Incorrect panel falloff");
                origin=tip.position;rest=tip.localPosition;foot=ankle.position;
                MagicaManager.OnPostSimulation+=Sample;
            }
            var cloths=player.GetComponentsInChildren<MagicaCloth>();
            var spring=cloths.First(c=>c.SerializeData.clothType==ClothProcess.ClothType.BoneSpring);
            var fabric=cloths.First(c=>c.SerializeData.clothType==ClothProcess.ClothType.MeshCloth);
            var legs=player.GetComponent<LegsAnimator>();
            if(++waiting>12000)throw new System.Exception("Rig initialization timeout");
            if(!fabric.IsValid()||!spring.IsValid()||!legs.LegsInitialized)return;
            frame++;
            float phase=frame<90||frame>=190?0:(frame-90)%55/28f;


            if(frame>20)ankleError=Mathf.Max(ankleError,Vector3.Distance(ankle.position,foot));
            player.Pose(phase>1?0:phase);
            if(frame>260&&simulations>240){
                Debug.Log($"RIG CHECK settled={settled} fabric={fabric.IsValid()} reversals={flips} low={low} high={high} residual={imbalance} idle={idle} active={active} simulations={simulations} dt={Time.deltaTime} time={Time.time} legs={legs.LegsInitialized} spring={spring.IsValid()} swing={peak} ankle={ankleError}");
                Finish(flips>=2&&imbalance<.002f&&low<-.07f&&high>.07f&&idle<.001f&&settled<.001f&&active>.075f&&peak>.001f&&peak<.25f&&ankleError<.04f?0:1);
            }
        }catch(System.Exception ex){Debug.LogException(ex);Finish(1);}
    }
    static void Sample(){
        simulations++;
        float left=tip.position.y-hips.position.y-centerY;
        float right=other.position.y-hips.position.y-centerY;
        if(frame>2){
            imbalance=Mathf.Max(imbalance,Mathf.Abs(left+right));
            low=Mathf.Min(left,low);high=Mathf.Max(left,high);
            if(Mathf.Abs(left)>.035f){
                int next=left>0?1:-1;
                if(sign!=0&&sign!=next)flips++;
                sign=next;
            }
        }
        var displacement=Vector3.Distance(tip.position,origin);
        if(frame<90)idle=Mathf.Max(idle,displacement);
        else if(frame>220)settled=Mathf.Max(settled,displacement);
        else active=Mathf.Max(active,displacement);
        peak=Mathf.Max(peak,Vector3.Distance(tip.position,anchor.position+player.transform.rotation*rest));
    }
    static void Finish(int code){
        MagicaManager.OnPostSimulation-=Sample;
        SessionState.EraseBool(Key);
        EditorApplication.update-=Tick;
        EditorApplication.Exit(code);
    }
}
}
