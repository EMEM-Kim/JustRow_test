using UnityEngine;
using UnityEngine.Rendering;

namespace JustRow
{
    // Only the selected CC0 models and one small palette texture are included.
    public sealed class RowingScenery : MonoBehaviour
    {
        Material palette;
        Material sand, grass;
        public void Build()
        {
            palette=new Material(Shader.Find("Unlit/Texture"));
            palette.mainTexture=Resources.Load<Texture2D>("RowingArt/colormap");
            sand=Solid(new Color(.91f,.82f,.60f));
            grass=Solid(new Color(.39f,.62f,.39f));
            for(int side=-1;side<=1;side+=2)
            {
                Shore(side,0,4,.02f,sand);
                Shore(side,3.2f,45,.11f,grass);
                for(int i=0;i<16;i++)
                {
                    float z=-12+i*9;
                    float x=side*(10.5f+(i%3)*1.8f);
                    Place(i%2==0?"palm-straight":"palm-bend",new Vector3(x,.15f,z),4.2f+(i%3)*.5f,i*47+side*30,true);
                    Place("grass-patch",new Vector3(side*(8.4f+(i%2)),.16f,z+3),1.5f,i*31,false);
                    if(i%3==0)Place("rocks-c",new Vector3(side*9,.1f,z-3),2.5f,i*23,false);
                }
            }
            Place("structure-platform-dock-small",new Vector3(-7.8f,.15f,-1),4.5f,90,false);
            Place("barrel",new Vector3(-8,.65f,-1),.85f,12,true);
            Place("crate",new Vector3(-8,.65f,1),.8f,15,true);
            Place("flag-pennant",new Vector3(-8,.2f,5),3.8f,90,true);
            Place("flag-pennant",new Vector3(8,.2f,108),4,270,true);
        }
        Material Solid(Color c){var m=new Material(Shader.Find("Unlit/Color"));m.color=c;return m;}
        public Transform Place(string name,Vector3 position,float size,float yaw,bool byHeight)
        {
            var model=Resources.Load<GameObject>("RowingArt/"+name);
            if(!model){Debug.LogError("Missing rowing asset: "+name);return null;}
            var root=new GameObject(name).transform;root.SetParent(transform,false);
            var visual=Instantiate(model,root).transform;
            visual.localPosition=Vector3.zero;visual.localRotation=Quaternion.identity;
            var renderers=visual.GetComponentsInChildren<Renderer>();
            if(renderers.Length==0)return root;
            Bounds bounds=renderers[0].bounds;
            foreach(var r in renderers)
            {
                bounds.Encapsulate(r.bounds);
                var slots=new Material[r.sharedMaterials.Length];for(int j=0;j<slots.Length;j++)slots[j]=palette;
                r.sharedMaterials=slots;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            }
            float extent=byHeight?bounds.size.y:Mathf.Max(bounds.size.x,bounds.size.z);
            float factor=size/Mathf.Max(.001f,extent);
            visual.localScale*=factor;
            visual.localPosition=-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*factor;
            root.position=position;root.rotation=Quaternion.Euler(0,yaw,0);
            foreach(var collider in visual.GetComponentsInChildren<Collider>())Destroy(collider);
            return root;
        }
        public static float BankWidth(float z)
        {
            float segment=(z+35)/6f;
            int i=Mathf.FloorToInt(segment);
            return Mathf.Lerp(Edge(i),Edge(i+1),segment-i);
        }
        static float Edge(int i)=>6.5f+Mathf.Sin(i*.65f)*.2f+Mathf.Cos(i*1.4f)*.1f;
        void Shore(int side,float offset,float width,float y,Material mat)
        {
            const int count=36;
            var vertices=new Vector3[count*2];var triangles=new int[(count-1)*6];
            for(int i=0;i<count;i++)
            {
                float z=-35+i*6;
                float edge=BankWidth(z);
                vertices[i*2]=new Vector3(side*(edge+offset),y,z);
                vertices[i*2+1]=new Vector3(side*(edge+offset+width),y,z);
                if(i==count-1)continue;
                int k=i*6,a=i*2;
                if(side>0){triangles[k]=a;triangles[k+1]=a+2;triangles[k+2]=a+1;triangles[k+3]=a+1;triangles[k+4]=a+2;triangles[k+5]=a+3;}
                else {triangles[k]=a;triangles[k+1]=a+1;triangles[k+2]=a+2;triangles[k+3]=a+1;triangles[k+4]=a+3;triangles[k+5]=a+2;}
            }
            var mesh=new Mesh{name="Low polygon shore"};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();
            var obj=new GameObject(offset==0?"Sand shoreline":"Grass bank");obj.transform.SetParent(transform,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        void OnDestroy(){Destroy(palette);Destroy(sand);Destroy(grass);foreach(var f in GetComponentsInChildren<MeshFilter>())if(f.sharedMesh && f.sharedMesh.name=="Low polygon shore")Destroy(f.sharedMesh);}
    }
}
