using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Connects the sliders and buttons to the simulation and shows the live readouts.
/// Every UI field is optional, so you can start with only what the Minimum Version needs.
///
/// Attach to: the Canvas (or an empty "UIController" object).
/// Uses TextMeshPro for text (Window > TextMeshPro > Import TMP Essential Resources once).
/// </summary>
public class UIController : MonoBehaviour
{
    [Header("Simulation")]
    public BallSpawner spawner;
    public Launcher launcher;

    [Tooltip("Ball colliders whose bounciness the slider controls. If empty, uses the spawner's balls + launcher projectile.")]
    public List<Collider> bouncyColliders = new List<Collider>();

    [Header("Sliders")]
    public Slider heightSlider;
    public Slider angleSlider;
    public Slider speedSlider;
    public Slider bouncinessSlider;

    [Header("Slider value labels")]
    public TMP_Text heightLabel;
    public TMP_Text angleLabel;
    public TMP_Text speedLabel;
    public TMP_Text bouncinessLabel;

    [Header("Buttons")]
    public Button dropButton;
    public Button launchButton;
    public Button resetButton;

    [Header("Readouts")]
    public TMP_Text velocityText;
    [Tooltip("Optional: shows predicted range / max height for the launch, and expected impact speed for the drop.")]
    public TMP_Text predictionText;

    [Header("Optional slow motion")]
    public Toggle slowMotionToggle;
    [Range(0.05f, 1f)] public float slowMotionScale = 0.3f;

    private Rigidbody trackedBall;
    private float defaultFixedDeltaTime;

    void Start()
    {
        defaultFixedDeltaTime = Time.fixedDeltaTime;
        Time.timeScale = 1f;

        // Collect ball colliders automatically if none were assigned.
        if (bouncyColliders.Count == 0)
        {
            if (spawner != null)
                foreach (Rigidbody rb in spawner.balls)
                    if (rb != null) AddCollider(rb);
            if (launcher != null && launcher.projectile != null)
                AddCollider(launcher.projectile);
        }

        if (spawner != null && spawner.balls.Count > 0) trackedBall = spawner.balls[0];

        SetupSlider(heightSlider, 1f, 20f, spawner != null ? spawner.dropHeight : 5f, OnHeightChanged);
        SetupSlider(angleSlider, 0f, 80f, launcher != null ? launcher.angle : 45f, OnAngleChanged);
        SetupSlider(speedSlider, 1f, 25f, launcher != null ? launcher.speed : 10f, OnSpeedChanged);
        // Start the bounciness slider at the first ball's real value and DON'T apply it yet,
        // so Rubber / Metal / Clay keep their own bounciness until you move the slider.
        float startBounce = 0.8f;
        if (bouncyColliders.Count > 0 && bouncyColliders[0] != null && bouncyColliders[0].sharedMaterial != null)
            startBounce = bouncyColliders[0].sharedMaterial.bounciness;
        SetupSlider(bouncinessSlider, 0f, 1f, startBounce, OnBouncinessChanged, applyNow: false);
        SetLabel(bouncinessLabel, "Bounciness: per material (move slider to override)");

        if (dropButton != null) dropButton.onClick.AddListener(OnDrop);
        if (launchButton != null) launchButton.onClick.AddListener(OnLaunch);
        if (resetButton != null) resetButton.onClick.AddListener(OnReset);
        if (slowMotionToggle != null) slowMotionToggle.onValueChanged.AddListener(SetSlowMotion);
    }

    void Update()
    {
        if (velocityText != null && trackedBall != null)
        {
            float v = trackedBall.GetVelocity().magnitude;
            float h = trackedBall.position.y;
            velocityText.text = $"Speed: {v:F2} m/s\nHeight: {h:F2} m";
        }

        if (predictionText != null)
        {
            string text = "";
            if (spawner != null)
                text += $"Drop impact speed (theory): {spawner.ExpectedImpactSpeed():F2} m/s\n";
            if (launcher != null)
                text += $"Launch range (theory): {launcher.PredictedRange():F2} m\n" +
                        $"Launch max height (theory): {launcher.PredictedMaxHeight():F2} m";
            predictionText.text = text;
        }
    }

    // ---------- Slider callbacks ----------

    private void OnHeightChanged(float value)
    {
        if (spawner != null) spawner.SetHeight(value);
        SetLabel(heightLabel, $"Height: {value:F1} m");
    }

    private void OnAngleChanged(float value)
    {
        if (launcher != null) launcher.SetAngle(value);
        SetLabel(angleLabel, $"Angle: {value:F0}°");
    }

    private void OnSpeedChanged(float value)
    {
        if (launcher != null) launcher.SetSpeed(value);
        SetLabel(speedLabel, $"Speed: {value:F1} m/s");
    }

    private void OnBouncinessChanged(float value)
    {
        foreach (Collider col in bouncyColliders)
        {
            if (col == null) continue;
            // .material gives this collider its own copy, so we never edit the asset on disk.
            var mat = col.material;
            mat.bounciness = value;
#if UNITY_6000_0_OR_NEWER
            mat.bounceCombine = PhysicsMaterialCombine.Maximum;
#else
            mat.bounceCombine = PhysicMaterialCombine.Maximum;
#endif
        }

        string type = value >= 0.85f ? "nearly elastic" : value <= 0.2f ? "highly inelastic" : "inelastic";
        SetLabel(bouncinessLabel, $"Bounciness: {value:F2} ({type})");
    }

    // ---------- Button callbacks ----------

    private void OnDrop()
    {
        if (spawner == null) return;
        spawner.Drop();
        if (spawner.balls.Count > 0) trackedBall = spawner.balls[0];
    }

    private void OnLaunch()
    {
        if (launcher == null) return;
        launcher.Launch();
        trackedBall = launcher.projectile;
    }

    private void OnReset()
    {
        // Simplest and most reliable reset: reload the scene.
        Time.timeScale = 1f;
        Time.fixedDeltaTime = defaultFixedDeltaTime;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void SetSlowMotion(bool on)
    {
        Time.timeScale = on ? slowMotionScale : 1f;
        // Scale the physics step too, so slow motion stays smooth instead of jerky.
        Time.fixedDeltaTime = defaultFixedDeltaTime * Time.timeScale;
    }

    // ---------- Helpers ----------

    private void SetupSlider(Slider slider, float min, float max, float start,
                             UnityEngine.Events.UnityAction<float> callback, bool applyNow = true)
    {
        if (slider == null) return;
        slider.minValue = min;
        slider.maxValue = max;
        slider.SetValueWithoutNotify(start);
        slider.onValueChanged.AddListener(callback);
        if (applyNow) callback(start); // apply the starting value and fill the label
    }

    private void AddCollider(Rigidbody rb)
    {
        Collider col = rb.GetComponent<Collider>();
        if (col != null && !bouncyColliders.Contains(col)) bouncyColliders.Add(col);
    }

    private void SetLabel(TMP_Text label, string text)
    {
        if (label != null) label.text = text;
    }
}
