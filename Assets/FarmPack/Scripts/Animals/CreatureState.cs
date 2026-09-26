namespace Assets.FarmPack.Scripts.Animals
{
    /// <summary>
    /// Creature state. The same parameter controls animation transitions.
    /// </summary>
    public enum CreatureState
    {
        Idle 	= 0,
        Ready 	= 1,
        Walk 	= 2,
        Run 	= 3,
        Death   = 9,
        Custom  = 4
    }
}