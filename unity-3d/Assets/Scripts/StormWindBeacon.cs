using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 // A weather signal on the safe deck. Its silhouette encodes calm, rising wind and gusts.
 public sealed class StormWindBeacon : MonoBehaviour {
  static Mesh detailed, distant;
  static readonly Mesh[] signals = new Mesh[3];
  static Material stone, bronze, signal;
  static readonly int Tint = Shader.PropertyToID("_Color");
  static readonly int Glow = Shader.PropertyToID("_EmissionColor");
  static readonly Color[] Colors = { new Color(.32f,.92f,.73f), new Color(1f,.75f,.28f), new Color(1f,.29f,.19f) };
  static readonly float[] ForwardPositions = { .30f,.19f,.08f,-.06f };
  static readonly float[] Shoulders = { .22f,-.22f,.31f,-.31f,.15f,-.15f };
  StormWindWindow wind;
  MeshFilter indicator;
  MeshRenderer lamp;
  MaterialPropertyBlock properties;
  internal int Phase { get; private set; } = -1;

  internal static void Place(ExplorationSite takeoff, StormWindWindow wind) {
   var deck=takeoff.transform;
   var toward=Vector3.ProjectOnPlane(wind.transform.position-deck.position,Vector3.up).normalized;
   var rotation=Quaternion.LookRotation(toward);
   foreach(float forward in ForwardPositions)foreach(float side in Shoulders) {
    var offset=(toward*forward+wind.Direction*side)*takeoff.Width;
    var local=deck.InverseTransformVector(offset);
    if(!RealmProps.TryDeckSurface(deck,local.x,local.z,null,out float height))continue;
    local.y=height;
    var position=deck.TransformPoint(local);
    if(Physics.CheckBox(position+Vector3.up*1.5f,new Vector3(.58f,1.28f,.58f),rotation,~0,QueryTriggerInteraction.Ignore))continue;
    Create(deck,position,rotation,wind);
    return;
   }
  }

  static void Create(Transform deck, Vector3 position, Quaternion rotation, StormWindWindow wind) {
   var root=new GameObject("Galeweaver wind beacon");
   root.transform.SetParent(deck,false);
   root.transform.SetPositionAndRotation(position,rotation);
   var beacon=root.AddComponent<StormWindBeacon>();
   beacon.wind=wind;
   beacon.Build();
   wind.ApproachSignal=root.transform;
  }

  void Build() {
   if (!detailed) {
    stone=MakeMaterial("Wind beacon slate",new Color(.21f,.29f,.34f),.14f,.18f);
    bronze=MakeMaterial("Wind beacon chased bronze",new Color(.55f,.36f,.17f),.58f,.36f);
    signal=MakeMaterial("Wind beacon signal",Color.white,.1f,.4f);
    signal.EnableKeyword("_EMISSION");
    detailed=Body(true);
    distant=Body(false);
    for (int i=0;i<signals.Length;i++) {
     var shape=new Geometry();
     for(int bar=0;bar<=i;bar++) {
      float y=1.95f+(bar-i*.5f)*.16f;
      shape.Profile(0,Vector2.zero,4,45,new Vector2(y-.05f,.30f),new Vector2(y+.05f,.30f));
     }
     signals[i]=shape.Mesh("Wind signal "+(i+1),1);
    }
   }
   var near=AddMesh("Carved slate and bronze",detailed,stone,bronze);
   var far=AddMesh("Beacon silhouette",distant,stone,bronze);
   lamp=AddMesh("Wind phase bars",signals[0],signal);
   indicator=lamp.GetComponent<MeshFilter>();
   properties=new MaterialPropertyBlock();
   var lod=gameObject.AddComponent<LODGroup>();
   lod.SetLODs(new[]{ new LOD(.078f,new Renderer[]{near,lamp}),new LOD(.021f,new Renderer[]{far,lamp}) });
   lod.RecalculateBounds();
  }

  MeshRenderer AddMesh(string name,Mesh mesh,params Material[] materials) {
   var child=new GameObject(name);
   child.transform.SetParent(transform,false);
   child.AddComponent<MeshFilter>().sharedMesh=mesh;
   var renderer=child.AddComponent<MeshRenderer>();
   renderer.sharedMaterials=materials;
   renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   renderer.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
   renderer.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
   return renderer;
  }

  void Update() {
   if(!wind||!RealmGame.I) return;
   int phase=wind.Gusting?2:wind.Warning?1:0;
   if(phase==Phase)return;
   Phase=phase;
   indicator.sharedMesh=signals[phase];
   properties.SetColor(Tint,Colors[phase]);
   properties.SetColor(Glow,Colors[phase]*.65f);
   lamp.SetPropertyBlock(properties);
  }

  static Material MakeMaterial(string name,Color color,float metallic,float gloss) {
   var material=new Material(Shader.Find("Standard")){name=name,color=color,enableInstancing=true};
   material.SetFloat("_Metallic",metallic);
   material.SetFloat("_Glossiness",gloss);
   return material;
  }

  static Mesh Body(bool carving) {
   var g=new Geometry();
   int edges=carving?8:4;
   g.Profile(0,Vector2.zero,edges,22.5f,new Vector2(0,.57f),new Vector2(.11f,.57f),new Vector2(.19f,.46f),new Vector2(.37f,.38f));
   g.Profile(0,Vector2.zero,edges,22.5f,new Vector2(.37f,.34f),new Vector2(.49f,.26f),new Vector2(1.35f,.18f),new Vector2(1.54f,.36f));
   g.Profile(1,Vector2.zero,edges,22.5f,new Vector2(1.52f,.44f),new Vector2(1.64f,.39f));
   g.Profile(1,Vector2.zero,edges,22.5f,new Vector2(2.25f,.46f),new Vector2(2.36f,.49f),new Vector2(2.50f,.32f),new Vector2(2.68f,.12f),new Vector2(2.73f,0));
   foreach(float side in new[]{-1f,1f}) {
    foreach(float depth in new[]{-.23f,.23f})
     g.Profile(1,new Vector2(side*.23f,depth),4,45,new Vector2(1.61f,.055f),new Vector2(2.26f,.055f));
    if(carving)g.Profile(1,new Vector2(side*.19f,0),4,45,new Vector2(.52f,.09f),new Vector2(1.21f,.07f),new Vector2(1.38f,.03f));
   }
   if(carving) {
    g.Profile(1,Vector2.zero,8,22.5f,new Vector2(.24f,.445f),new Vector2(.29f,.445f));
    g.Profile(1,Vector2.zero,8,22.5f,new Vector2(1.40f,.265f),new Vector2(1.45f,.295f));
   }
   return g.Mesh(carving?"Wind beacon carved LOD":"Wind beacon simple LOD",2);
  }

  sealed class Geometry {
   readonly List<Vector3> vertices=new List<Vector3>();
   readonly List<int>[] triangles={new List<int>(),new List<int>()};

   public void Profile(int material,Vector2 center,int sides,float angle,params Vector2[] rings) {
    Vector3 Point(int ring,int side) {
     float theta=(angle+side*360f/sides)*Mathf.Deg2Rad;
     return new Vector3(center.x+Mathf.Cos(theta)*rings[ring].y,rings[ring].x,center.y+Mathf.Sin(theta)*rings[ring].y);
    }
    for(int ring=1;ring<rings.Length;ring++)
     for(int side=0;side<sides;side++)
      Face(material,Point(ring-1,side),Point(ring,side),Point(ring,side+1),Point(ring-1,side+1));
    for(int side=1;side<sides-1;side++) {
     Triangle(material,Point(0,0),Point(0,side),Point(0,side+1));
     int top=rings.Length-1;
     Triangle(material,Point(top,0),Point(top,side+1),Point(top,side));
    }
   }

   void Face(int material,Vector3 a,Vector3 b,Vector3 c,Vector3 d) {
    int first=vertices.Count;
    vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
    triangles[material].AddRange(new[]{first,first+1,first+2,first,first+2,first+3});
   }

   void Triangle(int material,Vector3 a,Vector3 b,Vector3 c) {
    int first=vertices.Count;
    vertices.Add(a);vertices.Add(b);vertices.Add(c);
    triangles[material].AddRange(new[]{first,first+1,first+2});
   }

   public Mesh Mesh(string name,int slots) {
    var mesh=new Mesh{name=name,subMeshCount=slots};
    mesh.SetVertices(vertices);
    for(int i=0;i<slots;i++)mesh.SetTriangles(triangles[i],i);
    mesh.RecalculateNormals();
    mesh.UploadMeshData(true);
    return mesh;
   }
  }
 }
}
