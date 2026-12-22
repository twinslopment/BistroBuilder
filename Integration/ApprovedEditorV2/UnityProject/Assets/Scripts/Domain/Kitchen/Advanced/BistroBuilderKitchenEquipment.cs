using System;

[Flags]
public enum BistroBuilderKitchenEquipment
{
    None = 0,
    Workbench = 1 << 0,
    Washing = 1 << 1,
    Refrigerator = 1 << 2,
    Bin = 1 << 3,
    Fryer = 1 << 4,
    Extractor = 1 << 5,
    Range = 1 << 6,
    Grill = 1 << 7,
    Oven = 1 << 8,
    Bar = 1 << 9
}
