using UnityEngine;

public readonly struct BallImpactData
{
    public BallContactType Type { get; }
    public Vector3 Point { get; }
    public Vector3 Normal { get; }
    public float ImpactSpeed { get; }
    public Collider Collider { get; }

    public BallImpactData(
        BallContactType type,
        Vector3 point,
        Vector3 normal,
        float impactSpeed,
        Collider collider)
    {
        Type = type;
        Point = point;
        Normal = normal;
        ImpactSpeed = impactSpeed;
        Collider = collider;
    }
}
