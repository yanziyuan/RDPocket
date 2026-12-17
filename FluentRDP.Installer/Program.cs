using Microsoft.Win32;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using WixSharp;
using WixSharp.Controls;
using WixToolset.Dtf.WindowsInstaller;

namespace FluentRDP.Installer;

public static class Program
{
    private const string PRODUCT_REGISTRY_KEY = @"Software\RDPocket\RDPocket";
    private const string INSTALL_DIR_VALUE = "InstallationDirectory";

    public static void Main(string[] args)
    {
        // Handle MSBuild invocation from WixSharp.targets - just exit successfully
        if (args.Length > 0 && args[0].StartsWith("/MSBUILD:", StringComparison.OrdinalIgnoreCase))
            Environment.Exit(0);

        try
        {
            var options = CommandLineOptions.Parse(args);
            if (options == null)
                Environment.Exit(0);

            BuildMsi(options.Version, options.PublishFolder, options.OutputMsiPath);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error: {ex}");
            Environment.Exit(1);
        }
    }

    private static void BuildMsi(string version, string publishFolder, string outputMsiPath)
    {
        var publishFolderExists = Directory.Exists(publishFolder);
        if (!publishFolderExists)
            throw new DirectoryNotFoundException($"Publish folder not found: {publishFolder}");

        // New UpgradeCode: keeps RDPocket completely separate from upstream FluentRDP.
        var uniqueProductCode = new Guid("BE842EA6-ED32-4B2C-8A5C-68DFD92614B3");
        // The public version stays at 1.1.1 for upgrades/display. The internal
        // build number (fourth part of the assembly version) only changes the
        // ProductCode so each build can replace the previous one without an
        // explicit uninstall first.
        var fullVersion = ReadAssemblyVersion(publishFolder) ?? new Version(version);
        var publicVersion = fullVersion.Build >= 0
            ? new Version(fullVersion.Major, fullVersion.Minor, fullVersion.Build)
            : new Version(fullVersion.Major, fullVersion.Minor);
        var productVersionId = ProductIdFromVersion(fullVersion.ToString());
        var productIconFile = Path.Combine(publishFolder, "FluentRDP.ico");
        var productIcon = System.IO.File.Exists(productIconFile) ? productIconFile : null;

        var project = new Project(
            "RDPocket",
            new Dir(@"%ProgramFiles%\RDPocket", new Files($@"{publishFolder}\*.*")),
            new Dir(@"%ProgramMenu%\RDPocket", new ExeFileShortcut("RDPocket", "[INSTALLDIR]RDPocket.exe", "") { WorkingDirectory = "[INSTALLDIR]" }),
            new ManagedAction(ReadInstallDir, Return.ignore, When.Before, new Step("AppSearch"), Condition.NOT_Installed, Sequence.InstallExecuteSequence | Sequence.InstallUISequence) { Execute = Execute.firstSequence },
            new RegValue(WixSharp.RegistryHive.LocalMachine, PRODUCT_REGISTRY_KEY, INSTALL_DIR_VALUE, "[INSTALLDIR]") { AttributesDefinition = "Component:Permanent=yes" }
        )
        {
            // MSI: UpgradeCode = same for all versions. ProductId = different per version.
            GUID = uniqueProductCode,
            UpgradeCode = uniqueProductCode,
            ProductId = productVersionId,
            Description = "RDP client with live window resizing, saved connections and per-machine window memory.",
            EmitConsistentPackageId = true,
            Version = publicVersion,
            Language = "en-US",
            UI = WUI.WixUI_InstallDir,
            Platform = Platform.x64,
            Scope = InstallScope.perMachine,
            MajorUpgrade = new MajorUpgrade
            {
                Schedule = UpgradeSchedule.afterInstallInitialize,
                DowngradeErrorMessage = "A newer version of RDPocket is already installed.",
                AllowSameVersionUpgrades = true,
            },
            ControlPanelInfo = new ProductInfo
            {
                Manufacturer = "RDPocket",
                ProductIcon = productIcon,
                UrlInfoAbout = "https://github.com/yanziyuan/RDPocket",
                InstallLocation = "[INSTALLDIR]",
            },
            CustomUI = new DialogSequence()
                .On(NativeDialogs.WelcomeDlg, Buttons.Next, new ShowDialog(NativeDialogs.InstallDirDlg))
                .On(NativeDialogs.InstallDirDlg, Buttons.Back, new ShowDialog(NativeDialogs.WelcomeDlg)),
            OutFileName = Path.GetFileNameWithoutExtension(outputMsiPath),
            OutDir = Path.GetDirectoryName(outputMsiPath) ?? ".",
        };

        project.EnableResilientPackage();

        project.BuildMsi();
    }

    /// <summary>
    /// Reads the internal build number from the published assembly version.
    /// The version.props file owns the build number; the installer just uses it.
    /// </summary>
    private static Version ReadAssemblyVersion(string publishFolder)
    {
        var dll = Path.Combine(publishFolder, "RDPocket.dll");
        if (!System.IO.File.Exists(dll))
            return null;

        try
        {
            return System.Reflection.AssemblyName.GetAssemblyName(dll).Version;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Generates a deterministic ProductId (ProductCode) from the version.
    /// Must be different from UpgradeCode and unique per version.
    /// </summary>
    private static Guid ProductIdFromVersion(string version)
    {
        var bytes = Encoding.UTF8.GetBytes("RDPocket.ProductId." + version);
        using var md5 = MD5.Create();
        var hash = md5.ComputeHash(bytes);
        hash[6] = (byte)((hash[6] & 0x0F) | 0x40);
        hash[8] = (byte)((hash[8] & 0x3F) | 0x80);
        return new Guid(hash);
    }

    [CustomAction]
    public static ActionResult ReadInstallDir(Session session)
    {
        var currentInstallLocation = Registry.LocalMachine
            .OpenSubKey(PRODUCT_REGISTRY_KEY)?
            .GetValue(INSTALL_DIR_VALUE)
            .ToString();

        if (Directory.Exists(currentInstallLocation))
            session["INSTALLDIR"] = currentInstallLocation;

        return ActionResult.Success;
    }
}
