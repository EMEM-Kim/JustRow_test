using UnityEngine;
using System.Collections.Generic;
namespace JustRow.Banner {
public sealed class BannerFinale : MonoBehaviour {
    public Texture2D logo;
    public Transform[] actors;
    public Light[] spots;
    public Shader sprite;
    public Transform[] shadows;
    public const float Bang=4.93f;
    Camera cam;
    Transform title;
    Mesh fx;
    readonly List<Vector3> points=new();
    readonly List<Color> colors=new();
    readonly List<int> indices=new();
    readonly List<Material> materials=new();
    readonly List<(Material mat,Color tint)>[] skins=new List<(Material,Color)>[4];
    Vector3[] origin=new Vector3[4];
    float start;
    bool fired;
    public void Sync(){start=Time.time;}
    Material Paint(Shader sh){
        var m=new Material(sh);materials.Add(m);return m;
    }
    void Awake(){
        Sync();
        cam=GetComponent<Camera>();
        for(int i=0;i<4;i++){
            origin[i]=actors[i].position;
            skins[i]=new();
            foreach(var m in actors[i].GetComponentInChildren<SkinnedMeshRenderer>().materials){
                skins[i].Add((m,m.color));materials.Add(m);
            }
        }
        var plane=new GameObject("Stage beams and confetti");
        plane.transform.SetParent(transform,false);
        fx=new Mesh();fx.MarkDynamic();
        plane.AddComponent<MeshFilter>().sharedMesh=fx;
        var renderer=plane.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=Paint(sprite);
        renderer.sortingOrder=5;
        title=GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
        title.name="Just Row - title";
        Destroy(title.GetComponent<Collider>());
        title.SetParent(transform,false);
        var ink=Paint(sprite);ink.mainTexture=logo;
        var label=title.GetComponent<Renderer>();label.sharedMaterial=ink;label.sortingOrder=10;
        title.localScale=Vector3.zero;
    }
    void OnDestroy(){foreach(var m in materials)if(m)Destroy(m);if(fx)Destroy(fx);}
    static float Ease(float u)=>Mathf.SmoothStep(0,1,u);
    void Vertex(float x,float y,Color c){points.Add(new Vector3(x,y,2));colors.Add(c);}
    void Quad(float x,float y,float w,float h,Color c,float angle=0){
        int j=points.Count;
        float a=Mathf.Cos(angle),b=Mathf.Sin(angle);
        Vertex(x-w*a+h*b,y-w*b-h*a,c);Vertex(x+w*a+h*b,y+w*b-h*a,c);
        Vertex(x+w*a-h*b,y+w*b+h*a,c);Vertex(x-w*a-h*b,y-w*b+h*a,c);
        Join(j);
    }
    void Join(int j){
        indices.Add(j);indices.Add(j+1);indices.Add(j+2);
        indices.Add(j);indices.Add(j+2);indices.Add(j+3);
    }
    void Beam(float x,float s){

        for(int k=0;k<18;k++){
            float w=.92f-k*.0133f;
            int j=points.Count;
            Vertex(x-w,-.98f,new Color(1,.92f,.63f,.0053f*s));Vertex(x+w,-.98f,new Color(1,.92f,.63f,.0053f*s));
            Color tip=new Color(1,.95f,.73f,.021f*s);
            Vertex(x+.28f-k*.01f,1.46f,tip);Vertex(x-.28f+k*.01f,1.46f,tip);
            Join(j);
        }
        int t=points.Count;
        Vertex(x,-.976f,new Color(1,.98f,.74f,.65f*s));
        for(int n=0;n<=40;n++){
            float a=n*Mathf.PI/20;
            Vertex(x+.84f*Mathf.Cos(a),-.976f+.135f*Mathf.Sin(a),new Color(1,.83f,.45f,.22f*s));
            if(n>0){indices.Add(t);indices.Add(t+n);indices.Add(t+n+1);}
        }
    }
    void Pop(Vector3 at){
        var burst=Instantiate(Resources.Load<GameObject>("Wreck/Hit 2"),at,Quaternion.Euler(-90,0,0));
        burst.transform.localScale=Vector3.one*.74f;
        foreach(var ps in burst.GetComponentsInChildren<ParticleSystem>(true)){
            var r=ps.GetComponent<ParticleSystemRenderer>();if(!r)continue;
            var main=ps.main;main.loop=false;main.scalingMode=ParticleSystemScalingMode.Hierarchy;
            var collision=ps.collision;collision.enabled=false;
            bool smoke=ps.name=="Smoke";
            string tex=ps.name switch{"Smoke"=>"SS1c","Derbis"=>"Snow4","Splat"=>"Splat4","Sparks"=>"Point12","ShockWave"=>"Circle17","Glow"=>"Flash30",_=>"Trail59"};
            if(ps.name=="ShockWave")r.renderMode=ParticleSystemRenderMode.Billboard;
            var m=Paint(Shader.Find(smoke?"Legacy Shaders/Particles/Alpha Blended":"Legacy Shaders/Particles/Additive"));
            m.mainTexture=Resources.Load<Texture2D>("Wreck/"+tex);
            m.SetColor("_TintColor",smoke?new Color(.22f,.18f,.27f,.48f):new Color(1,.65f,.25f,.85f));
            r.sharedMaterial=m;if(ps.trails.enabled)r.trailMaterial=m;
            main.startColor=smoke?Color.white:new Color(1,.85f,.53f);
        }
        burst.GetComponent<ParticleSystem>().Play(true);Destroy(burst,1.3f);
    }
    static readonly Color[] party={new Color(1,.8f,.15f),new Color(1,.37f,.28f),new Color(.21f,.91f,1),Color.white,new Color(.5f,1,.5f)};
    void LateUpdate(){
        float t=Time.time-start,d=t-Bang;
        points.Clear();colors.Clear();indices.Clear();
        for(int i=0;i<4;i++){
            float u=t-i;
            float s=Ease((u-.08f)/.17f)*(1-.76f*Ease((u-1.04f)/.22f));
            s=Mathf.Lerp(s,.83f,Ease((t-4.17f)/.2f))*(1-Ease((d+.07f)/.14f));
            spots[i].intensity=1.55f*s;
            if(shadows!=null && i<shadows.Length) shadows[i].localScale=new Vector3(1.1f,.014f,.82f)*(1-.999f*Ease(d/.16f));
            float level=Mathf.Lerp(.29f,.83f,Ease((u-.08f)/.17f));
            foreach(var pair in skins[i])pair.mat.color=Color.Lerp(pair.tint*level,pair.tint,.72f*s);
            if(s>.001f)Beam(-origin[i].x,s);
            if(d<0){
                float squash=Ease((d+.22f)/.2f);
                actors[i].localScale=new Vector3(1+.13f*squash,1-.25f*squash,1);
            }else{
                float sign=i<2?1:-1;
                if(!fired)Pop(origin[i]+new Vector3(0,.67f,.43f));
                float scale=1-Ease((d-.18f)/.34f);
                var rot=Quaternion.Euler(d*(150+i*48),d*sign*100,-sign*d*(435+i*50));
                var center=Vector3.up*.85f;
                actors[i].localScale=Vector3.one*Mathf.Max(.001f,scale);
                actors[i].SetPositionAndRotation(origin[i]+center+new Vector3(sign*(1.8f+i*.25f)*d,(5.5f+i*.48f)*d-8*d*d,d)-rot*center*scale,rot);
                if(d>.52f)actors[i].GetComponentInChildren<SkinnedMeshRenderer>().enabled=false;
            }
        }
        if(d>=0){
            fired=true;
            Quad(0,0,12,5,new Color(.06f,.08f,.22f,.54f*Ease((d-.13f)/.48f)));
            for(int j=0;j<88;j++){
                float a=j*2.4f,r=(1.4f+(j%7)*.36f)*d;
                float x=(j%4-1.5f)*1.66f+r*Mathf.Cos(a);
                float y=-.37f+(3.4f+(j%11)*.27f)*d+r*Mathf.Sin(a)-4*d*d;
                var c=party[j%5];c.a=1-Ease((d-1.25f)/.63f);
                Quad(x,y,.018f,.052f,c,a+d*9);
            }
            float f=Mathf.Max(0,d-.42f);
            float size=Ease(f/.27f)*(1+.14f*Mathf.Sin((f-.13f)*14)*Mathf.Exp(-Mathf.Max(0,f-.2f)*6));
            title.localScale=new Vector3(5.87f,5.87f/3,1)*size;
            title.localPosition=new Vector3(0,-.22f*(1-Ease(f/.31f)),1);
            title.localRotation=Quaternion.Euler(0,0,7*Mathf.Sin(f*12)*Mathf.Exp(-f*5));
        }
        fx.Clear();fx.SetVertices(points);fx.SetColors(colors);fx.SetTriangles(indices,0);
    }
}
}


