using UnityEngine;

// Collision for things that move by script (#29): the hero, monsters and cars.
// Solid colliders (buildings, cars, trees, lamp posts) block; triggers (monsters,
// coins, balls, the hero) are ignored. Moving into a wall slides along it.
public static class Mover
{
    const float Skin = 0.02f;
    static readonly RaycastHit[] hits = new RaycastHit[16];
    static readonly Collider[] overlaps = new Collider[16];

    // Moves a sphere (center pos, radius) by delta on the ground plane.
    // self: colliders under this transform are not obstacles (e.g. the car's own box).
    public static Vector3 Slide(Vector3 pos, Vector3 delta, float radius, Transform self)
    {
        delta.y = 0f;
        for (int i = 0; i < 3; i++)
        {
            float distance = delta.magnitude;
            if (distance < 0.0001f) break;
            Vector3 dir = delta / distance;
            if (!SphereCast(pos, radius, dir, distance + Skin, self, out RaycastHit hit))
            {
                pos += delta;
                break;
            }

            float move = Mathf.Max(0f, hit.distance - Skin);
            pos += dir * move;
            Vector3 normal = hit.normal;
            normal.y = 0f;
            if (normal.sqrMagnitude < 0.0001f) break;
            normal.Normalize();

            // Keep only the part of the move that goes along the wall.
            delta = dir * (distance - move);
            delta -= normal * Vector3.Dot(delta, normal);
        }
        return PushOut(pos, radius, self);
    }

    // Nearest solid hit in front of a moving sphere (hits we start inside of don't count).
    public static bool SphereCast(Vector3 pos, float radius, Vector3 dir, float distance, Transform self, out RaycastHit nearest)
    {
        int count = Physics.SphereCastNonAlloc(pos, radius, dir, hits, distance, ~0, QueryTriggerInteraction.Ignore);
        return Nearest(count, self, out nearest);
    }

    // Same for a box (cars).
    public static bool BoxCast(Vector3 center, Vector3 halfExtents, Quaternion rotation, Vector3 dir, float distance,
                               Transform self, out RaycastHit nearest)
    {
        int count = Physics.BoxCastNonAlloc(center, halfExtents, dir, hits, rotation, distance, ~0, QueryTriggerInteraction.Ignore);
        return Nearest(count, self, out nearest);
    }

    static bool Nearest(int count, Transform self, out RaycastHit nearest)
    {
        nearest = default;
        float best = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            RaycastHit h = hits[i];
            if (h.distance <= 0f) continue;                                    // started inside it
            if (self != null && h.collider.transform.IsChildOf(self)) continue;
            if (h.distance < best) { best = h.distance; nearest = h; }
        }
        return best < float.MaxValue;
    }

    // If the sphere ended up inside something (pushed by a hit, a car drove into it), move it out.
    public static Vector3 PushOut(Vector3 pos, float radius, Transform self)
    {
        int count = Physics.OverlapSphereNonAlloc(pos, radius, overlaps, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider c = overlaps[i];
            if (self != null && c.transform.IsChildOf(self)) continue;
            if (c is MeshCollider mesh && !mesh.convex) continue;   // ClosestPoint needs a simple shape

            Vector3 closest = c.ClosestPoint(pos);
            Vector3 away = pos - closest;
            away.y = 0f;
            float d = away.magnitude;
            if (d > 0.0001f)
            {
                if (d < radius) pos += away / d * (radius - d);
            }
            else
            {
                // The center is inside: leave through the nearest side of its bounds.
                Bounds b = c.bounds;
                float left = pos.x - b.min.x, right = b.max.x - pos.x;
                float back = pos.z - b.min.z, front = b.max.z - pos.z;
                float m = Mathf.Min(Mathf.Min(left, right), Mathf.Min(back, front));
                if (m == left) pos.x = b.min.x - radius;
                else if (m == right) pos.x = b.max.x + radius;
                else if (m == back) pos.z = b.min.z - radius;
                else pos.z = b.max.z + radius;
            }
        }
        return pos;
    }

    // True when a sphere here touches nothing solid.
    public static bool IsFree(Vector3 pos, float radius, Transform self)
    {
        int count = Physics.OverlapSphereNonAlloc(pos, radius, overlaps, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (self == null || !overlaps[i].transform.IsChildOf(self)) return false;
        return true;
    }
}
