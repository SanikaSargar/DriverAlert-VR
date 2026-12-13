using UnityEngine;
using TMPro;
namespace DriverAlert {
public sealed class CockpitDisplay15C : MonoBehaviour {
 public Rigidbody body; public Transform wheel; public TMP_Text speed;
 Quaternion rest; float angle; int previous=-1;
 void Awake(){if(wheel)rest=wheel.localRotation;}
 void LateUpdate(){if(wheel){angle=Mathf.MoveTowards(angle,-DemoInput.Drive().x*100f,300f*Time.unscaledDeltaTime);wheel.localRotation=rest*Quaternion.Euler(0,0,angle);} if(body&&speed){var v=body.linearVelocity;int k=Mathf.RoundToInt(new Vector2(v.x,v.z).magnitude*3.6f);if(k!=previous){speed.text=k.ToString("00")+" km/h";previous=k;}}}
}}
