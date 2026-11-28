using System;

namespace QuantumRoom.Quantum
{
    /// <summary>
    /// Źródło losowości dla pomiarów. Wstrzykiwane, aby testy mogły być deterministyczne.
    /// </summary>
    public interface IRandomSource
    {
        /// <summary>Liczba z przedziału [0, 1).</summary>
        double NextDouble();
    }

    /// <summary>Domyślne źródło oparte na <see cref="System.Random"/>.</summary>
    public sealed class SystemRandomSource : IRandomSource
    {
        private readonly Random _random;

        public SystemRandomSource() { _random = new Random(); }
        public SystemRandomSource(int seed) { _random = new Random(seed); }

        public double NextDouble() => _random.NextDouble();
    }
}
