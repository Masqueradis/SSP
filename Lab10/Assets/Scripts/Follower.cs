using UnityEngine;

public class Follower : MonoBehaviour
{
    public Transform target;
    public float speed = 2.5f;

    void Update()
    {
        if (target == null)
        {
            return;
        }

        Vector2 next = Vector2.MoveTowards(transform.position, target.position, speed * Time.deltaTime);
        transform.position = new Vector3(next.x, next.y, transform.position.z);
    }
}
