using UnityEngine;

// Keep a position anchor and a short-lived collision response. The controller
// owns the entire step, including speed and vertical displacement.
internal sealed class DoorApproach
{
    Vector3 origin, toward, along, target;
    float start, last, deadline, retry;
    bool tracking;

    internal bool AtSameSpot(Vector3 pos, float now)
    {
        if (now - last > .24f || now < last || Mathf.Abs(origin.y - pos.y) > .25f) Reset();
        if (now < retry) return false;
        last = now;
        Vector3 delta = pos - origin;
        if (!tracking || delta.sqrMagnitude > .23f * .23f)
        {
            tracking = true;
            start = now;
            origin = pos;
        }
        if (now - start < .62f) return false;
        tracking = false;
        return true;
    }

    internal void Begin(Vector3 pos, Vector3 wallDirection, Vector3 axis, Vector3 goal, float now)
    {
        origin = pos;
        toward = wallDirection;
        along = axis;
        target = goal;
        tracking = false;
        deadline = now + 1.4f;
        last = now;
        retry = deadline + .55f;
    }

    internal bool Guide(Vector3 pos, ref Vector3 step, float now)
    {
        if (deadline <= now) return false;
        Vector3 delta = pos - origin;
        Vector3 drift = delta - along * Vector3.Dot(delta, along);
        if (now - last > .24f || now < last || Mathf.Abs(delta.y) > .25f ||
            drift.x * drift.x + drift.z * drift.z > .2f * .2f)
        {
            Reset();
            return false;
        }
        Vector3 flat = new Vector3(step.x, 0f, step.z);
        float speed = flat.magnitude;
        if (speed < .00001f) return false;
        float remaining = Vector3.Dot(target - pos, along);
        // A short diagonal step away from a corner opposes the original
        // pressure. Cancel it as soon as the bot turns away on its own.
        bool corner = Vector3.Dot(along, toward) < -.5f;
        if (remaining < .045f || speed > .32f ||
            Vector3.Dot(flat, toward) < speed * (corner ? .82f : .35f) ||
            (!corner && Vector3.Dot(flat, along) < -speed * .45f))
        {
            deadline = 0f;
            return false;
        }
        last = now;
        float distance = Mathf.Min(remaining, speed);
        step.x = along.x * distance;
        step.z = along.z * distance;
        return true;
    }

    internal void Reset()
    {
        deadline = 0f;
        tracking = false;
    }
}
