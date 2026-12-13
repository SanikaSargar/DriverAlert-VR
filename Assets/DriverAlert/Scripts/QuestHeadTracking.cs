using UnityEngine;
using UnityEngine.XR;
namespace DriverAlert {
[RequireComponent(typeof(Camera))] public class QuestHeadTracking:MonoBehaviour {
 Vector3 seat; Quaternion facing; bool calibrated; Vector3 origin;
 void Awake(){seat=transform.localPosition;facing=transform.localRotation;}
 void OnEnable(){Application.onBeforeRender+=Track;}
 void OnDisable(){Application.onBeforeRender-=Track;}
 void LateUpdate(){Track();}
 void Track(){var h=InputDevices.GetDeviceAtXRNode(XRNode.Head);if(!h.isValid){calibrated=false;return;} if(h.TryGetFeatureValue(CommonUsages.devicePosition,out Vector3 pos)){if(!calibrated){origin=pos;calibrated=true;}transform.localPosition=seat+facing*(pos-origin);}if(h.TryGetFeatureValue(CommonUsages.deviceRotation,out Quaternion rot))transform.localRotation=facing*rot;}
}
}
