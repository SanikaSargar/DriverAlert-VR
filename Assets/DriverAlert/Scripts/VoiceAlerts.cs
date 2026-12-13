using UnityEngine;
using System.Collections.Generic;
namespace DriverAlert {
[RequireComponent(typeof(AlertManager))]
public sealed class VoiceAlerts : MonoBehaviour {
 public bool voiceEnabled = true;
 [Min(4)] public float redRepeatSeconds = 8f;
 AudioSource voice;
 AlertManager manager;
 readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
 string lastKey = "";
 RiskLevel lastLevel = RiskLevel.Green;
 CrashSOS.State lastState = CrashSOS.State.Monitoring;
 float nextRepeat;
 void Awake() {
  manager = GetComponent<AlertManager>();
  voice = gameObject.AddComponent<AudioSource>();
  voice.playOnAwake = false; voice.loop = false; voice.spatialBlend = 0; voice.volume = .85f;
  foreach (var clip in Resources.LoadAll<AudioClip>("DriverAlertVoice")) clips[clip.name] = clip;
 }
 void StopVoice() { if(voice) voice.Stop(); }
 void Speak(string key) { StopVoice(); if(clips.TryGetValue(key,out var clip)) { voice.clip=clip; voice.Play(); } }
 void LateUpdate() {
  if(!voiceEnabled || !manager || !manager.isActiveAndEnabled || !manager.engine) { StopVoice(); lastKey=""; lastLevel=RiskLevel.Green; lastState=CrashSOS.State.Monitoring; return; }
  var e=manager.engine; var sos=manager.sos;
  var state=sos ? sos.Current : CrashSOS.State.Monitoring;
  if(state != lastState) {
   StopVoice(); lastKey=""; lastLevel=RiskLevel.Green; lastState=state;
   if(state==CrashSOS.State.Countdown) Speak(sos.ManualTest?"demo":"crash");
   else if(state==CrashSOS.State.Cancelled) Speak("cancel");
   else if(state==CrashSOS.State.Dispatched) Speak("dispatch");
  }
  if(state!=CrashSOS.State.Monitoring) return;
  var level=e.WarningLevel;
  if(!e.systemActive || level==RiskLevel.Green) { StopVoice(); lastKey=""; lastLevel=RiskLevel.Green; return; }
  string key;
  if(e.LaneIsPrimary) key=e.OncomingLaneConflict?"oncoming":e.RoadEdge?"edge":e.LaneLevel==RiskLevel.Yellow?"keep_left":"wrong_lane";
  else if(e.SpeedIsPrimary) key=level==RiskLevel.Red?"speed_red":level==RiskLevel.Orange?"speed_orange":"speed_yellow";
  else key=level==RiskLevel.Red?"collision_red":level==RiskLevel.Orange?"collision_orange":"collision_yellow";
  bool changed=key!=lastKey || level!=lastLevel;
  if(changed && (level>lastLevel || !voice.isPlaying || level==RiskLevel.Red)) {
   Speak(key); lastKey=key; lastLevel=level; nextRepeat=Time.unscaledTime+redRepeatSeconds;
  } else if(!changed && level==RiskLevel.Red && !voice.isPlaying && Time.unscaledTime>=nextRepeat) {
   Speak(key); nextRepeat=Time.unscaledTime+redRepeatSeconds;
  }
 }
 void OnDisable() { StopVoice(); lastKey=""; lastLevel=RiskLevel.Green; lastState=CrashSOS.State.Monitoring; }
}
}
