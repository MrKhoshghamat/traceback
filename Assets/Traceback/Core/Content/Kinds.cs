namespace Traceback.Core
{
    public enum EffectKind
    {
        Damage,
        DirectDamage,
        Shield,
        Draw,
        Bandwidth
    }

    public enum IntentKind
    {
        Attack,
        Shield,
        Trace
    }

    public enum NodeKind
    {
        Start,
        Branch,
        Boss
    }
}
