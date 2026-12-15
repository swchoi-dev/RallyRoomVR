using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class ReceiveEffect : MonoBehaviour
{
    private static readonly int BaseColorId =
        Shader.PropertyToID("_BaseColor");

    [SerializeField] private ReceiveController _receiveController;

    [Header("Flash Settings")]
    [SerializeField] private Color _impactColor =
        new Color(0.29f, 0.87f, 0.5f, 0.6f);

    [SerializeField, Min(0.01f)]
    private float _duration = 0.3f;

    private MeshRenderer _renderer;
    private MaterialPropertyBlock _propertyBlock;

    private float _elapsed;
    private bool _isPlaying;

    private void Awake()
    {
        _renderer = GetComponent<MeshRenderer>();
        _propertyBlock = new MaterialPropertyBlock();

        _renderer.enabled = false;
    }

    private void OnEnable()
    {
        _receiveController.BallReturned += PlayEffect;
    }

    private void OnDisable()
    {
        _receiveController.BallReturned -= PlayEffect;

        _isPlaying = false;
        _renderer.enabled = false;
    }

    private void Update()
    {
        if (!_isPlaying)
            return;

        _elapsed += Time.deltaTime;

        float progress = Mathf.Clamp01(_elapsed / _duration);
        float intensity = 1f - progress;

        // 처음에는 빠르게 어두워지고 점차 사라진다.
        intensity *= intensity;

        ApplyColor(intensity);

        if (progress >= 1f)
        {
            _isPlaying = false;
            _renderer.enabled = false;
        }
    }

    private void PlayEffect()
    {
        _elapsed = 0f;
        _isPlaying = true;

        ApplyColor(1f);
        _renderer.enabled = true;
    }

    private void ApplyColor(float intensity)
    {
        Color color = _impactColor;
        color.a *= intensity;

        _renderer.GetPropertyBlock(_propertyBlock);
        _propertyBlock.SetColor(BaseColorId, color);
        _renderer.SetPropertyBlock(_propertyBlock);
    }
}