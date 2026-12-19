using UnityEngine;
using System.Collections.Generic;

namespace JustRow {
// Presentation only. Only the server may commit contacts, answers or a finish.
public sealed class RowPrediction {
    struct Input { public int seq; public float time; }
    readonly List<Input> pending=new List<Input>(4);
    // x, heading in degrees, z
    Vector3 pose,error;
    float speed,turn,pulse,current,bx,bz,power,direction,turnLimit,lastSync,lastFrame,nextInput;
    int acknowledged,impacts;
    public bool Active { get; private set; }
    public void Clear(){
        Active=false;pending.Clear();error=Vector3.zero;nextInput=0;acknowledged=0;
    }
    public void Acknowledge(int seq){acknowledged=Mathf.Max(seq,acknowledged);}
    public bool Push(float now,int seq){
        if(!Active||now<nextInput||now-lastSync>.45f)return false;
        Advance(now);
        nextInput=now+.22f;
        pending.Add(new Input{seq=seq,time=now});
        Impulse();
        return true;
    }
    void Impulse(){
        speed=Mathf.Min(7,speed+1.15f*power*.65f);
        pulse=Mathf.Min(3,pulse+1.15f*power*.35f);
        turn=Mathf.Clamp(turn+direction*32*power,-turnLimit,turnLimit);
    }
    public void Sync(OnlineRace.BoatState b,int side,bool fourCoop,float now){
        var previous=Active?Advance(now):Vector3.zero;
        pose=new Vector3(b.x,b.heading,b.z);
        bool hit=Active&&impacts!=b.impacts;
        impacts=b.impacts;
        speed=b.speed;turn=b.turn;pulse=b.rowPulse;current=b.current;bx=b.bounceX;bz=b.bounceZ;
        turnLimit=b.leftPower>1||b.rightPower>1?160f:85f;
        float factor=side==0?b.leftPower:b.rightPower;
        power=(fourCoop?.5f:1)*(factor>0?factor:1);direction=side==0?1:-1;
        // WebSocket messages are ordered. The first state after an ack already
        // includes the server's accepted or rejected decision for that input.
        for(int i=pending.Count-1;i>=0;i--){
            var input=pending[i];
            if(input.seq<=acknowledged||now-input.time>.6f)pending.RemoveAt(i);
            else Impulse();
        }
        error=previous-pose;error.y=Mathf.DeltaAngle(pose.y,previous.y);
        if(!Active||hit||now-lastSync>.45f||error.x*error.x+error.z*error.z>2.25f)error=Vector3.zero;
        lastFrame=lastSync=now;Active=true;
    }
    public Vector3 Advance(float now){
        // Don't drift away from the authoritative hull during a network stall.
        float dt=Mathf.Max(0,Mathf.Min(now,lastSync+.18f)-lastFrame);
        lastFrame=now;
        while(dt>0){
            float h=Mathf.Min(dt,1f/30);dt-=h;
            float push=pulse*(1-Mathf.Exp(-18*h));pulse-=push;
            speed=Mathf.Min(7,speed+push)*Mathf.Exp(-.42f*h);
            turn*=Mathf.Exp(-2.5f*h);pose.y+=turn*h;
            float a=pose.y*Mathf.Deg2Rad;
            bx*=Mathf.Exp(-2.8f*h);bz*=Mathf.Exp(-2.8f*h);
            pose.x+=(Mathf.Sin(a)*speed+bx)*h;
            pose.z+=(Mathf.Cos(a)*speed+current+bz)*h;
            error*=Mathf.Exp(-12*h);
        }
        return pose+error;
    }
}
}
