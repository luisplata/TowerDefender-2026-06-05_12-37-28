using NUnit.Framework;
using TowerDefender.Infrastructure.UnityAdapters;
using UnityEngine;

namespace TowerDefender.Tests
{
    /// <summary>PR 1b 2.1 — UnityTimeService wraps Time.timeScale/deltaTime (R3/R5).</summary>
    public class UnityTimeServiceTests
    {
        private UnityTimeService _service;
        [SetUp] public void SetUp() => _service = new UnityTimeService();

        [Test]
        public void TimeScale_RoundTripsThroughUnityState() // set + get (R5 seam)
        {
            try
            {
                _service.TimeScale = 0.5f;
                Assert.That(Time.timeScale, Is.EqualTo(0.5f), "Setter must write through");
                Assert.That(_service.TimeScale, Is.EqualTo(0.5f), "Getter must read back");
            }
            finally { Time.timeScale = 1f; }
        }

        [Test]
        public void TimeScale_Zero_PausesUnity() // terminal states pause via timeScale 0
        {
            try
            {
                _service.TimeScale = 0f;
                Assert.That(Time.timeScale, Is.EqualTo(0f));
            }
            finally { Time.timeScale = 1f; }
        }

        [Test]
        public void DeltaTime_ReadsUnityDeltaTime() => Assert.That(_service.DeltaTime, Is.EqualTo(Time.deltaTime));
    }
}
