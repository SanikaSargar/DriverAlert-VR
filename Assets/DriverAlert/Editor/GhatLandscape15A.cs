#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace DriverAlert.EditorTools {
public static class GhatLandscape15A {
 const string Folder="Assets/DriverAlert/Generated/Stage15A";
 const string RootName="Stage15A_Landscape";
 [MenuItem("DriverAlert/Stage 15A/Apply Mountain Landscape")]
 public static void Apply() {
  if(EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Exit Play Mode first."); return; }
  var root=GameObject.Find("GhatScenario");
  var path=root ? root.transform.Find("RoadPath") : null;
  if(!path || path.childCount<3) { Debug.LogError("Open the existing GhatRoad scene first."); return; }
  var pts=new List<Vector3>(); foreach(Transform p in path) pts.Add(p.position);
  var bounds=new Bounds(pts[0],Vector3.zero); foreach(var p in pts) bounds.Encapsulate(p);
  if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/DriverAlert/Generated","Stage15A");
  var old=root.transform.Find(RootName); if(old) Undo.DestroyObjectImmediate(old.gameObject);
  var landscape=new GameObject(RootName); Undo.RegisterCreatedObjectUndo(landscape,"Add mountain landscape"); landscape.transform.SetParent(root.transform,false);
  var rp=GraphicsSettings.currentRenderPipeline;
  var shader=rp && rp.defaultMaterial ? rp.defaultMaterial.shader : Shader.Find("Standard");
  if(!shader) { Debug.LogError("No compatible landscape shader."); Undo.DestroyObjectImmediate(landscape); return; }
  Color[] colors={new Color(.24f,.36f,.17f),new Color(.32f,.43f,.21f),new Color(.18f,.29f,.14f),new Color(.39f,.39f,.29f),new Color(.31f,.29f,.24f)};
  var mats=new Material[colors.Length];
  for(int i=0;i<mats.Length;i++){string f=Folder+"/Terrain_"+i+".mat"; mats[i]=AssetDatabase.LoadAssetAtPath<Material>(f); if(!mats[i]){mats[i]=new Material(shader);AssetDatabase.CreateAsset(mats[i],f);} mats[i].color=colors[i]; EditorUtility.SetDirty(mats[i]);}
  // Four-by-four chunks; no physics components. Keep all terrain outside a 14m road corridor.
  const int chunks=4, cells=40; const float extent=640f; float size=extent/chunks;
  for(int cz=0;cz<chunks;cz++) for(int cx=0;cx<chunks;cx++) {
   var verts=new Vector3[(cells+1)*(cells+1)]; var uv=new Vector2[verts.Length];
   var tris=new List<int>[mats.Length]; for(int i=0;i<tris.Length;i++)tris[i]=new List<int>();
   for(int z=0;z<=cells;z++)for(int x=0;x<=cells;x++){
    float wx=bounds.center.x-extent*.5f+cx*size+x*size/cells;
    float wz=bounds.center.z-extent*.5f+cz*size+z*size/cells;
    int k=z*(cells+1)+x; verts[k]=new Vector3(wx,Height(wx,wz,pts,bounds.center),wz);uv[k]=new Vector2(wx*.03f,wz*.03f);
   }
   for(int z=0;z<cells;z++)for(int x=0;x<cells;x++){
    int a=z*(cells+1)+x,b=a+1,c=a+cells+1,d=c+1;
    float h=(verts[a].y+verts[b].y+verts[c].y+verts[d].y)*.25f;
    float slope=Mathf.Max(Mathf.Abs(verts[a].y-verts[b].y),Mathf.Abs(verts[a].y-verts[c].y));
    float noise=Mathf.PerlinNoise(verts[a].x*.045f+21,verts[a].z*.045f+31);
    int m=slope>5f?(noise>.5f?3:4):noise>.65f?1:noise<.35f?2:0;
    tris[m].AddRange(new[]{a,c,b,b,c,d});
   }
   string name="Mountain_"+cx+"_"+cz; var mesh=new Mesh{name=name};mesh.vertices=verts;mesh.uv=uv;mesh.subMeshCount=mats.Length;
   for(int i=0;i<tris.Length;i++)mesh.SetTriangles(tris[i],i);mesh.RecalculateNormals();mesh.RecalculateBounds();
   string asset=Folder+"/"+name+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(asset);if(existing){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;}else AssetDatabase.CreateAsset(mesh,asset);
   var go=new GameObject(name);go.transform.SetParent(landscape.transform,false);go.transform.position=Vector3.zero;go.transform.rotation=Quaternion.identity;go.AddComponent<MeshFilter>().sharedMesh=mesh;var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterials=mats;mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;go.isStatic=true;
  }
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(root.scene);Debug.Log("[DriverAlert] STAGE15A_LANDSCAPE_SUCCESS: 16 visual-only mountain chunks; road and physics unchanged. Save scene.");
 }
 static float Height(float x,float z,List<Vector3> pts,Vector3 center){
  var p=new Vector2(x,z);float dist=float.MaxValue;
  for(int i=1;i<pts.Count;i++){var a=new Vector2(pts[i-1].x,pts[i-1].z);var b=new Vector2(pts[i].x,pts[i].z);var v=b-a;float t=Mathf.Clamp01(Vector2.Dot(p-a,v)/Mathf.Max(.0001f,v.sqrMagnitude));dist=Mathf.Min(dist,Vector2.Distance(p,a+t*v));}
  float mask=Mathf.SmoothStep(0,1,Mathf.InverseLerp(18,65,dist));
  float n=Mathf.PerlinNoise(x*.009f+44,z*.009f+77);float detail=Mathf.PerlinNoise(x*.035f+11,z*.035f+19);
  float ridge=Mathf.PerlinNoise(x*.004f+7,z*.004f+14);
  return -.12f+mask*(12f+75f*n*n+17f*detail+45f*ridge*ridge);
 }
 [MenuItem("DriverAlert/Stage 15A/Remove Mountain Landscape")]
 public static void Remove(){if(EditorApplication.isPlayingOrWillChangePlaymode)return;var root=GameObject.Find("GhatScenario");if(!root)return;var old=root.transform.Find(RootName);if(old){Undo.DestroyObjectImmediate(old.gameObject);EditorSceneManager.MarkSceneDirty(root.scene);}}
}
}
#endif
