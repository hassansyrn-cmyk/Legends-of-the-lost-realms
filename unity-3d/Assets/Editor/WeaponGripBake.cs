using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace LostRealms {
 // Bakes Resources/Weapons/weapon_grips.json: for every weapon, measured from its real geometry in the model's own
 // space, where the hand closes (grip point on the handle axis), which way the blade/head points (handle -> tip)
 // and which way the edge / axe bit faces. Runtime (EquippedWeapon grip V2) seats that grip in Aster's palm.
 //  - Long axis: principal axis of all vertices (snapped to a model axis when within 10 degrees).
 //  - Handle end: the end with the longer run of thin AND round cross-sections (blades are flat, heads are wide),
 //    allowing a short pommel/cap at the extreme.
 //  - Grip: swords just below the guard (centre of a one-hand grip), axes/maces ~16 % from the butt, polearms ~28 %.
 //  - Edge: axe/halberd heads protrude to one side (centroid offset); symmetric blades use the blade's width axis.
 // Menu: Lost Realms/Weapons/Bake Grip Table, or -executeMethod LostRealms.WeaponGripBake.Run (batch).
 public static class WeaponGripBake {
  [System.Serializable] public class Entry{public int id;public string name;public string style;public Vector3 grip;public Vector3 blade;public Vector3 edge;public float length;public string note;}
  [System.Serializable] public class Table{public int version=1;public List<Entry> grips=new List<Entry>();}
  const string OutPath="Assets/Resources/Weapons/weapon_grips.json";

  [MenuItem("Lost Realms/Weapons/Bake Grip Table")]
  public static void Run(){
   var table=new Table();var report=new StringBuilder("# Weapon grip bake\n");
   for(int id=0;id<=WeaponCatalog.MaxId;id++){
    var def=WeaponCatalog.Get(id);if(string.IsNullOrEmpty(def.Resource))continue;
    var prefab=Resources.Load<GameObject>(def.Resource);if(!prefab){report.AppendLine(def.Name+": missing prefab");continue;}
    var go=Object.Instantiate(prefab);go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);go.transform.localScale=Vector3.one;
    try{
     var pts=Points(go);
     if(pts.Count<20){report.AppendLine(def.Name+": too few vertices");continue;}
     string style=WeaponCatalog.AttackStyle(def);
     bool pole=def.Id==WeaponId.PureScythe||def.Id==WeaponId.VoidReaper||def.Id==WeaponId.SageStaff||def.Id==WeaponId.AstralStaff||def.Id==WeaponId.Soulreaper;
     var e=Analyse(pts,style,def.ModelScale,pole,Anchor(go,def.Id),out string note);
     Authored(go,def.Id,e,ref note);
     e.id=id;e.name=def.Name;e.style=style;e.note=note;table.grips.Add(e);
     report.AppendLine(string.Format("{0,-18} {1,-6} grip=({2:F3},{3:F3},{4:F3}) blade=({5:F2},{6:F2},{7:F2}) edge=({8:F2},{9:F2},{10:F2}) L={11:F3} {12}",def.Name,style,e.grip.x,e.grip.y,e.grip.z,e.blade.x,e.blade.y,e.blade.z,e.edge.x,e.edge.y,e.edge.z,e.length,note));
    }finally{Object.DestroyImmediate(go);}
   }
   File.WriteAllText(OutPath,JsonUtility.ToJson(table,true));
   AssetDatabase.ImportAsset(OutPath);
   Directory.CreateDirectory("Validation/WeaponGrips");
   File.WriteAllText("Validation/WeaponGrips/grip-bake.txt",report.ToString());
   Debug.Log("WEAPON_GRIP_BAKE "+table.grips.Count+" weapons");
   if(Application.isBatchMode)EditorApplication.Exit(0);
  }

  // Every vertex of every mesh, in the model root's own space (the space EquippedWeapon rotates and offsets).
  static List<Vector3> Points(GameObject go){
   var pts=new List<Vector3>();var toRoot=go.transform.worldToLocalMatrix;
   void Add(Mesh mesh,Matrix4x4 m){
    if(!mesh)return;
    using(var data=Mesh.AcquireReadOnlyMeshData(mesh)){
     var arr=new NativeArray<Vector3>(data[0].vertexCount,Allocator.Temp);data[0].GetVertices(arr);
     for(int i=0;i<arr.Length;i++)pts.Add(m.MultiplyPoint3x4(arr[i]));
     arr.Dispose();
    }
   }
   foreach(var mf in go.GetComponentsInChildren<MeshFilter>(true)){var r=mf.GetComponent<MeshRenderer>();if(r&&!r.enabled)continue;Add(mf.sharedMesh,toRoot*mf.transform.localToWorldMatrix);}
   foreach(var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))Add(smr.sharedMesh,toRoot*smr.transform.localToWorldMatrix);
   return pts;
  }

  // The model-space point the approved legacy hold put in Aster's hand: the tuned grip anchor where one exists,
  // otherwise the FBX pivot (model origin).
  static Vector3 Anchor(GameObject go,WeaponId id){
   if(!EquippedWeapon.HasGripAnchor(id))return Vector3.zero;
   var r=go.GetComponentInChildren<Renderer>();if(!r)return Vector3.zero;
   var toRoot=go.transform.worldToLocalMatrix*r.transform.localToWorldMatrix;
   return toRoot.MultiplyPoint3x4(EquippedWeapon.GripAnchorPoint(id,r.localBounds));
  }
  // Hand-measured grips (EquippedWeapon.GripPoint / BladeAxis, renderer space) win over the automatic analysis.
  static void Authored(GameObject go,WeaponId id,Entry e,ref string note){
   if(!EquippedWeapon.HasAuthoredGrip(id)||id==WeaponId.AstersBlade)return; // the long sword's legacy point predates its current model
   var r=go.GetComponentInChildren<Renderer>();if(!r)return;
   var toRoot=go.transform.worldToLocalMatrix*r.transform.localToWorldMatrix;
   e.grip=toRoot.MultiplyPoint3x4(EquippedWeapon.GripPoint(id));
   e.blade=toRoot.MultiplyVector(EquippedWeapon.BladeAxis(id)).normalized;
   var edge=e.edge-e.blade*Vector3.Dot(e.edge,e.blade);
   if(edge.sqrMagnitude<.01f)edge=Vector3.Cross(e.blade,Vector3.Cross(Vector3.up,e.blade).sqrMagnitude>.01f?Vector3.up:Vector3.right);
   e.edge=edge.normalized;note+=" [authored grip]";
  }
  static Vector3 Mean(List<Vector3> p){Vector3 s=Vector3.zero;foreach(var v in p)s+=v;return s/Mathf.Max(1,p.Count);}
  // Principal axis by power iteration on the covariance (optionally with one axis projected out).
  static Vector3 Principal(List<Vector3> p,Vector3 c,Vector3 exclude){
   float xx=0,xy=0,xz=0,yy=0,yz=0,zz=0;
   foreach(var q0 in p){var q=q0-c;if(exclude!=Vector3.zero)q-=exclude*Vector3.Dot(q,exclude);xx+=q.x*q.x;xy+=q.x*q.y;xz+=q.x*q.z;yy+=q.y*q.y;yz+=q.y*q.z;zz+=q.z*q.z;}
   Vector3 v=exclude==Vector3.zero?new Vector3(.3f,1f,.2f):Vector3.Cross(exclude,new Vector3(.31f,.17f,.93f));
   for(int i=0;i<64;i++){var n=new Vector3(xx*v.x+xy*v.y+xz*v.z,xy*v.x+yy*v.y+yz*v.z,xz*v.x+yz*v.y+zz*v.z);if(exclude!=Vector3.zero)n-=exclude*Vector3.Dot(n,exclude);if(n.sqrMagnitude<1e-20f)break;v=n.normalized;}
   return v.normalized;
  }
  static Vector3 Snap(Vector3 a){
   foreach(var ax in new[]{Vector3.right,Vector3.up,Vector3.forward})if(Mathf.Abs(Vector3.Dot(a,ax))>Mathf.Cos(10f*Mathf.Deg2Rad))return ax*Mathf.Sign(Vector3.Dot(a,ax));
   return a;
  }

  static Entry Analyse(List<Vector3> pts,string style,float modelScale,bool pole,Vector3 anchor,out string note){
   var c=Mean(pts);var u=Snap(Principal(pts,c,Vector3.zero));
   float tmin=float.MaxValue,tmax=float.MinValue;foreach(var p in pts){float t=Vector3.Dot(p-c,u);if(t<tmin)tmin=t;if(t>tmax)tmax=t;}
   float L=tmax-tmin;const int N=48;float bin=L/N;
   // Two perpendicular reference axes for cross sections.
   Vector3 a=Snap(Principal(pts,c,u));a-=u*Vector3.Dot(a,u);a.Normalize();Vector3 b=Vector3.Cross(u,a);
   var minA=new float[N];var maxA=new float[N];var minB=new float[N];var maxB=new float[N];var cnt=new int[N];var sum=new Vector3[N];
   for(int i=0;i<N;i++){minA[i]=minB[i]=float.MaxValue;maxA[i]=maxB[i]=float.MinValue;}
   foreach(var p in pts){
    float t=Vector3.Dot(p-c,u);int k=Mathf.Clamp((int)((t-tmin)/bin),0,N-1);var q=p-c;float qa=Vector3.Dot(q,a),qb=Vector3.Dot(q,b);
    if(qa<minA[k])minA[k]=qa;if(qa>maxA[k])maxA[k]=qa;if(qb<minB[k])minB[k]=qb;if(qb>maxB[k])maxB[k]=qb;cnt[k]++;sum[k]+=p;
   }
   var ext=new float[N];var flat=new float[N];var list=new List<float>();
   for(int i=0;i<N;i++){if(cnt[i]==0){ext[i]=-1;continue;}float ea=maxA[i]-minA[i],eb=maxB[i]-minB[i];ext[i]=Mathf.Max(ea,eb);flat[i]=Mathf.Max(ea,eb)/Mathf.Max(1e-5f,Mathf.Min(ea,eb));list.Add(ext[i]);}
   list.Sort();float thinRef=list[Mathf.Clamp(list.Count/6,0,list.Count-1)];
   bool Thin(int i)=>ext[i]>=0&&ext[i]<=thinRef*1.7f+L*.004f&&flat[i]<=2.6f;
   int Run(int start,int dir,out int first){
    first=-1;
    for(int skip=0;skip<=4;skip++){int i=start+dir*skip;if(i<0||i>=N)break;if(Thin(i)){first=i;break;}}
    if(first<0)return 0;int n=0;for(int i=first;i>=0&&i<N;i+=dir){if(ext[i]<0){n++;continue;}if(!Thin(i))break;n++;}return n;
   }
   int runLo=Run(0,1,out int firstLo),runHi=Run(N-1,-1,out int firstHi);
   bool lowIsHandle;string how;
   // The approved legacy hold put each weapon's pivot (or tuned anchor) in the hand: the end nearest it is the handle.
   float anchorT=Vector3.Dot(anchor-c,u);
   if(Mathf.Abs(anchorT-(tmin+tmax)*.5f)>L*.12f){lowIsHandle=anchorT<(tmin+tmax)*.5f;how="pivot";}
   else if(runLo!=runHi){lowIsHandle=runLo>runHi;how="profile";}
   else{float lo=0,hi=0;for(int i=0;i<N/3;i++){lo+=Mathf.Max(0,ext[i]);hi+=Mathf.Max(0,ext[N-1-i]);}lowIsHandle=lo<=hi;how="mass";}
   int run=lowIsHandle?runLo:runHi;int first=lowIsHandle?firstLo:firstHi;int dirIn=lowIsHandle?1:-1;
   Vector3 blade=lowIsHandle?u:-u;
   float endT=lowIsHandle?tmin:tmax; // the extreme of the handle end, along u
   // Grip position along the axis, measured inward from the handle extreme.
   float metresPerUnit=modelScale/Mathf.Max(1e-5f,L);
   float runStart=(first<0?0:(lowIsHandle?first:N-1-first))*bin;float runLen=run*bin;
   float inward;
   if((style=="slash"||style=="unarmed")&&!pole){
    // One-hand grip just below the guard: the hand's centre ~4.5 cm short of the guard end of the handle.
    float guard=runStart+runLen;float handHalf=.045f/metresPerUnit;
    inward=run>0?Mathf.Max(runStart+Mathf.Min(runLen*.5f,handHalf*.6f),guard-handHalf):.09f*L;
    if(run<6)inward=Mathf.Max(inward,.09f*L); // short detected handle: centre of a typical grip
   }else if(style=="spear"||pole)inward=.28f*L;
   else inward=Mathf.Max(.16f*L,run>0?runStart+.06f/metresPerUnit:0f);
   if(run>=6&&style=="slash")inward=Mathf.Min(inward,runStart+runLen-bin*.5f);
   float tg=lowIsHandle?endT+inward:endT-inward;
   int kg=Mathf.Clamp((int)((tg-tmin)/bin),0,N-1);
   // Cross position: the shaft centre at that slice (mid of the slice extents).
   Vector3 grip=c+u*tg+a*(cnt[kg]>0?(minA[kg]+maxA[kg])*.5f:0f)+b*(cnt[kg]>0?(minB[kg]+maxB[kg])*.5f:0f);
   // Edge: a head that protrudes to one side faces that way; otherwise the blade's width axis.
   Vector3 headSum=Vector3.zero;int headN=0;var head=new List<Vector3>();
   foreach(var p in pts){float t=Vector3.Dot(p-grip,blade);if(t>L*.5f){headSum+=p;headN++;head.Add(p);}}
   Vector3 edge;string kind;
   if(headN>0){
    Vector3 off=headSum/headN-grip;off-=blade*Vector3.Dot(off,blade);
    if(off.magnitude>.035f*L&&style!="slash"){edge=off.normalized;kind="protruding head";}
    else{var hc=Mean(head);edge=Principal(head,hc,blade);edge-=blade*Vector3.Dot(edge,blade);edge.Normalize();if(Vector3.Dot(edge,off)<0f)edge=-edge;kind="width axis";}
   }else{edge=a;kind="fallback";}
   note=how+" "+string.Format("handle={0} run={1}/{2} inward={3:F2}L edge={4}",lowIsHandle?"low":"high",run,N,inward/L,kind);
   return new Entry{grip=grip,blade=blade.normalized,edge=edge.normalized,length=L};
  }
 }
}
