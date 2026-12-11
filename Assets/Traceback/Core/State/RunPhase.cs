namespace Traceback.Core
{
    public enum RunPhase
    {
        Map,
        Combat,
        Reward,
        Victory,
        Defeat
    }

    public enum DefeatReason
    {
        None,
        IntegrityDepleted,
        Lockdown
    }
}
