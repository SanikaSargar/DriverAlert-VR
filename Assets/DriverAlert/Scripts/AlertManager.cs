using UnityEngine;
using UnityEngine.XR;
namespace DriverAlert {
public class AlertManager:MonoBehaviour {
 public CrashSOS sos; public RiskEngine engine; public Renderer overlay; public AudioSource audioSource;
 [Min(1)] public float redRepeatSeconds=3f;
 RiskLevel last; string lastMessage; bool wasActive; AudioClip caution,high,urgent; float nextRed; MaterialPropertyBlock block;
 public static Color Tint(RiskLevel l)=>l==RiskLevel.Red?new Color(1,.24f,.22f):l==RiskLevel.Orange?new Color(1,.48f,.08f):l==RiskLevel.Yellow?new Color(1,.82f,.12f):new Color(.18f,.9f,.45f);
 AudioClip Tone(float hz,float duration,bool doublePulse){int n=(int)(22050*duration);var a=new float[n];for(int i=0;i<n;i++){float t=(float)i/n;float env=doublePulse?Mathf.Sin(Mathf.PI*Mathf.Repeat(t*2,1)):Mathf.Sin(Mathf.PI*t);a[i]=.22f*Mathf.Sin(i*hz*2*Mathf.PI/22050)*env;}var c=AudioClip.Create("DriverAlert tone",n,1,22050,false);c.SetData(a,0);return c;}
 void Awake(){if(!GetComponent<VoiceAlerts>())gameObject.AddComponent<VoiceAlerts>();block=new MaterialPropertyBlock();caution=Tone(550,.3f,false);high=Tone(750,.5f,true);urgent=Tone(950,.7f,true);if(audioSource){audioSource.spatialBlend=0;audioSource.loop=false;}}
 void Pulse(RiskLevel level){if(level==RiskLevel.Green)return;var watch=System.Diagnostics.Stopwatch.StartNew();if(audioSource){audioSource.Stop();audioSource.PlayOneShot(level==RiskLevel.Red?urgent:level==RiskLevel.Orange?high:caution);}foreach(var node in new[]{XRNode.LeftHand,XRNode.RightHand}){var device=InputDevices.GetDeviceAtXRNode(node);if(device.TryGetHapticCapabilities(out var caps)&&caps.supportsImpulse)device.SendHapticImpulse(0,level==RiskLevel.Red?.75f:level==RiskLevel.Orange?.5f:.3f,level==RiskLevel.Red?.4f:.15f);}watch.Stop();var logger=GetComponent<ScenarioLogger>();if(logger)logger.Warning(level,(float)watch.Elapsed.TotalMilliseconds);}
 void Silence(){if(audioSource)audioSource.Stop();foreach(var node in new[]{XRNode.LeftHand,XRNode.RightHand}){var device=InputDevices.GetDeviceAtXRNode(node);if(device.isValid)device.StopHaptics();}}
 void Update(){if(!engine)return;bool active=engine.systemActive&&(!sos||sos.Current==CrashSOS.State.Monitoring);bool changed=!wasActive||last!=engine.WarningLevel||lastMessage!=engine.WarningMessage;if(overlay){bool crashed=sos&&sos.Current!=CrashSOS.State.Monitoring;overlay.enabled=engine.systemActive;var tint=Tint(crashed?RiskLevel.Red:engine.WarningLevel);overlay.GetPropertyBlock(block);block.SetColor("_Color",tint);block.SetColor("_BaseColor",tint);block.SetColor("_EmissionColor",tint*.35f);overlay.SetPropertyBlock(block);}
 if(!active){if(wasActive)Silence();wasActive=false;return;}
 if(changed){Silence();last=engine.WarningLevel;lastMessage=engine.WarningMessage;Pulse(last);nextRed=Time.unscaledTime+redRepeatSeconds;}else if(last==RiskLevel.Red&&Time.unscaledTime>=nextRed){Pulse(last);nextRed=Time.unscaledTime+redRepeatSeconds;}wasActive=true;}
 void OnDisable(){Silence();if(overlay)overlay.enabled=false;wasActive=false;}
 void OnDestroy(){if(caution)Destroy(caution);if(high)Destroy(high);if(urgent)Destroy(urgent);}
}}
