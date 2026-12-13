#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace DriverAlert.EditorTools
{
    /// <summary>
    /// One-click scenario builder. Menu: DriverAlert > Ghat Scenario Builder.
    /// Builds: ground, curved road with centre line, continuous rock wall on the inside of the bend
    /// (blocks line of sight), fog, kinematic oncoming truck on a waypoint path, RiskConfig asset,
    /// RiskSystem (RiskEngine + debug readout), and moves your car to the start (left-hand traffic).
    /// Everything is created under a root object called "GhatScenario"; run again to rebuild.
    /// </summary>
    public class GhatScenarioBuilder : EditorWindow
    {
        public GameObject playerCar;

        public float straightIn = 100f;
        public float radius = 35f;
        [Range(30f, 180f)] public float sweepDegrees = 90f;
        public float straightOut = 100f;
        public float roadWidth = 8f;
        public float laneOffset = 2f;
        public float wallHeight = 10f;

        public float truckSpeedKmh = 40f;
        public float truckStartDelay = 0f;
        public float fogDensity = 0.012f;
        public bool roadsideDetails = true;
        public int scenerySeed = 42;

        const string Folder = "Assets/DriverAlert";
        const string GenFolder = "Assets/DriverAlert/Generated";

        [MenuItem("DriverAlert/Setup Complete VR Project")]
        static void SetupOpen() { Open(); }
        [MenuItem("DriverAlert/Ghat Scenario Builder")]
        static void Open() { GetWindow<GhatScenarioBuilder>("Ghat Scenario"); }

        void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "Tip: work in a COPY of your main scene. Disable or delete the old ground/track first so it does not overlap.\n" +
                "Drag your car (the root object that has the Rigidbody) into the field below.", MessageType.Info);

            playerCar = (GameObject)EditorGUILayout.ObjectField("Player car", playerCar, typeof(GameObject), true);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Road", EditorStyles.boldLabel);
            straightIn = EditorGUILayout.FloatField("Straight before bend (m)", straightIn);
            radius = EditorGUILayout.FloatField("Bend radius (m)", radius);
            sweepDegrees = EditorGUILayout.Slider("Bend angle (deg)", sweepDegrees, 30f, 180f);
            straightOut = EditorGUILayout.FloatField("Straight after bend (m)", straightOut);
            roadWidth = EditorGUILayout.FloatField("Road width (m)", roadWidth);
            laneOffset = EditorGUILayout.FloatField("Lane offset from centre (m)", laneOffset);
            wallHeight = EditorGUILayout.FloatField("Rock wall height (m)", wallHeight);
            fogDensity = EditorGUILayout.FloatField("Fog density", fogDensity);
            roadsideDetails = EditorGUILayout.Toggle("Roadside details", roadsideDetails);
            scenerySeed = EditorGUILayout.IntField("Scenery seed", scenerySeed);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Oncoming truck", EditorStyles.boldLabel);
            truckSpeedKmh = EditorGUILayout.FloatField("Truck speed (km/h)", truckSpeedKmh);
            truckStartDelay = EditorGUILayout.FloatField("Truck start delay (s)", truckStartDelay);

            EditorGUILayout.Space();
            if (GUILayout.Button("Build / Rebuild scenario", GUILayout.Height(34))) Build();
        }

        void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!Application.isBatchMode && !playerCar && !EditorUtility.DisplayDialog("Fallback car", "Generate a desktop fallback car in this scene? Use a new empty scene for this option.", "Generate", "Cancel")) return;
            if (playerCar && !playerCar.GetComponent<Rigidbody>()) { Debug.LogError("Assign the player Rigidbody root."); return; }
            roadWidth = Mathf.Clamp(roadWidth, 7f, 12f);
            laneOffset = Mathf.Clamp(laneOffset, 1.8f, roadWidth * .5f - 1.4f);
            straightIn = Mathf.Max(30f, straightIn); straightOut = Mathf.Max(30f, straightOut);
            wallHeight = Mathf.Clamp(wallHeight, 4f, 25f); fogDensity = Mathf.Clamp(fogDensity, 0f, .05f);
            radius = Mathf.Max(radius, roadWidth + 12f);   // keeps the inner wall from folding over itself

            var old = GameObject.Find("GhatScenario");
            if (!playerCar) playerCar = GameObject.Find("FallbackPlayer");
            if (old != null) Undo.DestroyObjectImmediate(old);

            var root = new GameObject("GhatScenario");
            Undo.RegisterCreatedObjectUndo(root, "Build ghat scenario");

            EnsureFolder(Folder);
            EnsureFolder(GenFolder);

            Material asphalt = Mat("Asphalt", new Color(0.18f, 0.18f, 0.19f));
            Material line = Mat("CentreLine", new Color(0.95f, 0.8f, 0.1f));
            Material rock = Mat("Rock", new Color(0.38f, 0.36f, 0.34f));
            Material grass = Mat("Ground", new Color(0.25f, 0.35f, 0.2f));
            Material truckMat = Mat("Truck", new Color(0.8f, 0.25f, 0.1f));

            // ---------- centre line (player drives A -> bend -> B, keeping LEFT) ----------
            const float step = 4f;
            var pts = new List<Vector3>();
            var dirs = new List<Vector3>();

            // Closed, continuous ghat circuit. Start in the middle of a straight.
            float r = Mathf.Max(35f, radius);
            float straight = Mathf.Max(180f, straightIn + straightOut);
            int n = Mathf.CeilToInt(straight / step);
            int arc = Mathf.CeilToInt(Mathf.PI * r / step);
            for(int i=0;i<=n;i++){pts.Add(new Vector3(0,0,straight*i/n));dirs.Add(Vector3.forward);}
            for(int i=1;i<=arc;i++){float t=Mathf.PI*i/arc;pts.Add(new Vector3(-r+r*Mathf.Cos(t),0,straight+r*Mathf.Sin(t)));dirs.Add(new Vector3(-Mathf.Sin(t),0,Mathf.Cos(t)));}
            for(int i=1;i<=n;i++){pts.Add(new Vector3(-2*r,0,straight*(1f-(float)i/n)));dirs.Add(Vector3.back);}
            for(int i=1;i<=arc;i++){float t=Mathf.PI+Mathf.PI*i/arc;pts.Add(new Vector3(-r+r*Mathf.Cos(t),0,r*Mathf.Sin(t)));dirs.Add(new Vector3(-Mathf.Sin(t),0,Mathf.Cos(t)));}
            pts[pts.Count-1]=pts[0];dirs[dirs.Count-1]=dirs[0];

            var rights = new List<Vector3>(pts.Count);
            for (int i = 0; i < dirs.Count; i++) rights.Add(new Vector3(dirs[i].z, 0f, -dirs[i].x));

            // ---------- ground ----------
            Bounds b = new Bounds(pts[0], Vector3.zero);
            foreach (var p in pts) b.Encapsulate(p);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground";
            ground.transform.SetParent(root.transform);
            ground.transform.position = new Vector3(b.center.x, -0.51f, b.center.z);
            ground.transform.localScale = new Vector3(b.size.x + 400f, 1f, b.size.z + 400f);
            ground.GetComponent<Renderer>().sharedMaterial = grass;

            // ---------- road + centre line ----------
            MakeRibbon("Road", root.transform, pts, rights, roadWidth, 0f, asphalt, true);
            MakeRibbon("CentreLine", root.transform, pts, rights, 0.15f, 0.02f, line, false);
            var white = Mat("EdgeWhite", new Color(.88f,.88f,.82f));
            MakeRibbon("LeftEdge",root.transform,Offset(pts,rights,-roadWidth*.5f+.18f),rights,.12f,.025f,white,false);
            MakeRibbon("RightEdge",root.transform,Offset(pts,rights,roadWidth*.5f-.18f),rights,.12f,.025f,white,false);
            if (roadsideDetails) BuildScenery(root.transform,pts,rights,dirs,rock,grass,white);

            // ---------- rock wall on the inside (left) of the bend, whole length ----------
            var wallRoot = new GameObject("RockWall");
            wallRoot.transform.SetParent(root.transform);
            const float wallThickness = 6f;
            for (int i = 0; i < pts.Count-1; i++)
            {
                var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                seg.name = "Wall_" + i;
                seg.transform.SetParent(wallRoot.transform);
                Vector3 centre = pts[i] - rights[i] * (roadWidth * 0.5f + wallThickness * 0.5f + 0.3f);
                seg.transform.position = centre + Vector3.up * (wallHeight * 0.5f);
                seg.transform.rotation = Quaternion.LookRotation(dirs[i], Vector3.up);
                seg.transform.localScale = new Vector3(wallThickness, wallHeight, step + 1f);
                seg.isStatic = true;
                seg.GetComponent<Renderer>().sharedMaterial = rock;
            }

            // ---------- oncoming truck: reverse path, in the player's RIGHT lane ----------
            var wpRoot = new GameObject("TruckWaypoints");
            wpRoot.transform.SetParent(root.transform);
            var wps = new List<Transform>();
            for (int k = 0; k <= pts.Count-1; k++)
            {
                int count=pts.Count-1; int i=(count/2-k+count)%count;
                var wp = new GameObject("WP_" + k);
                wp.transform.SetParent(wpRoot.transform);
                wp.transform.position = pts[i] + rights[i] * laneOffset;
                wps.Add(wp.transform);
            }

            var truck = new GameObject("OncomingTruck");
            truck.transform.SetParent(root.transform);
            truck.transform.position = wps[0].position;
            truck.transform.rotation = Quaternion.LookRotation(wps[1].position - wps[0].position, Vector3.up);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);   // collider included
            body.name = "Body";
            body.transform.SetParent(truck.transform, false);
            body.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            body.transform.localScale = new Vector3(2.5f, 3f, 8f);
            body.GetComponent<Renderer>().sharedMaterial = truckMat;
            body.GetComponent<Renderer>().enabled = false; // retain the full collision footprint
            BuildTruckVisual(truck.transform,truckMat);

            var truckRb = truck.AddComponent<Rigidbody>();
            truckRb.isKinematic = true; truckRb.interpolation = RigidbodyInterpolation.Interpolate;
            var truckTel = truck.AddComponent<Telemetry>();
            truckTel.body = truckRb;
            truckTel.vehicleLength = 8f; truckTel.vehicleWidth = 2.5f;
            var truckMove = truck.AddComponent<OncomingTruck>();
            truckMove.waypoints = wps.ToArray();
            truckMove.speedKmh = truckSpeedKmh;
            truckMove.startDelay = truckStartDelay;
            truckMove.snapToFirstWaypoint = true;
            truckMove.playOnStart = true;
            truckMove.loopPath = true;

            // ---------- config asset ----------
            string cfgPath = Folder + "/RiskConfig.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<RiskConfig>(cfgPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<RiskConfig>();
                AssetDatabase.CreateAsset(cfg, cfgPath);
            }

            var centerRoot = new GameObject("RoadPath"); centerRoot.transform.SetParent(root.transform);
            var centerPath = new List<Transform>();
            foreach(var p in pts){var g=new GameObject("Point");g.transform.SetParent(centerRoot.transform);g.transform.position=p;centerPath.Add(g.transform);}
            MakeRibbon("RiskOverlay",root.transform,pts,rights,1.0f,0.035f,Mat("RiskOverlay",Color.green),false);
            if(!playerCar){
                playerCar=new GameObject("FallbackPlayer"); var rb=playerCar.AddComponent<Rigidbody>();rb.mass=1200;rb.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
                var carBody=GameObject.CreatePrimitive(PrimitiveType.Cube);carBody.transform.SetParent(playerCar.transform,false);carBody.transform.localScale=new Vector3(1.8f,1.1f,4);carBody.transform.localPosition=new Vector3(0,.6f,0);
                carBody.GetComponent<Renderer>().sharedMaterial=Mat("PlayerBlue",new Color(.12f,.28f,.48f));
                playerCar.AddComponent<FallbackCar>();var cam=new GameObject("CockpitCamera");cam.transform.SetParent(playerCar.transform,false);cam.transform.localPosition=new Vector3(.35f,1.65f,.65f);cam.AddComponent<Camera>();cam.AddComponent<QuestHeadTracking>();cam.AddComponent<AudioListener>();cam.tag="MainCamera";
                
            }
            // ---------- player ----------
            Telemetry playerTel = null;
            if (playerCar != null)
            {
                Undo.RecordObject(playerCar.transform, "Place player car");
                playerCar.transform.position = pts[0] - rights[0] * laneOffset + new Vector3(0f, playerCar.GetComponent<FallbackCar>() ? .02f : 1f, 3f);
                playerCar.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);

                playerTel = playerCar.GetComponent<Telemetry>();
                if (playerTel == null) playerTel = Undo.AddComponent<Telemetry>(playerCar);
                if (playerTel.body == null) playerTel.body = playerCar.GetComponent<Rigidbody>();
                EditorUtility.SetDirty(playerTel);
            }
            else
            {
                Debug.LogWarning("[DriverAlert] No player car assigned. Add Telemetry to your car and assign it to RiskEngine.player yourself.");
            }

            // ---------- risk system ----------
            var risk = new GameObject("RiskSystem");
            risk.transform.SetParent(root.transform);
            var engine = risk.AddComponent<RiskEngine>();
            engine.player = playerTel;
            engine.oncoming = truckTel;
            engine.config = cfg;
            engine.roadPath=centerPath.ToArray();
            var alerts=risk.AddComponent<AlertManager>();alerts.engine=engine;alerts.overlay=root.transform.Find("RiskOverlay").GetComponent<Renderer>();alerts.audioSource=risk.AddComponent<AudioSource>();alerts.audioSource.playOnAwake=false;
            var crash=playerCar.GetComponent<CrashSOS>();if(!crash)crash=playerCar.AddComponent<CrashSOS>();crash.body=playerTel.body;crash.config=cfg;alerts.sos=crash;
            var oldHud=playerCar.transform.Find("DriverAlertHUD");if(oldHud)Undo.DestroyObjectImmediate(oldHud.gameObject);
            var hudRoot=new GameObject("DriverAlertHUD");hudRoot.transform.SetParent(playerCar.transform,false);
            var camera=playerCar.GetComponentInChildren<Camera>();if(!camera)camera=Camera.main;
            if(camera){hudRoot.transform.position=camera.transform.position+camera.transform.forward*2+camera.transform.up*.28f;hudRoot.transform.rotation=camera.transform.rotation;}else{hudRoot.transform.localPosition=new Vector3(0,1.4f,2);}
            var hud=TextObject("Status",hudRoot.transform,new Vector3(.22f,.22f,0), out var status);
            var dashboard=hudRoot.AddComponent<VRHUD>();dashboard.engine=engine;dashboard.sos=crash;dashboard.status=status;
            TextObject("Speed",hudRoot.transform,new Vector3(-.62f,.22f,0),out var speedText);dashboard.speed=speedText;speedText.fontSize=1.1f;
            TextObject("Details",hudRoot.transform,new Vector3(.22f,.08f,0),out var detailsText);dashboard.details=detailsText;detailsText.fontSize=.62f;
            TextObject("Controls",hudRoot.transform,new Vector3(0,-.65f,0),out var controlsText);dashboard.controls=controlsText;controlsText.fontSize=.55f;
            status.fontSize=.85f;
            speedText.rectTransform.sizeDelta=new Vector2(.55f,.18f);
            status.rectTransform.sizeDelta=new Vector2(1.05f,.20f);
            detailsText.rectTransform.sizeDelta=new Vector2(1.1f,.15f);
            controlsText.rectTransform.sizeDelta=new Vector2(1.65f,.15f);
            foreach(var text in new[]{status,speedText,detailsText,controlsText}) { text.enableAutoSizing=true; text.fontSizeMax=text.fontSize; text.fontSizeMin=.35f; }
            var countdown=TextObject("Countdown",hudRoot.transform,new Vector3(0,.10f,0),out var countdownText);
            var dispatch=TextObject("Dispatch",hudRoot.transform,new Vector3(0,.10f,0),out var dispatchText);
            foreach(var emergencyText in new[]{countdownText,dispatchText}){emergencyText.fontSize=.85f;emergencyText.enableAutoSizing=true;emergencyText.fontSizeMin=.45f;emergencyText.fontSizeMax=.85f;emergencyText.rectTransform.sizeDelta=new Vector2(1.65f,.65f);emergencyText.color=new Color(1f,.8f,.3f);}
            // Persistent TMP overlay material: always render emergency glyphs above scene depth.
            var overlayShader=Shader.Find("TextMeshPro/Distance Field Overlay");
            if(!overlayShader) throw new System.InvalidOperationException("TMP Distance Field Overlay shader missing. Import TMP Essential Resources.");
            string emergencyMaterialPath=GenFolder+"/EmergencyTextOverlay.mat";
            var emergencyMaterial=AssetDatabase.LoadAssetAtPath<Material>(emergencyMaterialPath);
            if(!emergencyMaterial){emergencyMaterial=new Material(countdownText.fontSharedMaterial);emergencyMaterial.shader=overlayShader;AssetDatabase.CreateAsset(emergencyMaterial,emergencyMaterialPath);}
            else {emergencyMaterial.CopyPropertiesFromMaterial(countdownText.fontSharedMaterial);emergencyMaterial.shader=overlayShader;}
            emergencyMaterial.renderQueue=4000;
            EditorUtility.SetDirty(emergencyMaterial);
            foreach(var emergencyText in new[]{countdownText,dispatchText}){
                emergencyText.fontSharedMaterial=emergencyMaterial;
                emergencyText.fontSizeMin=.32f;
                emergencyText.rectTransform.sizeDelta=new Vector2(1.65f,.85f);
                if(camera){emergencyText.transform.SetParent(camera.transform,false);emergencyText.transform.localPosition=new Vector3(0,.05f,1.4f);emergencyText.transform.localRotation=Quaternion.identity;emergencyText.transform.localScale=Vector3.one*.7f;}
            }
            crash.countdownPanel=countdown;crash.countdownText=countdownText;crash.dispatchPanel=dispatch;crash.dispatchText=dispatchText;countdown.SetActive(false);dispatch.SetActive(false);
            var manager=risk.AddComponent<ScenarioManager>();manager.engine=engine;manager.truck=truckMove;manager.car=playerTel.body;manager.sos=crash;manager.hud=null;dashboard.scenario=manager;manager.waypoints=wps.ToArray();manager.scenario=2;
            var quest = risk.AddComponent<QuestActions>();quest.manager=manager;quest.sos=crash;
            var readout = risk.AddComponent<RiskDebugReadout>();
            readout.engine = engine;
            readout.player = playerTel;
            readout.showOnScreen=false;

            // ---------- lighting and fog ----------
            bool hasSun=false; foreach(var l in Object.FindObjectsOfType<Light>()) if(l.type==LightType.Directional && l.enabled) hasSun=true;
            if(!hasSun){var sun=new GameObject("Sun");sun.transform.SetParent(root.transform);sun.transform.rotation=Quaternion.Euler(48,-35,0);var light=sun.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.1f;light.shadows=LightShadows.None;}
            RenderSettings.ambientMode=AmbientMode.Flat; RenderSettings.ambientLight=new Color(.58f,.61f,.64f);
            // ---------- fog ----------
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.fogColor = new Color(0.72f, 0.74f, 0.77f);

            foreach (var comp in new Object[] { truckMove, truckTel, truckRb, engine, readout }) EditorUtility.SetDirty(comp);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Selection.activeGameObject = root;
            EnsureFolder(Folder+"/Scenes");
            string scenePath=Folder+"/Scenes/GhatRoad.unity";
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),scenePath)) { Debug.LogError("Scene save failed."); return; }
            var scenes=new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(x=>x.path==scenePath);scenes.Insert(0,new EditorBuildSettingsScene(scenePath,true));EditorBuildSettings.scenes=scenes.ToArray();AssetDatabase.SaveAssets();

            Debug.Log($"[DriverAlert] Scenario built. Road {pts.Count} points, truck path {wps.Count} waypoints. " +
                      "Press Play: the truck starts at the far end of the road and drives toward the player.");
        }

        // ---------------- helpers ----------------


        static List<Vector3> Offset(List<Vector3> pts,List<Vector3> rights,float offset){var result=new List<Vector3>();for(int i=0;i<pts.Count;i++)result.Add(pts[i]+rights[i]*offset);return result;}
        static GameObject Shape(string name,Transform parent,PrimitiveType type,Vector3 position,Vector3 scale,Material mat,bool collision=false){
            var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=mat;
            if(!collision) Object.DestroyImmediate(go.GetComponent<Collider>());return go;
        }
        void BuildScenery(Transform root,List<Vector3> pts,List<Vector3> rights,List<Vector3> dirs,Material rock,Material grass,Material white){
            var scenery=new GameObject("RoadsideScenery").transform;scenery.SetParent(root,false);
            var metal=Mat("BarrierMetal",new Color(.55f,.59f,.61f));var bark=Mat("TreeBark",new Color(.29f,.19f,.11f));var leaves=Mat("TreeLeaves",new Color(.16f,.32f,.14f));var dark=Mat("ChevronBlack",new Color(.08f,.08f,.08f));var yellow=Mat("SignYellow",new Color(.95f,.72f,.08f));
            var random=new System.Random(scenerySeed);
            var rail=Offset(pts,rights,roadWidth*.5f+.65f);
            MakeRibbon("OuterShoulder",root,Offset(pts,rights,roadWidth*.5f+.55f),rights,1.1f,.005f,rock,false);
            for(int i=0;i<pts.Count-1;i++){
                Vector3 a=rail[i],b=rail[i+1];Vector3 delta=b-a;
                var beam=Shape("Guardrail",scenery,PrimitiveType.Cube,(a+b)*.5f+Vector3.up*.65f,new Vector3(.16f,.34f,delta.magnitude+.08f),metal,true);beam.transform.rotation=Quaternion.LookRotation(delta);beam.isStatic=true;
                if(i%2==0){var post=Shape("BarrierPost",scenery,PrimitiveType.Cube,a+Vector3.up*.4f,new Vector3(.18f,.8f,.18f),metal);post.isStatic=true;}
                if(i%4==0){float h=3f+(float)random.NextDouble()*3f;Vector3 pos=pts[i]+rights[i]*(roadWidth*.5f+5f+(float)random.NextDouble()*5f);Shape("TreeTrunk",scenery,PrimitiveType.Cylinder,pos+Vector3.up*h*.3f,new Vector3(.35f,h*.3f,.35f),bark).isStatic=true;Shape("TreeCrown",scenery,PrimitiveType.Sphere,pos+Vector3.up*h*.8f,new Vector3(h*.75f,h,h*.75f),leaves).isStatic=true;}
                if(i%3==0){float h=wallHeight*(.6f+(float)random.NextDouble()*.7f);Vector3 pos=pts[i]-rights[i]*(roadWidth*.5f+8f);var hill=Shape("RockMass",scenery,PrimitiveType.Sphere,pos+Vector3.up*(h*.4f),new Vector3(12f,h,11f),rock);hill.isStatic=true;}
                if(i>0 && i%5==0 && Vector3.Angle(dirs[i-1],dirs[i])>1f){var sign=new GameObject("BendChevron").transform;sign.SetParent(scenery,false);sign.position=rail[i]+rights[i]*.5f;sign.rotation=Quaternion.LookRotation(dirs[i]);Shape("Pole",sign,PrimitiveType.Cube,new Vector3(0,.8f,0),new Vector3(.09f,1.6f,.09f),metal);Shape("Board",sign,PrimitiveType.Cube,new Vector3(0,1.65f,0),new Vector3(.85f,.65f,.06f),yellow);for(int j=0;j<2;j++){var stripe=Shape("Arrow",sign,PrimitiveType.Cube,new Vector3(0,1.65f+(j==0?.12f:-.12f),-.045f),new Vector3(.38f,.1f,.025f),dark);stripe.transform.localRotation=Quaternion.Euler(0,0,j==0?35:-35);}}
            }
        }
        static void BuildTruckVisual(Transform truck,Material paint){
            var glass=Mat("TruckGlass",new Color(.18f,.32f,.4f));var tire=Mat("Tire",new Color(.07f,.07f,.07f));var cargo=Mat("Cargo",new Color(.65f,.65f,.58f));var lamp=Mat("Headlamp",new Color(.95f,.91f,.7f));
            Shape("CargoBox",truck,PrimitiveType.Cube,new Vector3(0,1.75f,-1.1f),new Vector3(2.45f,2.45f,5.65f),cargo);
            Shape("Cab",truck,PrimitiveType.Cube,new Vector3(0,1.45f,2.85f),new Vector3(2.4f,2.2f,2.15f),paint);
            Shape("Windshield",truck,PrimitiveType.Cube,new Vector3(0,2.05f,3.94f),new Vector3(2.05f,.65f,.035f),glass);
            foreach(float x in new[]{-.99f,.99f}){foreach(float z in new[]{2.8f,-1.5f,-2.8f}){var wheel=Shape("Wheel",truck,PrimitiveType.Cylinder,new Vector3(x,.48f,z),new Vector3(.95f,.24f,.95f),tire);wheel.transform.localRotation=Quaternion.Euler(0,0,90);}Shape("Headlight",truck,PrimitiveType.Cube,new Vector3(x*.8f,.85f,3.94f),new Vector3(.42f,.28f,.06f),lamp);}
        }

        static GameObject TextObject(string name,Transform parent,Vector3 offset,out TMPro.TextMeshPro text){
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=offset;go.transform.localRotation=Quaternion.identity;
            text=go.AddComponent<TMPro.TextMeshPro>();text.fontSize=2.4f;text.alignment=TMPro.TextAlignmentOptions.Center;text.rectTransform.sizeDelta=new Vector2(1.9f,.6f);text.color=Color.white;return go;
        }
        static void MakeRibbon(string name, Transform parent, List<Vector3> pts, List<Vector3> rights,
                               float width, float y, Material mat, bool collider)
        {
            int n = pts.Count;
            var verts = new Vector3[n * 2];
            var uvs = new Vector2[n * 2];
            var tris = new int[(n - 1) * 6];
            float dist = 0f;

            for (int i = 0; i < n; i++)
            {
                if (i > 0) dist += Vector3.Distance(pts[i], pts[i - 1]);
                Vector3 up = new Vector3(0f, y, 0f);
                verts[2 * i] = pts[i] - rights[i] * (width * 0.5f) + up;       // left
                verts[2 * i + 1] = pts[i] + rights[i] * (width * 0.5f) + up;   // right
                uvs[2 * i] = new Vector2(0f, dist / 8f);
                uvs[2 * i + 1] = new Vector2(1f, dist / 8f);
            }
            for (int i = 0; i < n - 1; i++)
            {
                int t = i * 6, a = 2 * i;
                tris[t] = a; tris[t + 1] = a + 2; tris[t + 2] = a + 1;
                tris[t + 3] = a + 1; tris[t + 4] = a + 2; tris[t + 5] = a + 3;
            }

            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            string meshPath=GenFolder+"/"+name+".asset";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if(existing){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;}else AssetDatabase.CreateAsset(mesh,meshPath);
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        static Material Mat(string name, Color color)
        {
            string path = GenFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(LitShader());
                AssetDatabase.CreateAsset(m, path);
            }
            m.color = color;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Shader LitShader()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp != null && rp.defaultMaterial != null) return rp.defaultMaterial.shader;
            return Shader.Find("Standard");
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
#endif