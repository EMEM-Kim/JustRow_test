using JustRow.Banner;using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using UnityEngine.Rendering;
public static partial class BannerBuilder {
 const string Root="Assets/RowBanner/";
 const int FPS=30;
 static string[] colors={"Green","Red","Yellow","Orange"};
 static string[] poses={"Female Dynamic Pose","Male Standing Pose","Female Standing Pose","Female Laying Pose"};
 static Dictionary<string,Transform> Bones(GameObject go)=>go.GetComponentsInChildren<Transform>().GroupBy(t=>t.name.Split(':').Last()).ToDictionary(g=>g.Key,g=>g.First());
 static Material Paint(Material src){
   var path=Root+src.name+".mat";
   var m=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(m)return m;
   string hex=src.name switch{"Red"=>"F43543","Yellow"=>"FFCA12","Green"=>"26C073","Orange"=>"FF7819","White"=>"FFF9EF","Nose"=>"F37A69","Pupil"=>"24192A","Smile"=>"672837",_=>"913843"};
   ColorUtility.TryParseHtmlString("#"+hex,out var c);
   m=new Material(Shader.Find("Legacy Shaders/Specular")){color=c};
   m.SetColor("_SpecColor",Color.gray*.36f);m.SetFloat("_Shininess",.18f);
   AssetDatabase.CreateAsset(m,path);return m;
 }
 static void Configure(BannerSequence seq){
    // Filter the repeated step cyclically, so the last stride blends into the first.
    var raw=Extract("Right Turn",67);
    int n=raw.Length-1;
    seq.turn=new BannerSequence.Sample[n+1];
    for(int k=0;k<=n;k++){
       var sample=new BannerSequence.Sample{muscles=new float[HumanTrait.MuscleCount]};
       float total=0;
       for(int j=-14;j<=14;j++){
          var src=raw[(k+n+j)%n];
          float w=Mathf.Exp(-j*j/60f);
          total+=w;
          sample.rotation=j==-14?src.rotation:Quaternion.Slerp(sample.rotation,src.rotation,w/total);
          for(int m=0;m<sample.muscles.Length;m++)
             sample.muscles[m]+=w*src.muscles[m];
       }
       for(int m=0;m<sample.muscles.Length;m++)sample.muscles[m]/=total;
       seq.turn[k]=sample;
    }
    seq.poses=poses.Select(n=>Extract(n,1)[0]).ToArray();
    var skins=new SkinnedMeshRenderer[4];
    for(int i=0;i<4;i++){
       var actor=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model),seq.transform);
       actor.name=colors[i];
       var skin=skins[i]=actor.GetComponentInChildren<SkinnedMeshRenderer>();
       skin.updateWhenOffscreen=true;
       var palette=Resources.Load<GameObject>("ThumbBuddy/ThumbBuddy_"+colors[i]).GetComponentInChildren<SkinnedMeshRenderer>();
       skin.sharedMaterials=palette.sharedMaterials.Select(Paint).ToArray();
       seq.actors[i]=actor.GetComponent<Animator>();
       seq.actors[i].cullingMode=AnimatorCullingMode.AlwaysAnimate;
    }
    seq.Prepare();
    var rigs=skins.Select(s=>s.bones).ToArray();

    var curves=skins.Select(_=>new AnimationCurve()).ToArray();
    for(int f=0;f<=180;f++){
       float t=f/30f;
       seq.SampleAt(t);
       for(int i=0;i<4;i++){
          float min=rigs[i].Min(b=>b.position.y)-.075f;          curves[i].AddKey(t,-min);
       }
    }

    seq.heights=curves;
    Bake(seq);
 } static void LightAt(string name,Vector3 angle,float power,Color color){
    var l=new GameObject(name).AddComponent<Light>();l.type=LightType.Directional;l.intensity=power;l.color=color;l.transform.rotation=Quaternion.Euler(angle);
 }
 [MenuItem("Just Row/Banner/Rebuild isolated scene")]
 public static void Build(){
   if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
   var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
   var group=new GameObject("ThumbBuddy Quartet");
   Configure(group.AddComponent<BannerSequence>());
   RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.62f,.63f,.7f);
   LightAt("Softbox",new Vector3(35,-145,0),.99f,new Color(1,.95f,.88f));
   LightAt("Rim",new Vector3(15,35,0),.75f,new Color(.85f,.94f,1));
   var cam=new GameObject("Banner Camera").AddComponent<Camera>();cam.tag="MainCamera";cam.gameObject.AddComponent<JustRow.Banner.BannerFraming>();
   cam.orthographic=true;cam.orthographicSize=1.31f;cam.transform.position=new Vector3(0,.42f,8);cam.transform.rotation=Quaternion.Euler(-4,180,0);
   cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(0,0,0,0);

   EditorSceneManager.SaveScene(scene,Root+"RowBanner.unity");
   AssetDatabase.SaveAssets();
   EditorSceneManager.OpenScene(Root+"RowBanner.unity"); Audit(); EditorSceneManager.OpenScene(Root+"RowBanner.unity");
 }
}



