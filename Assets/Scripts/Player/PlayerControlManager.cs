using UnityEngine;

public class PlayerControlManager : MonoBehaviour
{
    public static PlayerControlManager Instance;

    public bool CanMove { get; private set; } = true;
    public bool CanUseSkills { get; private set; } = true;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void DisableAllControls()
    {
        CanMove = false;
        CanUseSkills = false;
    }

    public void EnableAllControls()
    {
        CanMove = true;
        CanUseSkills = true;
    }
}
