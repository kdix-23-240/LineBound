using UnityEngine;

public class TrailController : MonoBehaviour
{
    [SerializeField] TrailRenderer _trailRenderer;

    public void ToggleTrail(bool enable)
    {
        if (_trailRenderer != null)
        {
            _trailRenderer.enabled = enable;
        }
    }

    public void ClearTrail()
    {
        if (_trailRenderer != null)
        {
            _trailRenderer.Clear();
        }
    }
}
