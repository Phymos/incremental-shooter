// ─────────────────────────────────────────────────────────────────────────────
// SceneSetupBuilder.cs  –  IGTAP Speedrun Arena & Klon Sistemi Kurulumu
// ─────────────────────────────────────────────────────────────────────────────
// Menü: Tools → Incremental Shooter → Build IGTAP Speedrun Arena
// Parkur, hedef dronelar, holografik klon oynatıcı, dükkan terminali ve
// gelişmiş HUD arayüzünü tek tıkla kurar.
// ─────────────────────────────────────────────────────────────────────────────

#if UNITY_EDITOR
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using IncrementalShooter.Data;
using IncrementalShooter.Core;
using IncrementalShooter.Combat;
using IncrementalShooter.Juice;
using IncrementalShooter.Persistence;
using IncrementalShooter.Player;
using IncrementalShooter.Speedrun;
using IncrementalShooter.UI;

namespace IncrementalShooter.Editor
{
    [InitializeOnLoad]
    public static class SceneSetupBuilder
    {
        static SceneSetupBuilder()
        {
            EditorApplication.delayCall += () =>
            {
                if (!EditorPrefs.GetBool("IGTAP_Scene_Built_v2", false))
                {
                    EditorPrefs.SetBool("IGTAP_Scene_Built_v2", true);
                    BuildPlaytestScene();
                }
            };
        }

        [MenuItem("Tools/Incremental Shooter/Build IGTAP Speedrun Arena", false, 1)]
        public static void BuildPlaytestScene()
        {
            // 1. Denge Asset'i
            GameBalanceData balanceData = EnsureBalanceData();

            // 2. Yeni temiz bir sahne oluştur
            var newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 3. Materyaller
            Material matGround = CreateMaterial("Mat_ArenaFloor", new Color(0.12f, 0.14f, 0.17f), 0.7f);
            Material matPlatform = CreateMaterial("Mat_Platform", new Color(0.20f, 0.24f, 0.28f), 0.6f);
            Material matWall = CreateMaterial("Mat_ArenaWall", new Color(0.15f, 0.18f, 0.22f), 0.4f);
            Material matDroneArmor = CreateMaterial("Mat_DroneArmor", new Color(0.25f, 0.28f, 0.32f), 0.8f);
            Material matDroneCore = CreateEmissionMaterial("Mat_DroneCore", new Color(1f, 0.3f, 0.1f), 3.5f);
            Material matPad = CreateEmissionMaterial("Mat_StartPad", new Color(0.1f, 0.8f, 1f), 2.5f);
            Material matGun = CreateMaterial("Mat_PlayerGun", new Color(0.15f, 0.17f, 0.20f), 0.7f);
            Material matKiosk = CreateMaterial("Mat_ShopKiosk", new Color(0.15f, 0.25f, 0.35f), 0.5f);
            Material matNeon = CreateEmissionMaterial("Mat_NeonSign", new Color(0.1f, 0.85f, 1f), 3.0f);
            Material matGhost = CreateGhostMaterial("Mat_HoloGhost", new Color(0.1f, 0.85f, 1f, 0.45f));
            Material matTracer = CreateEmissionMaterial("Mat_TracerLaser", new Color(1f, 0.85f, 0.2f), 2.0f);

            // 4. Prefablar
            LineRenderer tracerPrefab = EnsureTracerPrefab(matTracer);
            DamageTextItem textPrefab = EnsureDamageTextPrefab();
            ParticleSystem sparkPrefab = EnsureSparkPrefab();
            GhostReplayer ghostPrefab = EnsureGhostClonePrefab(matGhost, matNeon);

            // 5. Arena Mimarisi (Zemin + Duvarlar + Atlama Platformları + Işıklar)
            GameObject arenaRoot = CreateArenaArchitecture(matGround, matWall, matPlatform);

            // 6. Yöneticiler (_Managers)
            GameObject managersObj = new GameObject("_Managers");
            GameManager gm = managersObj.AddComponent<GameManager>();
            managersObj.AddComponent<UpgradeManager>();
            managersObj.AddComponent<PrestigeManager>();
            managersObj.AddComponent<SaveManager>();

            SerializedObject gmSo = new SerializedObject(gm);
            gmSo.FindProperty("_balanceData").objectReferenceValue = balanceData;
            gmSo.ApplyModifiedProperties();

            // 7. VFX Havuzları
            CreateVfxPools(textPrefab, sparkPrefab);

            // 8. Başlangıç Platformu (Start Pad)
            GameObject startPadObj = CreateStartPad(matPad, new Vector3(0f, 0.05f, -14f));

            // 9. Hedef Dronelar (Parkur Hedefleri)
            List<SpeedrunTarget> targets = CreateArenaTargets(arenaRoot.transform, matDroneArmor, matDroneCore);

            // 10. Fiziksel Geliştirme Kiosku (Seyir Balkonunda)
            GameObject kioskObj = CreateShopKiosk(matKiosk, matNeon, new Vector3(-8.5f, 0f, -13f));

            // 11. FPS Oyuncu Karakteri
            GameObject playerObj = CreateFPSPlayer(matGun, tracerPrefab, new Vector3(0f, 1.05f, -14f));

            // 12. Parkur Yöneticisi (SpeedrunRoomController)
            GameObject roomObj = new GameObject("_SpeedrunRoomController");
            SpeedrunRoomController roomCtrl = roomObj.AddComponent<SpeedrunRoomController>();
            SerializedObject roomSo = new SerializedObject(roomCtrl);
            roomSo.FindProperty("_startSpawnPoint").objectReferenceValue = startPadObj.transform;
            roomSo.FindProperty("_ghostPrefab").objectReferenceValue = ghostPrefab;

            SerializedProperty targetsProp = roomSo.FindProperty("_targets");
            targetsProp.arraySize = targets.Count;
            for (int i = 0; i < targets.Count; i++)
            {
                targetsProp.GetArrayElementAtIndex(i).objectReferenceValue = targets[i];
            }
            roomSo.ApplyModifiedProperties();

            // 13. UI Canvas (HUD, Live Timer, Dükkan)
            CreateHUDAndShopCanvas(kioskObj.GetComponent<ShopTerminal>(), roomCtrl);

            // 14. Sahneyi Kaydet
            string scenePath = "Assets/Scenes/IncrementalArena.unity";
            EditorSceneManager.SaveScene(newScene, scenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            UnityEngine.Debug.Log($"<color=green><b>[SceneSetupBuilder]</b> IGTAP Speedrun Arenası ve Klon Sistemi başarıyla kuruldu: {scenePath}</color>");
        }

        private static GameBalanceData EnsureBalanceData()
        {
            string folder = "Assets/_Project/Data";
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

            string path = $"{folder}/DefaultBalance.asset";
            GameBalanceData asset = AssetDatabase.LoadAssetAtPath<GameBalanceData>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<GameBalanceData>();
                asset.baseClickDamage = 15;
                asset.clickDamagePerUpgrade = 5;
                asset.baseClickUpgradeCost = 20;
                asset.clickUpgradeCostMultiplier = 1.25;
                asset.baseGoldReward = 50;

                AssetDatabase.CreateAsset(asset, path);
                AssetDatabase.SaveAssets();
            }
            return asset;
        }

        private static Material CreateMaterial(string name, Color color, float metallic = 0.5f)
        {
            string folder = "Assets/_Project/Materials";
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

            string path = $"{folder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                mat.color = color;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.6f);
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        private static Material CreateEmissionMaterial(string name, Color emissionColor, float intensity)
        {
            string folder = "Assets/_Project/Materials";
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

            string path = $"{folder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                mat.color = emissionColor;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", emissionColor);
                mat.EnableKeyword("_EMISSION");
                Color finalEmission = emissionColor * intensity;
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", finalEmission);
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        private static Material CreateGhostMaterial(string name, Color color)
        {
            string folder = "Assets/_Project/Materials";
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

            string path = $"{folder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                mat = new Material(shader);
                mat.color = color;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        private static GameObject CreateArenaArchitecture(Material matFloor, Material matWall, Material matPlatform)
        {
            GameObject arena = new GameObject("Arena_Architecture");

            // Işıklandırma
            GameObject lightObj = new GameObject("Sun_KeyLight");
            lightObj.transform.parent = arena.transform;
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.35f;
            light.color = new Color(0.96f, 0.98f, 1f);
            lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            GameObject pLightObj = new GameObject("Center_Light");
            pLightObj.transform.parent = arena.transform;
            pLightObj.transform.position = new Vector3(0f, 6f, 0f);
            Light pLight = pLightObj.AddComponent<Light>();
            pLight.type = LightType.Point;
            pLight.range = 35f;
            pLight.intensity = 2.5f;
            pLight.color = new Color(0.2f, 0.7f, 1f);

            // Zemin (32m x 42m)
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.parent = arena.transform;
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(26f, 1f, 38f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = matFloor;

            // 4 Duvar
            CreateWall(arena.transform, "Wall_North", new Vector3(0f, 4f, 19f), new Vector3(26f, 8f, 1f), matWall);
            CreateWall(arena.transform, "Wall_South", new Vector3(0f, 4f, -19f), new Vector3(26f, 8f, 1f), matWall);
            CreateWall(arena.transform, "Wall_East", new Vector3(13f, 4f, 0f), new Vector3(1f, 8f, 38f), matWall);
            CreateWall(arena.transform, "Wall_West", new Vector3(-13f, 4f, 0f), new Vector3(1f, 8f, 38f), matWall);

            // Parkur Atlama Platformları & Engeller
            // Platform 1 (Sol basamak)
            CreatePlatform(arena.transform, "Platform_Step_1", new Vector3(-6f, 1.0f, -6f), new Vector3(5f, 2.0f, 4f), matPlatform);
            // Platform 2 (Orta yüksek köprü)
            CreatePlatform(arena.transform, "Platform_Bridge_Mid", new Vector3(0f, 2.2f, 2f), new Vector3(8f, 0.6f, 5f), matPlatform);
            // Platform 3 (Sağ kule - Çift zıplamayla veya rampadan çıkış)
            CreatePlatform(arena.transform, "Platform_Tower_High", new Vector3(6f, 3.2f, 10f), new Vector3(5f, 0.6f, 5f), matPlatform);

            // Sütunlar (Siperler)
            CreatePlatform(arena.transform, "Pillar_Left", new Vector3(-7f, 3f, 4f), new Vector3(2f, 6f, 2f), matWall);
            CreatePlatform(arena.transform, "Pillar_Right", new Vector3(7f, 3f, -4f), new Vector3(2f, 6f, 2f), matWall);

            return arena;
        }

        private static void CreatePlatform(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            GameObject plat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plat.name = name;
            plat.transform.parent = parent;
            plat.transform.position = pos;
            plat.transform.localScale = size;
            plat.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void CreateWall(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.parent = parent;
            wall.transform.position = pos;
            wall.transform.localScale = size;
            wall.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static GameObject CreateStartPad(Material matPad, Vector3 position)
        {
            GameObject pad = new GameObject("Start_Run_Pad");
            pad.transform.position = position;

            GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylinder.name = "Pad_Mesh";
            cylinder.transform.parent = pad.transform;
            cylinder.transform.localPosition = Vector3.zero;
            cylinder.transform.localScale = new Vector3(3.2f, 0.08f, 3.2f);
            cylinder.GetComponent<MeshRenderer>().sharedMaterial = matPad;

            // Trigger alanı
            BoxCollider col = pad.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(3.4f, 2f, 3.4f);
            col.center = new Vector3(0f, 1f, 0f);

            return pad;
        }

        private static List<SpeedrunTarget> CreateArenaTargets(Transform parent, Material matArmor, Material matCore)
        {
            var targets = new List<SpeedrunTarget>();

            // Drone 1: Girişe yakın zemin hedefi (Hızlı başlangıç vuruşu)
            targets.Add(CreateTargetDrone(parent, "Target_Drone_1", new Vector3(-4f, 1.8f, -9f), 20.0, false, matArmor, matCore));

            // Drone 2: Havada süzülen dikey bobbing hedef
            targets.Add(CreateTargetDrone(parent, "Target_Drone_2", new Vector3(5f, 2.8f, -4f), 20.0, true, matArmor, matCore));

            // Drone 3: Orta köprünün üstünde duran hedef
            targets.Add(CreateTargetDrone(parent, "Target_Drone_3", new Vector3(0f, 3.8f, 2f), 25.0, false, matArmor, matCore));

            // Drone 4: Sütun arkasında devriye gezen hedef
            targets.Add(CreateTargetDrone(parent, "Target_Drone_4", new Vector3(-6f, 2.5f, 10f), 20.0, false, matArmor, matCore, true));

            // Drone 5: En arkada yüksek kule üstündeki final hedefi (Zıplayarak vurmaya uygun)
            targets.Add(CreateTargetDrone(parent, "Target_Drone_5", new Vector3(6f, 4.8f, 10f), 30.0, true, matArmor, matCore));

            return targets;
        }

        private static SpeedrunTarget CreateTargetDrone(Transform parent, string name, Vector3 pos, double health, bool floating, Material matArmor, Material matCore, bool patrolling = false)
        {
            GameObject drone = new GameObject(name);
            drone.transform.parent = parent;
            drone.transform.position = pos;

            // Dış Zırh Küresi
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "Drone_Body";
            body.transform.parent = drone.transform;
            body.transform.localPosition = Vector3.zero;
            body.transform.localScale = new Vector3(1.1f, 1.1f, 1.1f);
            body.GetComponent<MeshRenderer>().sharedMaterial = matArmor;

            // Parlayan Çekirdek (Kritik Nokta / Zayıf Nokta)
            GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eye.name = "Core_Eye_Weakspot";
            eye.transform.parent = drone.transform;
            eye.transform.localPosition = new Vector3(0f, 0f, 0.45f);
            eye.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
            eye.GetComponent<MeshRenderer>().sharedMaterial = matCore;

            Weakspot ws = eye.AddComponent<Weakspot>();
            SerializedObject wsSo = new SerializedObject(ws);
            wsSo.FindProperty("_damageMultiplier").floatValue = 2.5f;
            wsSo.ApplyModifiedProperties();

            SphereCollider col = drone.AddComponent<SphereCollider>();
            col.radius = 0.65f;

            SpeedrunTarget targetComp = drone.AddComponent<SpeedrunTarget>();
            SerializedObject so = new SerializedObject(targetComp);
            so.FindProperty("_maxHealth").doubleValue = health;
            so.FindProperty("_isFloating").boolValue = floating;
            so.FindProperty("_isPatrolling").boolValue = patrolling;
            so.FindProperty("_patrolOffset").vector3Value = new Vector3(2.5f, 0f, 0f);
            so.FindProperty("_patrolSpeed").floatValue = 2.0f;
            so.FindProperty("_meshRenderer").objectReferenceValue = body.GetComponent<MeshRenderer>();
            so.FindProperty("_targetCollider").objectReferenceValue = col;
            so.ApplyModifiedProperties();

            return targetComp;
        }

        private static GameObject CreateShopKiosk(Material matKiosk, Material matNeon, Vector3 position)
        {
            GameObject kiosk = new GameObject("Shop_Kiosk_Terminal");
            kiosk.transform.position = position;
            kiosk.transform.rotation = Quaternion.Euler(0f, 110f, 0f);

            GameObject desk = GameObject.CreatePrimitive(PrimitiveType.Cube);
            desk.name = "Desk_Mesh";
            desk.transform.parent = kiosk.transform;
            desk.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            desk.transform.localScale = new Vector3(2.4f, 1.1f, 1.2f);
            desk.GetComponent<MeshRenderer>().sharedMaterial = matKiosk;

            GameObject screen = GameObject.CreatePrimitive(PrimitiveType.Cube);
            screen.name = "Screen_Mesh";
            screen.transform.parent = kiosk.transform;
            screen.transform.localPosition = new Vector3(0f, 1.35f, 0.2f);
            screen.transform.localScale = new Vector3(1.6f, 0.9f, 0.15f);
            screen.transform.localRotation = Quaternion.Euler(-15f, 0f, 0f);
            screen.GetComponent<MeshRenderer>().sharedMaterial = matNeon;

            GameObject kLightObj = new GameObject("Kiosk_Light");
            kLightObj.transform.parent = kiosk.transform;
            kLightObj.transform.localPosition = new Vector3(0f, 2f, 0f);
            Light kl = kLightObj.AddComponent<Light>();
            kl.type = LightType.Point;
            kl.color = new Color(0.2f, 0.8f, 1f);
            kl.intensity = 2f;
            kl.range = 6f;

            SphereCollider trigger = kiosk.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 2.8f;
            trigger.center = new Vector3(0f, 1f, 0f);

            kiosk.AddComponent<ShopTerminal>();
            return kiosk;
        }

        private static GameObject CreateFPSPlayer(Material matWeapon, LineRenderer tracerPrefab, Vector3 spawnPos)
        {
            GameObject player = new GameObject("FPS_Player");
            player.tag = "Player";
            player.transform.position = spawnPos;

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.9f;
            cc.radius = 0.45f;
            cc.center = new Vector3(0f, 0.95f, 0f);

            GameObject camObj = new GameObject("Player_Camera");
            camObj.tag = "MainCamera";
            camObj.transform.parent = player.transform;
            camObj.transform.localPosition = new Vector3(0f, 1.65f, 0f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.08f, 0.10f);

            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<CameraShake>();

            FirstPersonController fpc = player.AddComponent<FirstPersonController>();
            SerializedObject fpcSo = new SerializedObject(fpc);
            fpcSo.FindProperty("_cameraHolder").objectReferenceValue = camObj.transform;
            fpcSo.ApplyModifiedProperties();

            // Ghost Recorder (Oyuncu koşu kaydedicisi)
            player.AddComponent<GhostRecorder>();

            // Silah
            GameObject gun = new GameObject("Player_Weapon");
            gun.transform.parent = camObj.transform;
            gun.transform.localPosition = new Vector3(0.35f, -0.28f, 0.65f);

            GameObject gunMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gunMesh.name = "Gun_Mesh";
            gunMesh.transform.parent = gun.transform;
            gunMesh.transform.localPosition = Vector3.zero;
            gunMesh.transform.localScale = new Vector3(0.12f, 0.14f, 0.55f);
            UnityEngine.Object.DestroyImmediate(gunMesh.GetComponent<Collider>());
            gunMesh.GetComponent<MeshRenderer>().sharedMaterial = matWeapon;

            GameObject muzzle = new GameObject("MuzzlePoint");
            muzzle.transform.parent = gun.transform;
            muzzle.transform.localPosition = new Vector3(0f, 0f, 0.35f);

            Light muzzleLight = muzzle.AddComponent<Light>();
            muzzleLight.type = LightType.Point;
            muzzleLight.intensity = 2.5f;
            muzzleLight.range = 3.5f;
            muzzleLight.color = new Color(1f, 0.85f, 0.3f);
            muzzleLight.enabled = false;

            PlayerWeapon pw = gun.AddComponent<PlayerWeapon>();
            SerializedObject pwSo = new SerializedObject(pw);
            pwSo.FindProperty("_muzzlePoint").objectReferenceValue = muzzle.transform;
            pwSo.FindProperty("_muzzleLight").objectReferenceValue = muzzleLight;
            pwSo.FindProperty("_tracerPrefab").objectReferenceValue = tracerPrefab;
            pwSo.FindProperty("_autoFire").boolValue = true;
            pwSo.FindProperty("_useScreenCenter").boolValue = true;
            pwSo.ApplyModifiedProperties();

            return player;
        }

        private static GhostReplayer EnsureGhostClonePrefab(Material matGhost, Material matNeon)
        {
            string folder = "Assets/_Project/Prefabs";
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

            string path = $"{folder}/HoloGhostClone.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing.GetComponent<GhostReplayer>();

            GameObject root = new GameObject("HoloGhostClone");

            // Kapsül gövde
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Ghost_Body";
            body.transform.parent = root.transform;
            body.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());
            body.GetComponent<MeshRenderer>().sharedMaterial = matGhost;

            // Parlayan Vizör
            GameObject visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visor.name = "Ghost_Visor";
            visor.transform.parent = body.transform;
            visor.transform.localPosition = new Vector3(0f, 0.4f, 0.35f);
            visor.transform.localScale = new Vector3(0.5f, 0.2f, 0.3f);
            UnityEngine.Object.DestroyImmediate(visor.GetComponent<Collider>());
            visor.GetComponent<MeshRenderer>().sharedMaterial = matNeon;

            // Mermi İzi (Laser LineRenderer)
            GameObject laserObj = new GameObject("Ghost_Laser");
            laserObj.transform.parent = root.transform;
            LineRenderer lr = laserObj.AddComponent<LineRenderer>();
            lr.startWidth = 0.04f;
            lr.endWidth = 0.02f;
            lr.material = matNeon;
            lr.startColor = new Color(0.1f, 0.85f, 1f, 0.9f);
            lr.endColor = new Color(0.1f, 0.85f, 1f, 0.2f);
            lr.enabled = false;

            // Trail Renderer (Hologram hareket izi)
            TrailRenderer tr = root.AddComponent<TrailRenderer>();
            tr.time = 0.35f;
            tr.startWidth = 0.45f;
            tr.endWidth = 0.05f;
            tr.material = matGhost;
            tr.startColor = new Color(0.1f, 0.85f, 1f, 0.5f);
            tr.endColor = new Color(0.1f, 0.85f, 1f, 0f);

            GhostReplayer replayer = root.AddComponent<GhostReplayer>();
            SerializedObject rSo = new SerializedObject(replayer);
            rSo.FindProperty("_visualModel").objectReferenceValue = body.transform;
            rSo.FindProperty("_ghostVisor").objectReferenceValue = visor.transform;
            rSo.FindProperty("_laserTracer").objectReferenceValue = lr;
            rSo.FindProperty("_trailRenderer").objectReferenceValue = tr;
            rSo.ApplyModifiedProperties();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab.GetComponent<GhostReplayer>();
        }

        private static LineRenderer EnsureTracerPrefab(Material matTracer)
        {
            string folder = "Assets/_Project/Prefabs";
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

            string path = $"{folder}/BulletTracer.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing.GetComponent<LineRenderer>();

            GameObject go = new GameObject("BulletTracer");
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.startWidth = 0.04f;
            lr.endWidth = 0.02f;
            lr.material = matTracer;
            lr.startColor = new Color(1f, 0.9f, 0.4f, 0.85f);
            lr.endColor = new Color(1f, 0.5f, 0.1f, 0.2f);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<LineRenderer>();
        }

        private static DamageTextItem EnsureDamageTextPrefab()
        {
            string folder = "Assets/_Project/Prefabs";
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

            string path = $"{folder}/DamageTextItem.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing.GetComponent<DamageTextItem>();

            GameObject go = new GameObject("DamageTextItem");
            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            tmp.fontSize = 4.5f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;

            DamageTextItem item = go.AddComponent<DamageTextItem>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<DamageTextItem>();
        }

        private static ParticleSystem EnsureSparkPrefab()
        {
            string folder = "Assets/_Project/Prefabs";
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

            string path = $"{folder}/HitSparks.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing.GetComponent<ParticleSystem>();

            GameObject go = new GameObject("HitSparks");
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.35f;
            main.startLifetime = 0.25f;
            main.startSpeed = 6f;
            main.startSize = 0.08f;
            main.startColor = new Color(1f, 0.8f, 0.2f);
            main.loop = false;
            main.playOnAwake = false;

            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 15) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 25f;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<ParticleSystem>();
        }

        private static void CreateVfxPools(DamageTextItem textPrefab, ParticleSystem sparkPrefab)
        {
            GameObject vfxObj = new GameObject("_VFX_Managers");

            DamageTextPool textPool = vfxObj.AddComponent<DamageTextPool>();
            SerializedObject tpSo = new SerializedObject(textPool);
            tpSo.FindProperty("_textPrefab").objectReferenceValue = textPrefab;
            tpSo.ApplyModifiedProperties();

            ImpactFXPool impactPool = vfxObj.AddComponent<ImpactFXPool>();
            SerializedObject ipSo = new SerializedObject(impactPool);
            ipSo.FindProperty("_sparkPrefab").objectReferenceValue = sparkPrefab;
            ipSo.ApplyModifiedProperties();
        }

        private static void CreateHUDAndShopCanvas(ShopTerminal shopTerminal, SpeedrunRoomController roomCtrl)
        {
            if (UnityEngine.Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
            }

            GameObject canvasObj = new GameObject("HUD_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            InGameHUD hud = canvasObj.AddComponent<InGameHUD>();
            SerializedObject hudSo = new SerializedObject(hud);

            // Crosshair
            GameObject crosshairObj = new GameObject("Crosshair");
            crosshairObj.transform.parent = canvasObj.transform;
            RectTransform chRect = crosshairObj.AddComponent<RectTransform>();
            chRect.anchoredPosition = Vector2.zero;
            chRect.sizeDelta = new Vector2(8f, 8f);
            Image chImg = crosshairObj.AddComponent<Image>();
            chImg.color = new Color(1f, 1f, 1f, 0.75f);

            // 1. Üst Bilgi Barı (Altın, Rekor, Klonlar)
            GameObject topPanel = CreateUIPanel(canvasObj.transform, "TopPanel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -45f), new Vector2(750f, 75f));
            TMP_Text goldText = CreateUIText(topPanel.transform, "GoldText", "GOLD: 0", 24f, TextAlignmentOptions.Center, new Vector2(0f, 14f), new Vector2(400f, 30f));
            goldText.fontStyle = FontStyles.Bold;
            TMP_Text bestTimeText = CreateUIText(topPanel.transform, "BestTimeText", "REKOR: Yok", 18f, TextAlignmentOptions.Left, new Vector2(-180f, -14f), new Vector2(300f, 25f));
            TMP_Text clonesInfoText = CreateUIText(topPanel.transform, "ClonesInfoText", "KLONLAR: 1 (Rekor Yok)", 18f, TextAlignmentOptions.Right, new Vector2(180f, -14f), new Vector2(320f, 25f));

            // 2. Canlı Koşu Ekranı (Live Speedrun Panel)
            GameObject livePanel = CreateUIPanel(canvasObj.transform, "LiveSpeedrunPanel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -125f), new Vector2(380f, 70f));
            TMP_Text liveTimer = CreateUIText(livePanel.transform, "LiveTimerText", "00.00s", 32f, TextAlignmentOptions.Center, new Vector2(0f, 10f), new Vector2(300f, 38f));
            liveTimer.fontStyle = FontStyles.Bold;
            liveTimer.color = new Color(0.2f, 1f, 0.4f);
            TMP_Text remTargets = CreateUIText(livePanel.transform, "RemainingTargetsText", "HEDEFLER: 0 / 5", 18f, TextAlignmentOptions.Center, new Vector2(0f, -16f), new Vector2(300f, 25f));
            livePanel.SetActive(false);

            // 3. İpuçları
            TMP_Text promptText = CreateUIText(canvasObj.transform, "PromptText", "[E] Geliştirme Dükkanı", 26f, TextAlignmentOptions.Center, new Vector2(0f, -180f), new Vector2(500f, 40f));
            promptText.color = new Color(0.3f, 1f, 0.5f);
            promptText.gameObject.SetActive(false);

            TMP_Text speedrunPrompt = CreateUIText(canvasObj.transform, "SpeedrunPrompt", "[R] KOŞU BAŞLAT / SIFIRLA", 20f, TextAlignmentOptions.Center, new Vector2(0f, -220f), new Vector2(500f, 35f));
            speedrunPrompt.color = new Color(1f, 0.85f, 0.2f, 0.85f);

            // 4. Sol Alt İstatistik
            GameObject statsPanel = CreateUIPanel(canvasObj.transform, "StatsPanel", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(160f, 75f), new Vector2(280f, 110f));
            TMP_Text clickDamageText = CreateUIText(statsPanel.transform, "ClickDmgText", "Silah Hasarı: 15", 18f, TextAlignmentOptions.Left, new Vector2(0f, 15f), new Vector2(260f, 25f));
            TMP_Text prestigeText = CreateUIText(statsPanel.transform, "PrestigeText", "Prestige #0 (x1.00)", 16f, TextAlignmentOptions.Left, new Vector2(0f, -15f), new Vector2(260f, 25f));

            // 5. Geliştirme Dükkanı Paneli (Shop Panel)
            GameObject shopPanel = CreateUIPanel(canvasObj.transform, "Shop_ModalPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 660f));
            CreateUIText(shopPanel.transform, "ShopHeader", "HIZ & KLON GELİŞTİRME TERMİNALİ", 24f, TextAlignmentOptions.Center, new Vector2(0f, 290f), new Vector2(490f, 40f));

            var (btnClick, txtClick) = CreateUIButton(shopPanel.transform, "Btn_ClickUpgrade", "Silahı Güçlendir", new Vector2(0f, 210f), new Vector2(460f, 65f), new Color(0.18f, 0.45f, 0.75f));
            var (btnClone, txtClone) = CreateUIButton(shopPanel.transform, "Btn_BuyClone", "Yeni Klon Satın Al", new Vector2(0f, 135f), new Vector2(460f, 65f), new Color(0.15f, 0.65f, 0.65f));
            var (btnSpeed, txtSpeed) = CreateUIButton(shopPanel.transform, "Btn_UpgradeSpeed", "Koşu Hızını Yükselt", new Vector2(0f, 60f), new Vector2(460f, 65f), new Color(0.2f, 0.6f, 0.35f));
            var (btnDJ, txtDJ) = CreateUIButton(shopPanel.transform, "Btn_DoubleJump", "Çift Zıplama Kilidini Aç", new Vector2(0f, -15f), new Vector2(460f, 65f), new Color(0.6f, 0.45f, 0.2f));
            var (btnYield, txtYield) = CreateUIButton(shopPanel.transform, "Btn_CloneYield", "Klon Verimini Artır", new Vector2(0f, -90f), new Vector2(460f, 65f), new Color(0.5f, 0.3f, 0.7f));
            var (btnPrest, txtPrest) = CreateUIButton(shopPanel.transform, "Btn_Prestige", "PRESTIGE", new Vector2(0f, -170f), new Vector2(460f, 75f), new Color(0.75f, 0.2f, 0.2f));

            var (btnClose, _) = CreateUIButton(shopPanel.transform, "Btn_CloseShop", "[X] Kapat (E veya ESC)", new Vector2(0f, -255f), new Vector2(460f, 45f), new Color(0.35f, 0.35f, 0.4f));
            btnClose.onClick.AddListener(() => shopTerminal.CloseShop());

            shopPanel.SetActive(false);

            // Bildirim Metni
            TMP_Text notifText = CreateUIText(canvasObj.transform, "NotificationText", "", 24f, TextAlignmentOptions.Center, new Vector2(0f, -60f), new Vector2(750f, 45f));
            notifText.color = new Color(1f, 0.85f, 0.2f);
            notifText.gameObject.SetActive(false);

            // Terminal referansları
            if (shopTerminal != null)
            {
                SerializedObject stSo = new SerializedObject(shopTerminal);
                stSo.FindProperty("_shopPanel").objectReferenceValue = shopPanel;
                stSo.FindProperty("_interactionPrompt").objectReferenceValue = promptText.gameObject;
                stSo.ApplyModifiedProperties();
            }

            // InGameHUD referansları
            hudSo.FindProperty("_goldText").objectReferenceValue = goldText;
            hudSo.FindProperty("_bestTimeText").objectReferenceValue = bestTimeText;
            hudSo.FindProperty("_clonesInfoText").objectReferenceValue = clonesInfoText;
            hudSo.FindProperty("_clickDamageText").objectReferenceValue = clickDamageText;
            hudSo.FindProperty("_prestigeText").objectReferenceValue = prestigeText;

            hudSo.FindProperty("_speedrunLivePanel").objectReferenceValue = livePanel;
            hudSo.FindProperty("_liveTimerText").objectReferenceValue = liveTimer;
            hudSo.FindProperty("_remainingTargetsText").objectReferenceValue = remTargets;
            hudSo.FindProperty("_speedrunPromptText").objectReferenceValue = speedrunPrompt;

            hudSo.FindProperty("_clickUpgradeBtn").objectReferenceValue = btnClick;
            hudSo.FindProperty("_clickUpgradeText").objectReferenceValue = txtClick;

            hudSo.FindProperty("_buyCloneBtn").objectReferenceValue = btnClone;
            hudSo.FindProperty("_buyCloneText").objectReferenceValue = txtClone;

            hudSo.FindProperty("_upgradeSpeedBtn").objectReferenceValue = btnSpeed;
            hudSo.FindProperty("_upgradeSpeedText").objectReferenceValue = txtSpeed;

            hudSo.FindProperty("_doubleJumpBtn").objectReferenceValue = btnDJ;
            hudSo.FindProperty("_doubleJumpText").objectReferenceValue = txtDJ;

            hudSo.FindProperty("_cloneYieldBtn").objectReferenceValue = btnYield;
            hudSo.FindProperty("_cloneYieldText").objectReferenceValue = txtYield;

            hudSo.FindProperty("_prestigeBtn").objectReferenceValue = btnPrest;
            hudSo.FindProperty("_prestigeBtnText").objectReferenceValue = txtPrest;

            hudSo.FindProperty("_notificationText").objectReferenceValue = notifText;

            hudSo.ApplyModifiedProperties();
        }

        private static GameObject CreateUIPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            GameObject panel = new GameObject(name);
            panel.transform.parent = parent;
            RectTransform rect = panel.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            Image img = panel.AddComponent<Image>();
            img.color = new Color(0.08f, 0.1f, 0.13f, 0.92f);
            return panel;
        }

        private static TMP_Text CreateUIText(Transform parent, string name, string text, float size, TextAlignmentOptions align, Vector2 pos, Vector2 boxSize)
        {
            GameObject txtObj = new GameObject(name);
            txtObj.transform.parent = parent;
            RectTransform rect = txtObj.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = boxSize;

            TMP_Text tmp = txtObj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = Color.white;
            return tmp;
        }

        private static (Button, TMP_Text) CreateUIButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.parent = parent;
            RectTransform rect = btnObj.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            Image img = btnObj.AddComponent<Image>();
            img.color = bgColor;

            Button btn = btnObj.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = bgColor * 1.25f;
            cb.pressedColor = bgColor * 0.85f;
            cb.disabledColor = new Color(0.2f, 0.2f, 0.22f, 0.6f);
            btn.colors = cb;

            TMP_Text txt = CreateUIText(btnObj.transform, "Label", label, 17f, TextAlignmentOptions.Center, Vector2.zero, size - new Vector2(10f, 10f));
            txt.fontStyle = FontStyles.Bold;

            return (btn, txt);
        }
    }
}
#endif
