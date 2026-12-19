using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Collections.Generic;
public static partial class BannerBuilder
{
 public static void Audit(){
   EditorSceneManager.OpenScene(Root+"RowBanner.unity");
   foreach(var p in GameObject.Find("ThumbBuddy Quartet").GetComponentsInChildren<Animator>()){
     p.Rebind();p.Update(0);
     var rig=Enumerable.Range(0,(int)HumanBodyBones.LastBone).Select(i=>(HumanBodyBones)i).ToArray();
     var missing=rig.Where(k=>HumanTrait.RequiredBone((int)k)&&!p.GetBoneTransform(k)).ToArray();
     var mapped=rig.Count(k=>p.GetBoneTransform(k));
     var seen=new List<string>();
     int blends=0;
     using var handler=new HumanPoseHandler(p.avatar,p.transform);
     var pose=new HumanPose();
     var skin=p.GetComponentInChildren<SkinnedMeshRenderer>();
     var arm=p.GetBoneTransform(HumanBodyBones.RightUpperArm);
     Debug.Log("MAP "+p.name+" "+arm.name+" "+System.Array.IndexOf(skin.bones,arm)+" "+p.GetBoneTransform(HumanBodyBones.RightHand).name);
     var limbs=new[]{HumanBodyBones.LeftUpperArm,HumanBodyBones.RightUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.RightLowerArm,HumanBodyBones.LeftUpperLeg,HumanBodyBones.RightUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.RightLowerLeg};
     var rot=limbs.Select(k=>new List<Quaternion>()).ToArray();
     for(int f=0;f<360;f++){
       if(p.IsInTransition(0))blends++;
       string n=p.GetCurrentAnimatorClipInfo(0)[0].clip.name;
       if(seen.LastOrDefault()!=n)seen.Add(n);
       float t=f/60f-JustRow.Banner.BannerSequence.Slot(System.Array.IndexOf(colors,p.name));
       if(t>1&&t<4.2f&&f%12==0){
            handler.GetHumanPose(ref pose);
            Debug.Log("POSE "+p.name+" "+t+" "+pose.muscles[48]+" "+arm.localEulerAngles+" "+p.GetBoneTransform(HumanBodyBones.RightHand).position);
       }
       if(t>.2f&&t<1.2f)for(int j=0;j<limbs.Length;j++)rot[j].Add(p.GetBoneTransform(limbs[j]).localRotation);
       p.Update(1f/60);
     }
     var angles=rot.Select(list=>list.Max(a=>list.Max(b=>Quaternion.Angle(a,b)))).ToArray();
     Debug.Log($"AUDIT {p.name} human={p.isHuman} valid={p.avatar.isValid} mapped={mapped} missingRequired={missing.Length} active={string.Join("/",seen)} blendingFrames={blends} arm={angles.Take(4).Max():F1} leg={angles.Skip(4).Max():F1}");
     if(!p.isHuman||!p.avatar.isValid||missing.Length>0||angles.Max()<5||seen.Count!=4)throw new System.Exception("Rig validation failed");
   }
 }
}


