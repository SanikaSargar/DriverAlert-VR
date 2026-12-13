using System;
using UnityEngine;

namespace DriverAlert
{
    /// <summary>
    /// Road-coordinate footprint prediction with linear fallback,
    /// closest-point-of-approach (time + separation), mapped to Green/Yellow/Red.
    /// Uses telemetry only, never line of sight, so it warns about vehicles the driver cannot see.
    /// </summary>
    public class RiskEngine : MonoBehaviour
    {
        [Header("Inputs")]
        public Telemetry player;
        public Telemetry oncoming;
        public RiskConfig config;
        public Transform[] roadPath;
        public bool DataValid { get; private set; }

        [Tooltip("Turn off to run the scenario WITHOUT the system (comparison mode). Internal prediction remains active.")]
        public bool systemActive = true;

        public RiskLevel Level { get; private set; } = RiskLevel.Green;
        /// <summary>Seconds until closest approach (Infinity if not closing).</summary>
        public float TimeToClosest { get; private set; } = float.PositiveInfinity;
        /// <summary>Predicted minimum separation in metres at closest approach.</summary>
        public float Separation { get; private set; } = float.PositiveInfinity;
        /// <summary>Current straight-line distance (ground plane) in metres.</summary>
        public float CurrentDistance { get; private set; } = float.PositiveInfinity;
        /// <summary>0..1 display score. Level is decided by thresholds, not by this.</summary>
        public float Score { get; private set; }

        /// <summary>Fired only when the level actually changes.</summary>
        public event Action<RiskLevel> OnRiskChanged;

        float _lowerTimer;
        public RiskLevel SpeedLevel { get; private set; }
        public RiskLevel CollisionLevel => DataValid ? Level : RiskLevel.Green;
        public RiskLevel LaneLevel { get; private set; }
        public bool OncomingLaneConflict { get; private set; }
        public bool RoadEdge { get; private set; }
        public RiskLevel WarningLevel => (RiskLevel)Mathf.Max((int)LaneLevel, Mathf.Max((int)CollisionLevel,(int)SpeedLevel));
        public bool LaneIsPrimary => LaneLevel != RiskLevel.Green && LaneLevel >= CollisionLevel && LaneLevel >= SpeedLevel;
        public bool SpeedIsPrimary => !LaneIsPrimary && SpeedLevel > CollisionLevel;
        public string WarningMessage => WarningLevel == RiskLevel.Green ? "" : LaneIsPrimary ?
            (OncomingLaneConflict ? "ONCOMING VEHICLE - BRAKE / KEEP LEFT" : RoadEdge ? "ROAD EDGE - RETURN TO ROAD" : LaneLevel == RiskLevel.Yellow ? "KEEP LEFT" : "WRONG LANE - RETURN TO YOUR LANE") : SpeedIsPrimary ?
            (SpeedLevel == RiskLevel.Red ? "DANGEROUS SPEED - BRAKE NOW" : SpeedLevel == RiskLevel.Orange ? "OVERSPEED - REDUCE SPEED" : $"SLOW DOWN - LIMIT {config.speedLimitKmh:F0}") :
            (CollisionLevel == RiskLevel.Red ? "COLLISION RISK - BRAKE" : CollisionLevel == RiskLevel.Orange ? "HIGH COLLISION RISK - SLOW DOWN" : "CAUTION - ONCOMING");
        void UpdateLaneWarning() {
            LaneLevel=RiskLevel.Green; OncomingLaneConflict=false; RoadEdge=false;
            if(!player || !config || !player.HasFreshSample || roadPath==null || roadPath.Length<2) return;
            Project(player.Position,out float a,out float x,out Vector3 da);
            float half=player.vehicleWidth*.5f;
            RoadEdge=Mathf.Abs(x)+half>=config.roadHalfWidth;
            if(RoadEdge) LaneLevel=RiskLevel.Orange;
            else if(x>0.15f) LaneLevel=RiskLevel.Orange;
            else if(x+half>-.15f) LaneLevel=RiskLevel.Yellow;
            if(!oncoming || !oncoming.isActiveAndEnabled || !oncoming.HasFreshSample) return;
            Project(oncoming.Position,out float b,out float y,out Vector3 db);
            float gap=WrappedGap(b-a);
            float closing=Vector3.Dot(player.Velocity,da)-Vector3.Dot(oncoming.Velocity,db);
            float clearance=gap-(player.vehicleLength+oncoming.vehicleLength)*.5f;
            float t=closing>.2f?Mathf.Max(0,clearance)/closing:float.PositiveInfinity;
            bool sharedLane=x+half>0 && y>0 && Mathf.Abs(y-x)<=half+oncoming.vehicleWidth*.5f+.5f;
            if(gap>0 && sharedLane && t<=config.laneConflictSeconds) { OncomingLaneConflict=true; LaneLevel=RiskLevel.Red; }
        }
        void UpdateSpeedWarning() {
            if (!player || !config || !player.HasFreshSample) { SpeedLevel=RiskLevel.Green; return; }
            float excess=player.SpeedKmh-config.speedLimitKmh;
            RiskLevel raw=excess>config.redOverspeedKmh?RiskLevel.Red:excess>config.orangeOverspeedKmh?RiskLevel.Orange:excess>0?RiskLevel.Yellow:RiskLevel.Green;
            if(raw<SpeedLevel && excess>0) {
                float boundary=SpeedLevel==RiskLevel.Red?config.redOverspeedKmh:SpeedLevel==RiskLevel.Orange?config.orangeOverspeedKmh:0;
                if(excess>boundary-1f)return;
            }
            SpeedLevel=raw;
        }

        void Update()
        {
            UpdateSpeedWarning();
            UpdateLaneWarning();
            DataValid = player != null && config != null && player.isActiveAndEnabled && player.HasFreshSample && (oncoming == null || !oncoming.gameObject.activeInHierarchy || (oncoming.isActiveAndEnabled && oncoming.HasFreshSample));
            if (!DataValid) { Score=0; TimeToCollision=TimeToClosest=Separation=CurrentDistance=RoadDistance=float.PositiveInfinity; return; }
            if (oncoming == null || !oncoming.gameObject.activeInHierarchy) { Score=0; RoadDistance=TimeToCollision=CurrentDistance = Separation = TimeToClosest = float.PositiveInfinity; ApplyHysteresis(RiskLevel.Green); return; }

            RiskLevel raw = Evaluate();
            ApplyHysteresis(raw);
        }

        RiskLevel Evaluate()
        {
            TimeToCollision=RoadDistance=float.PositiveInfinity;
            if (roadPath != null && roadPath.Length > 1) return EvaluateRoad();
            // Ground plane only, so road elevation differences do not distort the result.
            Vector2 p = new Vector2(player.Position.x, player.Position.z);
            Vector2 t = new Vector2(oncoming.Position.x, oncoming.Position.z);
            Vector2 vp = new Vector2(player.Velocity.x, player.Velocity.z);
            Vector2 vt = new Vector2(oncoming.Velocity.x, oncoming.Velocity.z);

            Vector2 r = t - p;     // relative position
            Vector2 v = vt - vp;   // relative velocity
            float dist = r.magnitude;
            float vv = v.sqrMagnitude;
            float rv = Vector2.Dot(r, v);

            CurrentDistance = dist;
            bool closing = vv > 1e-4f && rv < 0f;

            if (!closing)
            {
                TimeToClosest = float.PositiveInfinity;
                Separation = dist;
                Score = 0f;
                return RiskLevel.Green;
            }

            // Closed-form closest point of approach for constant-velocity motion.
            float tcpa = Mathf.Min(-rv / vv, config.horizonSeconds);
            float sep = (r + v * tcpa).magnitude;

            TimeToClosest = tcpa;
            Separation = sep;

            float timeFactor = 1f - Mathf.Clamp01(tcpa / config.yellowTimeToClosest);
            float distFactor = 1f - Mathf.Clamp01(sep / config.yellowSeparation);
            Score = timeFactor * distFactor;

            RiskLevel level = RiskLevel.Green;
            if (tcpa <= config.redTimeToClosest && sep <= Mathf.Min(config.redSeparation, 2.5f))
                level = RiskLevel.Red;
            else if (tcpa <= config.yellowTimeToClosest && sep <= Mathf.Min(config.yellowSeparation,(player.vehicleWidth+oncoming.vehicleWidth)*0.5f+config.footprintMargin+0.5f))
                level = RiskLevel.Yellow;

            // Safety net for hairpins where straight-line projection under-estimates danger.
            if (dist <= config.proximityRedMeters && sep <= 2.5f) level = RiskLevel.Red;
            else if (dist <= config.proximityYellowMeters && sep <= (player.vehicleWidth+oncoming.vehicleWidth)*0.5f+config.footprintMargin+0.5f && level < RiskLevel.Yellow) level = RiskLevel.Yellow;

            return level;
        }

        // Project onto the shared road polyline; preserve lateral offsets.
        Vector3 Project(Vector3 p, out float along, out float lateral, out Vector3 tangent)
        {
            float best = float.PositiveInfinity, length = 0; along = lateral = 0; tangent = Vector3.forward; Vector3 nearest = p;
            p.y = 0;
            for(int i=1;i<roadPath.Length;i++) {
                Vector3 a=roadPath[i-1].position,b=roadPath[i].position; a.y=b.y=0;
                Vector3 d=b-a; float l=d.magnitude; if(l<0.001f) continue;
                float u=Mathf.Clamp01(Vector3.Dot(p-a,d)/(l*l)); Vector3 q=a+d*u;
                if((p-q).sqrMagnitude<best) { best=(p-q).sqrMagnitude; along=length+u*l; tangent=d/l; lateral=Vector3.Dot(p-q,Vector3.Cross(Vector3.up,tangent)); nearest=q; }
                length+=l;
            } return nearest;
        }
        float WrappedGap(float gap){
            if(roadPath==null || roadPath.Length<3 || Vector3.Distance(roadPath[0].position,roadPath[roadPath.Length-1].position)>.1f)return gap;
            float length=0;for(int i=1;i<roadPath.Length;i++)length+=Vector3.Distance(roadPath[i-1].position,roadPath[i].position);
            return length>.01f?Mathf.Repeat(gap+length*.5f,length)-length*.5f:gap;
        }
        public float RoadDistance { get; private set; } = float.PositiveInfinity;
        public float TimeToCollision { get; private set; } = float.PositiveInfinity;
        // Intersection of time intervals in which longitudinal and lateral footprints overlap.
        public static bool OverlapWindow(float gap, float rate, float extent, ref float enter, ref float exit)
        {
            if (Mathf.Abs(rate) < 0.001f) return Mathf.Abs(gap) <= extent;
            float a = (-extent-gap)/rate, b = (extent-gap)/rate;
            enter = Mathf.Max(enter, Mathf.Min(a,b)); exit = Mathf.Min(exit, Mathf.Max(a,b));
            return enter <= exit;
        }
        RiskLevel EvaluateRoad() {
            Project(player.Position,out float a,out float x,out Vector3 da);
            Project(oncoming.Position,out float b,out float y,out Vector3 db);
            float gap=WrappedGap(b-a), relative=Vector3.Dot(oncoming.Velocity,db)-Vector3.Dot(player.Velocity,da);
            float lateral=y-x;
            float lateralRate=Vector3.Dot(oncoming.Velocity,Vector3.Cross(Vector3.up,db))-Vector3.Dot(player.Velocity,Vector3.Cross(Vector3.up,da));
            if(Mathf.Abs(lateralRate)<config.lateralDeadband) lateralRate=0;
            CurrentDistance=Vector3.Distance(player.Position,oncoming.Position);
            RoadDistance=Mathf.Abs(gap); TimeToClosest=float.PositiveInfinity; TimeToCollision=float.PositiveInfinity; Score=0;
            float horizon=Mathf.Max(0,config.horizonSeconds);
            float vv=relative*relative+lateralRate*lateralRate;
            float t=vv>0.0001f?Mathf.Clamp(-(gap*relative+lateral*lateralRate)/vv,0,horizon):0;
            Separation=new Vector2(gap+relative*t,lateral+lateralRate*t).magnitude;
            if(Mathf.Abs(relative)>0.001f && gap*relative<0) TimeToClosest=-gap/relative;
            float enter=0,exit=horizon;
            bool overlap=OverlapWindow(gap,relative,(player.vehicleLength+oncoming.vehicleLength)*0.5f+config.footprintMargin,ref enter,ref exit)
                && OverlapWindow(lateral,lateralRate,(player.vehicleWidth+oncoming.vehicleWidth)*0.5f+config.footprintMargin,ref enter,ref exit);
            if(overlap) TimeToCollision=enter;
            // Meeting time is informational; only footprint conflicts trigger warnings.
            float cautionEnter=0, cautionExit=horizon;
            bool nearConflict=OverlapWindow(gap,relative,(player.vehicleLength+oncoming.vehicleLength)*0.5f+config.footprintMargin,ref cautionEnter,ref cautionExit)
                && OverlapWindow(lateral,lateralRate,(player.vehicleWidth+oncoming.vehicleWidth)*0.5f+config.footprintMargin+0.5f,ref cautionEnter,ref cautionExit);
            float warning=nearConflict?cautionEnter:float.PositiveInfinity;
            Score=1-Mathf.Clamp01(warning/Mathf.Max(0.01f,horizon));
            if(TimeToCollision<=Mathf.Max(8f,config.redTimeToClosest)) return RiskLevel.Red;
            if(TimeToCollision<=15f) return RiskLevel.Orange;
            if(warning<=horizon && nearConflict) return RiskLevel.Yellow;
            return RiskLevel.Green;
        }
        public void ResetRisk(){ LaneLevel=RiskLevel.Green; OncomingLaneConflict=RoadEdge=false; SpeedLevel=RiskLevel.Green; _lowerTimer=0; RoadDistance=TimeToCollision=CurrentDistance=Separation=TimeToClosest=float.PositiveInfinity; Score=0; SetLevel(RiskLevel.Green); }
        void ApplyHysteresis(RiskLevel raw)
        {
            if (raw > Level)
            {
                _lowerTimer = 0f;
                SetLevel(raw);              // escalate immediately
            }
            else if (raw < Level)
            {
                _lowerTimer += Time.deltaTime;
                if (_lowerTimer >= config.deEscalateHoldSeconds)
                {
                    _lowerTimer = 0f;
                    SetLevel(raw);          // de-escalate only after the hold
                }
            }
            else
            {
                _lowerTimer = 0f;
            }
        }

        void SetLevel(RiskLevel newLevel)
        {
            if (newLevel == Level) return;
            Level = newLevel;
            OnRiskChanged?.Invoke(Level);
        }

        /// <summary>For the with/without-system toggle.</summary>
        public void SetSystemActive(bool active)
        {
            systemActive = active;
            if (!active)
            {
                _lowerTimer = 0f;
                // Keep internal prediction active for baseline logging.
            }
        }
    }
}
