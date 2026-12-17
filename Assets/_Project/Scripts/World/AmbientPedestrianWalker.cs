using UnityEngine;

/// <summary>Simple low-poly pedestrian loop for the prototype district.</summary>
public class AmbientPedestrianWalker : MonoBehaviour
{
    public Vector3 pointA;
    public Vector3 pointB;
    public float speed = 0.85f;
    public Transform leftLeg;
    public Transform rightLeg;
    public Transform body;
    public float phaseOffset;

    private bool movingToB = true;
    private Vector3 baseBodyPosition;
    private float animationTime;

    private void Start()
    {
        animationTime = phaseOffset;
        baseBodyPosition = body != null ? body.localPosition : Vector3.zero;
        if (pointA == Vector3.zero && pointB == Vector3.zero)
        {
            pointA = transform.position;
            pointB = transform.position + transform.forward * 3f;
        }
    }

    private void Update()
    {
        Vector3 target = movingToB ? pointB : pointA;
        Vector3 flatTarget = new Vector3(target.x, transform.position.y, target.z);
        Vector3 direction = flatTarget - transform.position;
        if (direction.sqrMagnitude < 0.18f)
        {
            movingToB = !movingToB;
            direction = (movingToB ? pointB : pointA) - transform.position;
            direction.y = 0f;
        }

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion desired = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desired, Time.deltaTime * 4f);
            transform.position += transform.forward * speed * Time.deltaTime;
        }

        animationTime += Time.deltaTime * speed * 7f;
        float swing = Mathf.Sin(animationTime) * 24f;
        if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
        if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
        if (body != null)
        {
            Vector3 p = baseBodyPosition;
            p.y += Mathf.Abs(Mathf.Sin(animationTime)) * 0.025f;
            body.localPosition = p;
        }
    }
}
