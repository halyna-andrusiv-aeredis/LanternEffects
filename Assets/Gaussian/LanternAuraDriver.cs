using UnityEngine;

public class LanternAuraDriver : MonoBehaviour
{
    [Header("Target")]
    public Transform playerOrTouchPoint;   // або гравець, або пустий об'єкт, куди ти ставиш touch
    public Transform lantern;              // для тесту можна 1 ліхтар

    [Header("Distance trigger")]
    public float startDistance = 3.0f;     // де починає світитись
    public float fullDistance = 1.2f;      // де на максимумі

    [Header("Pulse")]
    public AnimationCurve pulseCurve = AnimationCurve.EaseInOut(0, 0.6f, 1, 1.0f);
    public float pulseSpeed = 1.5f;

    [Range(0,1)]
    public float auraIntensity; // це будемо передавати в матеріал композиту

    void Update()
    {
        if (playerOrTouchPoint == null || lantern == null)
        {
            auraIntensity = 0;
            return;
        }

        float d = Vector3.Distance(playerOrTouchPoint.position, lantern.position);

        float t;
        if (d >= startDistance) t = 0f;
        else if (d <= fullDistance) t = 1f;
        else t = Mathf.InverseLerp(startDistance, fullDistance, d);

        // pulse 0..1
        float p = Mathf.Repeat(Time.time * pulseSpeed, 1f);
        float pulse = pulseCurve.Evaluate(p);

        auraIntensity = Mathf.Clamp01(t * pulse);
        
        Shader.SetGlobalFloat("_LanternAuraIntensity", auraIntensity);
    }
}
