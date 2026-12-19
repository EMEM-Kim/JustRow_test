using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Linq;
using JustRow.Banner;
public static partial class BannerBuilder
{
 static void Bake(BannerSequence seq){
    var names=new[]{"Green Bounce","Red Wave","Yellow Balance","Orange Kick"};
    var bindings=new[]{"RootT.x","RootT.y","RootT.z","RootQ.x","RootQ.y","RootQ.z","RootQ.w"}
      .Concat(HumanTrait.MuscleName.Take(55))
      .Select(n=>EditorCurveBinding.FloatCurve("",typeof(Animator),n)).ToArray();
    var curves=names.Select(_=>bindings.Select(b=>new AnimationCurve()).ToArray()).ToArray();
    float t=0;
    var prev=new Quaternion[4];
    seq.record=(i,p)=>{
       var q=p.bodyRotation;
       if(Quaternion.Dot(prev[i],q)<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
       prev[i]=q;
       for(int j=0;j<bindings.Length;j++)
           curves[i][j].AddKey(t,j<3?p.bodyPosition[j]:j<7?q[j-3]:p.muscles[j-7]);
    };
    for(int f=0;f<=180;f++){t=f/30f;seq.SampleAt(t);}
    seq.Release();
    for(int i=0;i<4;i++){
       string path=Root+names[i];
       var ctl=AssetDatabase.LoadAssetAtPath<AnimatorController>(path+".controller");
       if(!ctl)ctl=AnimatorController.CreateAnimatorControllerAtPath(path+".controller");
       var machine=ctl.layers[0].stateMachine;
       foreach(var old in machine.states)machine.RemoveState(old.state);
       var stages=new[]{"Wait","Turn","Strike","Hold"};
       int start=6+30*BannerSequence.Slot(i);
       int[] cuts={0,start-3,start+14,start+28,180};
       var states=new AnimatorState[4];
       for(int part=0;part<4;part++){
          string title=colors[i]+" "+stages[part];
          string asset=Root+title+".anim";
          var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(asset);
          if(!clip){clip=new AnimationClip{name=title,frameRate=30};AssetDatabase.CreateAsset(clip,asset);}
          int from=cuts[part],len=cuts[part+1]-from+(part==3?0:4);
          var slice=curves[i].Select(c=>{
              var keys=c.keys;
              var result=new AnimationCurve();
              for(int j=0;j<=len;j++){
                  int index=from+j;
                  var key=keys[index];

                  key.time=j/30f;
                  result.AddKey(key);
              }
              return result;
          }).ToArray();
          AnimationUtility.SetEditorCurves(clip,bindings,slice);
          var settings=AnimationUtility.GetAnimationClipSettings(clip);
          settings.loopTime=false;
          settings.keepOriginalOrientation=settings.keepOriginalPositionY=settings.keepOriginalPositionXZ=true;
          settings.loopBlendOrientation=settings.loopBlendPositionY=settings.loopBlendPositionXZ=true;
          settings.stopTime=len/30f;
          AnimationUtility.SetAnimationClipSettings(clip,settings);
          if(!clip.humanMotion)throw new System.Exception("Non human "+title);
          states[part]=machine.AddState(stages[part],new Vector3(300,40+part*85,0));
          states[part].motion=clip;
       }
       machine.defaultState=states[0];
       for(int j=0;j<3;j++){
          var fade=states[j].AddTransition(states[j+1]);
          fade.hasExitTime=true;
          fade.exitTime=(cuts[j+1]-cuts[j])/(float)(cuts[j+1]-cuts[j]+4);
          fade.hasFixedDuration=true;
          fade.duration=4f/30;
          fade.offset=0;
       }
       EditorUtility.SetDirty(ctl);
       var actor=seq.actors[i];
       actor.runtimeAnimatorController=ctl;
       actor.applyRootMotion=false;actor.Rebind();actor.Update(0);
       for(int f=0;f<138;f++)actor.Update(1f/30);
    }
    Object.DestroyImmediate(seq);
 }
}

