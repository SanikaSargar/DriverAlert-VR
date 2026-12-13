#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
namespace DriverAlert.EditorTools {
public static class DriverAlertValidation {
 [MenuItem("DriverAlert/Validate Scene")] public static void Validate(){ Check(); }
 public static bool Check(){
 int errors=0;
 void Require(bool ok,string message){if(!ok){errors++;Debug.LogError("DriverAlert: "+message);}}
 var e=Object.FindObjectOfType<RiskEngine>();var m=Object.FindObjectOfType<ScenarioManager>();var a=Object.FindObjectOfType<AlertManager>();var h=Object.FindObjectOfType<VRHUD>();var q=Object.FindObjectOfType<QuestActions>();
 Require(e && e.player && e.oncoming && e.config && e.roadPath!=null && e.roadPath.Length>=2,"Risk engine references or road path missing");
 Require(m && m.car && m.sos && m.truck && m.waypoints!=null && m.waypoints.Length>=2,"Scenario references missing");
 Require(a && a.overlay && a.audioSource && a.engine && a.sos,"Alert references missing");
 Require(h && h.status && h.speed && h.details && h.controls && h.engine,"Dashboard references missing");
 Require(q && q.manager && q.sos,"Quest action references missing");
 Require(Camera.main,"MainCamera missing");
 Require(m && m.sos && m.sos.countdownPanel && m.sos.dispatchPanel && m.sos.countdownText && m.sos.dispatchText,"SOS UI missing");
 if(errors==0)Debug.Log("DriverAlert scene reference checks passed; runtime and XR checks still required.");return errors==0;
 }
}}
#endif
