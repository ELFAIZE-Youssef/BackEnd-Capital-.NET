using System.Reflection;
using System.Runtime.Loader;
using System;

public class CustomAssemblyLoadContext : AssemblyLoadContext
{
    public IntPtr LoadUnmanagedLibrary(string absolutePath)
    {
        return LoadUnmanagedDll(absolutePath);
    }

    protected override IntPtr LoadUnmanagedDll(string unmanagedDllPath)
    {
        return LoadUnmanagedDllFromPath(unmanagedDllPath);
    }

    protected override Assembly Load(AssemblyName assemblyName)
    {
        // Retourne null pour indiquer qu'aucune assembly managée n'est chargée ici
        return null;
    }
}
