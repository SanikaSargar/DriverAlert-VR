using UnityEngine;
using TMPro;
namespace DriverAlert {
public class VRHUD : MonoBehaviour {
 public RiskEngine engine; public ScenarioManager scenario; public CrashSOS sos;
 public TMP_Text speed, status, details, controls;
 float next;
 static string Metric(float v,string unit) => float.IsInfinity(v)||float.IsNaN(v)?"--":v.ToString("F1")+unit;
 void LateUpdate(){
  if(!engine)return;
  bool visible=sos==null||sos.Current==CrashSOS.State.Monitoring;
  if(speed) speed.enabled=visible; if(status) status.enabled=visible; if(details) details.enabled=visible; if(controls) controls.enabled=visible;
  if(!visible||Time.unscaledTime<next)return; next=Time.unscaledTime+.1f;
  bool active=engine.systemActive, valid=engine.DataValid;
  if(speed) speed.text=(engine.player?engine.player.SpeedKmh.ToString("F0"):"--")+" km/h";
  bool warning=active && engine.WarningLevel!=RiskLevel.Green;
  if(status){status.color=AlertManager.Tint(engine.WarningLevel);status.text=warning?engine.WarningMessage:"";}
  if(details)details.text=warning&&!engine.SpeedIsPrimary&&(!engine.LaneIsPrimary||engine.OncomingLaneConflict)&&valid?"Distance: "+Metric(engine.RoadDistance," m")+" | TTC: "+Metric(engine.TimeToCollision," s"):"";
  if(controls)controls.text=scenario ? (scenario.EvaluationRunning ? scenario.EvaluationMode.ToUpperInvariant()+" | Scenario "+scenario.scenario : (scenario.logger!=null ? scenario.logger.FinalDashboard+"\nR / B to restart" : "SESSION SAVED | R / B to restart")) : "";
 }
}}
