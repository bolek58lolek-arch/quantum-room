using System;
using NUnit.Framework;
using QuantumRoom.Quantum;

namespace QuantumRoom.Tests
{
    [TestFixture]
    public class GateExerciseTests
    {
        private const double Tol = 1e-9;

        [TestCase(1, 0)]
        [TestCase(0, 1)]
        [TestCase(0.6, 0.8)]
        [TestCase(0.8, -0.6)]
        public void X_SwapsAmplitudes(double alpha, double beta)
        {
            var e = new GateExercise(Gates.X, alpha, beta);
            Assert.AreEqual(beta, e.Expected(0), Tol);
            Assert.AreEqual(alpha, e.Expected(1), Tol);
        }

        // Zadania z tablicy w komorze 03: liczby z Inspektora są typu float (0.70710678f).
        [TestCase(0f, 1f, 0.70710678f, -0.70710678f)]
        [TestCase(0.70710678f, 0.70710678f, 1f, 0f)]
        [TestCase(0.70710678f, -0.70710678f, 0f, 1f)]
        public void H_BoardTasks_HaveExactlyOneAnswerAmongChoices(float alpha, float beta, float top, float bottom)
        {
            var e = new GateExercise(Gates.H, alpha, beta);
            foreach (float choice in new[] { 0f, 1f, 0.70710678f, -0.70710678f, 0.5f, -1f })
            {
                Assert.AreEqual(choice == top, e.IsCorrect(0, choice), $"góra {choice}");
                Assert.AreEqual(choice == bottom, e.IsCorrect(1, choice), $"dół {choice}");
            }
        }

        [Test]
        public void Expected_MatchesStateVector()
        {
            foreach (var gate in new[] { Gates.X, Gates.H, Gates.Z, Gates.R })
            {
                var s = new StateVector(1);
                s.Apply(Gates.R, 0); // stan niesymetryczny – wykryłby zamianę wierszy z kolumnami
                var e = new GateExercise(gate, s.GetAmplitude(0).Real, s.GetAmplitude(1).Real);
                s.Apply(gate, 0);
                Assert.AreEqual(s.GetAmplitude(0).Real, e.Expected(0), Tol, gate.Name);
                Assert.AreEqual(s.GetAmplitude(1).Real, e.Expected(1), Tol, gate.Name);
            }
        }

        [Test]
        public void IsCorrect_AcceptsFloatInput_AndRejectsUnswappedOrWrongSign()
        {
            var e = new GateExercise(Gates.X, 0.8f, -0.6f);
            Assert.IsTrue(e.IsCorrect(0, -0.6f));
            Assert.IsTrue(e.IsCorrect(1, 0.8f));
            Assert.IsFalse(e.IsCorrect(0, 0.6f));
            Assert.IsFalse(e.IsCorrect(0, 0.8f));
        }

        [Test]
        public void NotNormalizedState_Throws() =>
            Assert.Throws<ArgumentException>(() => new GateExercise(Gates.X, 1, 1));
    }
}
