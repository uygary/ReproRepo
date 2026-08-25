namespace VulkanLargeTextures.Core;

public enum LoadStrategy : byte
{
    Serial = 0,
    Parallel = 1,
    Background = 2,
}