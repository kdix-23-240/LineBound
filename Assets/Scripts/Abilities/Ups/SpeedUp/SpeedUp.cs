/// <summary>
/// 能力向上時の速度増加量データを格納するクラス
/// SpeedUpDataのデータを使用する
/// 今後、能力セレクト時に能力のレベルが一定値をこえると、速度の増加量が上がる処理を担う
/// プロパティのgetで↑を実装する予定
/// </summary>
public class SpeedUp
{
    private int[] _speedUpList;
    public int[] SpeedUpList => _speedUpList;

    public SpeedUp(SpeedUpData speedUpData)
    {
        _speedUpList = speedUpData.SpeedUpList;
    }
}