using UnityEngine;

namespace ArenaKnockout.Gameplay;

public sealed class MatchCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new(-2f, 3f, -12f);
    [SerializeField] private float followSmooth = 4f;

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        var desired = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, desired, Time.deltaTime * followSmooth);
        transform.LookAt(target.position + Vector3.up * 1.5f);
    }

    public void SetTarget(Transform t) => target = t;
}
