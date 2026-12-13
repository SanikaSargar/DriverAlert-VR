#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
namespace DriverAlert.EditorTools {
public static class GhatCockpit15C {
 const string Root="Stage15C_Cockpit", Folder="Assets/DriverAlert/Generated/Stage15C";
 static Material Mat(string n,Material basis,Color c){string path=Folder+"/"+n+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(basis);AssetDatabase.CreateAsset(m,path);}m.color=c;if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.18f);if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",.18f);EditorUtility.SetDirty(m);return m;}
 static Transform Shape(Transform p,string n,Vector3 pos,Vector3 scale,Material m,PrimitiveType type=PrimitiveType.Cube){var g=GameObject.CreatePrimitive(type);g.name=n;g.transform.SetParent(p,false);g.transform.localPosition=pos;g.transform.localScale=scale;Object.DestroyImmediate(g.GetComponent<Collider>());g.GetComponent<Renderer>().sharedMaterial=m;return g.transform;}
 static void Beam(Transform p,string n,Vector3 a,Vector3 b,float width,Material m){var t=Shape(p,n,(a+b)*.5f,new Vector3(width,width,(b-a).magnitude),m);t.localRotation=Quaternion.LookRotation(b-a);}
 [MenuItem("DriverAlert/Stage 15C/Apply Cockpit")]
 public static void Apply(){if(EditorApplication.isPlayingOrWillChangePlaymode)return;var car=Object.FindFirstObjectByType<FallbackCar>();if(!car){Debug.LogError("Open GhatRoad first.");return;}var cam=car.GetComponentInChildren<Camera>();var basis=AssetDatabase.LoadAssetAtPath<Material>("Assets/DriverAlert/Generated/Asphalt.mat");if(!cam||!basis){Debug.LogError("Camera or material missing.");return;}Remove();if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/DriverAlert/Generated","Stage15C");var g=new GameObject(Root);Undo.RegisterCreatedObjectUndo(g,"Add cockpit");g.transform.SetParent(car.transform,false);var p=g.transform;var eye=cam.transform.localPosition;var dark=Mat("Dashboard",basis,new Color(.055f,.06f,.065f));var trim=Mat("Trim",basis,new Color(.19f,.20f,.21f));var rubber=Mat("Rubber",basis,new Color(.025f,.025f,.028f));var blue=Mat("Bonnet",basis,new Color(.12f,.28f,.48f));
 // Keep dashboard below the existing camera and HUD. Original body and collider stay intact.
 Shape(p,"Dashboard",new Vector3(0,eye.y-.48f,eye.z+.62f),new Vector3(1.72f,.24f,.55f),dark);
 Shape(p,"DashboardTrim",new Vector3(0,eye.y-.40f,eye.z+.43f),new Vector3(1.65f,.045f,.08f),trim);
 Shape(p,"Bonnet",new Vector3(0,eye.y-.68f,1.65f),new Vector3(1.72f,.12f,.65f),blue);
 foreach(float x in new[]{-.86f,.86f})Beam(p,"WindshieldPillar",new Vector3(x,eye.y-.37f,eye.z+.83f),new Vector3(x,eye.y+.48f,eye.z+.38f),.065f,trim);
 Beam(p,"RoofHeader",new Vector3(-.86f,eye.y+.48f,eye.z+.38f),new Vector3(.86f,eye.y+.48f,eye.z+.38f),.07f,trim);
 Shape(p,"CentreConsole",new Vector3(-.12f,eye.y-.70f,eye.z+.15f),new Vector3(.28f,.30f,.60f),dark);
 Shape(p,"GearSelector",new Vector3(-.12f,eye.y-.48f,eye.z+.08f),new Vector3(.08f,.16f,.08f),trim);
 var w=new GameObject("SteeringWheel").transform;w.SetParent(p,false);w.localPosition=new Vector3(eye.x,eye.y-.34f,eye.z+.34f);w.localRotation=Quaternion.Euler(12,0,0);
 for(int i=0;i<24;i++){float a=i*Mathf.PI*2/24,b=(i+1)*Mathf.PI*2/24;Beam(w,"Rim",new Vector3(Mathf.Cos(a)*.16f,Mathf.Sin(a)*.16f,0),new Vector3(Mathf.Cos(b)*.16f,Mathf.Sin(b)*.16f,0),.035f,rubber);}
 foreach(float a in new[]{0f,180f,270f}){float r=a*Mathf.Deg2Rad;Beam(w,"Spoke",Vector3.zero,new Vector3(Mathf.Cos(r)*.14f,Mathf.Sin(r)*.14f,0),.035f,trim);}Shape(w,"Hub",Vector3.zero,new Vector3(.13f,.09f,.055f),dark);
 var panel=Shape(p,"InstrumentPanel",new Vector3(eye.x,eye.y-.24f,eye.z+.57f),new Vector3(.36f,.105f,.045f),rubber);
 var text=new GameObject("LiveSpeed");text.transform.SetParent(p,false);text.transform.localPosition=panel.localPosition-new Vector3(0,0,.027f);var tm=text.AddComponent<TextMeshPro>();tm.text="00 km/h";tm.fontSize=1.4f;tm.alignment=TextAlignmentOptions.Center;tm.color=new Color(.65f,1f,.85f);tm.rectTransform.sizeDelta=new Vector2(.34f,.10f);tm.textWrappingMode=TextWrappingModes.NoWrap;
 var display=g.AddComponent<CockpitDisplay15C>();display.body=car.GetComponent<Rigidbody>();display.wheel=w;display.speed=tm;AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(car.gameObject.scene);Debug.Log("[DriverAlert] STAGE15C_COCKPIT_SUCCESS: visual cockpit added; camera and physics unchanged. Save scene.");}
 [MenuItem("DriverAlert/Stage 15C/Remove Cockpit")]
 public static void Remove(){if(EditorApplication.isPlayingOrWillChangePlaymode)return;var car=Object.FindFirstObjectByType<FallbackCar>();if(!car)return;var old=car.transform.Find(Root);if(old){Undo.DestroyObjectImmediate(old.gameObject);EditorSceneManager.MarkSceneDirty(car.gameObject.scene);}}
}}
#endif
