using R3;

public class PlayerStats
{
    public ReactiveProperty<float> Health = new(100);
    
    private void OnEnable()
    {
        Health.Value = 100;
    }
    
    public void TakeDamage(float damage)
    {
        Health.Value -= damage;
        if (Health.Value < 0) Health.Value = 0;
    }
}