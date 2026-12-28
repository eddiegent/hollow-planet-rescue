using System;
using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>Vector helpers for moving things around a sphere.</summary>
    public static class Geo
    {
        /// <summary>Rotates v around a unit axis. Same handedness as Quaternion.AngleAxis.</summary>
        public static Vector3 Rotate(Vector3 v, Vector3 axis, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return v * c + Vector3.Cross(axis, v) * s + axis * (Vector3.Dot(axis, v) * (1f - c));
        }

        public static Vector3 AnyTangent(Vector3 up)
        {
            Vector3 other = Mathf.Abs(up.y) < 0.9f ? Vector3.up : Vector3.right;
            return Vector3.Cross(up, other).normalized;
        }

        /// <summary>Part of v that lies along the surface, as a unit vector.</summary>
        public static Vector3 Tangent(Vector3 v, Vector3 up)
        {
            Vector3 t = v - up * Vector3.Dot(v, up);
            return t.sqrMagnitude < 1e-10f ? AnyTangent(up) : t.normalized;
        }

        public static float AngleDeg(Vector3 a, Vector3 b)
        {
            float m = Mathf.Sqrt(a.sqrMagnitude * b.sqrMagnitude);
            return m < 1e-12f ? 0f : Mathf.Acos(Mathf.Clamp(Vector3.Dot(a, b) / m, -1f, 1f)) * Mathf.Rad2Deg;
        }

        /// <summary>Carries v along as "up" moves from one unit vector to another.</summary>
        public static Vector3 Transport(Vector3 v, Vector3 fromUp, Vector3 toUp)
        {
            Vector3 axis = Vector3.Cross(fromUp, toUp);
            float s = axis.magnitude;
            if (s < 1e-8f) return v;
            return Rotate(v, axis / s, Mathf.Atan2(s, Vector3.Dot(fromUp, toUp)) * Mathf.Rad2Deg);
        }

        /// <summary>Moves over the surface toward goal, changing altitude separately, so nothing cuts through the planet.</summary>
        public static Vector3 StepOver(Vector3 pos, Vector3 goal, float horizontal, float goalRadius, float vertical)
        {
            float radius = pos.magnitude;
            Vector3 up = pos / radius;
            float arc = AngleDeg(up, goal) * Mathf.Deg2Rad * radius;
            float step = Mathf.Min(horizontal, arc);
            Vector3 dir = Tangent(goal, up);
            float angle = step / radius;
            Vector3 newUp = (up * Mathf.Cos(angle) + dir * Mathf.Sin(angle)).normalized;
            return newUp * Mathf.MoveTowards(radius, goalRadius, vertical);
        }

        /// <summary>
        /// Where a direction sits on the radar globe, given the ship's axes: Y is up from the ship, Z is ahead.
        /// Angles close to the ship are spread out, so nearby trouble does not pile up in one spot.
        /// </summary>
        public static Vector3 RadarDirection(Vector3 pos, Vector3 right, Vector3 up, Vector3 ahead)
        {
            float angle = AngleDeg(up, pos) / 180f;
            Vector3 t = Tangent(pos, up);
            float spread = Mathf.Exp(Mathf.Log(Mathf.Max(angle, 1e-5f)) * 0.6f) * Mathf.PI;
            float side = Mathf.Sin(spread);
            return new Vector3(Vector3.Dot(t, right) * side, Mathf.Cos(spread), Vector3.Dot(t, ahead) * side);
        }

        /// <summary>Towards the sun, or towards the lamps deep underground. The same sum as in Light.cginc.</summary>
        public static Vector3 Sun(Vector3 pos)
        {
            Vector3 up = pos.normalized, side = Vector3.Cross(up, new Vector3(0.36f, 0.80f, 0.48f));
            return Vector3.Lerp(up + side * 0.25f, (up * 0.5f + side).normalized, Smooth(236f, 252f, pos.magnitude)).normalized;
        }

        public static float SegmentDistance(Vector3 a, Vector3 b, Vector3 p)
        {
            Vector3 ab = b - a;
            float len = ab.sqrMagnitude;
            float t = len < 1e-9f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / len);
            return (a + ab * t - p).magnitude;
        }

        public static float Range(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        public static Vector3 RandomDir(System.Random rng)
        {
            float z = Range(rng, -1f, 1f), a = Range(rng, 0f, Mathf.PI * 2f), r = Mathf.Sqrt(1f - z * z);
            return new Vector3(r * Mathf.Cos(a), z, r * Mathf.Sin(a));
        }

        public static float Smooth(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / (to - from));
            return t * t * (3f - 2f * t);
        }
    }
}
