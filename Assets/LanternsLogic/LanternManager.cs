using System.Collections.Generic;

public class LanternManager
{
    private static LanternManager _instance;
    public static LanternManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = new LanternManager();
            }
            return _instance;
        }
    }

    private List<Lantern> _lanterns = new List<Lantern>();

    private LanternManager() { }

    public void RegisterLantern(Lantern lantern)
    {
        if (lantern != null && !_lanterns.Contains(lantern))
        {
            _lanterns.Add(lantern);
        }
    }

    public void UnregisterLantern(Lantern lantern)
    {
        if (lantern != null)
        {
            _lanterns.Remove(lantern);
        }
    }

    public List<Lantern> GetLanterns()
    {
        _lanterns.RemoveAll(l => l == null);
        return _lanterns;
    }

    public int GetLanternCount()
    {
        _lanterns.RemoveAll(l => l == null);
        return _lanterns.Count;
    }
}
