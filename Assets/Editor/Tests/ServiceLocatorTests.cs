using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Scritps;

namespace Editor.Tests
{
    public class ServiceLocatorTests
    {
        private interface ITestService { }
        private class TestService : ITestService { }

        private interface IOtherService { }
        private class OtherService : IOtherService { }

        [TearDown]
        public void Teardown()
        {
            ServiceLocator.ClearAll();
        }

        [Test]
        public void RegisterAndGet_ReturnsSameInstance()
        {
            var service = new TestService();
            ServiceLocator.Register<ITestService>(service);

            var retrieved = ServiceLocator.Get<ITestService>();

            Assert.AreSame(service, retrieved,
                "Get<ITestService>() should return the same instance that was registered");
        }

        [Test]
        public void Get_UnregisteredService_ReturnsNull()
        {
            LogAssert.Expect(LogType.Error, "Service of type Editor.Tests.ServiceLocatorTests+ITestService is not registered.");

            var retrieved = ServiceLocator.Get<ITestService>();

            Assert.IsNull(retrieved,
                "Get<ITestService>() should return null when no service is registered");
        }

        [Test]
        public void Get_AfterClear_ReturnsNull()
        {
            ServiceLocator.Register<ITestService>(new TestService());
            ServiceLocator.Clear<ITestService>();

            LogAssert.Expect(LogType.Error, "Service of type Editor.Tests.ServiceLocatorTests+ITestService is not registered.");

            var retrieved = ServiceLocator.Get<ITestService>();

            Assert.IsNull(retrieved,
                "Get<ITestService>() should return null after Clear<ITestService>()");
        }

        [Test]
        public void ClearAll_RemovesAllRegistrations()
        {
            ServiceLocator.Register<ITestService>(new TestService());
            ServiceLocator.Register<IOtherService>(new OtherService());
            ServiceLocator.ClearAll();

            LogAssert.Expect(LogType.Error, "Service of type Editor.Tests.ServiceLocatorTests+ITestService is not registered.");
            LogAssert.Expect(LogType.Error, "Service of type Editor.Tests.ServiceLocatorTests+IOtherService is not registered.");

            Assert.IsNull(ServiceLocator.Get<ITestService>(),
                "ITestService should be null after ClearAll()");
            Assert.IsNull(ServiceLocator.Get<IOtherService>(),
                "IOtherService should be null after ClearAll()");
        }

        [Test]
        public void ReRegister_ReplacesExistingRegistration()
        {
            var first = new TestService();
            var second = new TestService();
            ServiceLocator.Register<ITestService>(first);
            ServiceLocator.Register<ITestService>(second);

            var retrieved = ServiceLocator.Get<ITestService>();

            Assert.AreSame(second, retrieved,
                "ReRegister should replace the existing registration with the new instance");
        }
    }
}
