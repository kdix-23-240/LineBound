using UnityEngine;
using UnityEngine.UI;
public class TimerView : MonoBehaviour
{
    [SerializeField] private Text _timerText;
    [SerializeField] private GameObject _gameClearPopup;

    /// <summary>
    /// タイマーの表示を更新する
    /// time: 残り時間（秒）
    /// 引数は秒数で受け取る
    /// 表示は0:00の形式で行う
    /// 例: 90秒 -> 1:30
    /// </summary>
    /// <param name="time"></param>
    public void UpdateTimer(int time)
    {
        int minutes = time / 60;
        int seconds = time % 60;
        _timerText.text = $"Time:{minutes:D1}:{seconds:D2}";
        if (time <= 0)
        {
            _gameClearPopup.SetActive(true);
        }
    }
}