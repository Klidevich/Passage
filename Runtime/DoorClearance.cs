using UnityEngine;

// Horizontal swept capsule against the actual rotated leaf, in hinge-local
// coordinates. The controller handles the floor, jumps and vertical collision.
internal static class DoorClearance
{
    const float Skin = .012f;

    // During rotation the transform can lead the collider by a physics step.
    // Keep both poses solid. The moving tip needs extra room, the fully open
    // leaf must keep its original clearance for narrow exits.
    internal static void Swing(Vector3 offset, Vector3 previous, Vector3 span, Vector3 closed,
                               float thickness, float radius, ref Vector3 step, bool carry = true)
    {
        if (radius <= 0f || span.sqrMagnitude < .0001f) return;
        float fraction = Mathf.Clamp01(Mathf.Abs(Vector3.Dot(span, closed)) / span.sqrMagnitude);
        float margin = .085f * fraction;
        // Only pad the faces. Extending the tip can trap the capsule at the far jamb.
        float faces = thickness + 2f * margin;
        bool rotated = (span - previous).sqrMagnitude > 1e-10f;
        if (rotated)
            Slide(offset, previous, faces, radius, ref step);
        Slide(offset, span, faces, radius, ref step);
        if (carry) Sweep(offset, previous, span, thickness, radius, ref step);
        if (rotated) GuardTip(offset, span, thickness, radius, ref step);
    }

    // At the free end, movement tangent to the face can cut across the
    // rounded capsule corner as the leaf rotates (D047). Use the physical
    // thickness here. Only remove inward motion, leaving the bot free to turn.
    static void GuardTip(Vector3 offset, Vector3 span, float thickness, float radius, ref Vector3 step)
    {
        float width = span.magnitude;
        if (width < .01f) return;
        Vector3 u = span / width;
        float past = Vector3.Dot(offset, u) - width;
        if (past <= 0f) return;
        Vector3 n = new Vector3(-u.z, 0f, u.x);
        float side = Vector3.Dot(offset, n), half = .5f * thickness;
        Vector3 radial = u * past + n * (side - Mathf.Clamp(side, -half, half));
        float distance = radial.magnitude;
        if (distance < .0001f) return;
        Vector3 outward = radial / distance;
        float incoming = Vector3.Dot(step, outward);
        float limit = Mathf.Min(0f, radius + Skin - distance);
        if (incoming < limit) step += outward * (limit - incoming);
    }

    // At the foot of the post office stairs the controller can overshoot
    // the turn into a strip behind flight63 even after it was excluded
    // from the mesh. Slide along the outside edge of the lower lane.
    internal static void LowerL6(Vector3 feet, ref Vector3 step)
    {
        if (feet.y < -2.85f || feet.y > -2.08f || feet.x < 33.05f || feet.x > 38.95f ||
            feet.z < 5f || feet.z > 10.2f) return;
        const float lane = 6.78f; // centre z=6.946, tested half lane 0.21
        if (feet.z + step.z >= lane) return;
        if (feet.z >= lane)
        {
            step.z = lane - feet.z;
            return;
        }
        // If a contact nudged the bot past the edge, let it leave freely.
        // Redirect only an incoming step from the landing, never teleport.
        if (feet.x < 37.76f || step.x >= 0f) return;
        step.z = Mathf.Min(lane - feet.z, Mathf.Sqrt(step.x * step.x + step.z * step.z));
        step.x = 0f;
    }

    // The bot may have requested no movement at all while the leaf itself
    // swept into its capsule. Transfer only the incoming, normal displacement.
    internal static void Sweep(Vector3 offset, Vector3 previous, Vector3 span, float thickness, float radius, ref Vector3 step)
    {
        if ((span - previous).sqrMagnitude < 1e-10f || radius <= 0f) return;
        float width = span.magnitude;
        if (width < .01f || previous.sqrMagnitude < .0001f) return;
        Vector3 u = span / width;
        float x = Vector3.Dot(offset, u);
        if (x < 0f || x > width + radius) return;
        Vector3 old = previous.normalized;
        float before = old.x * offset.z - old.z * offset.x;
        Vector3 outward = new Vector3(-u.z, 0f, u.x) * Mathf.Sign(before);
        float advance = Mathf.Abs(before) - Vector3.Dot(offset, outward);
        if (advance <= 0f) return;
        float gap = radius + thickness * .5f + Skin - Vector3.Dot(offset + step, outward);
        if (gap <= 0f) return;
        // A 100 ms frame can sweep a 1.1 m tip by almost 20 cm.
        // Limit the response to actual travel and reject large pose jumps.
        float travel = Mathf.Min(.25f, (span - previous).magnitude);
        // A bot already leaning on the leaf has no skin left. Recover it
        // gradually, proportional to local travel so the hinge cannot kick.
        float push = advance + Mathf.Min(Skin, 1.25f * advance);
        step += outward * Mathf.Min(travel, Mathf.Min(push, gap));
    }

    // A cached AI corner may still point through the hinge after a carver
    // update. Spend the requested horizontal step on clearing that corner.
    // Across points into the opening; along points from the hinge to the tip.
    internal static bool Guide(Vector3 offset, Vector3 span, Vector3 closed, float thickness, float radius, ref Vector3 step)
    {
        float width = span.magnitude;
        if (width < .01f || radius <= 0f) return false;
        Vector3 along = span / width;
        Vector3 across = closed.normalized;
        if (Mathf.Abs(Vector3.Dot(along, across)) > .025f) return false;
        float s = Vector3.Dot(offset, along), t = Vector3.Dot(offset, across);
        float ds = Vector3.Dot(step, along), dt = Vector3.Dot(step, across);
        float end = radius + Skin, side = end + .5f * thickness;
        float lane = Mathf.Min(width * .5f, side + .07f);
        float tip = width + end;
        // Even a narrow leaf has a full-radius corner. Capping this at
        // half the width near its free end strands a diagonal approach.
        if (t >= (s >= width ? side + .07f : lane) || t < -side - .18f || s > tip + .18f) return false;

        Vector3 direction;
        if (s < 0f && s > -end - .15f && t > 0f && t + dt < side + .025f &&
            -dt > 1.5f * Mathf.Abs(ds))
        {
            // Travelling along the facade, not into the doorway. Clear the
            // near jamb on this side instead of reversing each other step.
            direction = -along;
        }
        else if (s < 0f && s + ds > -end - .15f && t > -side && ds > 0f && t + dt < side + .025f)
        {
            // Head-on contact with the short end at the jamb.
            direction = across;
        }
        else if (s >= 0f && s < tip && t < 0f && t + dt > -side - .09f && dt > 0f)
        {
            // In the pocket between wall and open leaf. Sliding toward the
            // hinge here would trap the controller against the wall.
            direction = along;
        }
        else if (s >= 0f && s < tip && t >= 0f && t + dt < side + .025f && -dt > 1.5f * Mathf.Abs(ds))
        {
            // Sideways traffic across the open end. Preserve movement
            // through the threshold if it is already mostly longitudinal.
            direction = along;
        }
        else if (s >= tip - .08f && s + ds < tip + .10f && ds < 0f && Mathf.Abs(t) < side + .025f)
        {
            // At the free end the next corner may be diagonally behind
            // the leaf. Reversing the requested side at 45 degrees made
            // the controller oscillate there on every path revision.
            // Prefer the doorway only for nearly axial input.
            direction = -dt > .2f * Mathf.Abs(ds) ? -across : across;
        }
        else return false;
        float distance = Mathf.Sqrt(step.x * step.x + step.z * step.z);
        step.x = direction.x * distance;
        step.z = direction.z * distance;
        return true;
    }

    internal static void Slide(Vector3 offset, Vector3 span, float thickness, float radius, ref Vector3 step)
    {
        float width = span.magnitude;
        if (width < .01f || !(radius > 0f)) return;
        Vector3 u = span / width;
        Vector3 n = new Vector3(-u.z, 0f, u.x);
        float x = Vector3.Dot(offset, u) - width * .5f;
        float z = Vector3.Dot(offset, n);
        float dx = Vector3.Dot(step, u);
        float dz = Vector3.Dot(step, n);
        float a = width * .5f + radius + Skin;
        float b = thickness * .5f + radius + Skin;

        // A rotating leaf can move onto a stationary bot. Let the bot back
        // out or slide along the face, but never push it across the plane.
        if (Mathf.Abs(x) <= a && Mathf.Abs(z) <= b)
        {
            if (a - Mathf.Abs(x) < b - Mathf.Abs(z))
            {
                if (x * dx < 0f) step -= u * dx;
            }
            else if (z * dz < 0f) step -= n * dz;
            return;
        }
        // Intersect the whole step, including low-FPS frames where the
        // destination can already be past the opposite face.
        float enter = 0f, exit = 1f;
        if (!Slab(x, dx, a, ref enter, ref exit)) return;
        float along = enter;
        if (!Slab(z, dz, b, ref enter, ref exit)) return;
        if (enter > along) step -= n * (dz * (1f - enter));
        else step -= u * (dx * (1f - enter));
    }

    static bool Slab(float p, float d, float half, ref float enter, ref float exit)
    {
        if (Mathf.Abs(d) < 1e-7f) return Mathf.Abs(p) <= half;
        float lo = (-half - p) / d, hi = (half - p) / d;
        enter = Mathf.Max(enter, Mathf.Min(lo, hi));
        exit = Mathf.Min(exit, Mathf.Max(lo, hi));
        return enter <= exit;
    }
}
