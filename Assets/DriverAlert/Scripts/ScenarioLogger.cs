using System;
using System.IO;
using System.Globalization;
using UnityEngine;
namespace DriverAlert {
public class ScenarioLogger : MonoBehaviour {
 public RiskEngine engine; public CrashSOS sos;
 public Rigidbody car;
 float distance, maxSpeed, overspeed, lane, unknown, measured, minTtc;
 float[] exposure=new float[4]; int[] entries=new int[4];
 int previousRisk, crashes, manualTests, activations, cancellations, dispatches;
 float metricTime; Vector3 metricPosition; bool metricReady;
 void ResetMetrics(){distance=maxSpeed=overspeed=lane=unknown=measured=0;minTtc=float.PositiveInfinity;Array.Clear(exposure,0,4);Array.Clear(entries,0,4);previousRisk=-1;crashes=manualTests=activations=cancellations=dispatches=0;metricTime=Time.unscaledTime;metricReady=car!=null;if(metricReady)metricPosition=car.position;}
 void Measure(){if(!running||!engine)return;float now=Time.unscaledTime;float dt=Mathf.Max(0,now-metricTime);metricTime=now;if(car){Vector3 p=car.position;if(metricReady){Vector3 d=p-metricPosition;d.y=0;distance+=d.magnitude;}metricPosition=p;metricReady=true;Vector3 v=car.linearVelocity;v.y=0;maxSpeed=Mathf.Max(maxSpeed,v.magnitude*3.6f);}if(!engine.DataValid){unknown+=dt;previousRisk=-1;return;}measured+=dt;int r=(int)engine.WarningLevel;if(r>=0&&r<4){exposure[r]+=dt;if(r!=previousRisk&&r!=0)entries[r]++;previousRisk=r;}if(engine.SpeedLevel!=RiskLevel.Green)overspeed+=dt;if(engine.LaneLevel>=RiskLevel.Orange&&!engine.RoadEdge)lane+=dt;float t=engine.TimeToCollision;if(!float.IsNaN(t)&&!float.IsInfinity(t)&&t>=0)minTtc=Mathf.Min(minTtc,t);}
 void SaveMetrics(string reason){float duration=Elapsed;float avg=duration>0?distance/duration*3.6f:0;Write("metrics_v16b.csv","session,scenario,alerts,duration_s,distance_m,average_kmh,max_kmh,overspeed_s,wrong_lane_proxy_s,green_s,yellow_s,orange_s,red_s,unknown_s,valid_s,yellow_entries,orange_entries,red_entries,min_ttc_s,qualifying_crashes,manual_sos,sos_activations,sos_cancellations,mock_dispatches,end_reason",$"{Session},{scenario},{alerts},{N(duration)},{N(distance)},{N(avg)},{N(maxSpeed)},{N(overspeed)},{N(lane)},{N(exposure[0])},{N(exposure[1])},{N(exposure[2])},{N(exposure[3])},{N(unknown)},{N(measured)},{entries[1]},{entries[2]},{entries[3]},{N(minTtc)},{crashes},{manualTests},{activations},{cancellations},{dispatches},{reason}");Debug.Log("[DriverAlert] METRICS_SAVED "+Session+" distance_m="+N(distance)+" average_kmh="+N(avg));}


 public string FinalDashboard {get;private set;} = "";
 int hazards,responses,nearMisses,unanswered,incomplete;
 float onset,criticalTtc,reactionSum,reactionMin,reactionMax,clearSince;
 bool encounter,responded,contact,priorBrake;
 void ResetEncounters(){hazards=responses=nearMisses=unanswered=incomplete=0;reactionSum=reactionMax=0;reactionMin=float.PositiveInfinity;encounter=false;priorBrake=DemoInput.Drive().y<-.1f;FinalDashboard="";}
 void CloseEncounter(bool resolved){if(!encounter)return;if(!responded){if(resolved||contact)unanswered++;else incomplete++;}if(resolved&&!contact&&criticalTtc<=3f)nearMisses++;encounter=false;}
 void ObserveEncounter(){if(crashes>0)return;bool braking=DemoInput.Drive().y<-.1f;float t=engine.TimeToCollision;bool valid=engine.DataValid;bool hazardNow=valid&&engine.CollisionLevel!=RiskLevel.Green&&!float.IsInfinity(t)&&!float.IsNaN(t)&&t>=0&&t<=30f;
 if(hazardNow){if(!encounter){encounter=true;hazards++;onset=Elapsed;criticalTtc=t;responded=false;contact=false;}criticalTtc=Mathf.Min(criticalTtc,t);clearSince=-1;}
 if(encounter){if(!valid){CloseEncounter(false);}else if(contact){CloseEncounter(false);}else {if(!responded&&hazardNow&&braking&&!priorBrake){float r=Elapsed-onset;responded=true;responses++;reactionSum+=r;reactionMin=Mathf.Min(reactionMin,r);reactionMax=Mathf.Max(reactionMax,r);}if(!hazardNow){if(clearSince<0)clearSince=Elapsed;if(Elapsed-clearSince>=1f)CloseEncounter(true);}}}priorBrake=braking;}
 void SaveEncounters(string reason){CloseEncounter(false);float avg=responses>0?reactionSum/responses:-1;Write("encounters_v16c.csv","session,scenario,alerts,hazards,brake_responses,unanswered,incomplete,predicted_near_misses,mean_reaction_s,min_reaction_s,max_reaction_s,end_reason",$"{Session},{scenario},{alerts},{hazards},{responses},{unanswered},{incomplete},{nearMisses},{N(avg)},{N(reactionMin)},{N(responses>0?reactionMax:-1)},{reason}");FinalDashboard=$"{(alerts?"ASSISTED":"BASELINE")} | {N(distance)} m | Avg {N(Elapsed>0?distance/Elapsed*3.6f:0)} km/h\nHazards {hazards} | Brake responses {responses} | Near-miss proxy {nearMisses}\nMean response {(responses>0?N(avg)+" s":"N/A")} | Crashes {crashes}";Debug.Log("[DriverAlert] ENCOUNTERS_SAVED "+Session+"\n"+FinalDashboard);}
 public string Session {get;private set;} public string LastSummary {get;private set;} = "No completed run";
 public string DirectoryPath => Path.Combine(Application.persistentDataPath,"DriverAlertResults");
 public float hazardDistance=120f;
 float start,next,hazard,warning,brake,min,latency; bool running,alerts,collision,manual,previousBrake; int scenario; string outcome;
 static string N(float x)=>float.IsNaN(x)||float.IsInfinity(x)||x<0?"":x.ToString("F3",CultureInfo.InvariantCulture);
 void Write(string name,string header,string row){try{Directory.CreateDirectory(DirectoryPath);string p=Path.Combine(DirectoryPath,name);if(!File.Exists(p))File.WriteAllText(p,header+"\n");File.AppendAllText(p,row+"\n");}catch(Exception e){Debug.LogWarning("DriverAlert logging: "+e.Message);}}
 float Elapsed=>Time.unscaledTime-start;
 public void Begin(int number,bool enabled,string sessionId=null){Finish("restart");Session=sessionId??Guid.NewGuid().ToString("N");scenario=number;alerts=enabled;start=Time.unscaledTime;next=0;hazard=warning=brake=latency=-1;min=float.PositiveInfinity;collision=manual=false;previousBrake=DemoInput.Drive().y<-.1f;outcome="Monitoring";ResetMetrics();ResetEncounters();running=true;}
 public void Observe(){if(!running||!engine)return;Measure();ObserveEncounter();float t=Elapsed;bool braking=DemoInput.Drive().y<-.1f;bool valid=engine.DataValid; if(valid&&!collision&&!manual){min=Mathf.Min(min,engine.CurrentDistance);if(hazard<0&&engine.RoadDistance<=hazardDistance)hazard=t;if(hazard>=0&&brake<0&&braking&&!previousBrake)brake=t;}previousBrake=braking;if(t>=next){next=t+.2f;Write("telemetry.csv","session,scenario,alerts,elapsed_s,utc,speed_kmh,data_valid,risk,distance_m,road_distance_m,ttc_s,brake_input",$"{Session},{scenario},{alerts},{N(t)},{DateTime.UtcNow:O},{N(engine.player.SpeedKmh)},{valid},{(valid?engine.Level.ToString():"Unavailable")},{N(engine.CurrentDistance)},{N(engine.RoadDistance)},{N(engine.TimeToCollision)},{braking}");}}
 public void Warning(RiskLevel level,float processingMs){if(running&&alerts&&level!=RiskLevel.Green&&warning<0){warning=Elapsed;latency=processingMs;}}
 public void Emergency(){if(!running)return;manual=sos.ManualTest;collision=!manual;outcome="Countdown";}
 public void Outcome(){if(running){string state=sos.Current.ToString();if(state!=outcome){if(state=="Cancelled")cancellations++;if(state=="Dispatched")dispatches++;}outcome=state;}}
 public void Finish(string reason){if(!running)return;Measure();SaveMetrics(reason);SaveEncounters(reason);running=false;float reaction=hazard>=0&&brake>=hazard?brake-hazard:-1;float lead=collision&&warning>=0&&incident>=warning?incident-warning:-1;Write("sessions.csv","session,scenario,alerts,duration_s,hazard_s,warning_s,brake_s,reaction_s,min_center_distance_m,qualifying_crash,manual_sos,sos_outcome,warning_handler_ms,warning_to_crash_s,end_reason",$"{Session},{scenario},{alerts},{N(Elapsed)},{N(hazard)},{N(warning)},{N(brake)},{N(reaction)},{N(min)},{collision},{manual},{outcome},{N(latency)},{N(lead)},{reason}");LastSummary=$"Scenario {scenario} | Alerts {(alerts?"ON":"OFF")}\nReaction: {(reaction<0?"N/A":N(reaction)+" s")} | Min distance: {(float.IsInfinity(min)?"N/A":N(min)+" m")}\nCrash: {collision} | SOS: {outcome}";incident=-1;}
 float incident=-1;
 public void MarkIncident(){if(!running)return;incident=Elapsed;activations++;if(sos.ManualTest)manualTests++;else {crashes++;if(encounter){contact=true;CloseEncounter(false);}}Emergency();}
 void OnApplicationPause(bool paused){if(paused)Finish("application_pause");}
 void OnApplicationQuit(){Finish("quit");}
}}
