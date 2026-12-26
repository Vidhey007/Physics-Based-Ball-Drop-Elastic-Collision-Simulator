#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-click setup for the AVR Ball Drop project.
/// Menu: AVR > Run Scene Setup
///
/// What it does (all undoable with Ctrl+Z):
///  1. Creates DustBurst and SparkBurst particle prefabs in Assets/Prefabs.
///  2. Adds ImpactEffect + a Trail Renderer to every ball and assigns the prefabs.
///  3. Sets every ball's Collision Detection to Continuous Dynamic.
///  4. Gives the floor a "Floor" physics material (bounciness 0) and sets the ball
///     materials' Bounce Combine to Maximum, so each ball's own bounciness decides the bounce.
///  5. Links the floor into BallSpawner.
///  6. Re-centres the launcher Cylinder's collider.
/// Then saves the scene.
/// </summary>
public static class AVRSetup
{
    const string PrefabFolder = "Assets/Prefabs";
    const string DustPath = PrefabFolder + "/DustBurst.prefab";
    const string SparkPath = PrefabFolder + "/SparkBurst.prefab";
    const string FxMatPath = PrefabFolder + "/FX_Particle.mat";
    const string FloorMatPath = "Assets/Floor.physicMaterial";

    [MenuItem("AVR/Run Scene Setup")]
    public static void Run()
    {
        var log = new List<string>();

        // ---------- 1. Effects ----------
        if (!AssetDatabase.IsValidFolder(PrefabFolder))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        Material fxMat = GetOrCreateFxMaterial();
        ParticleSystem dust = CreateBurstPrefab(DustPath, fxMat, isSpark: false);
        ParticleSystem spark = CreateBurstPrefab(SparkPath, fxMat, isSpark: true);
        log.Add("Created DustBurst + SparkBurst prefabs in Assets/Prefabs");

        // ---------- Find things in the scene ----------
        BallSpawner spawner = Object.FindFirstObjectByType<BallSpawner>();
        Launcher launcher = Object.FindFirstObjectByType<Launcher>();

        var balls = new List<Rigidbody>();
        if (spawner != null) balls.AddRange(spawner.balls.Where(b => b != null));
        if (launcher != null && launcher.projectile != null && !balls.Contains(launcher.projectile))
            balls.Add(launcher.projectile);
        // Any other dynamic sphere in the scene counts as a ball too.
        foreach (var rb in Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
            if (!rb.isKinematic && rb.GetComponent<SphereCollider>() != null && !balls.Contains(rb))
                balls.Add(rb);

        // ---------- 2 + 3. Balls ----------
        foreach (Rigidbody rb in balls)
        {
            Undo.RecordObject(rb, "AVR setup");
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            ImpactEffect fx = rb.GetComponent<ImpactEffect>();
            if (fx == null) fx = Undo.AddComponent<ImpactEffect>(rb.gameObject);
            Undo.RecordObject(fx, "AVR setup");
            fx.dustPrefab = dust;
            fx.sparkPrefab = spark;
            fx.referenceSpeed = 10f;

            TrailRenderer trail = rb.GetComponent<TrailRenderer>();
            if (trail == null) trail = Undo.AddComponent<TrailRenderer>(rb.gameObject);
            Undo.RecordObject(trail, "AVR setup");
            SetupTrail(trail, rb, fxMat);

            EditorUtility.SetDirty(rb.gameObject);
            log.Add($"Ball '{rb.name}': Continuous Dynamic, ImpactEffect, Trail");

            // Ball physics material: Maximum so the ball's own bounciness wins against the floor.
            Collider col = rb.GetComponent<Collider>();
            if (col != null && col.sharedMaterial != null)
            {
                var m = col.sharedMaterial;
                Undo.RecordObject(m, "AVR setup");
                m.bounceCombine = CombineMax();
                EditorUtility.SetDirty(m);
                log.Add($"  material '{m.name}': bounciness {m.bounciness:F2}, Bounce Combine = Maximum");
            }
        }

        // ---------- 4 + 5. Floor ----------
        Collider floor = FindFloor();
        if (floor != null)
        {
            var floorMat = GetOrCreateFloorMaterial();
            Undo.RecordObject(floor, "AVR setup");
            floor.sharedMaterial = floorMat;
            EditorUtility.SetDirty(floor);
            log.Add($"Floor '{floor.name}': Floor physics material (bounciness 0), top at Y = {floor.bounds.max.y:F2}");

            if (spawner != null)
            {
                Undo.RecordObject(spawner, "AVR setup");
                spawner.floor = floor;
                EditorUtility.SetDirty(spawner);
                log.Add("BallSpawner.Floor -> " + floor.name);
            }
        }
        else log.Add("WARNING: no floor found (looked for 'Plane' / 'Floor').");

        // ---------- 6. Launcher collider ----------
        if (launcher != null)
        {
            CapsuleCollider cap = launcher.GetComponent<CapsuleCollider>();
            if (cap != null && cap.center != Vector3.zero)
            {
                Undo.RecordObject(cap, "AVR setup");
                cap.center = Vector3.zero;
                EditorUtility.SetDirty(cap);
                log.Add("Launcher collider centre reset to (0,0,0)");
            }
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        Debug.Log("<b>AVR setup done</b>\n" + string.Join("\n", log));
    }

    // ================= helpers =================

    static Collider FindFloor()
    {
        foreach (string n in new[] { "Floor", "Plane", "Ground" })
        {
            GameObject go = GameObject.Find(n);
            if (go != null && go.TryGetComponent(out Collider c)) return c;
        }
        return null;
    }

#if UNITY_6000_0_OR_NEWER
    static PhysicsMaterialCombine CombineMax() => PhysicsMaterialCombine.Maximum;
    static PhysicsMaterial GetOrCreateFloorMaterial()
    {
        var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(FloorMatPath);
        if (m == null) { m = new PhysicsMaterial("Floor"); AssetDatabase.CreateAsset(m, FloorMatPath); }
        m.bounciness = 0f; m.dynamicFriction = 0.4f; m.staticFriction = 0.5f;
        m.bounceCombine = PhysicsMaterialCombine.Minimum;
        EditorUtility.SetDirty(m);
        return m;
    }
#else
    static PhysicMaterialCombine CombineMax() => PhysicMaterialCombine.Maximum;
    static PhysicMaterial GetOrCreateFloorMaterial()
    {
        var m = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(FloorMatPath);
        if (m == null) { m = new PhysicMaterial("Floor"); AssetDatabase.CreateAsset(m, FloorMatPath); }
        m.bounciness = 0f; m.dynamicFriction = 0.4f; m.staticFriction = 0.5f;
        m.bounceCombine = PhysicMaterialCombine.Minimum;
        EditorUtility.SetDirty(m);
        return m;
    }
#endif

    static Material GetOrCreateFxMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(FxMatPath);
        if (mat != null) return mat;

        // Sprites/Default is transparent, uses vertex colour, and renders in URP and Built-in.
        mat = new Material(Shader.Find("Sprites/Default"));
        Texture2D soft = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
        if (soft != null) mat.mainTexture = soft;
        AssetDatabase.CreateAsset(mat, FxMatPath);
        return mat;
    }

    static ParticleSystem CreateBurstPrefab(string path, Material mat, bool isSpark)
    {
        var go = new GameObject(isSpark ? "SparkBurst" : "DustBurst");
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 100;
        main.stopAction = ParticleSystemStopAction.Destroy;

        if (isSpark)
        {
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(8f, 16f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.5f), new Color(1f, 0.55f, 0.1f));
            main.gravityModifier = 1f;
        }
        else
        {
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.62f, 0.56f, 0.48f, 0.8f), new Color(0.45f, 0.40f, 0.34f, 0.8f));
            main.gravityModifier = 0.2f;
        }

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(isSpark ? 30 : 25)) });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = isSpark ? 70f : 60f;
        shape.radius = isSpark ? 0.2f : 0.6f;

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f,
            isSpark ? AnimationCurve.Linear(0, 1, 1, 0) : AnimationCurve.EaseInOut(0, 0.6f, 1, 1.4f));

        var colorOverLife = ps.colorOverLifetime;
        colorOverLife.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.7f, 0.4f), new GradientAlphaKey(0f, 1f) });
        colorOverLife.color = g;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mat;
        if (isSpark)
        {
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2f;
            renderer.velocityScale = 0.05f;
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<ParticleSystem>();
    }

    static void SetupTrail(TrailRenderer trail, Rigidbody rb, Material mat)
    {
        Collider col = rb.GetComponent<Collider>();
        float width = col != null ? col.bounds.size.x * 0.6f : 1f;

        trail.time = 0.5f;
        trail.minVertexDistance = 0.1f;
        trail.widthCurve = AnimationCurve.Linear(0, 1, 1, 0);
        trail.widthMultiplier = width;
        trail.sharedMaterial = mat;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Color c = Color.white;
        var mr = rb.GetComponent<MeshRenderer>();
        if (mr != null && mr.sharedMaterial != null && mr.sharedMaterial.HasProperty("_BaseColor"))
            c = mr.sharedMaterial.GetColor("_BaseColor");
        else if (mr != null && mr.sharedMaterial != null && mr.sharedMaterial.HasProperty("_Color"))
            c = mr.sharedMaterial.color;

        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
            new[] { new GradientAlphaKey(0.6f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = g;
    }
}
#endif
