using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scritps
{
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

        public static void Register<T>(T instance) where T : class
        {
            _services[typeof(T)] = instance;
        }

        public static T Get<T>() where T : class
        {
            if (_services.TryGetValue(typeof(T), out var instance))
            {
                return (T)instance;
            }

            Debug.LogError($"Service of type {typeof(T)} is not registered.");
            return null;
        }

        public static void Clear<T>() where T : class
        {
            _services.Remove(typeof(T));
        }

        public static void ClearAll()
        {
            _services.Clear();
        }
    }
}
