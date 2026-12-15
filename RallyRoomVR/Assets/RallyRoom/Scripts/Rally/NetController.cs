using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class NetController : MonoBehaviour
{
    private static readonly int ImpactElapsedId =
        Shader.PropertyToID("_ImpactElapsed");

    private static readonly int ImpactStrengthId =
        Shader.PropertyToID("_ImpactStrength");

    private static readonly int ImpactPositionId =
        Shader.PropertyToID("_ImpactPosition");

    private static readonly int ImpactRadiusId =
        Shader.PropertyToID("_ImpactRadius");

    private static readonly int PropagationSpeedId =
        Shader.PropertyToID("_PropagationSpeed");

    [Header("Ball Impact")]
    [SerializeField] private BallController _ball;
    [SerializeField] private float _minImpactSpeed = 0.5f;
    [SerializeField] private float _maxImpactSpeed = 10f;
    
    // 충돌 지점에서의 감쇠 진동 시간 (exp(-Damping * t) 가 충분히 작아지는 시간)
    private const float BaseOscillationDuration = 1.5f;

    private const float MinPropagationSpeed = 0.0001f;

    private MeshRenderer _renderer;
    private MaterialPropertyBlock _propertyBlock;

    private Vector3 _impactPositionOS;
    private float _elapsed;
    private float _strength;
    private float _oscillationDuration;
    private bool _isOscillating;

    private void Awake()
    {
        _renderer = GetComponent<MeshRenderer>();
        _propertyBlock = new MaterialPropertyBlock();

        ApplyProperties();
    }
    
    private void OnEnable()
    {
        BindBallEvents();
    }

    private void OnDisable()
    {
        UnBindBallEvents();
    }

    private void BindBallEvents()
    {
        _ball.Impacted += OnBallImpacted;
    }

    private void UnBindBallEvents()
    {
        _ball.Impacted -= OnBallImpacted;
    }

    private void Update()
    {
        if (!_isOscillating)
            return;

        _elapsed += Time.deltaTime;

        if (_elapsed >= _oscillationDuration)
        {
            _strength = 0f;
            _isOscillating = false;
        }

        ApplyProperties();
    }

    public void Impact(Vector3 worldPosition, float strength)
    {
        _impactPositionOS =
            transform.InverseTransformPoint(worldPosition);

        _elapsed = 0f;
        _strength = Mathf.Clamp01(strength);
        _oscillationDuration =
            BaseOscillationDuration + GetMaxPropagationDelay();
        _isOscillating = _strength > 0f;

        ApplyProperties();
    }

    // ImpactRadius 밖의 정점은 ImpactMask = 0 이므로,
    // 파동이 가장 늦게 도달하는 정점은 반경 경계에 있는 정점이다.
    private float GetMaxPropagationDelay()
    {
        float maxDelay = 0f;

        foreach (Material material in _renderer.sharedMaterials)
        {
            if (material == null
                || !material.HasProperty(ImpactRadiusId)
                || !material.HasProperty(PropagationSpeedId))
                continue;

            float radius = Mathf.Max(
                material.GetFloat(ImpactRadiusId), 0f);

            float speed = Mathf.Max(
                material.GetFloat(PropagationSpeedId), MinPropagationSpeed);

            maxDelay = Mathf.Max(maxDelay, radius / speed);
        }

        return maxDelay;
    }

    // Renderer 단위 PropertyBlock 이므로 그물망(MAT_NetCloth)과
    // 상단 테이프(MAT_NetTape) 서브메시에 동일한 값이 적용된다.
    private void ApplyProperties()
    {
        _renderer.GetPropertyBlock(_propertyBlock);

        _propertyBlock.SetFloat(
            ImpactElapsedId, _elapsed);

        _propertyBlock.SetFloat(
            ImpactStrengthId, _strength);

        _propertyBlock.SetVector(
            ImpactPositionId,
            new Vector4(
                _impactPositionOS.x,
                _impactPositionOS.y,
                _impactPositionOS.z,
                0f));

        _renderer.SetPropertyBlock(_propertyBlock);
    }
    
    private void OnBallImpacted(BallImpactData data)
    {
        if (data.Type != BallContactType.Net)
            return;

        if (_ball.IsHeld)
            return;

        if (data.ImpactSpeed < _minImpactSpeed)
            return;

        float strength = Mathf.InverseLerp(
            _minImpactSpeed,
            _maxImpactSpeed,
            data.ImpactSpeed);

        Impact(data.Point, strength);
    }
}
