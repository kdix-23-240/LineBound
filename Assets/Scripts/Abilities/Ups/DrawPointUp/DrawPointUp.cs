/// <summary>
/// 能力向上時のドローポイント増加量データを格納するクラス
/// DrawPointUpDataのデータを使用する
/// 今後、能力セレクト時に能力のレベルが一定値をこえると、ドローポイントの増加量が上がる処理を担う
/// プロパティのgetで↑を実装する予定
/// </summary>
public class DrawPointUp
{
    private int[] _drawPointUpList;
    public int[] DrawPointUpList => _drawPointUpList;

    public DrawPointUp(DrawPointUpData drawPointUpData)
    {
        _drawPointUpList = drawPointUpData.DrawPointUpList;
    }
}