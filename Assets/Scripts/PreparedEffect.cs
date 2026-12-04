using UnityEngine;

public class PreparedEffect : MonoBehaviour
{
    [SerializeField] Sprite[] frames;
    [SerializeField] float framesPerSecond = 14f;

    public Sprite[] Frames => frames;
    public float FramesPerSecond => framesPerSecond;
}
