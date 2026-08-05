using NUnit.Framework;
using TowerDefender.Infrastructure.Config;
using UnityEngine;

namespace TowerDefender.Tests
{
    /// <summary>
    /// EditMode tests for slice 2, T1: TowerConfig SO -> pure TowerSettings
    /// mapping (design D4). The SO is created in-memory via
    /// ScriptableObject.CreateInstance (no asset I/O in tests). Asserts the
    /// five user-confirmed values are carried UNCHANGED by ToSettings() and
    /// that the defaults match the confirmed configuration (10/3/1/1/8).
    /// </summary>
    public class TowerConfigTests
    {
        [Test]
        public void ToSettings_MapsAllFiveValues_Unchanged()
        {
            var config = ScriptableObject.CreateInstance<TowerConfig>();
            config.Range = 5f;
            config.Damage = 2f;
            config.FireRate = 0.5f;
            config.ProjectileSpeed = 12f;
            config.Cost = 25f;

            var settings = config.ToSettings();

            Assert.That(settings.Range, Is.EqualTo(5f), "Range must be carried unchanged");
            Assert.That(settings.Damage, Is.EqualTo(2f), "Damage must be carried unchanged");
            Assert.That(settings.FireRate, Is.EqualTo(0.5f), "FireRate must be carried unchanged");
            Assert.That(settings.ProjectileSpeed, Is.EqualTo(12f), "ProjectileSpeed must be carried unchanged");
            Assert.That(settings.Cost, Is.EqualTo(25f), "Cost must be carried unchanged");
        }

        [Test]
        public void Defaults_MatchUserConfirmedValues()
        {
            var config = ScriptableObject.CreateInstance<TowerConfig>();

            var settings = config.ToSettings();

            Assert.That(settings.Cost, Is.EqualTo(10f), "default Cost must be 10");
            Assert.That(settings.Range, Is.EqualTo(3f), "default Range must be 3");
            Assert.That(settings.FireRate, Is.EqualTo(1f), "default FireRate must be 1");
            Assert.That(settings.Damage, Is.EqualTo(1f), "default Damage must be 1");
            Assert.That(settings.ProjectileSpeed, Is.EqualTo(8f), "default ProjectileSpeed must be 8");
        }
    }
}
