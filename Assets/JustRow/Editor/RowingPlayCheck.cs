using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace JustRow
{
    [InitializeOnLoad]
    public static class RowingPlayCheck
    {
        static int stage;
        static double next;
        static bool running;
        static RowingPlayground game;
        static Transform boat;
        static double autoDeadline;
        static RowingPlayCheck()
        {
            if(SessionState.GetBool("JustRow.CheckPending",false)) EditorApplication.update+=ResumeAfterReload;
        }
        static void ResumeAfterReload(){EditorApplication.update-=ResumeAfterReload;Resume();}
        static void Resume()
        {
            running=true;stage=0;next=EditorApplication.timeSinceStartup+2;
            EditorApplication.update-=Tick;EditorApplication.update+=Tick;
        }
        [MenuItem("Just Row/Run play checks")]
        static void Begin()
        {
            if(EditorApplication.isCompiling || EditorApplication.isUpdating){EditorApplication.delayCall+=Begin;return;}
            SessionState.SetBool("JustRow.CheckPending",true);
            Resume();
            EditorApplication.isPlaying=true;
        }
        static T Field<T>(string name)=>(T)typeof(RowingPlayground).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(game);
        static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
        static void Tick()
        {
            // Domain reload restores this callback through the constructor below.
            if(!running || !EditorApplication.isPlaying || EditorApplication.timeSinceStartup<next)return;
            try
            {
                if(stage==0)
                {
                    game=UnityEngine.Object.FindFirstObjectByType<RowingPlayground>();
                    if(!game || !GameObject.Find("Boat - two seated rowers")){next=EditorApplication.timeSinceStartup+.5;return;}
                    boat=GameObject.Find("Boat - two seated rowers").transform;
                    game.SendMessage("ResetBoat");game.Stroke(true,true);
                }
                if(stage==1)
                {
                    Require(boat.position.z>.2f && Mathf.Abs(boat.eulerAngles.y)<.1f,"Straight motion failed");
                    game.SendMessage("ResetBoat");game.Stroke(true,false);
                }
                if(stage==2)
                {
                    Require(boat.eulerAngles.y>1 && boat.eulerAngles.y<90,"Left oar steering failed");
                    game.SendMessage("ResetBoat");game.Stroke(false,true);
                }
                if(stage==3)
                {
                    Require(boat.eulerAngles.y>270,"Right oar steering failed");
                    game.SendMessage("ResetBoat");boat.position=new Vector3(-1.6f,0,16.9f);game.Stroke(true,true);
                }
                if(stage==4)
                {
                    Require(Field<int>("bumps")>0,"Rock collision failed");
                    game.SendMessage("ResetBoat");boat.position=new Vector3(0,0,109.5f);game.Stroke(true,true);
                }
                if(stage==5)
                {
                    Require(Field<bool>("finished"),"Finish detection failed");
                    game.SendMessage("ResetBoat");
                    Require(boat.position==Vector3.zero && Field<int>("bumps")==0 && !Field<bool>("finished"),"Reset failed");
                    foreach(int side in new[]{-1,1})
                    {
                        boat.position=new Vector3(side*6,0,0);game.SendMessage("Update");
                        Require(game.Dead && !game.AutoPlay,"Bank contact must kill player");
                        game.ToggleAutoPlay();game.Stroke(true,true);
                        Require(!game.AutoPlay && Field<float>("speed")==0,"Dead player must not move");
                        game.SendMessage("ResetBoat");Require(!game.Dead,"Reset must revive player");
                    }
                    foreach(var rower in UnityEngine.Object.FindObjectsByType<RowingCharacter>(FindObjectsSortMode.None))
                    {
                        rower.Pose(0);
                        var spine=System.Array.Find(rower.GetComponentsInChildren<Transform>(),b=>b.name=="mixamorig:Spine" || b.name=="mixamorigSpine" || b.name=="Spine");
                        var idle=spine.rotation;rower.Pose(.65f);
                        Require(rower.UsesPaddling,"Mixamo Paddling data missing");
                        Require(Quaternion.Angle(idle,spine.rotation)>10,"Captured rowing motion missing");
                        foreach(var bone in rower.GetComponentsInChildren<Transform>())Require(float.IsFinite(bone.position.sqrMagnitude),"Invalid pose");
                        rower.Pose(0);
                    }
                    game.ToggleAutoPlay();Require(game.AutoPlay,"Auto enable failed");
                    game.ToggleAutoPlay();Require(!game.AutoPlay,"Auto disable failed");
                    game.ToggleAutoPlay();autoDeadline=EditorApplication.timeSinceStartup+40;
                }
                if(stage==6)
                {
                    if(!Field<bool>("finished"))
                    {
                        Require(!game.Dead,"Auto play hit the narrow riverbank");
                        Require(EditorApplication.timeSinceStartup<autoDeadline,"Auto play did not finish");
                        next=EditorApplication.timeSinceStartup+.3;return;
                    }
                    Require(boat.position.z>=110 && Field<int>("bumps")==0 && !game.AutoPlay,"Auto finish/collision check failed");
                    float finishTime=Field<float>("elapsed");
                    game.SendMessage("ResetBoat");Require(!game.AutoPlay,"Reset must stop auto play");
                    Directory.CreateDirectory("Evidence");
                    File.WriteAllText("Evidence/play-check.txt",$"PASS: straight, steering, rock collision, left/right bank death, dead input lockout, restart/revive, finite rowing poses, auto toggle, narrow-course automatic finish with zero bumps in {finishTime:0.0}s.\n");
                    Debug.Log("JUST_ROW_RUNTIME_PASS");
                    SessionState.SetBool("JustRow.CheckPending",false);
                    running=false;EditorApplication.update-=Tick;
                }
                stage++;next=EditorApplication.timeSinceStartup+.65;
            }
            catch(Exception e)
            {
                Directory.CreateDirectory("Evidence");File.WriteAllText("Evidence/play-check.txt","FAIL: "+e);
                Debug.LogException(e);running=false;EditorApplication.update-=Tick;
                SessionState.SetBool("JustRow.CheckPending",false);
            }
        }
    }
}
