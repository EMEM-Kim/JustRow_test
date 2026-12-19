using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace JustRow
{
    public static class PaddlingPreview
    {
        public static void Run()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var game=new GameObject("Preview").AddComponent<RowingPlayground>();
            game.SendMessage("Start");
            var rowers=Object.FindObjectsByType<RowingCharacter>(FindObjectsSortMode.None);
            if(rowers.Length!=2 || rowers.Any(r=>!r.UsesPaddling))throw new System.Exception("Missing captured motion");
            var camera=Camera.main;
            var rt=new RenderTexture(880,560,24);camera.targetTexture=rt;RenderTexture.active=rt;
            var tex=new Texture2D(880,560,TextureFormat.RGB24,false);
            var skins=rowers.SelectMany(r=>r.GetComponentsInChildren<SkinnedMeshRenderer>()).ToArray();
            var baked=skins.Select(s=>new Mesh()).ToArray();
            for(int i=0;i<skins.Length;i++)
            {
                var obj=new GameObject("Preview skin");obj.transform.SetParent(skins[i].transform,false);
                obj.AddComponent<MeshFilter>().sharedMesh=baked[i];
                obj.AddComponent<MeshRenderer>().sharedMaterials=skins[i].sharedMaterials;
                skins[i].enabled=false;
            }
            Directory.CreateDirectory("Evidence");
            foreach(var r in rowers)File.WriteAllText("Evidence/"+(r.name.StartsWith("Left")?"MaleGrip":"FemaleGrip")+".json",JsonUtility.ToJson(r.Calibration));
            for(int f=0;f<24;f++)
            {
                foreach(var r in rowers)r.Pose(f/24f);
                foreach(var r in rowers)if(r.GripError>.002f)throw new System.Exception("Palm is off the paddle shaft");
                for(int i=0;i<skins.Length;i++)skins[i].BakeMesh(baked[i],false);
                foreach(var r in rowers)foreach(var t in r.GetComponentsInChildren<Transform>())
                    if(!float.IsFinite(t.position.sqrMagnitude))throw new System.Exception("Invalid pose");
                camera.Render();tex.ReadPixels(new Rect(0,0,880,560),0,0);tex.Apply();
                File.WriteAllBytes($"Evidence/paddling-{f:00}.png",tex.EncodeToPNG());
            }
            foreach(var r in rowers)
            {
                var spine=r.GetComponentsInChildren<Transform>().First(t=>t.name=="mixamorig:Spine");
                r.Pose(0);var start=spine.rotation;r.Pose(.65f);
                if(Quaternion.Angle(start,spine.rotation)<10)throw new System.Exception("Motion not retargeted");
                r.Pose(1);
                if(Quaternion.Angle(start,spine.rotation)>.01f)throw new System.Exception("Loop seam");
            }
            File.WriteAllText("Evidence/paddling-validation.txt","PASS: two Meshy characters, Mixamo captured motion, 24 finite poses, palm-to-shaft distance below 2mm, torso movement and seamless recovery.");
            EditorApplication.Exit(0);
        }
    }
}
