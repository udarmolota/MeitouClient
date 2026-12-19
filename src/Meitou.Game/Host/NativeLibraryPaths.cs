using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Silk.NET.Core.Loader;

namespace Meitou.Game.Host;

/// <summary>
/// Lets Silk.NET find the native libraries its packages put under <c>runtimes/&lt;rid&gt;/native</c> (GLFW, OpenAL Soft, shaderc) in a build not
/// published for one platform (<c>dotnet build</c>, <c>dotnet run</c>, the tests). Silk names the platform from <c>/etc/os-release</c> and falls back
/// to <c>linux-…</c> by replacing the part before the first '-': an ID with a hyphen of its own, such as openSUSE Tumbleweed's
/// <c>opensuse-tumbleweed.20261016-x64</c>, falls back to <c>linux-tumbleweed.20261016-x64</c>, the <c>linux-x64</c> folder is never searched and no
/// window opens without a system GLFW. .NET's own portable identifier names the folder the build copied them to.
/// </summary>
static class NativeLibraryPaths
{
    /// <summary>
    /// Adds the runtimes folder of .NET's identifier as Silk's last resort when it exists (a published build has the libraries beside the
    /// executable instead); runs when the assembly loads, before any Silk API is made.
    /// </summary>
    [ModuleInitializer]
    internal static void AddRuntimesFolder()
    {
        if (PathResolver.Default is not DefaultPathResolver resolver) return;

        AddAndroidFolder(resolver);

        string folder = Path.Combine(AppContext.BaseDirectory, "runtimes", RuntimeInformation.RuntimeIdentifier, "native");
        if (!Directory.Exists(folder)) return;

        resolver.Resolvers.Add(name => FindIn(folder, name));
    }

    /// <summary>
    /// The variable naming the Android app's native library folder, set by the KenshiDroid launcher.
    /// </summary>
    const string AndroidLibraryFolderVariable = "KENSHIDROID_NATIVE_LIB_DIR";

    /// <summary>
    /// Android (KenshiDroid): Silk's names for Vulkan and GLFW go first to the app's own libraries, by their full paths. Asked by a bare name,
    /// Android 13 hands out the system's libvulkan.so and passes over the app's wrapper (the launcher's driver choice and frame counter).
    /// </summary>
    static void AddAndroidFolder(DefaultPathResolver resolver)
    {
        string? folder = Environment.GetEnvironmentVariable(AndroidLibraryFolderVariable);
        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;

        resolver.Resolvers.Insert(0, name => FindIn(folder, AndroidLibraryName(name)));
    }

    /// <summary>
    /// The app's file for one of Silk's library names: libvulkan.so for every Vulkan name, libglfw.so for every GLFW name, otherwise the
    /// name itself.
    /// </summary>
    static string AndroidLibraryName(string name)
    {
        if (name.StartsWith("libvulkan.so", StringComparison.Ordinal)) return "libvulkan.so";
        if (name.StartsWith("libglfw.so", StringComparison.Ordinal)) return "libglfw.so";
        return name;
    }

    /// <summary>
    /// The library <paramref name="name"/> in <paramref name="folder"/>, or nothing when it is not there.
    /// </summary>
    static IEnumerable<string> FindIn(string folder, string name)
    {
        string path = Path.Combine(folder, name);
        return File.Exists(path) ? [path] : [];
    }
}
