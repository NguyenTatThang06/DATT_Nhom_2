using UnityEngine;

// TÁI TẠO LẠI BẢNG TRẠNG THÁI
public enum AnimalState
{
    Normal,
    Stressed,
    Buffed,
    Debuffed
}

public class Animal : MonoBehaviour
{
    // Script này chỉ gắn vào con bò để gom 7 con vào 1 List cho dễ quản lý
    public string animalID;
}