using UnityEngine;

public sealed class OpenableElement : MonoBehaviour
{
    public Transform[] hinges;
    public float[] angles;
    public bool sliding;
    public Vector3[] slideOffsets;
    public float speed = 5f;
    private Quaternion[] closedRotations;
    private Vector3[] closedPositions;
    private bool open;

    private void Awake()
    {
        closedRotations = new Quaternion[hinges.Length];
        closedPositions = new Vector3[hinges.Length];
        for (int i = 0; i < hinges.Length; i++)
            if (hinges[i] != null) { closedRotations[i] = hinges[i].localRotation; closedPositions[i] = hinges[i].localPosition; }
    }

    public void Toggle() { open = !open; }

    private void Update()
    {
        float blend = 1f - Mathf.Exp(-speed * Time.deltaTime);
        for (int i = 0; i < hinges.Length; i++)
        {
            if (hinges[i] == null) continue;
            if (sliding)
            {
                Vector3 offset = open && i < slideOffsets.Length ? slideOffsets[i] : Vector3.zero;
                hinges[i].localPosition = Vector3.Lerp(hinges[i].localPosition, closedPositions[i] + offset, blend);
            }
            else
            {
                float angle = open && i < angles.Length ? angles[i] : 0f;
                Quaternion target = closedRotations[i] * Quaternion.Euler(0f, angle, 0f);
                hinges[i].localRotation = Quaternion.Slerp(hinges[i].localRotation, target, blend);
            }
        }
    }
}
