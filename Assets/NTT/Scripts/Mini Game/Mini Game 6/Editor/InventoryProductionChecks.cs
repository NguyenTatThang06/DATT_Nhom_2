using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class InventoryProductionChecks
{
    private static readonly MethodInfo Tick = typeof(AnimalPenManager).GetMethod(
        "Update", BindingFlags.Instance | BindingFlags.NonPublic);

    [MenuItem("Tools/Farm/Check production inventory capacity")]
    public static void Run()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Run in Edit Mode");
        Require(FarmDataManager.Instance == null, "Run with no active FarmDataManager");

        using (var test = new Fixture())
        {
            test.Inventory.slots.Add(Slot(test.Other, 1));
            test.Pen.Produce();
            test.Pen.Produce();
            test.AssertPending(0);
            Require(test.Inventory.slots[0].quantity == 1, "Existing item was not touched");
            Require(test.Inventory.RemoveItem(test.Other.itemId), "Could not clear the last occupied slot");
            test.AssertNextTickCollects(8);
            Debug.Log("PASS | Full inventory: entire batch held and collected after freeing a slot");
        }

        using (var test = new Fixture())
        {
            test.Inventory.slots.Add(Slot(test.Product, 9));
            test.Inventory.slots.Add(new InventorySlot());
            test.Pen.Produce();
            test.AssertPending(9);
            Require(test.Inventory.slots[1].IsEmpty, "Free slot must not bypass the product cap");
            Require(test.Inventory.RemoveItem(test.Product.itemId, 7), "Could not make room in the stack");
            test.AssertNextTickCollects(10);
            Debug.Log("PASS | Near product cap: no partial award; exact remaining capacity accepts all eight");
        }

        using (var test = new Fixture())
        {
            test.Inventory.slots.Add(Slot(test.Product, 2));
            test.Inventory.slots.Add(Slot(test.Other, 1));
            test.AssertNextTickCollects(10);
            Require(test.Inventory.slots[1].itemData == test.Other, "Existing unrelated stack was replaced");
            Debug.Log("PASS | All slots occupied: existing stack can still accept the entire batch");
        }

        using (var test = new Fixture())
        {
            test.Inventory.slots.Add(Slot(test.Product, 9));
            Require(!test.Inventory.TryAddFullAmount(test.Product, 8), "Exact mode must reject a partial add");
            Require(test.CountProduct() == 9 && test.Changes == 0, "Exact failure modified the inventory");
            Require(test.Inventory.AddItem(test.Product, 8), "Existing AddItem should retain partial-add behavior");
            Require(test.CountProduct() == 10 && test.Changes == 1, "Existing AddItem no longer fills remaining space");
            Debug.Log("PASS | Exact add is atomic and existing partial-add callers remain compatible");
        }

        Debug.Log("INVENTORY_PRODUCTION_CHECKS_PASS (4 cases)");
    }

    private static InventorySlot Slot(ItemData item, int quantity) =>
        new InventorySlot { itemData = item, quantity = quantity };

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("INVENTORY_PRODUCTION_CHECK_FAILED: " + message);
    }

    private sealed class Fixture : IDisposable
    {
        private readonly InventoryManager previousInventory = InventoryManager.Instance;
        private readonly AnimalManager previousAnimalManager = AnimalManager.Instance;
        private readonly GameObject root = new GameObject("Inventory production check");
        private readonly AnimalData data = ScriptableObject.CreateInstance<AnimalData>();
        public readonly InventoryManager Inventory;
        public readonly AnimalPenManager Pen;
        public readonly ItemData Product = ScriptableObject.CreateInstance<ItemData>();
        public readonly ItemData Other = ScriptableObject.CreateInstance<ItemData>();
        public int Changes { get; private set; }

        public Fixture()
        {
            root.SetActive(false);
            Inventory = root.AddComponent<InventoryManager>();
            Inventory.slots.Clear();
            InventoryManager.Instance = Inventory;
            AnimalManager.Instance = null;
            Inventory.OnInventoryChanged += () => Changes++;

            Product.itemId = "test_product";
            Product.itemType = ItemType.AnimalProduct;
            Product.maxStackSize = 10;
            Other.itemId = "test_other";

            Pen = root.AddComponent<AnimalPenManager>();
            Pen.data = data;
            data.productItem = Product;
            var animal = root.AddComponent<Animal>();
            Pen.herd = new List<Animal> { animal, animal, animal, animal, animal, animal, animal };
            Pen.currentState = AnimalState.Buffed;
            Pen.currentTimer = 48f;
            Pen.hasRolledStress = true;
        }

        public int CountProduct()
        {
            int quantity = 0;
            foreach (var slot in Inventory.slots)
                if (!slot.IsEmpty && slot.itemData == Product) quantity += slot.quantity;
            return quantity;
        }

        public void AssertPending(int expectedQuantity)
        {
            Require(CountProduct() == expectedQuantity && Changes == 0, "A blocked batch changed inventory");
            Require(Pen.currentTimer == 48f, "The production timer changed on a failed harvest");
            Require(Pen.currentState == AnimalState.Buffed && Pen.hasRolledStress, "The pending batch lost its state");
        }

        public void AssertNextTickCollects(int expectedQuantity)
        {
            int previousChanges = Changes;
            Tick.Invoke(Pen, null);
            Require(CountProduct() == expectedQuantity && Changes == previousChanges + 1, "Next tick did not award one complete batch");
            Require(Pen.currentTimer == 0f && Pen.currentState == AnimalState.Normal && !Pen.hasRolledStress,
                "The cycle did not reset after the full delivery");
            Tick.Invoke(Pen, null);
            Require(Changes == previousChanges + 1 && CountProduct() == expectedQuantity, "Next tick delivered the same batch twice");
        }

        public void Dispose()
        {
            InventoryManager.Instance = previousInventory;
            AnimalManager.Instance = previousAnimalManager;
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(data);
            Object.DestroyImmediate(Product);
            Object.DestroyImmediate(Other);
        }
    }
}
