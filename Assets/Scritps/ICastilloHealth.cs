using System;

namespace Scritps
{
    public interface ICastilloHealth
    {
        float CurrentHealth { get; }
        float MaxHealth { get; }
        event Action<float> HealthChanged;
    }
}
