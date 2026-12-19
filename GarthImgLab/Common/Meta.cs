namespace GarthImgLab.Common;

using System.Reflection;

static class Meta {
    public const Str Name = "Garth 的图像工具";

    public static readonly Str? Version = Assembly.GetExecutingAssembly()
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
        ?.InformationalVersion;
}
