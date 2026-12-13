using UnityEngine;
using UnityEngine.XR;
namespace DriverAlert {
public static class QuestInput {
 public static Vector2 Drive() {
 var l=InputDevices.GetDeviceAtXRNode(XRNode.LeftHand); var r=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
 l.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 stick);
 l.TryGetFeatureValue(CommonUsages.trigger,out float brake); r.TryGetFeatureValue(CommonUsages.trigger,out float throttle);
 return new Vector2(stick.x,throttle-brake);
 }
}
}
