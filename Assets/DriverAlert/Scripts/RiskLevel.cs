namespace DriverAlert
{
    /// <summary>Same 0/1/2 mapping used in the original synopsis.</summary>
    public enum RiskLevel
    {
        Green = 0,   // safe
        Yellow = 1,  // caution
        Orange = 2, // high risk
        Red = 3      // imminent threat
    }
}
