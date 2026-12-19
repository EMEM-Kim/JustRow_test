using UnityEditor;
using UnityEngine;
using System.Linq;
using System.IO;
public static partial class BannerBuilder {
 const string Model=Root+"Buddy.fbx";
 public static void ImportRig(){
    if(!File.Exists(Model))File.Copy("Assets/JustRow/Resources/ThumbBuddy/ThumbBuddy_Red.fbx",Model);
    AssetDatabase.ImportAsset(Model);
    foreach(var path in Directory.GetFiles(Root+"Motions","*.fbx").Append(Model)){
       var imp=(ModelImporter)AssetImporter.GetAtPath(path);
       imp.animationType=ModelImporterAnimationType.Human;
       imp.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
       imp.animationCompression=ModelImporterAnimationCompression.Off;
       imp.SaveAndReimport();
    }
 }
 static JustRow.Banner.BannerSequence.Sample[] Extract(string name,int count){
    var path=Root+"Motions/Ch09_nonPBR@"+name+".fbx";
    var obj=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
    var an=obj.GetComponent<Animator>();
    if(!an.isHuman||!an.avatar.isValid)throw new System.Exception("Invalid avatar "+name);
    var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>c.humanMotion&&!c.name.StartsWith("__"));
    if(count>1){
       var copy=Object.Instantiate(clip);copy.name="Right Turn";
       AssetDatabase.CreateAsset(copy,Root+"Right Turn.anim");
    }
    an.Rebind();
    using var h=new HumanPoseHandler(an.avatar,obj.transform);
    var samples=new JustRow.Banner.BannerSequence.Sample[count];
    for(int i=0;i<count;i++){
       float f=i/(float)Mathf.Max(1,count-1);
       clip.SampleAnimation(obj,clip.length*f);
       var p=new HumanPose();h.GetHumanPose(ref p);
       var q=p.bodyRotation;
       if(count>1)q=Quaternion.Euler(0,50.94f-91.1f*f,0)*q;
       samples[i]=new JustRow.Banner.BannerSequence.Sample{rotation=q,muscles=p.muscles};
    }
    Object.DestroyImmediate(obj);
    return samples;
 }
}
