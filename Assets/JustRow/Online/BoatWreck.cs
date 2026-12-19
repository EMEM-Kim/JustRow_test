using System.Collections.Generic;
using UnityEngine;

namespace JustRow {
    // Render-only sequence. The network simulation remains the source of the death state.
    public sealed class BoatWreck {
        struct Piece {
            public Transform part;
            public RowingCharacter rower;
            public Vector3 start,velocity,spin;
            public Quaternion rotation;
        }
        readonly Transform boat;
        readonly List<Piece> pieces=new List<Piece>();
        readonly List<Material> materials=new List<Material>();
        GameObject burst;
        float age;
        public bool Active { get; private set; }
        public bool Settled => Active && age>=1.55f;

        public BoatWreck(Transform boat){
            this.boat=boat;
        }
        void Explode(){
            age=0;Active=true;
            foreach(Transform part in boat){
                int i=pieces.Count;
                var person=part.GetComponent<RowingCharacter>();
                if(person)person.BeginFall();
                int seat=person?person.FallIndex:0;
                float side=Mathf.Abs(part.localPosition.x)>.05f?Mathf.Sign(part.localPosition.x):(i%2==0?1:-1);
                pieces.Add(new Piece{
                    part=part,rower=person,start=part.localPosition,rotation=part.localRotation,
                    velocity=person?new Vector3(side*(1.7f+.32f*seat),5.35f+.42f*seat,seat<2?-.8f:1.2f):
                        new Vector3(side*(1.4f+.28f*(i%6)),3.8f+.48f*(i%5),Mathf.Sin(i*2.4f)*2.6f),
                    spin=person?new Vector3(-210,side*90,-side*195):new Vector3(110+31*i,side*160,side*240)
                });
            }
            burst=Object.Instantiate(Resources.Load<GameObject>("Wreck/Hit 2"),boat.TransformPoint(Vector3.up*.83f),Quaternion.Euler(-90,0,0));
            burst.transform.localScale=Vector3.one*1.35f;
            // The purchased Hit 2 particle curves use lightweight built-in WebGL materials.
            foreach(var ps in burst.GetComponentsInChildren<ParticleSystem>(true)){
                var renderer=ps.GetComponent<ParticleSystemRenderer>();
                if(!renderer)continue;
                var main=ps.main;main.loop=false;main.scalingMode=ParticleSystemScalingMode.Hierarchy;
                var collision=ps.collision;collision.enabled=false;
                bool smoke=ps.name=="Smoke";
                string tex=ps.name switch{
                    "Smoke"=>"SS1c","Derbis"=>"Snow4","Splat"=>"Splat4","Sparks"=>"Point12",
                    "ShockWave"=>"Circle17","Glow"=>"Flash30",_=>"Trail59"
                };
                if(ps.name=="ShockWave")renderer.renderMode=ParticleSystemRenderMode.Billboard;
                var material=new Material(Shader.Find(smoke?"Legacy Shaders/Particles/Alpha Blended":"Legacy Shaders/Particles/Additive"));
                material.mainTexture=Resources.Load<Texture2D>("Wreck/"+tex);
                material.SetColor("_TintColor",smoke?new Color(.22f,.18f,.27f,.48f):new Color(1,.65f,.25f,.85f));
                materials.Add(material);renderer.sharedMaterial=material;
                if(ps.trails.enabled)renderer.trailMaterial=material;
                main.startColor=smoke?Color.white:new Color(1,.85f,.53f);
            }
            burst.GetComponent<ParticleSystem>().Play(true);
        }
        public void Step(bool dead){
            if(!dead){
                if(!Active)return;
                foreach(var p in pieces){
                    p.part.SetLocalPositionAndRotation(p.start,p.rotation);
                    if(p.rower)p.rower.EndFall();
                }
                pieces.Clear();Active=false;
                if(burst)Object.Destroy(burst);
                foreach(var m in materials)Object.Destroy(m);
                materials.Clear();
                return;
            }
            if(!Active)Explode();
            if(Settled)return;
            age=Mathf.Min(age+Mathf.Min(Time.unscaledDeltaTime,.08f),1.55f);
            foreach(var p in pieces){
                float t=age;
                var pos=p.start+p.velocity*t-Vector3.up*(8.9f*t*t);
                if(p.rower){
                    p.rower.FallAt(t);
                    Vector3 pose=p.rower.FallIndex switch{
                        0=>new Vector3(-12,25,14),1=>new Vector3(22,-22,76),
                        2=>new Vector3(-18,-32,-18),_=>new Vector3(8,165,12)};
                    var turn=Quaternion.Euler(p.spin*Mathf.Max(0,t-.49f))*
                        Quaternion.Euler(pose*Mathf.SmoothStep(0,1,t/.28f));
                    var pivot=Vector3.up*1.05f;
                    p.part.SetLocalPositionAndRotation(pos+pivot-turn*pivot,turn*p.rotation);
                    continue;
                }
                p.part.SetLocalPositionAndRotation(pos,Quaternion.Euler(p.spin*t)*p.rotation);
            }
            if(Settled && burst)burst.SetActive(false);
        }
        public void Dispose(){if(burst)Object.Destroy(burst);foreach(var m in materials)Object.Destroy(m);}
    }
}
