using UnityEngine;

public class EnemySpriteAnimator : MonoBehaviour
{
    [SerializeField] SpriteRenderer target;
    [SerializeField] Sprite[] frames;
    [SerializeField] float framesPerSecond = 6f;

    float timer;
    int frame;

    public void SetTarget(SpriteRenderer renderer)
    {
        if (renderer != null)
            target = renderer;
    }

    void Awake()
    {
        if (target == null)
            target = GetComponentInChildren<SpriteRenderer>();
    }

    void Update()
    {
        if (target == null || frames == null || frames.Length == 0)
            return;

        if (!GameManager.GameplayActive)
        {
            target.sprite = frames[0];
            return;
        }

        timer += Time.deltaTime;
        float step = framesPerSecond <= 0f ? 0.16f : 1f / framesPerSecond;
        if (timer < step)
            return;

        timer = 0f;
        frame = (frame + 1) % frames.Length;
        target.sprite = frames[frame];
    }
}
