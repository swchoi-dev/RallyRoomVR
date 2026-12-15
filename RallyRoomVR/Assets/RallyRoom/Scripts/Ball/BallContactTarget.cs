using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public class BallContactTarget : MonoBehaviour
{
    [SerializeField] private BallContactType _contactType;
    
    public BallContactType ContactType => _contactType;
}
