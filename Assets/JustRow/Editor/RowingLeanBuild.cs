using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor.SceneManagement;
namespace JustRow {
public static class RowingLeanBuild {
    public static void Run(){
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        float maxGripError=0;
        for(int color=0;color<4;color++){
            int side=color%2==0?-1:1;
            var root=new GameObject("Motion validation");
            var rower=root.AddComponent<RowingCharacter>();rower.Build(side,color);
            var oar=new GameObject("Oar").transform;
            new GameObject("Oar shaft").transform.SetParent(oar,false);
            new GameObject("Oar blade").transform.SetParent(oar,false);
            rower.Oar=oar;
            var spine=rower.GetComponentsInChildren<Transform>().First(t=>t.name.EndsWith(":Spine"));
            var mesh=rower.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
            int left=mesh.bindposes.Length-2;
            for(int j=0;j<2;j++){
                int count=mesh.boneWeights.Count(w=>w.boneIndex0==left+j||w.boneIndex1==left+j||w.boneIndex2==left+j||w.boneIndex3==left+j);
                Debug.Log("Spring weights "+count);
                if(count<5)throw new Exception("Missing hip weights");
            }
            rower.Pose(0);var start=spine.rotation;
            var anchor=rower.GetComponentsInChildren<Transform>().First(t=>t.name=="Hip spring 0");
            var home=anchor.position;
            var foot=rower.GetComponentsInChildren<Transform>().First(t=>t.name.EndsWith(":LeftFoot"));
            var plant=foot.position;
            var blade=oar.Find("Oar blade");
            float minY=0,maxY=0,deepest=10,highest=-10;
            int wetFrames=0;
            for(int frame=0;frame<=48;frame++){
                rower.Pose(frame/48f);
                float tipY=blade.TransformPoint(Vector3.right*side*.5f).y;
                deepest=Mathf.Min(deepest,tipY);highest=Mathf.Max(highest,tipY);
                if(tipY<-.12f)wetFrames++;
                minY=Mathf.Min(minY,anchor.position.y-home.y);
                maxY=Mathf.Max(maxY,anchor.position.y-home.y);
                if(Vector3.Distance(foot.position,plant)>.002f)throw new Exception("Foot drift");
                maxGripError=Mathf.Max(maxGripError,rower.GripError);
                if(rower.GripError>.002f)throw new Exception("Hand detached from oar");
                foreach(var bone in rower.GetComponentsInChildren<Transform>())
                    if(!float.IsFinite(bone.position.sqrMagnitude))throw new Exception("Invalid animated pose");
            }
            Debug.Log($"BLADE color={color} min={deepest} max={highest} immersed={wetFrames}/49");
            if(wetFrames<9||highest<0)throw new Exception("Blade failed to enter and leave the water");
            if(Quaternion.Angle(start,spine.rotation)>.02f)throw new Exception("Rowing loop seam");
            for(int j=0;j<100;j++){rower.Pose(0);maxY=Mathf.Max(maxY,anchor.position.y-home.y);}
            Debug.Log($"RECOIL {color} low={minY} high={maxY} settled={Vector3.Distance(anchor.position,home)}");
            if(maxY-minY<.10f||Vector3.Distance(anchor.position,home)>.002f)throw new Exception("Recoil timing");
            rower.Pose(.55f);
            if(Quaternion.Angle(start,spine.rotation)<8)throw new Exception("Insufficient torso motion");
            UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(oar.gameObject);
        }
        Directory.CreateDirectory("Evidence");
        File.WriteAllText("Evidence/lean-motion-check.txt","PASS: all four colors, 49 phases each, finite poses, seamless loop, torso motion; maximum grip error = "+maxGripError+"m.");
        OnlineBuild.Build();
    }
}}
