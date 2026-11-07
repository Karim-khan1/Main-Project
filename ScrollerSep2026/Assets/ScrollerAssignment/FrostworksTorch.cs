using UnityEngine;

/// <summary>Small shared-sheet torch animation; pauses naturally with gameplay.</summary>
[DisallowMultipleComponent]
public sealed class FrostworksTorch : MonoBehaviour
{
    public Sprite[] frames;
    public float framesPerSecond = 10f;
    public float phase;
    SpriteRenderer visual;
    void Awake() { visual = GetComponent<SpriteRenderer>(); }
    void Update()
    {
        if (visual && frames != null && frames.Length > 0)
            visual.sprite = frames[Mathf.FloorToInt((Time.time + phase) * framesPerSecond) % frames.Length];
    }
}
