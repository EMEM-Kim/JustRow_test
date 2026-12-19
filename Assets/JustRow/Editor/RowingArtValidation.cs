using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JustRow
{
    [InitializeOnLoad]
    public static class RowingArtValidation
    {
        static double deadline;
        static RowingArtValidation()
        {
            if(SessionState.GetBool("JustRow.ArtValidation",false))EditorApplication.update+=ResumeWatch;
        }
        static void ResumeWatch(){EditorApplication.update-=ResumeWatch;Watch();}
        public static void Run()
        {
            if(File.Exists("Evidence/play-check.txt"))File.Delete("Evidence/play-check.txt");
            EditorSceneManager.OpenScene("Assets/JustRow/Rowing.unity");
            SessionState.SetBool("JustRow.ArtValidation",true);
            EditorApplication.update+=Launch;
            Watch();
        }
        static void Launch()
        {
            if(EditorApplication.isCompiling || EditorApplication.isUpdating)return;
            EditorApplication.update-=Launch;
            EditorApplication.isPaused=false;
            EditorApplication.ExecuteMenuItem("Just Row/Run play checks");
        }
        static void Watch(){deadline=EditorApplication.timeSinceStartup+45;EditorApplication.update-=Poll;EditorApplication.update+=Poll;}
        static void Poll()
        {
            if(!EditorApplication.isPlaying)return;
            if(!File.Exists("Evidence/play-check.txt"))
            {if(EditorApplication.timeSinceStartup>deadline)EditorApplication.Exit(2);return;}
            try
            {
                if(!File.ReadAllText("Evidence/play-check.txt").StartsWith("PASS"))throw new Exception("Play checks failed");
                var scenery=UnityEngine.Object.FindFirstObjectByType<RowingScenery>();
                var people=UnityEngine.Object.FindObjectsByType<RowingCharacter>(FindObjectsSortMode.None);
                if(people.Length!=2 || people.Any(p=>p.GetComponentsInChildren<SkinnedMeshRenderer>().Length==0))throw new Exception("Two skinned rowers required");
                if(!scenery)throw new Exception("Scenery not created");
                var renderers=scenery.GetComponentsInChildren<Renderer>();
                if(renderers.Length<50)throw new Exception("Imported models missing");
                if(renderers.Any(r=>r.sharedMaterials.Any(m=>!m || !m.shader || !m.shader.isSupported)))throw new Exception("Invalid material");
                var camera=Camera.main;
                camera.SendMessage("LateUpdate",SendMessageOptions.DontRequireReceiver);
                var rt=new RenderTexture(1100,700,24);camera.targetTexture=rt;camera.Render();
                var old=RenderTexture.active;RenderTexture.active=rt;
                var image=new Texture2D(1100,700,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1100,700),0,0);image.Apply();
                File.WriteAllBytes("Evidence/scenery-preview.png",image.EncodeToPNG());
                for(int frame=0;frame<16;frame++)
                {
                    foreach(var person in people)person.Pose(frame/16f);
                    camera.Render();image.ReadPixels(new Rect(0,0,1100,700),0,0);image.Apply();
                    File.WriteAllBytes($"Evidence/paddling-{frame:00}.png",image.EncodeToPNG());
                }
                camera.targetTexture=null;RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(image);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
                File.WriteAllText("Evidence/art-validation.txt","PASS: imported scenery, supported materials, runtime movement checks. Renderers: "+renderers.Length);
                EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
