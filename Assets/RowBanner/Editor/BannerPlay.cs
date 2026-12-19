using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.IO;
[InitializeOnLoad]
public static partial class BannerBuilder {
 public static void Sequential(){Build();Run();}
 const string Flag="RowBanner.PlayCapture";
 static BannerBuilder(){
    if(SessionState.GetBool(Flag,false))EditorApplication.update+=CapturePlay;
 }
 [MenuItem("Just Row/Banner/Capture animated preview in Play Mode")]
 public static void Run(){
    if(EditorApplication.isPlayingOrWillChangePlaymode)return;
    if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
    index=0;lastPlay=-1;players=null;
    EditorSceneManager.OpenScene(Root+(SessionState.GetBool("FallsCapture",false)?"Waterfall":"RowBanner")+".unity");
    SessionState.SetBool(Flag,true);
    EditorApplication.update-=CapturePlay;
    EditorApplication.update+=CapturePlay;
    EditorApplication.EnterPlaymode();
 }
 static void Finish(int code){
    SessionState.SetBool("FallsCapture",false);
    SessionState.SetBool(Flag,false);
    EditorApplication.update-=CapturePlay;
    Time.captureFramerate=0;
    if(surface){surface.Release();Object.DestroyImmediate(surface);}
    if(shot)Object.DestroyImmediate(shot);
    if(Application.isBatchMode)EditorApplication.Exit(code);
    else EditorApplication.ExitPlaymode();
 }
 static string Folder=>"../output/RowBanner/"+(SessionState.GetBool("FallsCapture",false)?"falls":"sequential");
 static int lastPlay=-1,index;
 static Animator[] players;
 static RenderTexture surface;
 static Texture2D shot;
 static void CapturePlay(){
    if(!EditorApplication.isPlaying||!Application.isPlaying||lastPlay==Time.frameCount)return;
    lastPlay=Time.frameCount;
    try{
       if(players==null){
          Time.captureFramerate=30;
          Camera.main.GetComponent<JustRow.Banner.BannerFinale>()?.Sync();
          players=GameObject.Find("ThumbBuddy Quartet").GetComponentsInChildren<Animator>();
          foreach(var a in players){a.Rebind();a.Update(0);}
          surface=new RenderTexture(900,300,24,RenderTextureFormat.ARGB32){antiAliasing=4};
          shot=new Texture2D(900,300,TextureFormat.RGBA32,false);
          Directory.CreateDirectory(Folder);
       }
       if(index%15==0)Debug.Log("LIVE "+index+" "+string.Join(" | ",players.Select(a=>a.GetCurrentAnimatorClipInfo(0)[0].clip.name+" "+a.GetBoneTransform(HumanBodyBones.RightHand).position.y.ToString("F2"))));
       var cam=Camera.main;
       cam.targetTexture=surface;cam.Render();RenderTexture.active=surface;
       shot.ReadPixels(new Rect(0,0,900,300),0,0);shot.Apply();
       File.WriteAllBytes(Folder+"/"+index+".png",shot.EncodeToPNG());
       RenderTexture.active=null;cam.targetTexture=null;
       if(++index>=(SessionState.GetBool("FallsCapture",false)?241:181)){
          Debug.Log("LIVE PASS");Finish(0);
       }
    }catch(System.Exception e){Debug.LogException(e);Finish(1);}
 }
}




