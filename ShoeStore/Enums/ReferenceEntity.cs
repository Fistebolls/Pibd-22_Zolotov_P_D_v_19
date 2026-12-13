using System.ComponentModel;

namespace ShoeStore.Enums;

[Flags]
public enum ReferenceEntity
{
    None = 0,

    [Description("Фабрики-изготовители")]
    Manufacturers = 1 << 0,

    [Description("Обувь (ассортимент)")]
    Shoes = 1 << 1
}
