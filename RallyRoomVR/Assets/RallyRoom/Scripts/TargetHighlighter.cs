using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRSimpleInteractable))]
public class TargetHighlighter : MonoBehaviour
{
    private XRSimpleInteractable _interactable;
    private Renderer _renderer;
    
    private void Awake()
    {
        CacheComponents();
    }

    private void OnEnable()
    {
        BindInteractableEvents();
    }

    private void Start()
    {
        _renderer.gameObject.SetActive(false);
    }
    
    private void OnDisable()
    {
        UnBindInteractableEvents();
    }

    private void CacheComponents()
    {
        _interactable = GetComponent<XRSimpleInteractable>();
        _renderer = GetComponentInChildren<Renderer>();
    }

    private void BindInteractableEvents()
    {
        _interactable.firstHoverEntered.AddListener(OnFirstHoverEntered);
        _interactable.lastHoverExited.AddListener(OnLastHoverExited);
    }

    private void UnBindInteractableEvents()
    {
        _interactable.firstHoverEntered.RemoveListener(OnFirstHoverEntered);
        _interactable.lastHoverExited.RemoveListener(OnLastHoverExited);
    }

    private void OnFirstHoverEntered(HoverEnterEventArgs args)
    {
        _renderer.gameObject.SetActive(true);
    }

    private void OnLastHoverExited(HoverExitEventArgs args)
    {
        _renderer.gameObject.SetActive(false);
    }
}
