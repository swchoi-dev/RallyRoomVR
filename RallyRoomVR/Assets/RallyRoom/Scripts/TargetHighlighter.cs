using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRSimpleInteractable), typeof(Renderer))]
public class TargetHighlighter : MonoBehaviour
{
    [SerializeField] private Color _highlightColor = Color.red;

    private Color _originalColor;
    private XRSimpleInteractable _interactable;
    private Renderer _renderer;
    
    private void Awake()
    {
        CacheComponents();
        Initialzie();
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
        _interactable = GetComponent<XRSimpleInteractable>();
        _renderer = GetComponent<Renderer>();
    }

    private void Initialzie()
    {
        _originalColor = _renderer.material.color;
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
        _renderer.material.color = _highlightColor;
    }

    private void OnLastHoverExited(HoverExitEventArgs args)
    {
        _renderer.material.color = _originalColor;
    }
}
