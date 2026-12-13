#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
namespace DriverAlert.EditorTools {
public static class GhatRoad15B {
 const string Folder="Assets/DriverAlert/Generated/Stage15B";
 const string Root="Stage15B_RoadDetails";
 static Material Mat(string name, Material basis, Color color, Texture2D tex=null){
 string path=Folder+"/"+name+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(path);
 if(!m){m=new Material(basis);AssetDatabase.CreateAsset(m,path);} m.color=color;
 if(tex){m.mainTexture=tex;m.mainTextureScale=new Vector2(8,8);} if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.15f);if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",.15f);EditorUtility.SetDirty(m);return m; }
 static Texture2D Asphalt(){string path=Folder+"/AsphaltGrain.asset";var t=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(t)return t;t=new Texture2D(128,128,TextureFormat.RGBA32,true);var rng=new System.Random(154);var pixels=new Color[128*128];for(int i=0;i<pixels.Length;i++){float g=.35f+(float)rng.NextDouble()*.32f;pixels[i]=new Color(g,g,g,1);}t.SetPixels(pixels);t.wrapMode=TextureWrapMode.Repeat;t.filterMode=FilterMode.Trilinear;t.Apply();AssetDatabase.CreateAsset(t,path);return t;}
 static void Cube(Transform parent,string name,Vector3 pos,Quaternion rot,Vector3 scale,Material m){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.SetPositionAndRotation(pos,rot);g.transform.localScale=scale;Object.DestroyImmediate(g.GetComponent<Collider>());g.GetComponent<Renderer>().sharedMaterial=m;g.isStatic=true;}
 static Vector3 Sample(List<Vector3> p,List<float> d,float s,out Vector3 forward){int i=1;while(i<d.Count-1&&d[i]<s)i++;forward=(p[i]-p[i-1]).normalized;return Vector3.Lerp(p[i-1],p[i],Mathf.InverseLerp(d[i-1],d[i],s));}
 [MenuItem("DriverAlert/Stage 15B/Apply Road Infrastructure")]
 public static void Apply(){if(EditorApplication.isPlayingOrWillChangePlaymode)return;var root=GameObject.Find("GhatScenario");if(!root)return;var path=root.transform.Find("RoadPath");var road=root.transform.Find("Road");if(!path||path.childCount<3||!road){Debug.LogError("Open GhatRoad first.");return;}var rr=road.GetComponent<MeshRenderer>();var original=AssetDatabase.LoadAssetAtPath<Material>("Assets/DriverAlert/Generated/Asphalt.mat");if(!rr||!original){Debug.LogError("Original road material missing.");return;}
 if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/DriverAlert/Generated","Stage15B");Remove();var go=new GameObject(Root);Undo.RegisterCreatedObjectUndo(go,"Road details");go.transform.SetParent(root.transform,false);var parent=go.transform;
 Undo.RecordObject(rr,"Asphalt appearance");rr.sharedMaterial=Mat("AsphaltDetail",original,new Color(.52f,.52f,.52f),Asphalt());
 var white=Mat("White",original,new Color(.92f,.92f,.88f));var red=Mat("Red",original,new Color(.78f,.035f,.035f));var dark=Mat("Black",original,new Color(.04f,.04f,.04f));var metal=Mat("Metal",original,new Color(.62f,.65f,.68f));
 var p=new List<Vector3>();var d=new List<float>();float total=0;foreach(Transform child in path){if(p.Count>0){float delta=Vector3.Distance(p[p.Count-1],child.position);if(delta<.01f)continue;total+=delta;}p.Add(child.position);d.Add(total);}if(p.Count<2)return;
 // Offset dashes keep the original central risk overlay fully visible.
 for(float s=3;s<total-3;s+=8){Vector3 f;var pos=Sample(p,d,s,out f);var right=Vector3.Cross(Vector3.up,f).normalized;var q=Quaternion.LookRotation(f);foreach(float side in new[]{-1f,1f})Cube(parent,"ReflectiveStud",pos+right*side*.65f+Vector3.up*.025f,q,new Vector3(.12f,.025f,.16f),white);}
 // Reuse existing guardrail locations and colliders; add a visual upper rib only.
 var scenery=root.transform.Find("RoadsideScenery");if(scenery)foreach(Transform child in scenery){if(child.name=="Guardrail")Cube(parent,"GuardrailRib",child.position+Vector3.up*.10f,child.rotation,new Vector3(child.lossyScale.x+.035f,.07f,child.lossyScale.z),metal);}
 for(float s=18;s<total-8;s+=100){Vector3 f;var pos=Sample(p,d,s,out f);var right=Vector3.Cross(Vector3.up,f).normalized;var q=Quaternion.LookRotation(f); // right shoulder avoids existing left rock wall
 var basePos=pos+right*5.3f;Cube(parent,"SpeedSignPole",basePos+Vector3.up*.9f,q,new Vector3(.07f,1.8f,.07f),metal);
 var sign=GameObject.CreatePrimitive(PrimitiveType.Cylinder);sign.name="SpeedLimit40";sign.transform.SetParent(parent,false);sign.transform.SetPositionAndRotation(basePos+Vector3.up*1.95f,q*Quaternion.Euler(90,0,0));sign.transform.localScale=new Vector3(.75f,.035f,.75f);Object.DestroyImmediate(sign.GetComponent<Collider>());sign.GetComponent<Renderer>().sharedMaterial=red;
 var face=GameObject.CreatePrimitive(PrimitiveType.Cylinder);face.name="WhiteFace";face.transform.SetParent(parent,false);face.transform.SetPositionAndRotation(basePos+Vector3.up*1.95f-f*.045f,q*Quaternion.Euler(90,0,0));face.transform.localScale=new Vector3(.61f,.01f,.61f);Object.DestroyImmediate(face.GetComponent<Collider>());face.GetComponent<Renderer>().sharedMaterial=white;
 var text=new GameObject("40");text.transform.SetParent(parent,false);text.transform.SetPositionAndRotation(basePos+Vector3.up*1.95f-f*.06f,q);var tm=text.AddComponent<TMPro.TextMeshPro>();tm.text="40";tm.fontSize=3;tm.alignment=TMPro.TextAlignmentOptions.Center;tm.color=Color.black;tm.rectTransform.sizeDelta=new Vector2(.6f,.5f);
 }
 AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(root.scene);Debug.Log("[DriverAlert] STAGE15B_ROAD_SUCCESS: visual road details applied; physics and risk overlay unchanged. Save scene.");}
 [MenuItem("DriverAlert/Stage 15B/Remove Road Infrastructure")]
 public static void Remove(){if(EditorApplication.isPlayingOrWillChangePlaymode)return;var root=GameObject.Find("GhatScenario");if(!root)return;var old=root.transform.Find(Root);if(!old)return;Undo.DestroyObjectImmediate(old.gameObject);var road=root.transform.Find("Road");var original=AssetDatabase.LoadAssetAtPath<Material>("Assets/DriverAlert/Generated/Asphalt.mat");if(road&&original){var rr=road.GetComponent<MeshRenderer>();if(rr){Undo.RecordObject(rr,"Restore asphalt");rr.sharedMaterial=original;}}EditorSceneManager.MarkSceneDirty(root.scene);}
}
}
#endif
