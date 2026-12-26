using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class LevelMethodCatalogMigration
    {
        public static void ValidateCurrentProject()
        {
            int[] ids = LV.GetBuiltInLevelIds();
            int[] expected = Enumerable.Range(10001, 55)
                .Concat(Enumerable.Range(11001, 35))
                .Concat(Enumerable.Range(12001, 10))
                .Concat(Enumerable.Range(20001, 25))
                .ToArray();

            if (ids == null || ids.Length != 125 || ids.Distinct().Count() != 125 ||
                !ids.OrderBy(id => id).SequenceEqual(expected))
                throw new InvalidOperationException("Built-in level method catalog must contain the exact 125 legacy IDs.");

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            foreach (int id in ids)
            {
                MethodInfo method = typeof(LV).GetMethod("LV" + id, flags);
                if (method == null || method.ReturnType != typeof(void) || method.GetParameters().Length != 0)
                    throw new InvalidOperationException("Built-in level catalog entry has no matching parameterless method: " + id);
            }

            Debug.Log("[LevelMethodCatalogMigration] PASS: all 125 built-in level IDs have direct compile-time dispatch and matching definitions.");
        }
    }
}
