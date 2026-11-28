using System;
using System.Numerics;
using NUnit.Framework;
using QuantumRoom.Quantum;

namespace QuantumRoom.Tests
{
    /// <summary>Losowanie z ustalonej sekwencji – pełna kontrola wyniku pomiaru w testach.</summary>
    internal sealed class FixedRandomSource : IRandomSource
    {
        private readonly double[] _values;
        private int _index;

        public FixedRandomSource(params double[] values) { _values = values; }

        public double NextDouble() => _values[_index++ % _values.Length];
    }

    [TestFixture]
    public class StateVectorTests
    {
        private const double Tol = 1e-9;
        private static readonly double InvSqrt2 = 1.0 / Math.Sqrt(2.0);

        [Test]
        public void NewState_IsZero()
        {
            var s = new StateVector(1);
            Assert.AreEqual(1.0, s.Probability(0), Tol);
            Assert.AreEqual(0.0, s.Probability(1), Tol);
        }

        [Test]
        public void H_OnZero_GivesPlusState_WithEqualProbabilities()
        {
            var s = new StateVector(1);
            s.Apply(Gates.H, 0);

            Assert.AreEqual(InvSqrt2, s.GetAmplitude(0).Real, Tol);
            Assert.AreEqual(InvSqrt2, s.GetAmplitude(1).Real, Tol);
            Assert.AreEqual(0.5, s.Probability(0), Tol);
            Assert.AreEqual(0.5, s.Probability(1), Tol);
        }

        [Test]
        public void X_FlipsZeroToOne()
        {
            var s = new StateVector(1);
            s.Apply(Gates.X, 0);
            Assert.AreEqual(1.0, s.Probability(1), Tol);
        }

        [Test]
        public void HH_ReturnsToZero_Interference()
        {
            var s = new StateVector(1);
            s.Apply(Gates.H, 0);
            s.Apply(Gates.H, 0);
            Assert.AreEqual(1.0, s.Probability(0), Tol);
        }

        [Test]
        public void HZH_EqualsX()
        {
            var s = new StateVector(1);
            s.Apply(Gates.H, 0);
            s.Apply(Gates.Z, 0);
            s.Apply(Gates.H, 0);
            Assert.AreEqual(1.0, s.Probability(1), Tol);
        }

        [Test]
        public void Norm_IsPreserved_AfterManyGates()
        {
            var s = new StateVector(2);
            Gate[] sequence = { Gates.H, Gates.Z, Gates.X, Gates.H, Gates.H, Gates.Z };
            for (int i = 0; i < sequence.Length; i++)
            {
                s.Apply(sequence[i], i % 2);
                Assert.AreEqual(1.0, s.TotalProbability(), Tol);
            }
        }

        [Test]
        public void MeasureAll_Collapses_AndRepeatedMeasurementGivesSameResult()
        {
            var s = new StateVector(1);
            s.Apply(Gates.H, 0);

            int first = s.MeasureAll(new FixedRandomSource(0.9)); // 0.9 ≥ 0.5 → wynik 1
            Assert.AreEqual(1, first);
            Assert.AreEqual(1.0, s.Probability(1), Tol);

            // Po kolapsie żadne losowanie nie zmieni wyniku.
            int second = s.MeasureAll(new FixedRandomSource(0.0));
            Assert.AreEqual(first, second);
        }

        [Test]
        public void MeasureAll_LowRandom_GivesZero()
        {
            var s = new StateVector(1);
            s.Apply(Gates.H, 0);
            Assert.AreEqual(0, s.MeasureAll(new FixedRandomSource(0.1)));
            Assert.AreEqual(1.0, s.Probability(0), Tol);
        }

        [Test]
        public void Reset_PreparesFreshZeroState()
        {
            var s = new StateVector(1);
            s.Apply(Gates.X, 0);
            s.Reset();
            Assert.AreEqual(1.0, s.Probability(0), Tol);
        }

        [Test]
        public void PlusState_Statistics_AreAboutFiftyFifty()
        {
            var rng = new SystemRandomSource(12345);
            const int shots = 10000;
            int zeros = 0;

            for (int i = 0; i < shots; i++)
            {
                var s = new StateVector(1);
                s.Apply(Gates.H, 0);
                if (s.MeasureAll(rng) == 0) zeros++;
            }

            double ratio = (double)zeros / shots;
            Assert.IsTrue(ratio > 0.48 && ratio < 0.52, $"Udział zer: {ratio}");
        }

        [Test]
        public void TwoQubits_GateOnQ1_ChangesHighBit()
        {
            var s = new StateVector(2);
            s.Apply(Gates.X, 1);
            Assert.AreEqual(1.0, s.Probability(2), Tol); // indeks 2 = |10⟩
            Assert.AreEqual("10", s.BasisLabel(2));
        }

        [Test]
        public void MeasureSingleQubit_KeepsOtherQubitSuperposition()
        {
            var s = new StateVector(2);
            s.Apply(Gates.H, 0);
            s.Apply(Gates.H, 1);

            int r = s.Measure(0, new FixedRandomSource(0.1)); // P(q0=1)=0.5, 0.1 < 0.5 → 1
            Assert.AreEqual(1, r);
            Assert.AreEqual(1.0, s.ProbabilityOfOne(0), Tol);
            Assert.AreEqual(0.5, s.ProbabilityOfOne(1), Tol);
            Assert.AreEqual(1.0, s.TotalProbability(), Tol);
        }

        [Test]
        public void FromAmplitudes_RejectsUnnormalizedState()
        {
            Assert.Throws<ArgumentException>(() => StateVector.FromAmplitudes(1, 1));
        }

        [Test]
        public void Apply_RejectsQubitOutOfRange()
        {
            var s = new StateVector(1);
            Assert.Throws<ArgumentOutOfRangeException>(() => s.Apply(Gates.X, 1));
        }
    }

    [TestFixture]
    public class GateTests
    {
        [Test]
        public void StandardGates_AreUnitary()
        {
            Assert.IsTrue(Gates.I.IsUnitary());
            Assert.IsTrue(Gates.X.IsUnitary());
            Assert.IsTrue(Gates.Z.IsUnitary());
            Assert.IsTrue(Gates.H.IsUnitary());
        }

        [Test]
        public void NonUnitaryMatrix_IsRejected()
        {
            Assert.Throws<ArgumentException>(() => new Gate("BAD", 1, 1, 0, 1));
        }
    }

    [TestFixture]
    public class CircuitTests
    {
        private const double Tol = 1e-9;

        [Test]
        public void Experiment01_PreparedCircuit_GivesPlusState()
        {
            var circuit = new Circuit(1).Add(Gates.H);
            var s = circuit.Prepare();
            Assert.AreEqual(0.5, s.Probability(0), Tol);
            Assert.AreEqual(0.5, s.Probability(1), Tol);
        }

        [Test]
        public void Prepare_AlwaysStartsFresh()
        {
            var circuit = new Circuit(1).Add(Gates.H);
            var a = circuit.Prepare();
            a.MeasureAll(new FixedRandomSource(0.9));
            var b = circuit.Prepare();
            Assert.AreEqual(0.5, b.Probability(1), Tol);
        }

        [Test]
        public void PrepareWithHistory_ContainsInitialAndEachStep()
        {
            var circuit = new Circuit(1).Add(Gates.X).Add(Gates.H);
            var history = circuit.PrepareWithHistory();

            Assert.AreEqual(3, history.Count);
            Assert.AreEqual(1.0, history[0].Probability(0), Tol);
            Assert.AreEqual(1.0, history[1].Probability(1), Tol);
            Assert.AreEqual(-1.0 / Math.Sqrt(2.0), history[2].GetAmplitude(1).Real, Tol);
        }
    }

    [TestFixture]
    public class InterferenceAndMidCircuitMeasurementTests
    {
        private const double Tol = 1e-9;

        [Test]
        public void HH_GivesCertainZero_Interference()
        {
            var c = new Circuit(1).Add(Gates.H).Add(Gates.H);
            Assert.AreEqual(0.0, c.ProbabilityOfOne(0), Tol);
        }

        [Test]
        public void X_DoesNotChangePlusState()
        {
            // „Odwrócenie ukrytej monety” nic nie daje: X|+⟩ = |+⟩.
            var c = new Circuit(1).Add(Gates.H).Add(Gates.X);
            Assert.AreEqual("|+⟩", DiracFormatter.ShortName(c.Prepare()));
            Assert.AreEqual(0.5, c.ProbabilityOfOne(0), Tol);
        }

        [Test]
        public void MeasurementBetweenH_DestroysInterference()
        {
            var c = new Circuit(1).Add(Gates.H).AddMeasurement().Add(Gates.H);
            Assert.AreEqual(0.5, c.ProbabilityOfOne(0), Tol);
        }

        [Test]
        public void BranchHistory_SplitsOnMeasurement()
        {
            var history = new Circuit(1).Add(Gates.H).AddMeasurement().Add(Gates.H).BranchHistory();

            Assert.AreEqual(4, history.Count);
            Assert.AreEqual(1, history[1].Count);   // po H: jedna gałąź |+⟩
            Assert.AreEqual(2, history[2].Count);   // po M: |0⟩ i |1⟩, po 50%
            Assert.AreEqual(0.5, history[2][0].Probability, Tol);
            Assert.AreEqual(0.5, history[2][1].Probability, Tol);
            Assert.AreEqual(2, history[3].Count);   // po H: |+⟩ i |−⟩
        }

        [Test]
        public void BranchHistory_MergesIdenticalStates()
        {
            // Pomiar stanu bazowego nie rozgałęzia, a dwa pomiary z rzędu nie mnożą gałęzi.
            var history = new Circuit(1).Add(Gates.H).AddMeasurement().AddMeasurement().BranchHistory();
            Assert.AreEqual(2, history[3].Count);
            Assert.AreEqual(1, new Circuit(1).Add(Gates.X).AddMeasurement().FinalBranches().Count);
        }

        [Test]
        public void Prepare_WithoutRandom_RejectsMidCircuitMeasurement()
        {
            var c = new Circuit(1).Add(Gates.H).AddMeasurement();
            Assert.Throws<InvalidOperationException>(() => c.Prepare());
            Assert.Throws<InvalidOperationException>(() => c.PrepareWithHistory());
        }

        [Test]
        public void Prepare_WithRandom_CollapsesAtMeasurement()
        {
            var c = new Circuit(1).Add(Gates.H).AddMeasurement();
            var s = c.Prepare(new FixedRandomSource(0.1)); // 0.1 < 0.5 → 1
            Assert.AreEqual(1.0, s.Probability(1), Tol);
        }

        [Test]
        public void Collapse_ProjectsAndRenormalizes()
        {
            var s = new Circuit(1).Add(Gates.H).Prepare();
            s.Collapse(0, 0);
            Assert.AreEqual(1.0, s.Probability(0), Tol);
            Assert.Throws<InvalidOperationException>(() => s.Collapse(0, 1));
        }
    }

    [TestFixture]
    public class RotationAndStatisticsTests
    {
        private const double Tol = 1e-9;

        [Test]
        public void R_ComposesRotations_25_75_100()
        {
            Assert.AreEqual(0.25, new Circuit(1).Add(Gates.R).ProbabilityOfOne(0), Tol);
            Assert.AreEqual(0.75, new Circuit(1).Add(Gates.R).Add(Gates.R).ProbabilityOfOne(0), Tol);
            Assert.AreEqual(1.0, new Circuit(1).Add(Gates.R).Add(Gates.R).Add(Gates.R).ProbabilityOfOne(0), Tol);
        }

        [Test]
        public void R_OnOne_AlsoGives75()
        {
            Assert.AreEqual(0.75, new Circuit(1).Add(Gates.X).Add(Gates.R).ProbabilityOfOne(0), Tol);
        }

        [Test]
        public void Ry_IsUnitary()
        {
            Assert.IsTrue(Gates.R.IsUnitary());
            Assert.IsTrue(Gates.Ry("T", 1.234).IsUnitary());
        }

        [Test]
        public void AcceptedCountRange_HandlesFloatingPointEdges()
        {
            var (min, max) = Statistics.AcceptedCountRange(60, 0.75, 0.10);
            Assert.AreEqual(39, min);
            Assert.AreEqual(51, max);
        }

        [Test]
        public void BinomialProbability_MatchesKnownValues()
        {
            // B(2, 0.5): P(K=1) = 0.5, P(0..2) = 1
            Assert.AreEqual(0.5, Statistics.BinomialProbabilityInRange(2, 0.5, 1, 1), Tol);
            Assert.AreEqual(1.0, Statistics.BinomialProbabilityInRange(2, 0.5, 0, 2), Tol);
            // B(3, 0.5): trzy jedynki = 1/8
            Assert.AreEqual(0.125, Statistics.BinomialProbabilityInRange(3, 0.5, 3, 3), Tol);
            // Pewne wyniki
            Assert.AreEqual(1.0, Statistics.BinomialProbabilityInRange(60, 1.0, 39, 60), Tol);
            Assert.AreEqual(0.0, Statistics.BinomialProbabilityInRange(60, 0.0, 39, 51), Tol);
        }

        [Test]
        public void Lab04Design_GoodCircuitUsuallyPasses_BadRarely()
        {
            var (min, max) = Statistics.AcceptedCountRange(60, 0.75, 0.10);
            double good = Statistics.BinomialProbabilityInRange(60, 0.75, min, max);
            double half = Statistics.BinomialProbabilityInRange(60, 0.5, min, max);
            Assert.IsTrue(good > 0.9, $"Poprawny obwód: {good}");
            Assert.IsTrue(half < 0.03, $"Obwód 50%: {half}");
        }
    }

    [TestFixture]
    public class PhaseTests
    {
        private const double Tol = 1e-9;

        [Test]
        public void Insert_PlacesGateBetweenLockedH()
        {
            var c = new Circuit(1).Add(Gates.H).Add(Gates.H);
            c.Insert(1, Gates.Z);
            Assert.AreEqual("H(q0) → Z(q0) → H(q0)", c.ToString());
            Assert.AreEqual(1.0, c.ProbabilityOfOne(0), Tol); // HZH = X
        }

        [Test]
        public void Z_ChangesPhaseButNotProbabilities()
        {
            // |+⟩ i |−⟩ mają identyczne P(1) = 50% – różnią się tylko znakiem amplitudy (fazą).
            var plus = new Circuit(1).Add(Gates.H).Prepare();
            var minus = new Circuit(1).Add(Gates.H).Add(Gates.Z).Prepare();
            Assert.AreEqual(plus.ProbabilityOfOne(0), minus.ProbabilityOfOne(0), Tol);
            Assert.AreEqual("|−⟩", DiracFormatter.ShortName(minus));
            Assert.IsTrue(!plus.ApproximatelyEquals(minus));
        }

        [Test]
        public void HXH_GivesZero_XCannotFlipPlus()
        {
            var c = new Circuit(1).Add(Gates.H).Add(Gates.X).Add(Gates.H);
            Assert.AreEqual(0.0, c.ProbabilityOfOne(0), Tol);
        }

        [Test]
        public void InsertMeasurement_BetweenH_GivesFiftyFifty()
        {
            var c = new Circuit(1).Add(Gates.H).Add(Gates.H);
            c.InsertMeasurement(1);
            Assert.AreEqual(0.5, c.ProbabilityOfOne(0), Tol);
        }
    }

    [TestFixture]
    public class EntanglementTests
    {
        private const double Tol = 1e-9;

        private static Circuit Bell() => new Circuit(2).Add(Gates.H, 0).AddControlled(Gates.X, 0, 1);

        [Test]
        public void HThenCX_GivesBellStatePhiPlus()
        {
            var s = Bell().Prepare();
            Assert.AreEqual("|Φ+⟩", DiracFormatter.ShortName(s));
            Assert.AreEqual(0.5, s.Probability(0), Tol); // |00⟩
            Assert.AreEqual(0.5, s.Probability(3), Tol); // |11⟩
            Assert.AreEqual(0.0, s.Probability(1), Tol);
            Assert.AreEqual(0.0, s.Probability(2), Tol);
        }

        [Test]
        public void CX_FlipsTargetOnlyWhenControlIsOne()
        {
            Assert.AreEqual("|00⟩", DiracFormatter.ShortName(new Circuit(2).AddControlled(Gates.X, 0, 1).Prepare()));
            var s = new Circuit(2).Add(Gates.X, 0).AddControlled(Gates.X, 0, 1).Prepare();
            Assert.AreEqual("|11⟩", DiracFormatter.ShortName(s));
        }

        [Test]
        public void Concurrence_ZeroForProductStates_OneForBell()
        {
            Assert.AreEqual(1.0, Bell().Prepare().Concurrence(), Tol);
            Assert.AreEqual(0.0, new Circuit(2).Add(Gates.H, 0).Add(Gates.H, 1).Prepare().Concurrence(), Tol);
            Assert.AreEqual(0.0, new Circuit(2).Add(Gates.X, 1).Prepare().Concurrence(), Tol);
        }

        [Test]
        public void BellMeasurements_AreAlwaysCorrelated()
        {
            var rng = new SystemRandomSource(7);
            int zeros = 0;
            for (int i = 0; i < 2000; i++)
            {
                int r = Bell().Prepare().MeasureAll(rng);
                Assert.IsTrue(r == 0 || r == 3, $"Wynik niezgodny: {r}");
                if (r == 0) zeros++;
            }
            Assert.IsTrue(zeros > 900 && zeros < 1100, $"00: {zeros}/2000");
        }

        [Test]
        public void IndependentSuperpositions_AreNotCorrelated()
        {
            var p = new Circuit(2).Add(Gates.H, 0).Add(Gates.H, 1).OutcomeProbabilities();
            for (int i = 0; i < 4; i++) Assert.AreEqual(0.25, p[i], Tol);
        }

        [Test]
        public void OtherBellStates_AreRecognized()
        {
            Assert.AreEqual("|Ψ+⟩", DiracFormatter.ShortName(Bell().Add(Gates.X, 1).Prepare()));
            Assert.AreEqual("|Φ−⟩", DiracFormatter.ShortName(Bell().Add(Gates.Z, 0).Prepare()));
        }

        [Test]
        public void ControlledStep_ValidatesQubits()
        {
            Assert.Throws<ArgumentException>(() => new Circuit(2).AddControlled(Gates.X, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Circuit(1).AddControlled(Gates.X, 0, 1));
            Assert.AreEqual("CX(q0→q1)", GateStep.Controlled(Gates.X, 0, 1).ToString());
        }
    }

    [TestFixture]
    public class DeutschAlgorithmTests
    {
        private const double Tol = 1e-9;

        /// <summary>Algorytm Deutscha: X q1, H q0, H q1, Uf, H q0 → q0 = 0 (stała) / 1 (zbalansowana).</summary>
        private static Circuit Deutsch(int table) =>
            new Circuit(2).Add(Gates.X, 1).Add(Gates.H, 0).Add(Gates.H, 1).AddOracle(table, 0, 1).Add(Gates.H, 0);

        [Test]
        public void Deutsch_ClassifiesAllFourFunctionsWithOneQuery()
        {
            foreach (int f in OracleFunctions.All)
            {
                double expected = OracleFunctions.IsBalanced(f) ? 1.0 : 0.0;
                Assert.AreEqual(expected, Deutsch(f).ProbabilityOfOne(0), Tol);
            }
        }

        [Test]
        public void Oracle_ComputesYXorFx_OnBasisStates()
        {
            // |x=1, y=0⟩ z f(x)=x → y = 1 → |11⟩ (indeks 3)
            var s = new Circuit(2).Add(Gates.X, 0).AddOracle(OracleFunctions.Identity, 0, 1).Prepare();
            Assert.AreEqual(1.0, s.Probability(3), Tol);
            // f = 0 nic nie zmienia
            var t = new Circuit(2).Add(Gates.X, 0).AddOracle(OracleFunctions.ConstantZero, 0, 1).Prepare();
            Assert.AreEqual(1.0, t.Probability(1), Tol);
        }

        [Test]
        public void WithoutMinusOnTarget_BalancedIsUndetermined()
        {
            // Samo H na q0 (q1 = |0⟩): stałe rozpoznane, zbalansowane – 50/50.
            var c = new Circuit(2).Add(Gates.H, 0).AddOracle(OracleFunctions.Identity, 0, 1).Add(Gates.H, 0);
            Assert.AreEqual(0.5, c.ProbabilityOfOne(0), Tol);
            var k = new Circuit(2).Add(Gates.H, 0).AddOracle(OracleFunctions.ConstantOne, 0, 1).Add(Gates.H, 0);
            Assert.AreEqual(0.0, k.ProbabilityOfOne(0), Tol);
        }

        [Test]
        public void SetOracleTable_SwapsFunctionInPlace()
        {
            var c = Deutsch(OracleFunctions.ConstantZero);
            Assert.AreEqual(0.0, c.ProbabilityOfOne(0), Tol);
            c.SetOracleTable(OracleFunctions.Negation);
            Assert.AreEqual(1.0, c.ProbabilityOfOne(0), Tol);
            Assert.IsTrue(c.HasOracle);
        }

        [Test]
        public void Oracle_PreservesNorm()
        {
            var s = new Circuit(2).Add(Gates.H, 0).Add(Gates.R, 1).AddOracle(OracleFunctions.Negation, 0, 1).Prepare();
            Assert.AreEqual(1.0, s.TotalProbability(), Tol);
        }
    }

    [TestFixture]
    public class DiracFormatterTests
    {
        [Test]
        public void Formats_ZeroState()
        {
            Assert.AreEqual("|0⟩", DiracFormatter.Format(new StateVector(1)));
        }

        [Test]
        public void Formats_PlusState()
        {
            var s = new Circuit(1).Add(Gates.H).Prepare();
            Assert.AreEqual("0.707|0⟩ + 0.707|1⟩", DiracFormatter.Format(s));
        }

        [Test]
        public void Formats_MinusState()
        {
            var s = new Circuit(1).Add(Gates.X).Add(Gates.H).Prepare();
            Assert.AreEqual("0.707|0⟩ - 0.707|1⟩", DiracFormatter.Format(s));
        }

        [Test]
        public void ShortName_RecognizesBasisAndSuperpositionStates()
        {
            Assert.AreEqual("|0⟩", DiracFormatter.ShortName(new Circuit(1).Prepare()));
            Assert.AreEqual("|1⟩", DiracFormatter.ShortName(new Circuit(1).Add(Gates.X).Prepare()));
            Assert.AreEqual("|+⟩", DiracFormatter.ShortName(new Circuit(1).Add(Gates.H).Prepare()));
            Assert.AreEqual("|−⟩", DiracFormatter.ShortName(new Circuit(1).Add(Gates.X).Add(Gates.H).Prepare()));
        }

        [Test]
        public void ShortName_IgnoresGlobalPhase()
        {
            // Z|1⟩ = −|1⟩ – fizycznie ten sam stan co |1⟩.
            var s = new Circuit(1).Add(Gates.X).Add(Gates.Z).Prepare();
            Assert.AreEqual(-1.0, s.GetAmplitude(1).Real, 1e-9);
            Assert.AreEqual("|1⟩", DiracFormatter.ShortName(s));

            // X|−⟩ = −|−⟩
            var minus = new Circuit(1).Add(Gates.X).Add(Gates.H).Add(Gates.X).Prepare();
            Assert.AreEqual("|−⟩", DiracFormatter.ShortName(minus));
        }

        [Test]
        public void ShortName_ReturnsNullForMultiQubitOrUnknown()
        {
            Assert.AreEqual(null, DiracFormatter.ShortName(new StateVector(3)));
            Assert.AreEqual("|00⟩", DiracFormatter.ShortName(new StateVector(2)));
            var odd = StateVector.FromAmplitudes(new Complex(0.6, 0), new Complex(0.8, 0));
            Assert.AreEqual(null, DiracFormatter.ShortName(odd));
        }

        [Test]
        public void Formats_ComplexAmplitude()
        {
            double h = 1.0 / Math.Sqrt(2.0);
            var s = StateVector.FromAmplitudes(new Complex(h, 0), new Complex(0, h));
            Assert.AreEqual("0.707|0⟩ + (0.707i)|1⟩", DiracFormatter.Format(s));
        }
    }
}
