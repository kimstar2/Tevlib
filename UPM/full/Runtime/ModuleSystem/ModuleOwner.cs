using System;
using System.Collections.Generic;
using UnityEngine;

namespace _TevLib.ModuleSystem
{
    public abstract class ModuleOwner : MonoBehaviour
    {
        private Dictionary<Type,IModule> _moduleDict;
        public IReadOnlyDictionary<Type,IModule> ModuleDict => _moduleDict;

        public virtual void Awake()
        {
            _moduleDict = new Dictionary<Type, IModule>();
            foreach (IModule component in GetComponentsInChildren<IModule>())
                _moduleDict.Add(component.GetType(), component);
            
            InitializeModules();
            AfterInitializeModules();
        }

        protected virtual void InitializeModules()
        {
            foreach (IModule module in _moduleDict.Values)
                if (module is IInitModule initModule)
                    initModule.Init(this);
        }

        protected virtual void AfterInitializeModules()
        {
            foreach (IModule module in _moduleDict.Values)
                if (module is IAfterInitModule afterInitModule)
                    afterInitModule.AfterInit();
        }

        public T GetModule<T>()
        {
            if (_moduleDict.TryGetValue(typeof(T), out IModule module))
                return (T) module;
            
            foreach (IModule candidate in _moduleDict.Values)
                if (candidate is T casted)
                    return casted;
            
            return default;
        }
    }
}