using UnityEngine;

// 必須: SpriteRenderer を要求
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteRendererFillAmount : MonoBehaviour
{
    // シェーダーのプロパティ名
    private static readonly int FillId = Shader.PropertyToID("_FillAmount");

    [Range(0f, 1f)]
    [SerializeField] private float _fillAmount = 1f;

    private SpriteRenderer _sr;
    private MaterialPropertyBlock _mpb;

    // GaugeHandler から参照されるプロパティ
    public float FillAmount
    {
        get
        {
            return _fillAmount;
        }
        set
        {
            float v = Mathf.Clamp01(value);
            if (Mathf.Approximately(_fillAmount, v) == false)
            {
                _fillAmount = v;
                ApplyToRenderer();
            }
        }
    }

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        if (_mpb == null)
        {
            _mpb = new MaterialPropertyBlock();
        }

        ApplyToRenderer();
    }

#if UNITY_EDITOR
    // インスペクタで値を変更したとき即時反映
    private void OnValidate()
    {
        if (_sr == null)
        {
            _sr = GetComponent<SpriteRenderer>();
        }
        if (_mpb == null)
        {
            _mpb = new MaterialPropertyBlock();
        }

        // 0–1に制限
        _fillAmount = Mathf.Clamp01(_fillAmount);

        ApplyToRenderer();
    }
#endif

    // MPBでプロパティを適用（material/sharedMaterial には触らない）
    private void ApplyToRenderer()
    {
        if (_sr == null)
        {
            return;
        }

        _sr.GetPropertyBlock(_mpb);
        _mpb.SetFloat(FillId, _fillAmount);
        _sr.SetPropertyBlock(_mpb);
    }
}
