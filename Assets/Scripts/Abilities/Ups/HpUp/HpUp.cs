/// <summary>
/// 能力向上時のHP増加量データを格納するクラス
/// HpUpDataのデータを使用する
/// 今後、能力セレクト時に能力のレベルが一定値をこえると、HPの増加量が上がる処理を担う
/// プロパティのgetで↑を実装する予定
/// </summary>
public class HpUp
{
    private int[] _hpUpList;
    public int[] HpUpList => _hpUpList;

    public HpUp(HpUpData hpUpData)
    {
        _hpUpList = hpUpData.HpUpList;
    }
}