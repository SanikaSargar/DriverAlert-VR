using UnityEngine;
namespace DriverAlert {
 public class TruckWheels15D : MonoBehaviour {
 public Transform[] wheels; public Transform truck; Vector3 previous;
 void OnEnable(){if(truck)previous=truck.position;}
 void LateUpdate(){if(!truck)return; Vector3 delta=truck.position-previous; previous=truck.position; if(delta.magnitude>5f)return; float angle=Vector3.Dot(delta,truck.forward)/.48f*Mathf.Rad2Deg; foreach(var w in wheels)if(w)w.Rotate(Vector3.right,angle,Space.Self);}
 }
}
