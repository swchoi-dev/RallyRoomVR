using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(XRGrabInteractable), typeof(TrailRenderer), typeof(Rigidbody))]
public class BallController : MonoBehaviour
{
    [SerializeField] private Transform _spawnPoint;
    
    [Header("Hit Settings")]
    [SerializeField, Range(0.1f, 1f)]
    private float _hitSpeedMultiplier = 0.7f;

    [SerializeField, Min(0.1f)]
    private float _maxHitSpeed = 6f;
    
    private XRGrabInteractable _grabInteractable;
    private TrailRenderer _trailRenderer;
    private Rigidbody _rigidbody;
    private readonly WaitForEndOfFrame _waitForEndOfFrame = new WaitForEndOfFrame();

    public event Action<IXRSelectInteractor> Grabbed;
    public event Action Released;
    public event Action<BallImpactData> Impacted;

    public bool IsHeld => _grabInteractable.isSelected;
    public Vector3 Position => _rigidbody.position;
    public Vector3 Velocity => _rigidbody.linearVelocity;
    
    public void ResetToSpawn()
    {
        if (!IsHeld)
        {
            PlaceAtSpawn();
            return;
        }

        // XRGrabInteractable은 Select 해제 프레임의 LateUpdate에서 Throw 속도를 적용하므로
        // 선택을 취소한 뒤 프레임 끝에서 위치·속도를 초기화한다.
        _grabInteractable.interactionManager.CancelInteractableSelection((IXRSelectInteractable)_grabInteractable);
        StartCoroutine(PlaceAtSpawnAtEndOfFrame());
    }

    public void Launch(Vector3 velocity)
    {
        // 회전이 남아 있으면 바운스 방향이 달라지므로 회전을 제거해 계산한 궤적을 따르게 한다.
        _rigidbody.linearVelocity = velocity;
        _rigidbody.angularVelocity = Vector3.zero;
    }

    private void Awake()
    {
        CacheComponents();
    }

    private void OnEnable()
    {
        BindInteractableEvents();
    }

    private void OnDisable()
    {
        UnBindInteractableEvents();
    }

    private void OnCollisionEnter(Collision collision)
    {
        BallContactType type = GetContactType(collision.collider);
        
        if (type == BallContactType.None)
            return;

        if (collision.contactCount == 0)
            return;
        
        ContactPoint contact = collision.contacts[0];
        
        BallImpactData data = new(
            type,
            contact.point,
            contact.normal,
            collision.relativeVelocity.magnitude,
            collision.collider);
        
        if (type == BallContactType.Blade && !IsHeld)
        {
            AdjustHitVelocity();
        }
        
        Impacted?.Invoke(data);
    }

    private void CacheComponents()
    {
        _grabInteractable = GetComponent<XRGrabInteractable>();
        _trailRenderer = GetComponent<TrailRenderer>();
        _rigidbody = GetComponent<Rigidbody>();
    }

    private void BindInteractableEvents()
    {
        _grabInteractable.firstSelectEntered.AddListener(OnSelectEnter);
        _grabInteractable.lastSelectExited.AddListener(OnSelectExit);
    }

    private void UnBindInteractableEvents()
    {
        _grabInteractable.firstSelectEntered.RemoveListener(OnSelectEnter);
        _grabInteractable.lastSelectExited.RemoveListener(OnSelectExit);
    }

    private void OnSelectEnter(SelectEnterEventArgs args)
    {
        // 손에 든 동안의 궤적은 그리지 않고, 놓는 순간부터 비행 궤적을 그린다.
        _trailRenderer.emitting = false;
        _trailRenderer.Clear();
        
        Grabbed?.Invoke(args.interactorObject);
    }

    private void OnSelectExit(SelectExitEventArgs args)
    {
        _trailRenderer.emitting = true;
        Released?.Invoke();
    }

    private IEnumerator PlaceAtSpawnAtEndOfFrame()
    {
        yield return _waitForEndOfFrame;
        PlaceAtSpawn();
    }

    private void PlaceAtSpawn()
    {
        _rigidbody.linearVelocity = Vector3.zero;
        _rigidbody.angularVelocity = Vector3.zero;
        _rigidbody.position = _spawnPoint.position;
        _rigidbody.rotation = _spawnPoint.rotation;
        transform.SetPositionAndRotation(_spawnPoint.position, _spawnPoint.rotation);
        _rigidbody.Sleep();
        _trailRenderer.Clear();
    }
    
    private BallContactType GetContactType(Collider other)
    {
        return other.TryGetComponent<BallContactTarget>(out var target)
            ? target.ContactType
            : BallContactType.None;
    }
    
    private void AdjustHitVelocity()
    {
        Vector3 velocity =
            _rigidbody.linearVelocity * _hitSpeedMultiplier;

        _rigidbody.linearVelocity =
            Vector3.ClampMagnitude(velocity, _maxHitSpeed);
    }
}
