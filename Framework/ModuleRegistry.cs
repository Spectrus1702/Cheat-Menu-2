using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace CheatMenu.BuildTest
{
    public static class ModuleRegistry
    {
        public static List<IModModule> DiscoverModules()
        {
            var modules = new List<IModModule>();
            try
            {
                var types = Assembly.GetExecutingAssembly().GetTypes()
                    .Where(t => !t.IsAbstract && typeof(IModModule).IsAssignableFrom(t));

                foreach (var type in types)
                {
                    try
                    {
                        if (Activator.CreateInstance(type) is IModModule module)
                            modules.Add(module);
                    }
                    catch (Exception ex)
                    {
                        UnityEngine.Debug.Log($"[ModuleRegistry] Failed to create {type.Name}: {ex.Message}");
                    }
                }

                modules.Sort((a, b) => a.TabPriority.CompareTo(b.TabPriority));
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.Log("[ModuleRegistry] Discovery error: " + ex.Message);
            }
            return modules;
        }
    }
}
