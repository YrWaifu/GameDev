#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.AI.Navigation;
using StealthGame;
using StealthGame.UI;

namespace StealthGame.EditorTools
{
    public static class SatelliteLevelBuilder
    {
        private const float WALL_HEIGHT = 3.5f;
        private const float WALL_THICKNESS = 0.4f;
        private const float FLOOR_Y = 0f;
        private const string LEVEL_ROOT_NAME = "_SatelliteLevel";
        private const string SCENE_PATH = "Assets/Scenes/SatelliteLevel.unity";

        private static Material wallMat, floorMat, playerMat, droneMat, nodeInactiveMat,
            nodeActiveMat, controlNodeMat, throwableMat, terminalMat, trapActiveMat, trapInactiveMat, doorMat,
            ceilingMat;

        [MenuItem("Tools/Build Satellite Level")]
        public static void Build()
        {
            CreateSceneIfNeeded();

            ClearScene();
            CreateMaterials();
            ConfigureRenderSettings();
            EnsureEventSystem();

            var root = new GameObject(LEVEL_ROOT_NAME);
            var navParent = new GameObject("NavSurface");
            navParent.transform.SetParent(root.transform);
            var navSurface = navParent.AddComponent<NavMeshSurface>();
            navSurface.collectObjects = CollectObjects.Children;

            BuildFloorAndCeiling(navParent.transform);

            var rooms = DefineRooms();
            var corridors = DefineCorridors();

            BuildAllWalls(rooms, corridors, navParent.transform);

            var gameRoot = new GameObject("_GameObjects");
            gameRoot.transform.SetParent(root.transform);

            var doors = PlaceDoors(gameRoot.transform, navParent.transform);
            var (lights, lightControllers) = PlaceLights(gameRoot.transform);
            var deployTraps = PlaceDeployableTraps(gameRoot.transform);
            var speakers = PlaceSpeakers(gameRoot.transform);
            var (powerA, powerB) = PlacePowerNodes(gameRoot.transform);
            var controlNode = PlaceControlNode(gameRoot.transform);
            var terminals = PlaceTerminals(gameRoot.transform, deployTraps, speakers);

            ConfigureTerminals(terminals, doors);

            PlaceThrowables(gameRoot.transform);

            var player = PlacePlayer(gameRoot.transform);
            var drones = PlaceDrones(gameRoot.transform, navParent.transform);

            SetupManagers(gameRoot.transform, controlNode);
            var hud = SetupUI(gameRoot.transform);

            ConfigureSpawnReferences(player, hud);

            navSurface.BuildNavMesh();

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();

            Debug.Log("SATELLITE LEVEL BUILD COMPLETE");
        }

        // ============================================================
        // SCENE MANAGEMENT
        // ============================================================

        private static void CreateSceneIfNeeded()
        {
            if (!System.IO.Directory.Exists("Assets/Scenes")) System.IO.Directory.CreateDirectory("Assets/Scenes");
            if (!System.IO.File.Exists(SCENE_PATH))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, SCENE_PATH);
            }
            else
            {
                EditorSceneManager.OpenScene(SCENE_PATH);
            }
        }

        private static void ClearScene()
        {
            var scene = SceneManager.GetActiveScene();
            bool keptCamera = false;
            bool keptLight = false;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "Main Camera" && !keptCamera) { StripExtraComponents(root, typeof(Camera), typeof(AudioListener)); keptCamera = true; continue; }
                if (root.name == "Directional Light" && !keptLight) { StripExtraComponents(root, typeof(Light)); keptLight = true; continue; }
                Object.DestroyImmediate(root);
            }
        }

        private static void StripExtraComponents(GameObject go, params System.Type[] keep)
        {
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);

            var keepSet = new HashSet<System.Type>(keep) { typeof(Transform) };
            var comps = go.GetComponents<Component>();
            foreach (var c in comps)
            {
                if (c == null) continue;
                var t = c.GetType();
                bool kept = false;
                foreach (var k in keepSet)
                {
                    if (k.IsAssignableFrom(t)) { kept = true; break; }
                }
                if (!kept) Object.DestroyImmediate(c);
            }
            go.transform.SetParent(null);
            go.SetActive(true);
        }

        private static void EnsureEventSystem()
        {
            var es = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (es == null)
            {
                var go = new GameObject("EventSystem");
                go.AddComponent<UnityEngine.EventSystems.EventSystem>();
                go.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }
        }

        // ============================================================
        // MATERIALS
        // ============================================================

        private static Shader GetLitShader()
        {
            if (GraphicsSettings.defaultRenderPipeline != null)
            {
                var urp = Shader.Find("Universal Render Pipeline/Lit");
                if (urp != null) return urp;
            }
            var std = Shader.Find("Standard");
            if (std != null) return std;
            return Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Diffuse");
        }

        private static Material MakeMat(string name, Color baseColor, float metallic, float smoothness, Color emission, float emissionIntensity = 0f)
        {
            var shader = GetLitShader();
            var m = new Material(shader);
            m.name = name;
            if (m.HasProperty("_Color")) m.SetColor("_Color", baseColor);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseColor);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);

            Color e = emission * emissionIntensity;
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", e);
            if (emissionIntensity > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            return m;
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        private static void CreateMaterials()
        {
            wallMat = MakeMat("Mat_Wall", Hex("#1A1A2E"), 0.7f, 0.4f, Color.black);
            ceilingMat = MakeMat("Mat_Ceiling", Hex("#0F0F1A"), 0.6f, 0.3f, Color.black);
            floorMat = MakeMat("Mat_Floor", Hex("#0D0D1A"), 0.3f, 0.2f, Color.black);
            playerMat = MakeMat("Mat_Player", Hex("#2244AA"), 0.2f, 0.4f, Hex("#1133AA"), 0.3f);
            droneMat = MakeMat("Mat_Drone", Hex("#AA2222"), 0.3f, 0.5f, Hex("#AA2222"), 0.4f);
            nodeInactiveMat = MakeMat("Mat_NodeInactive", Hex("#444444"), 0.6f, 0.4f, Color.black);
            nodeActiveMat = MakeMat("Mat_NodeActive", Hex("#00FF44"), 0.2f, 0.6f, Hex("#00FF44"), 1.5f);
            controlNodeMat = MakeMat("Mat_ControlNode", Hex("#FF6600"), 0.4f, 0.5f, Hex("#FF6600"), 1.2f);
            throwableMat = MakeMat("Mat_Throwable", Hex("#AAAA00"), 0.4f, 0.5f, Hex("#333300"), 0.4f);
            terminalMat = MakeMat("Mat_Terminal", Hex("#00AAAA"), 0.3f, 0.7f, Hex("#008888"), 0.8f);
            trapActiveMat = MakeMat("Mat_TrapActive", Hex("#FF0000"), 0.2f, 0.3f, Hex("#FF0000"), 1.2f);
            trapInactiveMat = MakeMat("Mat_TrapInactive", Hex("#441111"), 0.3f, 0.3f, Color.black);
            doorMat = MakeMat("Mat_Door", Hex("#333333"), 0.7f, 0.5f, Color.black);
        }

        private static void ConfigureRenderSettings()
        {
            RenderSettings.fog = true;
            RenderSettings.fogColor = Hex("#05050F");
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.04f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Hex("#0A0A18");

            Light sun = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (l.type == LightType.Directional) { sun = l; break; }
            }
            if (sun != null)
            {
                sun.color = Hex("#050510");
                sun.intensity = 0.3f;
                sun.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(55f, 30f, 0f);
            }
        }

        // ============================================================
        // FLOOR / CEILING
        // ============================================================

        private static void BuildFloorAndCeiling(Transform parent)
        {
            var bounds = new Rect(-42f, -42f, 84f, 84f);

            var floor = CreatePrimitive(PrimitiveType.Cube, "Floor", parent);
            floor.transform.position = new Vector3(bounds.center.x, FLOOR_Y - 0.5f, bounds.center.y);
            floor.transform.localScale = new Vector3(bounds.width, 1f, bounds.height);
            SetMaterial(floor, floorMat);
            floor.isStatic = true;
            var fmb = floor.GetComponent<MeshRenderer>();
            if (fmb != null) fmb.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;

            var ceiling = CreatePrimitive(PrimitiveType.Cube, "Ceiling", parent);
            ceiling.transform.position = new Vector3(bounds.center.x, FLOOR_Y + WALL_HEIGHT + 0.1f, bounds.center.y);
            ceiling.transform.localScale = new Vector3(bounds.width, 0.2f, bounds.height);
            SetMaterial(ceiling, ceilingMat);
            ceiling.isStatic = true;
        }

        // ============================================================
        // ROOM / CORRIDOR DEFINITIONS
        // ============================================================

        private struct Room
        {
            public string name;
            public float minX, maxX, minZ, maxZ;
            public Vector3 Center => new Vector3((minX + maxX) * 0.5f, 0f, (minZ + maxZ) * 0.5f);
            public Room(string n, float a, float b, float c, float d) { name = n; minX = a; maxX = b; minZ = c; maxZ = d; }
        }

        private struct Corridor
        {
            public float minX, maxX, minZ, maxZ;
            public Corridor(float a, float b, float c, float d) { minX = a; maxX = b; minZ = c; maxZ = d; }
            public bool IsVertical => (maxZ - minZ) > (maxX - minX);
        }

        private static List<Room> DefineRooms()
        {
            return new List<Room>
            {
                new Room("R1_Start",    -38f, -22f, -34f, -18f),
                new Room("R2_Dark",     -16f,  14f, -34f, -18f),
                new Room("R3_PowerA",   -38f, -22f, -12f,   4f),
                new Room("R4_TwoDrones",-16f,  22f, -12f,  14f),
                new Room("R5_PowerB",   -38f, -22f,  10f,  26f),
                new Room("R6_Exit",       2f,  22f,  18f,  34f),
            };
        }

        private static List<Corridor> DefineCorridors()
        {
            return new List<Corridor>
            {
                new Corridor(-22f, -16f, -27.5f, -24.5f),
                new Corridor(-33.5f, -30.5f, -18f, -12f),
                new Corridor(-2.5f, 0.5f, -18f, -12f),
                new Corridor(-22f, -16f, -5.5f, -2.5f),
                new Corridor(-33.5f, -30.5f, 4f, 10f),
                new Corridor(10.5f, 13.5f, 14f, 18f),
            };
        }

        // ============================================================
        // WALLS
        // ============================================================

        private static GameObject BuildWallSegment(Vector3 start, Vector3 end, float thickness, Transform parent, string name = "Wall")
        {
            Vector3 mid = (start + end) * 0.5f;
            Vector3 diff = end - start;
            float length = diff.magnitude;
            if (length < 0.01f) return null;

            var wall = CreatePrimitive(PrimitiveType.Cube, name, parent);
            wall.transform.position = new Vector3(mid.x, FLOOR_Y + WALL_HEIGHT * 0.5f, mid.z);
            float angle = Mathf.Atan2(diff.z, diff.x) * Mathf.Rad2Deg;
            wall.transform.rotation = Quaternion.Euler(0f, -angle, 0f);
            wall.transform.localScale = new Vector3(length, WALL_HEIGHT, thickness);
            SetMaterial(wall, wallMat);
            wall.isStatic = true;
            return wall;
        }

        private static void BuildAllWalls(List<Room> rooms, List<Corridor> corridors, Transform parent)
        {
            var wallsRoot = new GameObject("Walls");
            wallsRoot.transform.SetParent(parent);

            foreach (var room in rooms)
            {
                BuildRoomWallSide(room, 'S', corridors, wallsRoot.transform);
                BuildRoomWallSide(room, 'N', corridors, wallsRoot.transform);
                BuildRoomWallSide(room, 'W', corridors, wallsRoot.transform);
                BuildRoomWallSide(room, 'E', corridors, wallsRoot.transform);
            }

            foreach (var c in corridors)
            {
                BuildCorridorWalls(c, rooms, corridors, wallsRoot.transform);
            }
        }

        private static void BuildRoomWallSide(Room room, char side, List<Corridor> corridors, Transform parent)
        {
            float wallCoord, startAlong, endAlong;
            bool alongX;

            switch (side)
            {
                case 'S': wallCoord = room.minZ; startAlong = room.minX; endAlong = room.maxX; alongX = true; break;
                case 'N': wallCoord = room.maxZ; startAlong = room.minX; endAlong = room.maxX; alongX = true; break;
                case 'W': wallCoord = room.minX; startAlong = room.minZ; endAlong = room.maxZ; alongX = false; break;
                case 'E': wallCoord = room.maxX; startAlong = room.minZ; endAlong = room.maxZ; alongX = false; break;
                default: return;
            }

            var gaps = new List<Vector2>();
            foreach (var c in corridors)
            {
                if (alongX)
                {
                    bool touchesWall = Mathf.Approximately(wallCoord, c.minZ) || Mathf.Approximately(wallCoord, c.maxZ) ||
                                       (wallCoord >= c.minZ - 0.01f && wallCoord <= c.maxZ + 0.01f);
                    if (!touchesWall) continue;
                    float gStart = Mathf.Max(startAlong, c.minX);
                    float gEnd = Mathf.Min(endAlong, c.maxX);
                    if (gEnd - gStart > 0.1f) gaps.Add(new Vector2(gStart, gEnd));
                }
                else
                {
                    bool touchesWall = Mathf.Approximately(wallCoord, c.minX) || Mathf.Approximately(wallCoord, c.maxX) ||
                                       (wallCoord >= c.minX - 0.01f && wallCoord <= c.maxX + 0.01f);
                    if (!touchesWall) continue;
                    float gStart = Mathf.Max(startAlong, c.minZ);
                    float gEnd = Mathf.Min(endAlong, c.maxZ);
                    if (gEnd - gStart > 0.1f) gaps.Add(new Vector2(gStart, gEnd));
                }
            }

            gaps.Sort((a, b) => a.x.CompareTo(b.x));

            float cursor = startAlong;
            foreach (var gap in gaps)
            {
                if (gap.x > cursor + 0.05f)
                {
                    Vector3 s = alongX ? new Vector3(cursor, 0f, wallCoord) : new Vector3(wallCoord, 0f, cursor);
                    Vector3 e = alongX ? new Vector3(gap.x, 0f, wallCoord) : new Vector3(wallCoord, 0f, gap.x);
                    BuildWallSegment(s, e, WALL_THICKNESS, parent, $"W_{room.name}_{side}");
                }
                cursor = Mathf.Max(cursor, gap.y);
            }
            if (endAlong > cursor + 0.05f)
            {
                Vector3 s = alongX ? new Vector3(cursor, 0f, wallCoord) : new Vector3(wallCoord, 0f, cursor);
                Vector3 e = alongX ? new Vector3(endAlong, 0f, wallCoord) : new Vector3(wallCoord, 0f, endAlong);
                BuildWallSegment(s, e, WALL_THICKNESS, parent, $"W_{room.name}_{side}");
            }
        }

        private static void BuildCorridorWalls(Corridor c, List<Room> rooms, List<Corridor> corridors, Transform parent)
        {
            if (c.IsVertical)
            {
                BuildWallSegment(new Vector3(c.minX, 0f, c.minZ), new Vector3(c.minX, 0f, c.maxZ), WALL_THICKNESS, parent, "W_Cor");
                BuildWallSegment(new Vector3(c.maxX, 0f, c.minZ), new Vector3(c.maxX, 0f, c.maxZ), WALL_THICKNESS, parent, "W_Cor");
            }
            else
            {
                BuildWallSegment(new Vector3(c.minX, 0f, c.minZ), new Vector3(c.maxX, 0f, c.minZ), WALL_THICKNESS, parent, "W_Cor");
                BuildWallSegment(new Vector3(c.minX, 0f, c.maxZ), new Vector3(c.maxX, 0f, c.maxZ), WALL_THICKNESS, parent, "W_Cor");
            }
        }

        private static List<Vector2> MergeGaps(List<Vector2> gaps)
        {
            gaps.Sort((a, b) => a.x.CompareTo(b.x));
            var result = new List<Vector2>();
            foreach (var g in gaps)
            {
                if (result.Count > 0 && g.x <= result[result.Count - 1].y + 0.01f)
                {
                    var last = result[result.Count - 1];
                    last.y = Mathf.Max(last.y, g.y);
                    result[result.Count - 1] = last;
                }
                else
                {
                    result.Add(g);
                }
            }
            return result;
        }

        // ============================================================
        // DOORS
        // ============================================================

        public class DoorRefs { public DoorController doorR1R2; public DoorController lockedDoorR3R5; }

        private static DoorRefs PlaceDoors(Transform gameRoot, Transform navParent)
        {
            var refs = new DoorRefs();

            refs.doorR1R2 = MakeDoor("Door_R1_R2", new Vector3(-19f, 0f, -26f), new Vector3(0.4f, WALL_HEIGHT, 3f), gameRoot, navParent, false);
            refs.lockedDoorR3R5 = MakeDoor("Door_R3_R5_Locked", new Vector3(-32f, 0f, 7f), new Vector3(3f, WALL_HEIGHT, 0.4f), gameRoot, navParent, true);

            return refs;
        }

        private static DoorController MakeDoor(string name, Vector3 pos, Vector3 size, Transform gameRoot, Transform navParent, bool startLocked)
        {
            var go = CreatePrimitive(PrimitiveType.Cube, name, gameRoot);
            go.transform.position = new Vector3(pos.x, FLOOR_Y + WALL_HEIGHT * 0.5f, pos.z);
            go.transform.localScale = size;
            SetMaterial(go, doorMat);
            var d = go.AddComponent<DoorController>();
            d.openOffset = new Vector3(0f, WALL_HEIGHT - 0.1f, 0f);
            d.startLocked = startLocked;
            d.isLocked = startLocked;
            go.AddComponent<NoiseEmitter>();
            var rb = go.GetComponent<Rigidbody>();
            if (rb != null) Object.DestroyImmediate(rb);
            return d;
        }

        // ============================================================
        // LIGHTS
        // ============================================================

        private static (List<Light>, List<LightController>) PlaceLights(Transform parent)
        {
            var lights = new List<Light>();
            var controllers = new List<LightController>();

            var lightsRoot = new GameObject("Lights");
            lightsRoot.transform.SetParent(parent);

            (Vector3 pos, string group, bool on, string name)[] lightData = new (Vector3, string, bool, string)[]
            {
                (new Vector3(-30f, 3f, -26f), "R1",  true,  "Light_R1"),
                (new Vector3( -8f, 3f, -26f), "R2",  false, "Light_R2a"),
                (new Vector3(  6f, 3f, -26f), "R2",  false, "Light_R2b"),
                (new Vector3(-30f, 3f,  -4f), "R3",  true,  "Light_R3"),
                (new Vector3( -4f, 3f,  -4f), "R4",  true,  "Light_R4a"),
                (new Vector3( 14f, 3f,   8f), "R4",  true,  "Light_R4b"),
                (new Vector3(-30f, 3f,  18f), "R5",  true,  "Light_R5"),
                (new Vector3( 12f, 3f,  26f), "R6",  true,  "Light_R6"),
            };

            var groups = new Dictionary<string, GameObject>();

            foreach (var d in lightData)
            {
                var go = new GameObject(d.name);
                go.transform.SetParent(lightsRoot.transform);
                go.transform.position = d.pos;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 12f;
                l.intensity = 1.5f;
                l.color = new Color(1f, 0.9f, 0.75f);
                l.enabled = d.on;
                l.shadows = LightShadows.None;
                lights.Add(l);

                if (!groups.TryGetValue(d.group, out var groupGO))
                {
                    groupGO = new GameObject("LightGroup_" + d.group);
                    groupGO.transform.SetParent(lightsRoot.transform);
                    groups[d.group] = groupGO;
                }
                go.transform.SetParent(groupGO.transform);
            }

            foreach (var kv in groups)
            {
                var lc = kv.Value.AddComponent<LightController>();
                lc.lights = kv.Value.GetComponentsInChildren<Light>();
                lc.startOn = kv.Key != "R2";
                controllers.Add(lc);
            }

            return (lights, controllers);
        }

        // ============================================================
        // TRAPS
        // ============================================================

        private static List<DeployableTrap> PlaceDeployableTraps(Transform parent)
        {
            var traps = new List<DeployableTrap>();
            traps.Add(MakeDeployableTrap("DeployTrap_R2", parent));
            traps.Add(MakeDeployableTrap("DeployTrap_R3", parent));
            traps.Add(MakeDeployableTrap("DeployTrap_R4", parent));
            return traps;
        }

        private static DeployableTrap MakeDeployableTrap(string name, Transform parent)
        {
            var go = CreatePrimitive(PrimitiveType.Cube, name, parent);
            go.transform.position = new Vector3(0f, -50f, 0f);
            go.transform.localScale = new Vector3(2.0f, 0.18f, 2.0f);
            SetMaterial(go, trapActiveMat);
            var col = go.GetComponent<Collider>();
            if (col != null) { col.isTrigger = true; col.enabled = false; }
            var rend = go.GetComponent<Renderer>();
            if (rend != null) rend.enabled = false;

            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.None;
            rb.collisionDetectionMode = CollisionDetectionMode.Discrete;

            var trap = go.AddComponent<DeployableTrap>();
            trap.trapRenderer = rend;
            trap.stunDuration = 5f;

            var lgo = new GameObject("TrapGlow");
            lgo.transform.SetParent(go.transform, false);
            lgo.transform.localPosition = new Vector3(0f, 3f, 0f);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 5f;
            l.intensity = 2.5f;
            l.color = new Color(1f, 0.15f, 0.1f);
            l.shadows = LightShadows.None;
            l.enabled = false;
            trap.glowLight = l;
            return trap;
        }

        private static List<DistractionSpeaker> PlaceSpeakers(Transform parent)
        {
            var list = new List<DistractionSpeaker>();
            list.Add(MakeSpeaker("Speaker_R2", new Vector3(12f, 0.9f, -32f), parent));
            list.Add(MakeSpeaker("Speaker_R4", new Vector3(20f, 0.9f, -10f), parent));
            list.Add(MakeSpeaker("Speaker_R5", new Vector3(-24f, 0.9f, 24f), parent));
            return list;
        }

        private static DistractionSpeaker MakeSpeaker(string name, Vector3 pos, Transform parent)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.position = pos;

            var body = CreatePrimitive(PrimitiveType.Cylinder, "Body", root.transform);
            body.transform.localPosition = new Vector3(0f, 0f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            var mat = MakeMat("Mat_Speaker", Hex("#CC4411"), 0.3f, 0.5f, Hex("#FF6622"), 0f);
            SetMaterial(body, mat);

            var cone = CreatePrimitive(PrimitiveType.Cylinder, "Cone", root.transform);
            cone.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            cone.transform.localScale = new Vector3(0.45f, 0.08f, 0.45f);
            SetMaterial(cone, mat);
            Object.DestroyImmediate(cone.GetComponent<Collider>());

            var lgo = new GameObject("Glow");
            lgo.transform.SetParent(root.transform);
            lgo.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 6f;
            l.intensity = 2f;
            l.color = new Color(1f, 0.4f, 0.1f);
            l.shadows = LightShadows.None;
            l.enabled = false;

            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.loop = true;
            audio.spatialBlend = 1f;
            audio.volume = 0.8f;
            audio.maxDistance = 30f;
            audio.rolloffMode = AudioRolloffMode.Linear;

            var speaker = root.AddComponent<DistractionSpeaker>();
            speaker.bodyRenderer = body.GetComponent<Renderer>();
            speaker.glowLight = l;
            speaker.audioSource = audio;
            speaker.duration = 15f;
            speaker.noiseIntensity = 40f;

            return speaker;
        }

        // ============================================================
        // POWER NODES
        // ============================================================

        private static (PowerNode, PowerNode) PlacePowerNodes(Transform parent)
        {
            var a = MakePowerNode("PowerNode_A", new Vector3(-30f, 0.6f, -4f), parent);
            var b = MakePowerNode("PowerNode_B", new Vector3(-30f, 0.6f, 18f), parent);
            return (a, b);
        }

        private static PowerNode MakePowerNode(string name, Vector3 pos, Transform parent)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.position = pos;

            var pedestal = CreatePrimitive(PrimitiveType.Cube, "Pedestal", root.transform);
            pedestal.transform.localPosition = new Vector3(0f, -0.3f, 0f);
            pedestal.transform.localScale = new Vector3(1.6f, 0.6f, 1.6f);
            SetMaterial(pedestal, wallMat);

            var core = CreatePrimitive(PrimitiveType.Cube, "Core", root.transform);
            core.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            core.transform.localScale = new Vector3(0.8f, 1.2f, 0.8f);
            SetMaterial(core, nodeInactiveMat);

            var node = root.AddComponent<PowerNode>();
            node.nodeRenderer = core.GetComponent<Renderer>();

            var lgo = new GameObject("NodeLight");
            lgo.transform.SetParent(root.transform);
            lgo.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 8f;
            l.intensity = 2f;
            l.color = new Color(0f, 1f, 0.27f);
            l.shadows = LightShadows.None;
            l.enabled = false;
            node.nodeLight = l;

            var col = pedestal.GetComponent<Collider>();
            if (col != null) col.enabled = false;
            var coreCol = core.GetComponent<BoxCollider>();
            if (coreCol != null) coreCol.size = new Vector3(1.5f, 2f, 1.5f);

            return node;
        }

        // ============================================================
        // CONTROL NODE (EXIT)
        // ============================================================

        private static ControlNode PlaceControlNode(Transform parent)
        {
            var root = new GameObject("ControlNode_Exit");
            root.transform.SetParent(parent);
            root.transform.position = new Vector3(12f, 0.6f, 26f);

            var pedestal = CreatePrimitive(PrimitiveType.Cube, "Pedestal", root.transform);
            pedestal.transform.localPosition = new Vector3(0f, -0.3f, 0f);
            pedestal.transform.localScale = new Vector3(2f, 0.6f, 2f);
            SetMaterial(pedestal, wallMat);
            var pc = pedestal.GetComponent<Collider>();
            if (pc != null) Object.DestroyImmediate(pc);

            var core = CreatePrimitive(PrimitiveType.Cube, "Core", root.transform);
            core.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            core.transform.localScale = new Vector3(1.2f, 1.8f, 1.2f);
            SetMaterial(core, controlNodeMat);

            var coreCol = core.GetComponent<Collider>();
            if (coreCol != null) Object.DestroyImmediate(coreCol);

            var bc = root.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.center = new Vector3(0f, 0.8f, 0f);
            bc.size = new Vector3(2.5f, 2.2f, 2.5f);

            var cn = root.AddComponent<ControlNode>();
            cn.nodeRenderer = core.GetComponent<Renderer>();

            var lgo = new GameObject("NodeLight");
            lgo.transform.SetParent(root.transform);
            lgo.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 10f;
            l.intensity = 2.5f;
            l.color = new Color(1f, 0.4f, 0f);
            l.shadows = LightShadows.None;
            l.enabled = false;
            cn.nodeLight = l;

            return cn;
        }

        // ============================================================
        // TERMINALS
        // ============================================================

        private struct TerminalRefs { public StationTerminal T1, T2, T3; }

        private static TerminalRefs PlaceTerminals(Transform parent, List<DeployableTrap> deployTraps, List<DistractionSpeaker> speakers)
        {
            var refs = new TerminalRefs();

            refs.T1 = MakeTerminal("Terminal_R1", new Vector3(-24f, 0.9f, -20f), parent);
            refs.T1.trap = deployTraps.Find(t => t.name == "DeployTrap_R2");
            refs.T1.trapRoomMin = new Vector3(-38f, 0f, -34f);
            refs.T1.trapRoomMax = new Vector3(-22f, 0f, -18f);
            refs.T1.decoy = speakers.Find(s => s.name == "Speaker_R2");

            refs.T2 = MakeTerminal("Terminal_R3", new Vector3(-24f, 0.9f, 2f), parent);
            refs.T2.trap = deployTraps.Find(t => t.name == "DeployTrap_R3");
            refs.T2.trapRoomMin = new Vector3(-38f, 0f, -12f);
            refs.T2.trapRoomMax = new Vector3(-22f, 0f,   4f);
            refs.T2.decoy = speakers.Find(s => s.name == "Speaker_R5");

            refs.T3 = MakeTerminal("Terminal_R4", new Vector3(20f, 0.9f, 12f), parent);
            refs.T3.trap = deployTraps.Find(t => t.name == "DeployTrap_R4");
            refs.T3.trapRoomMin = new Vector3(-16f, 0f, -12f);
            refs.T3.trapRoomMax = new Vector3( 22f, 0f,  14f);
            refs.T3.decoy = speakers.Find(s => s.name == "Speaker_R4");

            Debug.Log($"[Builder] T1: trap={(refs.T1.trap!=null?refs.T1.trap.name:"NULL")}  decoy={(refs.T1.decoy!=null?refs.T1.decoy.name:"NULL")}");
            Debug.Log($"[Builder] T2: trap={(refs.T2.trap!=null?refs.T2.trap.name:"NULL")}  decoy={(refs.T2.decoy!=null?refs.T2.decoy.name:"NULL")}");
            Debug.Log($"[Builder] T3: trap={(refs.T3.trap!=null?refs.T3.trap.name:"NULL")}  decoy={(refs.T3.decoy!=null?refs.T3.decoy.name:"NULL")}");

            return refs;
        }

        private static void ConfigureTerminals(TerminalRefs terms, DoorRefs doors)
        {
            terms.T3.doorsToUnlock = new[] { doors.lockedDoorR3R5 };
        }

        private static StationTerminal MakeTerminal(string name, Vector3 pos, Transform parent)
        {
            var go = CreatePrimitive(PrimitiveType.Cube, name, parent);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(1.2f, 1.8f, 0.5f);
            SetMaterial(go, terminalMat);
            var bc = go.GetComponent<BoxCollider>();
            if (bc != null) bc.size = new Vector3(1.5f, 2f, 1.2f);
            var t = go.AddComponent<StationTerminal>();
            return t;
        }

        // ============================================================
        // THROWABLES
        // ============================================================

        private static void PlaceThrowables(Transform parent)
        {
            var positions = new[]
            {
                new Vector3(-34f, 0.2f, -30f),
                new Vector3(-26f, 0.2f, -30f),
                new Vector3(-12f, 0.2f, -30f),
                new Vector3(  0f, 0.2f, -30f),
                new Vector3( 10f, 0.2f, -22f),
                new Vector3(-10f, 0.2f,  -8f),
                new Vector3(  8f, 0.2f,  -8f),
                new Vector3( 18f, 0.2f,   4f),
                new Vector3( -2f, 0.2f,  10f),
                new Vector3(-30f, 0.2f,  20f),
            };

            int i = 0;
            foreach (var p in positions)
            {
                var go = CreatePrimitive(PrimitiveType.Cube, "Throwable_" + i, parent);
                go.transform.position = p;
                go.transform.localScale = Vector3.one * 0.3f;
                SetMaterial(go, throwableMat);
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 0.5f;
                rb.linearDamping = 0.4f;
                rb.angularDamping = 0.6f;
                go.AddComponent<NoiseEmitter>();
                var tr = go.AddComponent<ThrowableObject>();
                tr.mainRenderer = go.GetComponent<Renderer>();
                i++;
            }
        }

        // ============================================================
        // PLAYER
        // ============================================================

        private static GameObject PlacePlayer(Transform parent)
        {
            var existing = GameObject.FindGameObjectWithTag("Player");
            if (existing != null) Object.DestroyImmediate(existing);

            var root = new GameObject("Player");
            root.transform.SetParent(parent);
            root.transform.position = new Vector3(-30f, 1f, -30f);
            root.tag = "Player";

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            var mesh = CreatePrimitive(PrimitiveType.Capsule, "PlayerMesh", root.transform);
            mesh.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            mesh.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            SetMaterial(mesh, playerMat);
            var meshCol = mesh.GetComponent<Collider>();
            if (meshCol != null) Object.DestroyImmediate(meshCol);

            var eyes = CreatePrimitive(PrimitiveType.Cube, "Eyes", mesh.transform);
            eyes.transform.localPosition = new Vector3(0f, 0.5f, 0.35f);
            eyes.transform.localScale = new Vector3(0.5f, 0.12f, 0.1f);
            var eyesMat = MakeMat("Mat_Eyes", Color.cyan, 0f, 0.8f, Color.cyan, 1.5f);
            SetMaterial(eyes, eyesMat);
            Object.DestroyImmediate(eyes.GetComponent<Collider>());

            var rig = new GameObject("CameraRig");
            rig.transform.SetParent(parent);
            rig.transform.position = root.transform.position + new Vector3(0f, 1.7f, 0f);

            var pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(rig.transform);
            pivot.transform.localPosition = Vector3.zero;
            pivot.transform.localRotation = Quaternion.identity;

            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGO = new GameObject("Main Camera");
                cam = camGO.AddComponent<Camera>();
                camGO.tag = "MainCamera";
            }
            else if (!cam.gameObject.CompareTag("MainCamera"))
            {
                cam.gameObject.tag = "MainCamera";
            }

            var listeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var l in listeners)
            {
                if (l != null && l.gameObject != cam.gameObject) Object.DestroyImmediate(l);
            }
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            var camListener = cam.GetComponent<AudioListener>();
            if (camListener != null) camListener.enabled = true;
            cam.transform.SetParent(pivot.transform);
            cam.transform.localPosition = new Vector3(0f, 0.7f, -4f);
            cam.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = Hex("#05050F");
            cam.nearClipPlane = 0.05f;

            var camCol = cam.gameObject.AddComponent<CameraCollision>();
            camCol.pivot = pivot.transform;
            camCol.defaultLocalPosition = new Vector3(0f, 0.7f, -4f);
            camCol.probeRadius = 0.3f;
            camCol.buffer = 0.25f;
            camCol.minDistance = 0.6f;

            root.AddComponent<NoiseEmitter>();
            var thrower = root.AddComponent<PlayerThrower>();
            thrower.playerCamera = cam;

            var motor = root.AddComponent<PlayerMotor>();
            motor.playerMesh = mesh.transform;
            motor.cameraRig = rig.transform;
            motor.cameraPivot = pivot.transform;
            motor.playerCamera = cam;
            motor.mouseSensitivity = 350f;
            motor.minPitch = -55f;
            motor.maxPitch = 45f;

            var interactor = root.AddComponent<PlayerInteractor>();
            interactor.playerCamera = cam;
            interactor.interactRange = 3.5f;
            interactor.probeRadius = 0.35f;

            var follow = rig.AddComponent<CameraFollow>();
            follow.target = new GameObject("CameraTarget").transform;
            follow.target.SetParent(root.transform);
            follow.target.localPosition = new Vector3(0f, 1.7f, 0f);

            return root;
        }

        // ============================================================
        // DRONES
        // ============================================================

        private static List<DroneAI> PlaceDrones(Transform parent, Transform navParent)
        {
            var drones = new List<DroneAI>();

            drones.Add(MakeDrone("Drone_R2", new Vector3(0f, 0.5f, -26f), new Vector3[]
            {
                new Vector3(-12f, 0.5f, -30f),
                new Vector3(10f, 0.5f, -30f),
                new Vector3(10f, 0.5f, -22f),
                new Vector3(-12f, 0.5f, -22f),
            }, parent));

            drones.Add(MakeDrone("Drone_R4a", new Vector3(-8f, 0.5f, -6f), new Vector3[]
            {
                new Vector3(-12f, 0.5f, -8f),
                new Vector3(6f, 0.5f, -8f),
                new Vector3(6f, 0.5f, 10f),
                new Vector3(-12f, 0.5f, 10f),
            }, parent));

            drones.Add(MakeDrone("Drone_R4b", new Vector3(16f, 0.5f, -6f), new Vector3[]
            {
                new Vector3(18f, 0.5f, -8f),
                new Vector3(8f, 0.5f, -8f),
                new Vector3(8f, 0.5f, 10f),
                new Vector3(18f, 0.5f, 10f),
            }, parent));

            return drones;
        }

        private static DroneAI MakeDrone(string name, Vector3 pos, Vector3[] waypoints, Transform parent)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.position = pos;

            var body = CreatePrimitive(PrimitiveType.Cube, "Body", root.transform);
            body.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            body.transform.localScale = new Vector3(0.9f, 0.6f, 0.9f);
            SetMaterial(body, droneMat);
            Object.DestroyImmediate(body.GetComponent<Collider>());

            var top = CreatePrimitive(PrimitiveType.Sphere, "Top", body.transform);
            top.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            top.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);
            SetMaterial(top, droneMat);
            Object.DestroyImmediate(top.GetComponent<Collider>());

            var eye = CreatePrimitive(PrimitiveType.Sphere, "Eye", top.transform);
            eye.transform.localPosition = new Vector3(0f, 0f, 0.45f);
            eye.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
            var eyeMat = MakeMat("Mat_DroneEye", Hex("#FF3333"), 0f, 0.9f, Hex("#FF3333"), 2f);
            SetMaterial(eye, eyeMat);
            Object.DestroyImmediate(eye.GetComponent<Collider>());

            var col = root.AddComponent<CapsuleCollider>();
            col.height = 1.4f;
            col.radius = 0.45f;
            col.center = new Vector3(0f, 0.7f, 0f);

            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.4f;
            agent.height = 1.4f;
            agent.speed = 3f;
            agent.acceleration = 12f;
            agent.angularSpeed = 360f;
            agent.stoppingDistance = 0.3f;

            var ai = root.AddComponent<DroneAI>();
            ai.bodyRenderer = body.GetComponent<Renderer>();
            ai.baseHearingRange = 26f;
            ai.darkHearingRange = 14f;
            ai.alertDecayRate = 5f;
            ai.alertFromNoiseScale = 2.8f;
            ai.catchDistance = 1.8f;

            var pathGO = new GameObject("Path");
            pathGO.transform.SetParent(root.transform.parent);
            pathGO.transform.position = pos;
            var path = pathGO.AddComponent<DronePatrolPath>();

            var wpTransforms = new Transform[waypoints.Length];
            for (int i = 0; i < waypoints.Length; i++)
            {
                var wp = new GameObject("WP_" + i);
                wp.transform.SetParent(pathGO.transform);
                wp.transform.position = waypoints[i];
                wpTransforms[i] = wp.transform;
            }
            path.waypoints = wpTransforms;
            ai.patrolPath = path;

            return ai;
        }

        // ============================================================
        // MANAGERS
        // ============================================================

        private static void SetupManagers(Transform parent, ControlNode controlNode)
        {
            var gm = new GameObject("GameManager");
            var gmc = gm.AddComponent<GameManager>();

            var ns = new GameObject("NoiseSystem");
            ns.AddComponent<NoiseSystem>();

            var sm = new GameObject("StationSystemManager");
            sm.transform.SetParent(parent);
            sm.AddComponent<StationSystemManager>();

            var gs = new GameObject("GameSounds");
            gs.transform.SetParent(parent);
            gs.AddComponent<GameSounds>();

            var bootstrap = gm.AddComponent<GameManagerBootstrap>();
            bootstrap.controlNode = controlNode;
        }

        // ============================================================
        // UI
        // ============================================================

        private static GameHUD SetupUI(Transform parent)
        {
            var canvasGO = new GameObject("HUD_Canvas");
            canvasGO.transform.SetParent(parent);
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var hud = canvasGO.AddComponent<GameHUD>();

            (hud.alertSlider, hud.alertFill, hud.alertLabel) = CreateAlertBar(canvasGO.transform, font);
            hud.nodesText = CreateCornerText(canvasGO.transform, font, "NODES: 0/2", TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(30f, -30f));
            hud.systemsText = CreateCornerText(canvasGO.transform, font, "SYSTEMS: 0/2", TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(-30f, -30f));
            hud.interactHint = CreateCenteredHint(canvasGO.transform, font);
            hud.noiseIndicator = CreateNoiseIndicator(canvasGO.transform, font);
            hud.decoyTimer = CreateDecoyTimer(canvasGO.transform, font);

            hud.missionCompletePanel = CreateEndPanel(canvasGO.transform, font, "MISSION COMPLETE", new Color(0.2f, 1f, 0.3f));
            hud.gameOverPanel = CreateEndPanel(canvasGO.transform, font, "DETECTED", new Color(1f, 0.2f, 0.2f));

            CreateTerminalUI(canvasGO.transform, font);

            return hud;
        }

        private static (Slider, Image, Text) CreateAlertBar(Transform parent, Font font)
        {
            var sliderGO = new GameObject("AlertBar");
            sliderGO.transform.SetParent(parent, false);
            var rt = sliderGO.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -30f);
            rt.sizeDelta = new Vector2(500f, 50f);

            var bgImg = sliderGO.AddComponent<Image>();
            bgImg.color = new Color(0f, 0f, 0f, 0.6f);

            var slider = sliderGO.AddComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.minValue = 0f;
            slider.maxValue = 1f;

            var fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sliderGO.transform, false);
            var faRT = fillArea.AddComponent<RectTransform>();
            faRT.anchorMin = new Vector2(0f, 0f);
            faRT.anchorMax = new Vector2(1f, 1f);
            faRT.offsetMin = new Vector2(4f, 4f);
            faRT.offsetMax = new Vector2(-4f, -4f);

            var fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var fRT = fill.AddComponent<RectTransform>();
            fRT.anchorMin = Vector2.zero;
            fRT.anchorMax = Vector2.one;
            fRT.offsetMin = Vector2.zero;
            fRT.offsetMax = Vector2.zero;
            var fImg = fill.AddComponent<Image>();
            fImg.color = new Color(0.2f, 1f, 0.2f);

            slider.fillRect = fRT;

            var labelGO = new GameObject("Label");
            labelGO.transform.SetParent(sliderGO.transform, false);
            var lRT = labelGO.AddComponent<RectTransform>();
            lRT.anchorMin = Vector2.zero; lRT.anchorMax = Vector2.one;
            lRT.offsetMin = Vector2.zero; lRT.offsetMax = Vector2.zero;
            var txt = labelGO.AddComponent<Text>();
            txt.font = font;
            txt.text = "THREAT LEVEL: 0%";
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.fontSize = 22;
            txt.fontStyle = FontStyle.Bold;

            return (slider, fImg, txt);
        }

        private static Text CreateCornerText(Transform parent, Font font, string text, TextAnchor anchor, Vector2 anchorPos, Vector2 pos)
        {
            var go = new GameObject("CornerText_" + text);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorPos;
            rt.anchorMax = anchorPos;
            rt.pivot = anchorPos;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(400f, 50f);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = 26;
            t.fontStyle = FontStyle.Bold;
            t.text = text;
            t.color = Color.white;
            t.alignment = anchor;
            return t;
        }

        private static Text CreateCenteredHint(Transform parent, Font font)
        {
            var go = new GameObject("InteractHint");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -80f);
            rt.sizeDelta = new Vector2(600f, 50f);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = 26;
            t.fontStyle = FontStyle.Bold;
            t.text = "";
            t.color = new Color(1f, 1f, 1f, 0f);
            t.alignment = TextAnchor.MiddleCenter;
            return t;
        }

        private static Text CreateNoiseIndicator(Transform parent, Font font)
        {
            var go = new GameObject("NoiseIndicator");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 40f);
            rt.sizeDelta = new Vector2(500f, 40f);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = 24;
            t.fontStyle = FontStyle.Bold;
            t.text = "SILENT";
            t.color = new Color(0.4f, 1f, 0.4f);
            t.alignment = TextAnchor.MiddleCenter;
            return t;
        }

        private static Text CreateDecoyTimer(Transform parent, Font font)
        {
            var go = new GameObject("DecoyTimer");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 90f);
            rt.sizeDelta = new Vector2(500f, 40f);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = 26;
            t.fontStyle = FontStyle.Bold;
            t.text = "";
            t.color = new Color(1f, 0.5f, 0.15f);
            t.alignment = TextAnchor.MiddleCenter;
            go.SetActive(false);
            return t;
        }

        private static GameObject CreateEndPanel(Transform parent, Font font, string title, Color titleColor)
        {
            var panel = new GameObject("EndPanel_" + title);
            panel.transform.SetParent(parent, false);
            var rt = panel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = panel.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.75f);

            var titleGO = new GameObject("Title");
            titleGO.transform.SetParent(panel.transform, false);
            var trt = titleGO.AddComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.5f, 0.5f);
            trt.anchorMax = new Vector2(0.5f, 0.5f);
            trt.pivot = new Vector2(0.5f, 0.5f);
            trt.anchoredPosition = new Vector2(0f, 80f);
            trt.sizeDelta = new Vector2(900f, 120f);
            var ttxt = titleGO.AddComponent<Text>();
            ttxt.font = font;
            ttxt.fontSize = 80;
            ttxt.fontStyle = FontStyle.Bold;
            ttxt.text = title;
            ttxt.alignment = TextAnchor.MiddleCenter;
            ttxt.color = titleColor;

            var buttonGO = new GameObject("RestartButton");
            buttonGO.transform.SetParent(panel.transform, false);
            var brt = buttonGO.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 0.5f);
            brt.anchorMax = new Vector2(0.5f, 0.5f);
            brt.pivot = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = new Vector2(0f, -50f);
            brt.sizeDelta = new Vector2(260f, 60f);
            var bimg = buttonGO.AddComponent<Image>();
            bimg.color = new Color(0.15f, 0.15f, 0.3f, 1f);
            var btn = buttonGO.AddComponent<Button>();

            var btnTxt = new GameObject("Text");
            btnTxt.transform.SetParent(buttonGO.transform, false);
            var btrt = btnTxt.AddComponent<RectTransform>();
            btrt.anchorMin = Vector2.zero; btrt.anchorMax = Vector2.one;
            btrt.offsetMin = Vector2.zero; btrt.offsetMax = Vector2.zero;
            var bt = btnTxt.AddComponent<Text>();
            bt.font = font;
            bt.fontSize = 32;
            bt.fontStyle = FontStyle.Bold;
            bt.text = "RESTART";
            bt.alignment = TextAnchor.MiddleCenter;
            bt.color = Color.white;

            var hookup = panel.AddComponent<RestartButtonHookup>();
            hookup.button = btn;

            panel.SetActive(false);
            return panel;
        }

        private static void CreateTerminalUI(Transform parent, Font font)
        {
            var panel = new GameObject("TerminalPanel");
            panel.transform.SetParent(parent, false);
            var rt = panel.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(520f, 420f);
            var img = panel.AddComponent<Image>();
            img.color = new Color(0f, 0.05f, 0.1f, 0.95f);

            var ui = parent.gameObject.AddComponent<TerminalUI>();
            ui.panel = panel;

            var titleGO = new GameObject("Title");
            titleGO.transform.SetParent(panel.transform, false);
            var trt = titleGO.AddComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -10f);
            trt.sizeDelta = new Vector2(0f, 50f);
            var t = titleGO.AddComponent<Text>();
            t.font = font;
            t.fontSize = 32;
            t.fontStyle = FontStyle.Bold;
            t.text = "STATION TERMINAL";
            t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(0f, 1f, 1f);
            ui.titleText = t;

            ui.deployTrapButton = MakeTerminalButton(panel.transform, font, "DEPLOY TRAP", new Vector2(0f, 80f));
            ui.activateDecoyButton = MakeTerminalButton(panel.transform, font, "ACTIVATE DECOY", new Vector2(0f, 10f));
            ui.unlockButton = MakeTerminalButton(panel.transform, font, "UNLOCK DOOR", new Vector2(0f, -60f));
            ui.closeButton = MakeTerminalButton(panel.transform, font, "CLOSE", new Vector2(0f, -130f));

            panel.SetActive(false);
        }

        private static Button MakeTerminalButton(Transform parent, Font font, string label, Vector2 pos)
        {
            var go = new GameObject("Btn_" + label);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(380f, 50f);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.05f, 0.2f, 0.25f);
            var btn = go.AddComponent<Button>();

            var txt = new GameObject("Text");
            txt.transform.SetParent(go.transform, false);
            var trt = txt.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            var t = txt.AddComponent<Text>();
            t.font = font;
            t.fontSize = 24;
            t.fontStyle = FontStyle.Bold;
            t.text = label;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(0.2f, 1f, 1f);

            return btn;
        }

        // ============================================================
        // FINAL WIRING
        // ============================================================

        private static void ConfigureSpawnReferences(GameObject player, GameHUD hud)
        {
            hud.RefreshReferences();
        }

        // ============================================================
        // HELPERS
        // ============================================================

        private static GameObject CreatePrimitive(PrimitiveType type, string name, Transform parent)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent);
            return go;
        }

        private static void SetMaterial(GameObject go, Material mat)
        {
            if (go == null || mat == null) return;
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }
    }
}
#endif
