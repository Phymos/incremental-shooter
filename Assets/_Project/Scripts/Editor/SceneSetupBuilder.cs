// ─────────────────────────────────────────────────────────────────────────────
// SceneSetupBuilder.cs  –  First-Person Sandbox Arena & Dükkan Kurulumu
// ─────────────────────────────────────────────────────────────────────────────
// Menü: Tools → Incremental Shooter → Build Playtest Scene & Arena
// Odanın içinde serbestçe yürünebilen (WASD + Fare), fiziksel dükkan terminaline
// gidilebilen, taretlerin istenen yere serbestçe yerleştirilebildiği tam FPS
// inkremental oyun alanını tek tıkla kurar.
// ─────────────────────────────────────────────────────────────────────────────

#if UNITY_EDITOR
using System.IO;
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
using IncrementalShooter.UI;

namespace IncrementalShooter.Editor
{
    public static class SceneSetupBuilder
    {
        [MenuItem("Tools/Incremental Shooter/Build Playtest Scene & Arena", false, 1)]
        public static void BuildPlaytestScene()
        {
            // 1. Denge Asset'i
            GameBalanceData balanceData = EnsureBalanceData();

            // 2. Yeni temiz bir sahne oluştur
            var newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 3. Materyaller
            Material matGround = CreateMaterial("Mat_HangarFloor", new Color(0.14f, 0.16f, 0.19f), 0.6f);
            Material matWall = CreateMaterial("Mat_HangarWall", new Color(0.18f, 0.20f, 0.24f), 0.4f);
            Material matMonolith = CreateMaterial("Mat_MonolithVault", new Color(0.22f, 0.28f, 0.38f), 0.85f);
            Material matWeakspot = CreateEmissionMaterial("Mat_WeakspotCore", new Color(1f, 0.45f, 0.05f), 3.5f);
            Material matTurret = CreateMaterial("Mat_TurretArmor", new Color(0.35f, 0.42f, 0.48f), 0.5f);
            Material matWeapon = CreateMaterial("Mat_PlayerGun", new Color(0.15f, 0.17f, 0.20f), 0.7f);
            Material matKiosk = CreateMaterial("Mat_ShopKiosk", new Color(0.15f, 0.25f, 0.35f), 0.5f);
            Material matNeon = CreateEmissionMaterial("Mat_NeonSign", new Color(0.1f, 0.85f, 1f), 3.0f);
            Material matGhost = CreateGhostMaterial("Mat_TurretGhost", new Color(0.2f, 1f, 0.3f, 0.45f));

            // 4. Prefablar (Turret, Ghost, Tracer, VFX)
            LineRenderer tracerPrefab = EnsureTracerPrefab();
            TurretController turretPrefab = EnsureTurretPrefab(matTurret, tracerPrefab);
            GameObject ghostPrefab = EnsureGhostPrefab(matGhost);
            DamageTextItem textPrefab = EnsureDamageTextPrefab();
            ParticleSystem sparkPrefab = EnsureSparkPrefab();

            // 5. Hangar Odası (Zemin + 4 Duvar + Sütunlar + Işıklar)
            CreateHangarRoom(matGround, matWall);

            // 6. Yöneticiler (_Managers)
            GameObject managersObj = new GameObject("_Managers");
            GameManager gm = managersObj.AddComponent<GameManager>();
            managersObj.AddComponent<UpgradeManager>();
            managersObj.AddComponent<PrestigeManager>();
            managersObj.AddComponent<SaveManager>();

            SerializedObject gmSo = new SerializedObject(gm);
            gmSo.FindProperty("_balanceData").objectReferenceValue = balanceData;
            gmSo.ApplyModifiedProperties();

            // 7. Merkezi Monolit Hedef ve Zayıf Noktalar
            TargetCore targetCore = CreateTargetMonolith(matMonolith, matWeakspot);

            // 8. VFX Havuzları
            CreateVfxPools(textPrefab, sparkPrefab);

            // 9. Fiziksel Dükkan / Kiosk İstasyonu (Köşede)
            GameObject kioskObj = CreateShopKiosk(matKiosk, matNeon);

            // 10. FPS Oyuncu Karakteri (WASD + Bakış + Silah + Taret Yerleştirici)
            GameObject playerObj = CreateFPSPlayer(matWeapon, tracerPrefab, turretPrefab, ghostPrefab);

            // 11. Tam İn-Game HUD ve Dükkan Canvas'ı
            CreateHUDAndShopCanvas(kioskObj.GetComponent<ShopTerminal>());

            // 12. Sahneyi Kaydet
            string scenePath = "Assets/Scenes/IncrementalArena.unity";
            EditorSceneManager.SaveScene(newScene, scenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            UnityEngine.Debug.Log($"<color=green><b>[SceneSetupBuilder]</b> FPS Sandbox Odası ve Dükkan başarıyla kuruldu: {scenePath}</color>");

            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("FPS Sandbox Arenası Hazır!",
                    "1. WASD ve Fare ile odada serbestçe yürü.\n" +
                    "2. Sol tıkla ortadaki Monolit'e ateş et (öndeki turuncu zayıf noktaya nişan al).\n" +
                    "3. Köşedeki Mavi Neonlu DÜKKAN Terminaline yaklaş ve [E] tuşuna basarak alışveriş yap.\n" +
                    "4. [B] tuşuna basarak odanın istediğin yerine yeşil hologramla serbestçe taret dik!",
                    "Hemen Oyna!");
            }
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
                asset.baseHealth = 100;
                asset.healthMultiplier = 1.35;
                asset.baseClickDamage = 6;
                asset.clickDamagePerUpgrade = 3;
                asset.baseTurretDps = 4;
                asset.turretDpsMultiplier = 1.25;
                asset.baseTurretBuyCost = 40;
                asset.turretBuyCostMultiplier = 1.5;
                asset.baseClickUpgradeCost = 15;
                asset.clickUpgradeCostMultiplier = 1.2;
                asset.maxTurrets = 12;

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

        private static void CreateHangarRoom(Material matGround, Material matWall)
        {
            GameObject room = new GameObject("Hangar_Arena");

            // Directional Light
            GameObject lightObj = new GameObject("Sun_KeyLight");
            lightObj.transform.parent = room.transform;
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.3f;
            light.color = new Color(1f, 0.96f, 0.92f);
            lightObj.transform.rotation = Quaternion.Euler(50f, -40f, 0f);

            // Ambient Point Light (Merkezde hafif aydınlatma)
            GameObject pLightObj = new GameObject("Center_PointLight");
            pLightObj.transform.parent = room.transform;
            pLightObj.transform.position = new Vector3(0f, 5f, 0f);
            Light pLight = pLightObj.AddComponent<Light>();
            pLight.type = LightType.Point;
            pLight.range = 24f;
            pLight.intensity = 2f;
            pLight.color = new Color(0.85f, 0.9f, 1f);

            // Geniş Zemin (28m x 28m)
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.parent = room.transform;
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(28f, 1f, 28f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = matGround;

            // 4 Duvar (Kuzey, Güney, Doğu, Batı)
            CreateWall(room.transform, "Wall_North", new Vector3(0f, 3f, 14f), new Vector3(28f, 6f, 1f), matWall);
            CreateWall(room.transform, "Wall_South", new Vector3(0f, 3f, -14f), new Vector3(28f, 6f, 1f), matWall);
            CreateWall(room.transform, "Wall_East", new Vector3(14f, 3f, 0f), new Vector3(1f, 6f, 28f), matWall);
            CreateWall(room.transform, "Wall_West", new Vector3(-14f, 3f, 0f), new Vector3(1f, 6f, 28f), matWall);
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

        private static TargetCore CreateTargetMonolith(Material matMonolith, Material matWeakspot)
        {
            GameObject targetObj = new GameObject("Monolith_Target");
            targetObj.transform.position = new Vector3(0f, 1.4f, 0f);

            // Ana gövde
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Vault_Body";
            body.transform.parent = targetObj.transform;
            body.transform.localPosition = Vector3.zero;
            body.transform.localScale = new Vector3(2.4f, 2.8f, 2.4f);
            body.GetComponent<MeshRenderer>().sharedMaterial = matMonolith;

            BoxCollider col = targetObj.AddComponent<BoxCollider>();
            col.size = new Vector3(2.4f, 2.8f, 2.4f);
            col.center = Vector3.zero;

            TargetCore targetCore = targetObj.AddComponent<TargetCore>();

            // Ön Zayıf Nokta Reaktörü
            CreateWeakspotCore(targetObj.transform, "Weakspot_Front", new Vector3(0f, 0.2f, -1.15f), targetCore, matWeakspot);
            // Arka Zayıf Nokta Reaktörü (farklı açılardan vurabilmek için)
            CreateWeakspotCore(targetObj.transform, "Weakspot_Back", new Vector3(0f, 0.2f, 1.15f), targetCore, matWeakspot);

            return targetCore;
        }

        private static void CreateWeakspotCore(Transform parent, string name, Vector3 localPos, TargetCore core, Material mat)
        {
            GameObject wsObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            wsObj.name = name;
            wsObj.transform.parent = parent;
            wsObj.transform.localPosition = localPos;
            wsObj.transform.localScale = new Vector3(0.7f, 0.7f, 0.7f);
            wsObj.GetComponent<MeshRenderer>().sharedMaterial = mat;

            Weakspot ws = wsObj.AddComponent<Weakspot>();
            SerializedObject wsSo = new SerializedObject(ws);
            wsSo.FindProperty("_targetCore").objectReferenceValue = core;
            wsSo.FindProperty("_damageMultiplier").floatValue = 2.5f;
            wsSo.ApplyModifiedProperties();
        }

        private static GameObject CreateShopKiosk(Material matKiosk, Material matNeon)
        {
            GameObject kiosk = new GameObject("Shop_Kiosk_Terminal");
            kiosk.transform.position = new Vector3(-10.5f, 0f, 10.5f);
            kiosk.transform.rotation = Quaternion.Euler(0f, 135f, 0f);

            // Kiosk Masası / Tezgahı
            GameObject desk = GameObject.CreatePrimitive(PrimitiveType.Cube);
            desk.name = "Desk_Mesh";
            desk.transform.parent = kiosk.transform;
            desk.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            desk.transform.localScale = new Vector3(2.4f, 1.1f, 1.2f);
            desk.GetComponent<MeshRenderer>().sharedMaterial = matKiosk;

            // Kiosk Ekranı / Terminal Paneli
            GameObject screen = GameObject.CreatePrimitive(PrimitiveType.Cube);
            screen.name = "Screen_Mesh";
            screen.transform.parent = kiosk.transform;
            screen.transform.localPosition = new Vector3(0f, 1.35f, 0.2f);
            screen.transform.localScale = new Vector3(1.6f, 0.9f, 0.15f);
            screen.transform.localRotation = Quaternion.Euler(-15f, 0f, 0f);
            screen.GetComponent<MeshRenderer>().sharedMaterial = matNeon;

            // Kiosk Işığı
            GameObject kLightObj = new GameObject("Kiosk_Light");
            kLightObj.transform.parent = kiosk.transform;
            kLightObj.transform.localPosition = new Vector3(0f, 2f, 0f);
            Light kl = kLightObj.AddComponent<Light>();
            kl.type = LightType.Point;
            kl.color = new Color(0.2f, 0.8f, 1f);
            kl.intensity = 2f;
            kl.range = 6f;

            // Etkileşim Trigger Collider'ı
            SphereCollider trigger = kiosk.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 2.8f;
            trigger.center = new Vector3(0f, 1f, 0f);

            kiosk.AddComponent<ShopTerminal>();
            return kiosk;
        }

        private static GameObject CreateFPSPlayer(Material matWeapon, LineRenderer tracerPrefab, TurretController turretPrefab, GameObject ghostPrefab)
        {
            GameObject player = new GameObject("FPS_Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 1.05f, -8f);

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.9f;
            cc.radius = 0.45f;
            cc.center = new Vector3(0f, 0.95f, 0f);

            // Kamera
            GameObject camObj = new GameObject("Player_Camera");
            camObj.tag = "MainCamera";
            camObj.transform.parent = player.transform;
            camObj.transform.localPosition = new Vector3(0f, 1.65f, 0f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 65f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f);

            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<CameraShake>();

            // Controller
            FirstPersonController fpc = player.AddComponent<FirstPersonController>();
            SerializedObject fpcSo = new SerializedObject(fpc);
            fpcSo.FindProperty("_cameraHolder").objectReferenceValue = camObj.transform;
            fpcSo.ApplyModifiedProperties();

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

            // Taret Yerleştirici (Placement System)
            TurretPlacementSystem tps = player.AddComponent<TurretPlacementSystem>();
            SerializedObject tpsSo = new SerializedObject(tps);
            tpsSo.FindProperty("_turretPrefab").objectReferenceValue = turretPrefab;
            tpsSo.FindProperty("_ghostObject").objectReferenceValue = ghostPrefab;
            tpsSo.ApplyModifiedProperties();

            return player;
        }

        private static TurretController EnsureTurretPrefab(Material matTurret, LineRenderer tracerPrefab)
        {
            string folder = "Assets/_Project/Prefabs";
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

            string path = $"{folder}/Turret_Placed.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing.GetComponent<TurretController>();

            GameObject root = new GameObject("Turret_Placed");

            // Taban
            GameObject baseMesh = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseMesh.name = "Turret_Base";
            baseMesh.transform.parent = root.transform;
            baseMesh.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            baseMesh.transform.localScale = new Vector3(0.85f, 0.12f, 0.85f);
            baseMesh.GetComponent<MeshRenderer>().sharedMaterial = matTurret;

            // Başlık
            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Turret_Head";
            head.transform.parent = root.transform;
            head.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            head.transform.localScale = new Vector3(0.55f, 0.45f, 0.55f);
            UnityEngine.Object.DestroyImmediate(head.GetComponent<Collider>());
            head.GetComponent<MeshRenderer>().sharedMaterial = matTurret;

            // Namlu
            GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            barrel.name = "Barrel";
            barrel.transform.parent = head.transform;
            barrel.transform.localPosition = new Vector3(0f, 0f, 0.35f);
            barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            barrel.transform.localScale = new Vector3(0.16f, 0.32f, 0.16f);
            UnityEngine.Object.DestroyImmediate(barrel.GetComponent<Collider>());
            barrel.GetComponent<MeshRenderer>().sharedMaterial = matTurret;

            GameObject muzzle = new GameObject("MuzzlePoint");
            muzzle.transform.parent = head.transform;
            muzzle.transform.localPosition = new Vector3(0f, 0f, 0.7f);

            TurretController tc = root.AddComponent<TurretController>();
            SerializedObject tcSo = new SerializedObject(tc);
            tcSo.FindProperty("_turretHead").objectReferenceValue = head.transform;
            tcSo.FindProperty("_barrelTransform").objectReferenceValue = barrel.transform;
            tcSo.FindProperty("_muzzlePoint").objectReferenceValue = muzzle.transform;
            tcSo.FindProperty("_tracerPrefab").objectReferenceValue = tracerPrefab;
            tcSo.FindProperty("_yawOnly").boolValue = true;
            tcSo.ApplyModifiedProperties();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab.GetComponent<TurretController>();
        }

        private static GameObject EnsureGhostPrefab(Material matGhost)
        {
            string folder = "Assets/_Project/Prefabs";
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

            string path = $"{folder}/Turret_Ghost.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            GameObject root = new GameObject("Turret_Ghost");

            GameObject baseMesh = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseMesh.name = "Base";
            baseMesh.transform.parent = root.transform;
            baseMesh.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            baseMesh.transform.localScale = new Vector3(0.85f, 0.12f, 0.85f);
            UnityEngine.Object.DestroyImmediate(baseMesh.GetComponent<Collider>());
            baseMesh.GetComponent<MeshRenderer>().sharedMaterial = matGhost;

            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.parent = root.transform;
            head.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            head.transform.localScale = new Vector3(0.55f, 0.45f, 0.55f);
            UnityEngine.Object.DestroyImmediate(head.GetComponent<Collider>());
            head.GetComponent<MeshRenderer>().sharedMaterial = matGhost;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static LineRenderer EnsureTracerPrefab()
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
            lr.material = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default"));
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

        private static void CreateHUDAndShopCanvas(ShopTerminal shopTerminal)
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

            // 1. Ekran Ortası Crosshair
            GameObject crosshairObj = new GameObject("Crosshair");
            crosshairObj.transform.parent = canvasObj.transform;
            RectTransform chRect = crosshairObj.AddComponent<RectTransform>();
            chRect.anchoredPosition = Vector2.zero;
            chRect.sizeDelta = new Vector2(8f, 8f);
            Image chImg = crosshairObj.AddComponent<Image>();
            chImg.color = new Color(1f, 1f, 1f, 0.75f);

            // 2. Üst Bar: Seviye, Altın, Can Barı
            GameObject topPanel = CreateUIPanel(canvasObj.transform, "TopPanel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(620f, 90f));
            TMP_Text levelText = CreateUIText(topPanel.transform, "LevelText", "SEVİYE 1", 26f, TextAlignmentOptions.Center, new Vector2(0f, 22f), new Vector2(400f, 35f));
            TMP_Text goldText = CreateUIText(topPanel.transform, "GoldText", "GOLD: 0", 24f, TextAlignmentOptions.Center, new Vector2(0f, -8f), new Vector2(400f, 35f));

            // Can Slider
            GameObject sliderObj = new GameObject("HealthSlider");
            sliderObj.transform.parent = topPanel.transform;
            RectTransform sRect = sliderObj.AddComponent<RectTransform>();
            sRect.anchoredPosition = new Vector2(0f, -42f);
            sRect.sizeDelta = new Vector2(500f, 20f);

            Slider slider = sliderObj.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            GameObject sBg = new GameObject("Background");
            sBg.transform.parent = sliderObj.transform;
            RectTransform sBgRect = sBg.AddComponent<RectTransform>();
            sBgRect.anchorMin = Vector2.zero;
            sBgRect.anchorMax = Vector2.one;
            sBgRect.sizeDelta = Vector2.zero;
            Image bgImg = sBg.AddComponent<Image>();
            bgImg.color = new Color(0.15f, 0.15f, 0.18f);

            GameObject sFillArea = new GameObject("Fill Area");
            sFillArea.transform.parent = sliderObj.transform;
            RectTransform sFaRect = sFillArea.AddComponent<RectTransform>();
            sFaRect.anchorMin = Vector2.zero;
            sFaRect.anchorMax = Vector2.one;
            sFaRect.sizeDelta = Vector2.zero;

            GameObject sFill = new GameObject("Fill");
            sFill.transform.parent = sFillArea.transform;
            RectTransform sFillRect = sFill.AddComponent<RectTransform>();
            sFillRect.anchorMin = Vector2.zero;
            sFillRect.anchorMax = Vector2.one;
            sFillRect.sizeDelta = Vector2.zero;
            Image fillImg = sFill.AddComponent<Image>();
            fillImg.color = new Color(0.9f, 0.22f, 0.22f);
            slider.fillRect = sFillRect;

            TMP_Text healthText = CreateUIText(sliderObj.transform, "HealthText", "100 / 100", 16f, TextAlignmentOptions.Center, Vector2.zero, new Vector2(300f, 20f));

            // 3. Sol Alt Bilgi Paneli
            GameObject statsPanel = CreateUIPanel(canvasObj.transform, "StatsPanel", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(160f, 80f), new Vector2(280f, 120f));
            TMP_Text dpsText = CreateUIText(statsPanel.transform, "DpsText", "Toplam DPS: 0", 20f, TextAlignmentOptions.Left, new Vector2(0f, 25f), new Vector2(260f, 25f));
            TMP_Text clickDamageText = CreateUIText(statsPanel.transform, "ClickDmgText", "Tıklama: 6 Hasar", 18f, TextAlignmentOptions.Left, new Vector2(0f, 0f), new Vector2(260f, 25f));
            TMP_Text prestigeText = CreateUIText(statsPanel.transform, "PrestigeText", "Prestige #0 (x1.00)", 16f, TextAlignmentOptions.Left, new Vector2(0f, -25f), new Vector2(260f, 25f));

            // 4. Etkileşim & Taret Yerleştirme İpucu Metinleri
            TMP_Text promptText = CreateUIText(canvasObj.transform, "PromptText", "[E] Geliştirme Dükkanı", 28f, TextAlignmentOptions.Center, new Vector2(0f, -120f), new Vector2(500f, 50f));
            promptText.color = new Color(0.3f, 1f, 0.5f);
            promptText.gameObject.SetActive(false);

            TMP_Text buildHelpText = CreateUIText(canvasObj.transform, "BuildHelpText", "[B] Taret Yerleştir (Sol Tık: Dik / Sağ Tık: Çık)", 20f, TextAlignmentOptions.Center, new Vector2(0f, -240f), new Vector2(600f, 40f));
            buildHelpText.color = new Color(1f, 0.9f, 0.4f, 0.8f);

            // 5. Açılır Dükkan Paneli (Shop Panel)
            GameObject shopPanel = CreateUIPanel(canvasObj.transform, "Shop_ModalPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480f, 580f));
            CreateUIText(shopPanel.transform, "ShopHeader", "GELİŞTİRME & DÜKKAN TERMİNALİ", 24f, TextAlignmentOptions.Center, new Vector2(0f, 240f), new Vector2(450f, 40f));

            var (btnClick, txtClick) = CreateUIButton(shopPanel.transform, "Btn_ClickUpgrade", "Silahı Güçlendir", new Vector2(0f, 130f), new Vector2(420f, 80f), new Color(0.18f, 0.45f, 0.75f));
            var (btnTurret, txtTurret) = CreateUIButton(shopPanel.transform, "Btn_BuyTurret", "Taret Satın Al / Yerleştir", new Vector2(0f, 35f), new Vector2(420f, 80f), new Color(0.2f, 0.6f, 0.35f));
            var (btnTDps, txtTDps) = CreateUIButton(shopPanel.transform, "Btn_TurretDps", "Taretleri Yükselt", new Vector2(0f, -60f), new Vector2(420f, 80f), new Color(0.6f, 0.45f, 0.2f));
            var (btnPrest, txtPrest) = CreateUIButton(shopPanel.transform, "Btn_Prestige", "PRESTIGE", new Vector2(0f, -165f), new Vector2(420f, 90f), new Color(0.75f, 0.2f, 0.2f));

            // Kapatma butonu
            var (btnClose, _) = CreateUIButton(shopPanel.transform, "Btn_CloseShop", "[X] Kapat (E veya ESC)", new Vector2(0f, -245f), new Vector2(420f, 45f), new Color(0.35f, 0.35f, 0.4f));

            btnClose.onClick.AddListener(() =>
            {
                shopTerminal.CloseShop();
            });

            // Ekran bildirim metni (Yetersiz altın, mod aktif vb.)
            TMP_Text notifText = CreateUIText(canvasObj.transform, "NotificationText", "", 24f, TextAlignmentOptions.Center, new Vector2(0f, -80f), new Vector2(700f, 45f));
            notifText.color = new Color(1f, 0.85f, 0.2f);
            notifText.gameObject.SetActive(false);

            shopPanel.SetActive(false);

            // ShopTerminal referanslarını bağla
            if (shopTerminal != null)
            {
                SerializedObject stSo = new SerializedObject(shopTerminal);
                stSo.FindProperty("_shopPanel").objectReferenceValue = shopPanel;
                stSo.FindProperty("_interactionPrompt").objectReferenceValue = promptText.gameObject;
                stSo.ApplyModifiedProperties();
            }

            // InGameHUD alanlarını bağla
            hudSo.FindProperty("_goldText").objectReferenceValue = goldText;
            hudSo.FindProperty("_levelText").objectReferenceValue = levelText;
            hudSo.FindProperty("_healthText").objectReferenceValue = healthText;
            hudSo.FindProperty("_healthSlider").objectReferenceValue = slider;
            hudSo.FindProperty("_dpsText").objectReferenceValue = dpsText;
            hudSo.FindProperty("_clickDamageText").objectReferenceValue = clickDamageText;
            hudSo.FindProperty("_prestigeText").objectReferenceValue = prestigeText;

            hudSo.FindProperty("_clickUpgradeBtn").objectReferenceValue = btnClick;
            hudSo.FindProperty("_clickUpgradeText").objectReferenceValue = txtClick;

            hudSo.FindProperty("_buyTurretBtn").objectReferenceValue = btnTurret;
            hudSo.FindProperty("_buyTurretText").objectReferenceValue = txtTurret;

            hudSo.FindProperty("_turretDpsBtn").objectReferenceValue = btnTDps;
            hudSo.FindProperty("_turretDpsText").objectReferenceValue = txtTDps;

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
            img.color = new Color(0.08f, 0.1f, 0.13f, 0.9f);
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

            TMP_Text txt = CreateUIText(btnObj.transform, "Label", label, 18f, TextAlignmentOptions.Center, Vector2.zero, size - new Vector2(10f, 10f));
            txt.fontStyle = FontStyles.Bold;

            return (btn, txt);
        }
    }
}
#endif
