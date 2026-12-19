using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
public static partial class BannerBuilder{
 public static void Falls(){
    var scene=EditorSceneManager.OpenScene(Root+"RowBanner.unity");
    var cam=Camera.main;
    cam.backgroundColor=new Color(.46f,.59f,.68f,1);
    cam.transform.position=new Vector3(0,1.61f,8);
    cam.transform.rotation=Quaternion.Euler(4.5f,180,0);
    var env=new GameObject("Cenji - Waterfall overlook").transform;
    Material Tint(string hex){
       string path=Root+"Falls/Tint"+hex+".mat";
       var m=AssetDatabase.LoadAssetAtPath<Material>(path);
       
       ColorUtility.TryParseHtmlString("#"+hex,out var color);
       if(!m){m=new Material(Shader.Find("Legacy Shaders/Diffuse"));AssetDatabase.CreateAsset(m,path);}
       var gray=Color.gray*(2*color.grayscale);
       m.color=Color.Lerp(gray,color,.34f)*.68f;
       EditorUtility.SetDirty(m);return m;
    }
    void Place(string file,float x,float y,float z,float h,float yaw=0){
       var obj=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Falls/FBX/"+file+".fbx"),env);
       var r=obj.GetComponentInChildren<Renderer>();
       if(x==0)Debug.Log("FALLS "+string.Join(",",r.sharedMaterials.Select(m=>m.name)));
       r.sharedMaterials=r.sharedMaterials.Select(m=>{
          var n=m.name.ToLower();
          return Tint(n.Contains("foam")?"ABDBEF":n.Contains("water")?"429AC6":n.Contains("moss")?"70B855":n.Contains("rocklight")?"648599":n.Contains("rockdark")?"375565":n.Contains("rock")?"437489":n.Contains("wood")||n.Contains("bark")?"935535":n.Contains("light")?"76AC57":"206E60");
       }).ToArray();
       obj.transform.Rotate(Vector3.up,yaw,Space.World);
       obj.transform.localScale*=h/r.bounds.size.y;
       var b=r.bounds;
       obj.transform.position+=new Vector3(x-b.center.x,y-b.min.y,z-b.center.z);
    }
    void Board(string name,float x,float y,float z,float w,float h,float d,string hex){
       var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(env);
       Object.DestroyImmediate(o.GetComponent<Collider>());
       o.transform.position=new Vector3(x,y,z);o.transform.localScale=new Vector3(w,h,d);
       o.GetComponent<Renderer>().sharedMaterial=Tint(hex);
    }
    Board("Pool",0,-.19f,-4,22,.2f,10,"238AAB");
    Place("HERO_06_MultiWaterfall",0,-.12f,-4,2.58f);
    foreach(int side in new[]{-1,1}){
       Place("WATER_08_SmallWaterfall",side*2.31f,-.1f,-4.6f,1.72f);
       for(int j=0;j<7;j++)Place("TREE_05_PineMedium",side*(.55f+j*.53f),-.15f,-6.6f,2.15f+.5f*Mathf.Sin(j*4+side),30*j);
       Place("TREE_05_PineMedium",side*4.13f,-.2f,-2.3f,3.2f,45);
       Place("PLANT_08_FernLarge",side*3.96f,-.12f,.45f,.68f);
    }
    for(int j=-7;j<=7;j++)Board("Pier",j*.55f,-.135f,0,.545f,.23f,2.15f,j%2==0?"A15C34":"AF6938");
    Board("Pier support",0,-.17f,0,8.2f,.22f,2.1f,"643735");
    for(int i=0;i<4;i++){
       var shadow=GameObject.CreatePrimitive(PrimitiveType.Sphere);
       Object.DestroyImmediate(shadow.GetComponent<Collider>());
       shadow.name="Contact shadow";
       shadow.transform.SetParent(env);
       shadow.transform.position=new Vector3(2.49f-1.66f*i,-.018f,.05f);
       shadow.transform.localScale=new Vector3(1.1f,.014f,.82f);
       var path=Root+"Falls/Contact.mat";
       var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
       if(!mat){mat=new Material(Shader.Find("Unlit/Color")){color=new Color(.42f,.225f,.13f)};AssetDatabase.CreateAsset(mat,path);}
       shadow.GetComponent<Renderer>().sharedMaterial=mat;
    }
    var show=cam.gameObject.AddComponent<JustRow.Banner.BannerFinale>();
    show.sprite=Shader.Find("Sprites/Default");
    show.logo=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"JustRow.png");
    show.actors=GameObject.Find("ThumbBuddy Quartet").GetComponentsInChildren<Animator>().Select(a=>a.transform).ToArray();
    show.shadows=env.Cast<Transform>().Where(t=>t.name=="Contact shadow").ToArray();
    show.spots=new Light[4];
    for(int i=0;i<4;i++){
        var l=show.spots[i]=new GameObject("Spot "+show.actors[i].name).AddComponent<Light>();
        l.type=LightType.Spot;l.color=new Color(1,.94f,.78f);l.range=6;l.spotAngle=34;l.innerSpotAngle=21;
        l.renderMode=LightRenderMode.ForcePixel;l.intensity=0;
        var target=show.actors[i].position+Vector3.up*.84f;
        l.transform.position=target+new Vector3(0,2.45f,2.35f);l.transform.LookAt(target);
    }
    EditorSceneManager.SaveScene(scene,Root+"Waterfall.unity");
    AssetDatabase.SaveAssets();
    SessionState.SetBool("FallsCapture",true);Run();
 }
}



