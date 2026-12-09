using UnityEngine;
using TMPro;

// Keeps the existing inspector bindings and legacy input axes.
public class FlashlightAdvanced : MonoBehaviour
{
    public Light light;
    public TMP_Text text;
    public TMP_Text batteryText;
    [Range(0f, 100f)] public float lifetime = 100f;
    [Min(0f)] public float batteries = 0f;
    public AudioSource flashON;
    public AudioSource flashOFF;

    [Header("Flashlight polish")]
    [Min(0f)] public float drainPerSecond = 1f;
    [Range(1f, 100f)] public float batteryRestore = 50f;
    [Range(0f, 100f)] public float lowChargeThreshold = 15f;
    [Range(0f, 1f)] public float lowChargeFlicker = 0.13f;
    [Min(0f)] public float flickerFrequency = 16f;

    private bool isOn;
    private float baseIntensity;

    public bool IsEmittingLight => isOn && lifetime > 0f && light != null && light.enabled;

    private void Awake()
    {
        if (light == null) light = GetComponent<Light>();
        if (light != null) baseIntensity = light.intensity;
    }

    private void Start()
    {
        SetLight(false, false);
        RefreshUI();
    }

    private void Update()
    {
        lifetime = Mathf.Clamp(lifetime, 0f, 100f);
        batteries = Mathf.Max(0f, batteries);

        if (Input.GetButtonDown("flashlight"))
        {
            if (isOn) SetLight(false, true);
            else if (lifetime > 0f) SetLight(true, true);
        }

        if (Input.GetButtonDown("reload") && batteries >= 1f && lifetime < 100f)
        {
            batteries -= 1f;
            lifetime = Mathf.Min(100f, lifetime + batteryRestore);
        }

        if (isOn)
        {
            lifetime = Mathf.Max(0f, lifetime - drainPerSecond * Time.deltaTime);
            if (lifetime <= 0f) SetLight(false, true);
        }

        if (light != null && isOn)
        {
            float flicker = lifetime <= lowChargeThreshold
                ? 1f - (Mathf.PerlinNoise(Time.time * flickerFrequency, 0.17f) * lowChargeFlicker)
                : 1f;
            light.intensity = baseIntensity * flicker;
        }

        RefreshUI();
    }

    public void AddBattery(int amount = 1)
    {
        batteries = Mathf.Max(0f, batteries + amount);
        RefreshUI();
    }

    private void SetLight(bool enabled, bool playSound)
    {
        isOn = enabled && lifetime > 0f && light != null;
        if (light != null)
        {
            light.enabled = isOn;
            if (!isOn) light.intensity = baseIntensity;
        }

        if (!playSound) return;
        AudioSource sound = isOn ? flashON : flashOFF;
        if (sound != null) sound.Play();
    }

    private void RefreshUI()
    {
        if (text != null) text.text = Mathf.CeilToInt(lifetime) + "%";
        if (batteryText != null) batteryText.text = Mathf.FloorToInt(batteries).ToString();
    }
}
