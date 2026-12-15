using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

public class HapticManager : MonoBehaviour
{
    [Header("Interactables")]
    [SerializeField] private BallController _ball;
    [SerializeField] private XRGrabInteractable _racket;

    [Header("Left Controller")]
    [SerializeField] private XRBaseInteractor _leftInteractor;
    [SerializeField] private HapticImpulsePlayer _leftHaptic;

    [Header("Right Controller")]
    [SerializeField] private XRBaseInteractor _rightInteractor;
    [SerializeField] private HapticImpulsePlayer _rightHaptic;

    [Header("Grip Feedback")]
    [SerializeField, Range(0f, 1f)]
    private float _gripAmplitude = 0.2f;
    [SerializeField] private float _gripDuration = 0.05f;

    [Header("Impact Feedback")]
    [SerializeField, Range(0f, 1f)]
    private float _minImpactAmplitude = 0.15f;
    [SerializeField, Range(0f, 1f)]
    private float _maxImpactAmplitude = 0.8f;
    [SerializeField] private float _impactDuration = 0.05f;
    [SerializeField] private float _minImpactSpeed = 0.5f;
    [SerializeField] private float _maxImpactSpeed = 10f;

    private void OnEnable()
    {
        BindEvents();
    }

    private void OnDisable()
    {
        UnBindEvents();
    }

    private void BindEvents()
    {
        _ball.Grabbed += OnBallGripped;
        _ball.Impacted += OnBallImpacted;
    }

    private void UnBindEvents()
    {
        _ball.Grabbed -= OnBallGripped;
        _ball.Impacted -= OnBallImpacted;
    }

    private void OnBallGripped(IXRSelectInteractor interactor)
    {
        PlayHaptic(
            interactor,
            _gripAmplitude,
            _gripDuration);
    }

    private void OnBallImpacted(BallImpactData data)
    {
        if (data.Type != BallContactType.Blade)
            return;

        if (!_racket.isSelected || _ball.IsHeld)
            return;

        if (data.ImpactSpeed < _minImpactSpeed)
            return;

        float strength = Mathf.InverseLerp(
            _minImpactSpeed,
            _maxImpactSpeed,
            data.ImpactSpeed);

        float amplitude = Mathf.Lerp(
            _minImpactAmplitude,
            _maxImpactAmplitude,
            strength);

        foreach (var interactor in _racket.interactorsSelecting)
        {
            PlayHaptic(
                interactor,
                amplitude,
                _impactDuration);
        }
    }

    private void PlayHaptic(
        IXRSelectInteractor interactor,
        float amplitude,
        float duration)
    {
        if (ReferenceEquals(interactor, _leftInteractor))
        {
            _leftHaptic.SendHapticImpulse(amplitude, duration);
        }
        else if (ReferenceEquals(interactor, _rightInteractor))
        {
            _rightHaptic.SendHapticImpulse(amplitude, duration);
        }
    }
}