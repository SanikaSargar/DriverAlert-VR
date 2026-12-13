using UnityEngine;
using UnityEngine.XR;
namespace DriverAlert {
public class QuestActions : MonoBehaviour {
 public ScenarioManager manager; public CrashSOS sos;
 bool a,b,x,y;
 void Update(){var l=InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);var r=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
 r.TryGetFeatureValue(CommonUsages.primaryButton,out bool na);r.TryGetFeatureValue(CommonUsages.secondaryButton,out bool nb);
 l.TryGetFeatureValue(CommonUsages.primaryButton,out bool nx);l.TryGetFeatureValue(CommonUsages.secondaryButton,out bool ny);
 if(na&&!a&&sos)sos.CancelSOS();if(manager){if(nb&&!b)manager.ResetRun();if(nx&&!x){manager.BeginEvaluation(!manager.engine.systemActive);}if(ny&&!y){manager.FinishEvaluation("scenario_change");manager.scenario=manager.scenario%5+1;manager.ResetRun();}}
 a=na;b=nb;x=nx;y=ny;
 }
}
}
