using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(XRGrabInteractable), typeof(TrailRenderer))]
public class BallController : MonoBehaviour
{
    private XRGrabInteractable _grabInteractable;
    private TrailRenderer _trailRenderer;

    public void ResetBallTrail()
    {
        _trailRenderer.gameObject.SetActive(false);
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

    private void CacheComponents()
    {
        _grabInteractable = GetComponent<XRGrabInteractable>();
        _trailRenderer = GetComponent<TrailRenderer>();
    }

    private void BindInteractableEvents()
    {
        _grabInteractable.firstSelectEntered.AddListener(OnSelectEnter);
    }

    private void UnBindInteractableEvents()
    {
        _grabInteractable.lastSelectExited.AddListener(OnSelectExit);
    }

    private void OnSelectEnter(SelectEnterEventArgs interactor)
    {
        _trailRenderer.gameObject.SetActive(true);
    }

    private void OnSelectExit(SelectExitEventArgs interactor)
    {
        _trailRenderer.gameObject.SetActive(false);
    }
}
