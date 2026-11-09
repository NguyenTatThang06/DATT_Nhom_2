using System;
using System.Collections.Generic;

[Serializable]
public class InventoryItemSaveData
{
    public string itemId;
    public int quantity;
}

[Serializable]
public class PlotSaveData
{
    public int x, y, z;          // Vị trí Ô đất trên Tilemap
    public string state;         // Empty, Seedling, Growing, Mature, Stubble
    public string cropName;      // Tên loại cây đang trồng (để tra cứu CropData)
    public string plantTime;     // Thời gian trồng (UTC string để tính offline growth)
    public bool hasBug;          // Trạng thái có sâu bọ hay không
    public float progress;
}

[System.Serializable]
public class AnimalSaveData
{
    public string animalID;
    public string animalState; // Lưu trạng thái: Normal, Stressed, Buffed, Debuffed
    public float currentTimer;
    public bool hasRolledStress;
}

[Serializable]
public class FarmData
{
    public List<PlotSaveData> plots = new List<PlotSaveData>();
    public List<InventoryItemSaveData> inventory = new List<InventoryItemSaveData>();
    public List<AnimalSaveData> animals = new List<AnimalSaveData>();
}