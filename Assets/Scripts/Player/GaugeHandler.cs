using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using R3;

public class GaugeHandler : MonoBehaviour
{
    [Header("Gauge UI")]
    [SerializeField] private Image HPGuageFillArea;
    [SerializeField] private SpriteRendererFillAmount DPGuageFillArea;
    [SerializeField] private Image EXPGaugeFillArea;
    [SerializeField] private Image TimeGaugeFillArea;
    [SerializeField] private TextMeshProUGUI ScoreText;

    [Header("Time Text UI")]
    [SerializeField] private TextMeshProUGUI TimeText; // 時間表示用テキスト（即時更新）

    [Header("Runtime Current Values (Editable in Inspector)")]
    [SerializeField] private float currentHP = 100f;
    [SerializeField] private float currentDP = 100f;
    [SerializeField] private float currentEXP = 0f;
    [SerializeField] private int currentTime = 60;
    [SerializeField] private int currentScore = 0;

    [Header("Max Values")]
    [SerializeField] private float maxHP = 100f;
    [SerializeField] private float maxDP = 100f;
    [SerializeField] private float maxEXP = 100f;
    [SerializeField] private int maxTime = 60;

    [Header("Tween Settings")]
    public float tweenDuration = 0.3f;

    // Reactive Properties
    public ReactiveProperty<float> HP { get; private set; }
    public ReactiveProperty<float> DP { get; private set; }
    public ReactiveProperty<float> EXP { get; private set; }
    public ReactiveProperty<int> Time { get; private set; }
    public ReactiveProperty<int> Score { get; private set; }

    private void Awake()
    {
        // 初期化
        HP = new ReactiveProperty<float>(currentHP);
        DP = new ReactiveProperty<float>(currentDP);
        EXP = new ReactiveProperty<float>(currentEXP);
        Time = new ReactiveProperty<int>(currentTime);
        Score = new ReactiveProperty<int>(currentScore);
    }

    private void Start()
    {
        // 初期通知
        HP.ForceNotify();
        DP.ForceNotify();
        EXP.ForceNotify();
        Time.ForceNotify();
        Score.ForceNotify();

        // HP: Gaugeをアニメーション更新
        HP.Subscribe(value =>
        {
            float fill = Mathf.Clamp01(value / maxHP);
            if (HPGuageFillArea != null)
            {
                HPGuageFillArea.DOFillAmount(fill, tweenDuration);
            }
        });

        // DP: SpriteRendererFillAmountをアニメーション更新
        DP.Subscribe(value =>
        {
            float fill = Mathf.Clamp01(value / maxDP);
            DOTween.To(
                () => DPGuageFillArea != null ? DPGuageFillArea.FillAmount : 0f,
                x =>
                {
                    if (DPGuageFillArea != null)
                    {
                        DPGuageFillArea.FillAmount = x;
                    }
                },
                fill,
                tweenDuration
            );
        });

        // EXP: Gaugeをアニメーション更新
        EXP.Subscribe(value =>
        {
            float fill = Mathf.Clamp01(value / maxEXP);
            if (EXPGaugeFillArea != null)
            {
                EXPGaugeFillArea.DOFillAmount(fill, tweenDuration);
            }
        });

        // Time: Gaugeはアニメーション、テキストは即時反映
        Time.Subscribe(value =>
        {
            float fill = Mathf.Clamp01((float)value / maxTime);
            if (TimeGaugeFillArea != null)
            {
                TimeGaugeFillArea.DOFillAmount(fill, tweenDuration);
            }

            if (TimeText != null)
            {
                TimeText.text = value.ToString(); // 即時更新
            }
        });

        // Score: 即時反映
        Score.Subscribe(value =>
        {
            if (ScoreText != null)
            {
                ScoreText.text = value.ToString();
            }
        });
    }

    private void Update()
    {
        // インスペクタ変更の反映
        HP.Value = currentHP;
        DP.Value = currentDP;
        EXP.Value = currentEXP;
        Time.Value = currentTime;
        Score.Value = currentScore;
    }

    // 外部アクセス用のsetter
    public void SetHP(float value)
    {
        currentHP = value;
        HP.Value = value;
    }

    public void SetMaxHP(float value)
    {
        maxHP = value;
    }

    public void SetDP(float value)
    {
        currentDP = value;
        DP.Value = value;
    }

    public void SetMaxDP(float value)
    {
        maxDP = value;
    }

    public void SetEXP(float value)
    {
        currentEXP = value;
        EXP.Value = value;
    }

    public void SetMaxEXP(float value)
    {
        maxEXP = value;
    }

    public void SetTime(int value)
    {
        currentTime = value;
        Time.Value = value; // テキストは即時更新される
    }

    public void SetMaxTime(int value)
    {
        maxTime = value;
    }

    public void SetScore(int value)
    {
        currentScore = value;
        Score.Value = value;
    }

    // 時間テキストを直接設定するセッター（任意フォーマット用）
    public void SetTimeText(string text)
    {
        if (TimeText != null)
        {
            TimeText.text = text;
        }
    }
}
