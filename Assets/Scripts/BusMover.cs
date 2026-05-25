using UnityEngine;

public class BusMover : MonoBehaviour
{
    public float speed = 6f;
    public float startX = -50f;
    public float endX = 50f;

    void Update()
    {
        Vector3 p = transform.position;
        p.x += speed * Time.deltaTime;
        if (speed >= 0f && p.x > endX) p.x = startX;
        else if (speed < 0f && p.x < startX) p.x = endX;
        transform.position = p;
    }
}
