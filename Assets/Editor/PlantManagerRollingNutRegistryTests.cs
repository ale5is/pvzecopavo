using System.Reflection;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class PlantManagerRollingNutRegistryTests
{
    private GameObject managerObject;
    private GameObject firstNutObject;
    private GameObject secondNutObject;
    private PlantManager manager;
    private WallNut firstNut;
    private WallNut secondNut;

    [SetUp]
    public void SetUp()
    {
        managerObject = new GameObject("PlantManagerRollingNutRegistryTest");
        manager = managerObject.AddComponent<PlantManager>();
        firstNutObject = new GameObject("FirstRollingNut");
        secondNutObject = new GameObject("SecondRollingNut");
        firstNut = firstNutObject.AddComponent<WallNut>();
        secondNut = secondNutObject.AddComponent<WallNut>();
    }

    [TearDown]
    public void TearDown()
    {
        if (firstNutObject != null)
            Object.DestroyImmediate(firstNutObject);
        if (secondNutObject != null)
            Object.DestroyImmediate(secondNutObject);
        if (managerObject != null)
            Object.DestroyImmediate(managerObject);
    }

    [Test]
    public void RegistryEncapsulatesSerializedListAndPreservesAddRemoveOrderAndResetSemantics()
    {
        FieldInfo serializedField = typeof(PlantManager).GetField(
            "RollNuts", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(serializedField, "The existing RollNuts serialized field name must be preserved.");
        Assert.IsTrue(serializedField.IsPrivate, "RollNuts must no longer be publicly mutable.");
        Assert.IsNotNull(serializedField.GetCustomAttribute<SerializeField>(),
            "RollNuts must remain serialized so existing GameplayWorld scene data is preserved.");
        Assert.IsNull(typeof(PlantManager).GetField("RollNuts", BindingFlags.Instance | BindingFlags.Public),
            "PlantManager must not expose the mutable RollNuts field.");

        PropertyInfo readOnlyView = typeof(PlantManager).GetProperty("RollingNuts");
        Assert.IsNotNull(readOnlyView, "PlantManager must expose a read-only rolling-nut view.");
        Assert.AreEqual(typeof(System.Collections.Generic.IReadOnlyList<WallNut>), readOnlyView.PropertyType);
        Assert.IsFalse(manager.RollingNuts is List<WallNut>,
            "The read-only view must not expose the backing List for a caller downcast.");
        Assert.Throws<System.NotSupportedException>(
            () => ((IList<WallNut>)manager.RollingNuts).Add(firstNut),
            "The rolling-nut view must reject mutation even when cast to IList.");

        manager.RegisterRollingNut(firstNut);
        manager.RegisterRollingNut(secondNut);
        manager.RegisterRollingNut(firstNut);
        manager.RegisterRollingNut(null);
        CollectionAssert.AreEqual(new[] { firstNut, secondNut, firstNut, null }, manager.RollingNuts,
            "Registration must preserve List.Add order and duplicate semantics.");

        SerializedObject serialized = new SerializedObject(manager);
        SerializedProperty serializedNuts = serialized.FindProperty("RollNuts");
        Assert.IsNotNull(serializedNuts, "Unity SerializedObject must still find the original RollNuts field key.");
        Assert.AreEqual(4, serializedNuts.arraySize, "The serialized view must reflect the exact runtime list count.");
        Assert.AreSame(firstNut, serializedNuts.GetArrayElementAtIndex(0).objectReferenceValue);
        Assert.AreSame(secondNut, serializedNuts.GetArrayElementAtIndex(1).objectReferenceValue);
        Assert.AreSame(firstNut, serializedNuts.GetArrayElementAtIndex(2).objectReferenceValue);
        Assert.IsNull(serializedNuts.GetArrayElementAtIndex(3).objectReferenceValue);

        manager.UnregisterRollingNut(firstNut);
        CollectionAssert.AreEqual(new[] { secondNut, firstNut, null }, manager.RollingNuts,
            "Unregister must preserve List.Remove first-match semantics and relative order.");
        manager.UnregisterRollingNut(firstNut);
        manager.UnregisterRollingNut(firstNut);
        manager.UnregisterRollingNut(null);
        CollectionAssert.AreEqual(new[] { secondNut }, manager.RollingNuts,
            "Unregistering the final occurrence or an absent nut must leave the remaining order unchanged.");

        manager.RegisterRollingNut(firstNut);
        manager.LvReset();
        Assert.IsEmpty(manager.RollingNuts, "LvReset must clear the rolling-nut registry.");

        serializedField.SetValue(manager, null);
        Assert.IsEmpty(manager.RollingNuts, "A null serialized list must be recovered as an empty registry.");
        manager.RegisterRollingNut(firstNut);
        CollectionAssert.AreEqual(new[] { firstNut }, manager.RollingNuts,
            "Registration must recover storage after a null serialized list without retaining a stale read-only wrapper.");
    }

    [Test]
    public void GameplayWorldMigrationRetainsTheSerializedRollingNutFieldAndEncapsulatedConsumers()
    {
        Pavo.EditorAudit.ManagersGameplayWorldMigration.ValidateCurrentProject();
    }
}
