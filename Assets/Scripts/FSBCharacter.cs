using UnityEngine;

/// <summary>
/// Root component of every generated FSB character prefab.
/// Attach it to a character root to identify its form and optionally
/// rotate it slowly in place (useful for a showcase scene).
/// </summary>
[AddComponentMenu("FSB/FSB Character")]
public class FSBCharacter : MonoBehaviour
{
    [Header("Identity")]
    [Tooltip("Which of the three FSB forms this character is.")]
    public FSBCharacterForm form = FSBCharacterForm.BalaclavaCap;

    [Tooltip("Human readable name shown in the Inspector / hierarchy.")]
    public string displayName = "FSB Character";

    [Header("Showcase")]
    [Tooltip("If true, the character slowly rotates around Y in Play mode.")]
    public bool autoRotate = false;

    [Tooltip("Rotation speed in degrees per second when autoRotate is on.")]
    [Range(0f, 180f)]
    public float rotateSpeed = 30f;

    [Tooltip("Small idle bobbing amplitude in metres. 0 disables it.")]
    [Range(0f, 0.05f)]
    public float bobAmplitude = 0.01f;

    [Tooltip("Idle bobbing speed.")]
    public float bobSpeed = 2f;

    private Vector3 startPosition;
    private float bobTime;

    private void Awake()
    {
        startPosition = transform.position;
        if (string.IsNullOrEmpty(displayName))
        {
            displayName = form.ToString();
        }
        name = displayName;
    }

    private void Update()
    {
        if (autoRotate)
        {
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.Self);
        }

        if (bobAmplitude > 0.0001f)
        {
            bobTime += Time.deltaTime * bobSpeed;
            Vector3 pos = transform.position;
            pos.y = startPosition.y + Mathf.Sin(bobTime) * bobAmplitude;
            transform.position = pos;
        }
    }

    /// <summary>Human readable Russian label for the form.</summary>
    public string GetFormLabel()
    {
        switch (form)
        {
            case FSBCharacterForm.BalaclavaCap:
                return "Форма 1 — Балаклава + кепка ФСБ, чёрная футболка ФСБ";
            case FSBCharacterForm.UniformHelmet:
                return "Форма 2 — Зелёная форма + каска, надпись ФСБ";
            case FSBCharacterForm.ElegantGlassesTie:
                return "Форма 3 — Элегантный костюм, очки, галстук с надписью ФСБ";
            case FSBCharacterForm.UniformCap:
                return "Форма 4 — Зелёная форма + кепка, надпись ФСБ";
            default:
                return displayName;
        }
    }

    /// <summary>Reset position/rotation to the prefab origin.</summary>
    public void ResetPose()
    {
        transform.position = startPosition;
        transform.rotation = Quaternion.identity;
        bobTime = 0f;
    }
}
